using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
#if IL2CPP
using Il2CppScheduleOne;
using Il2CppScheduleOne.Avatar;
using Il2CppScheduleOne.Clothing;
using Il2CppScheduleOne.Core.Avatar;
using Il2CppScheduleOne.ItemFramework;
using Il2CppScheduleOne.UI.Shop;
#else
using ScheduleOne;
using ScheduleOne.Avatar;
using ScheduleOne.Clothing;
using ScheduleOne.Core.Avatar;
using ScheduleOne.ItemFramework;
using ScheduleOne.UI.Shop;
#endif
using static ThriftyThreadsExpanded.ClothingVariants;

namespace ThriftyThreadsExpanded;

// Saves and checkout store a palette index. Only these shorts interpret Navy
// as the MainColor from Jessi's outfit.
[HarmonyPatch]
internal static class JessiShortsPatches
{
    private static readonly Color Denim = new(0.29130042f, 0.35267407f, 0.5000099f);
    private static ShopColorPicker? _denimPicker;
    private static AvatarObject? _shorts;

    // The base outfit already includes maleunderwear. ApplyAvatarObject skips
    // duplicate IDs, so both the definition and the library need the same copy.
    internal static AvatarObject GetShortsTemplate(AvatarObject source)
    {
        if (!_shorts)
        {
            if (source.Id != "maleunderwear")
                throw new InvalidOperationException($"Unexpected shorts template '{source.Id}'.");

            // Keep the template dormant while preserving activeSelf on its clones.
            var holder = new GameObject("Thrifty Threads Expanded - Templates");
            holder.SetActive(false);
            UnityEngine.Object.DontDestroyOnLoad(holder);
            try
            {
                var copy = UnityEngine.Object.Instantiate(source, holder.transform, false);
#if IL2CPP
                copy._id = JessiShortsId;
#else
                AccessTools.Field(typeof(AvatarObject), "_id").SetValue(copy, JessiShortsId);
#endif
                copy.name = "Jessi's Shorts";
                if (copy.Id != JessiShortsId || source.Id != "maleunderwear")
                    throw new InvalidOperationException("Failed to give Jessi's Shorts a separate avatar ID.");
                _shorts = copy;
            }
            catch
            {
                UnityEngine.Object.Destroy(holder);
                throw;
            }
        }

        RegisterShorts();
        return _shorts!;
    }

    // The item registry can awaken before or after the game builds this lookup.
    [HarmonyPostfix]
    [HarmonyPatch(typeof(AvatarObjectLibrary), nameof(AvatarObjectLibrary.Initialize))]
    private static void RegisterShorts()
    {
        if (!_shorts)
            return;

#if IL2CPP
        var objects = AvatarObjectLibrary._avatarObjects;
#else
        var objects = AccessTools.Field(typeof(AvatarObjectLibrary), "_avatarObjects")
            .GetValue(null) as Dictionary<string, AvatarObject>;
#endif
        if (objects == null)
            return;

        objects[JessiShortsId] = _shorts!;
        Log.Message($"Registered avatar object '{JessiShortsId}' for Jessi's Shorts.");
    }

    [HarmonyPrefix]
    [HarmonyPatch(typeof(ClothingInstance), nameof(ClothingInstance.GetSerializedAvatarObject))]
    private static bool ApplyDenim(ClothingInstance __instance, ref SerializedAvatarObject __result)
    {
        if (__instance.Color != JessiDenim || __instance.ID != JessiShortsId)
            return true;

#if IL2CPP
        var definition = __instance.Definition.TryCast<ClothingDefinition>();
#else
        var definition = __instance.Definition as ClothingDefinition;
#endif
        if (!definition || !definition!.ClothingAvatarObject)
            return true;

        __result = definition.ClothingAvatarObject.SerializeWithPrimaryColor(Denim);
        return false;
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShopColorPicker), nameof(ShopColorPicker.Open))]
    private static void SelectDenim(ShopColorPicker __instance, ItemDefinition __0)
    {
        if (__0.ID != JessiShortsId)
            return;

        _denimPicker = __instance;
        var button = DenimButton(__instance);
        button.transform.Find("Color").GetComponent<Image>().color = Denim;
        AccessTools.Method(typeof(UIPanel), "Select", new[] { typeof(UISelectable), typeof(bool) })
            ?.Invoke(__instance.Panel, new object[] { button, false });
        PreviewDenim(__instance, JessiDenim);
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShopColorPicker), "ColorHovered")]
    private static void PreviewDenim(ShopColorPicker __instance, EClothingColor __0)
    {
        if (__instance == _denimPicker && __0 == JessiDenim)
        {
            __instance.AssetIconImage.color = Denim;
            __instance.ColorLabel.text = "Muted Denim";
        }
    }

    [HarmonyPostfix]
    [HarmonyPatch(typeof(ShopColorPicker), nameof(ShopColorPicker.Close))]
    private static void RestoreNavy(ShopColorPicker __instance)
    {
        if (__instance != _denimPicker)
            return;

        _denimPicker = null;
        DenimButton(__instance).transform.Find("Color").GetComponent<Image>().color =
            ClothingColorExtensions.GetActualColor(JessiDenim);
    }

    private static UISelectable DenimButton(ShopColorPicker picker)
    {
#if IL2CPP
        return picker.colorButtons[(int)JessiDenim];
#else
        var buttons = (List<UISelectable>)AccessTools.Field(typeof(ShopColorPicker), "colorButtons").GetValue(picker);
        return buttons[(int)JessiDenim];
#endif
    }
}
