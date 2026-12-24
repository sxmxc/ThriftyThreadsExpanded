#if IL2CPP
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppScheduleOne;
using Il2CppScheduleOne.Core.Avatar;
using Il2CppScheduleOne.Clothing;
using Il2CppScheduleOne.DevUtilities;
using Il2CppScheduleOne.ItemFramework;
#else
using ScheduleOne;
using ScheduleOne.Core.Avatar;
using ScheduleOne.Clothing;
using ScheduleOne.DevUtilities;
using ScheduleOne.ItemFramework;
#endif
using HarmonyLib;
using ThriftyThreadsExpanded.Utils;
using S1API.Items;
using ApiClothingColor = S1API.Items.Clothing.ClothingColor;
using ApiClothingItemCreator = S1API.Items.Clothing.ClothingItemCreator;
using ApiClothingSlot = S1API.Items.Clothing.ClothingSlot;
using UnityEngine;

namespace ThriftyThreadsExpanded;

internal static class ClothingInjector
{
    private static readonly object RegistrationGate = new();
    private static bool _registrationInProgress;
    private static bool _warnedAboutBaseDefinition;
    private static readonly HashSet<string> WarnedUnavailableAvatarObjects = new(StringComparer.OrdinalIgnoreCase);

    public static void RegisterAll()
    {
        lock (RegistrationGate)
        {
            if (_registrationInProgress)
            {
                return;
            }

            _registrationInProgress = true;
        }

        try
        {
            RegisterAllCore();
        }
        finally
        {
            lock (RegistrationGate)
            {
                _registrationInProgress = false;
            }
        }
    }

    private static void RegisterAllCore()
    {
        var registry = Singleton<Registry>.Instance;
        if (registry is null)
        {
            Log.Warning("Registry is not ready; clothing registration will be retried.");
            return;
        }

        var baseDefinition = FindBaseDefinition(registry);
        if (!baseDefinition && !_warnedAboutBaseDefinition)
        {
            Log.Warning($"Could not find base item '{Constants.BaseDefinitionName}'. New items will use reduced defaults.");
            _warnedAboutBaseDefinition = true;
        }

        var enabledCount = 0;
        var registeredCount = 0;
        foreach (var variant in ClothingVariants.All)
        {
            variant.Definition = null;
            if (!ModPreferences.IsEnabled(variant))
            {
                continue;
            }

            enabledCount++;
            if (TryFindExisting(registry, variant.Id, out var existing))
            {
                variant.Definition = existing;
                registeredCount++;
                continue;
            }

            var definition = BuildDefinition(variant, baseDefinition, registry);
            if (!definition)
            {
                Log.Warning($"Failed to create ClothingDefinition for '{variant.Id}'.");
                continue;
            }

            // Keep runtime-created assets alive between Registry.Awake and shop Start.
            definition!.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            variant.Definition = definition;
            registeredCount++;
            Log.Message($"Registered clothing item: {variant.Name} ({variant.Id}).");
        }

        if (registeredCount != enabledCount)
        {
            Log.Warning($"Registered {registeredCount}/{enabledCount} enabled clothing items; missing items will be retried.");
        }
        else
        {
            Log.Message($"Registered {registeredCount} enabled NPC clothing copies.");
        }
    }

    private static ClothingDefinition? FindBaseDefinition(Registry registry)
    {
        foreach (var definition in registry.GetAllItems())
        {
            if (definition && definition!.name == Constants.BaseDefinitionName)
            {
#if IL2CPP
                return definition.TryCast<ClothingDefinition>();
#else
                return definition as ClothingDefinition;
#endif
            }
        }

        return null;
    }

    private static bool TryFindExisting(Registry registry, string id, out ClothingDefinition? result)
    {
        foreach (var definition in registry.GetAllItems())
        {
            if (!definition || !string.Equals(definition!.ID, id, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

#if IL2CPP
            result = ((Il2CppObjectBase)definition).TryCast<ClothingDefinition>();
#else
            result = definition as ClothingDefinition;
#endif
            return result;
        }

        result = null;
        return false;
    }

    private static ClothingDefinition? BuildDefinition(
        ClothingVariant variant,
        ClothingDefinition? baseDefinition,
        Registry registry)
    {
        try
        {
            var avatarObject = ResolveAvatarObject(variant);
            if (!avatarObject)
            {
                if (WarnedUnavailableAvatarObjects.Add(variant.Id))
                {
                    Log.Warning($"Skipped clothing item '{variant.Id}': no AvatarObject was found for '{variant.AssetPath}'.");
                }
                return null;
            }

            WarnedUnavailableAvatarObjects.Remove(variant.Id);

            if (variant.Id == ClothingVariants.JessiShortsId)
                avatarObject = JessiShortsPatches.GetShortsTemplate(avatarObject!);

            var builder = baseDefinition
                ? ApiClothingItemCreator.CloneFrom(baseDefinition!.ID)
                : ApiClothingItemCreator.CreateBuilder();
            if (builder is null)
            {
                return null;
            }

            builder
                .WithBasicInfo(variant.Id, variant.Name, variant.Description, ItemCategory.Clothing)
                .WithPricing(variant.Price)
                .WithStackLimit(1)
                .WithSlot((ApiClothingSlot)(int)variant.Slot)
                .WithApplicationType(variant.ApplicationType)
                .WithColorable(variant.Colorable)
                .WithDefaultColor((ApiClothingColor)(int)variant.DefaultColor)
                .WithBlockedSlots();

            // Schedule I 0.4.7 replaced ClothingAssetPath with an AvatarObject.
            // The beta S1API asset-path setter cannot resolve the legacy paths
            // used by this mod, so bind the resolved object before Build()
            // registers the definition with the game's registry.
            var nativeDefinition = AccessTools.Property(builder.GetType(), "ClothingDefinition")?.GetValue(builder);
            var avatarProperty = nativeDefinition is null
                ? null
                : AccessTools.Property(nativeDefinition.GetType(), nameof(ClothingDefinition.ClothingAvatarObject));
            if (avatarProperty is null)
            {
                Log.Error($"Skipped clothing item '{variant.Id}': S1API did not expose its native clothing definition.");
                return null;
            }

            avatarProperty.SetValue(nativeDefinition, avatarObject);

            var icon = IconLoader.Load(variant.Id);
            if (icon)
            {
                builder.WithIcon(icon!);
            }

            builder.Build();
            return TryFindExisting(registry, variant.Id, out var definition) ? definition : null;
        }
        catch (Exception exception)
        {
            // S1API registers the native definition before completing Build().
            // If a later step fails, the next registration attempt must adopt
            // that definition instead of inserting the same ID again.
            if (TryFindExisting(registry, variant.Id, out var partiallyRegistered))
            {
                Log.Warning($"Recovered partially registered clothing item '{variant.Id}' after build failure: {exception.GetBaseException().Message}");
                return partiallyRegistered;
            }

            Log.Error($"S1API failed to build clothing item '{variant.Id}': {exception}");
            return null;
        }
    }

    private static AvatarObject? ResolveAvatarObject(ClothingVariant variant)
    {
        var direct = Resources.Load<AvatarObject>(variant.AssetPath);
        if (direct)
        {
            return direct;
        }

        var expectedName = string.IsNullOrWhiteSpace(variant.AvatarObjectName)
            ? variant.AssetPath[(variant.AssetPath.LastIndexOf('/') + 1)..]
            : variant.AvatarObjectName;
        AvatarObject? closestMatch = null;
        var closestMatchScore = 0;
        foreach (var candidate in Resources.LoadAll<AvatarObject>(string.Empty))
        {
            if (candidate && (string.Equals(candidate.name, expectedName, StringComparison.OrdinalIgnoreCase)
                              || string.Equals(candidate.Id, expectedName, StringComparison.OrdinalIgnoreCase)))
            {
                Log.Message($"Resolved 0.4.7 avatar object '{candidate.name}' for '{variant.Id}'.");
                return candidate;
            }

            if (!candidate)
            {
                continue;
            }

            var score = CountNameTokensInCommon(variant.Name, candidate.name);
            if (score > closestMatchScore)
            {
                closestMatch = candidate;
                closestMatchScore = score;
            }
        }

        if (closestMatch && closestMatchScore >= 2)
        {
            Log.Message($"Resolved renamed 0.4.7 avatar object '{closestMatch!.name}' for '{variant.Id}'.");
            return closestMatch;
        }

        return null;
    }

    private static int CountNameTokensInCommon(string left, string right)
    {
        var leftTokens = TokenizeName(left);
        var rightTokens = TokenizeName(right);
        return leftTokens.Count(token => rightTokens.Contains(token));
    }

    private static HashSet<string> TokenizeName(string value)
    {
        return value
            .Split(new[] { ' ', '-', '_', '/' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(token => token.Trim().ToLowerInvariant())
            .Where(token => token.Length > 2 && token != "staff")
            .ToHashSet(StringComparer.Ordinal);
    }
}
