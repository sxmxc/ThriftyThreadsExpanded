# Thrifty Threads Expanded

[![Polyfill](https://polyfill.doomods.com/badge/thrifty-threads-expanded.svg)](https://polyfill.doomods.com/mod/thrifty-threads-expanded)
[![Release packages](https://github.com/sxmxc/ThriftyThreadsExpanded/actions/workflows/release.yml/badge.svg)](https://github.com/sxmxc/ThriftyThreadsExpanded/actions/workflows/release.yml)
[![Validate packages](https://github.com/sxmxc/ThriftyThreadsExpanded/actions/workflows/build.yml/badge.svg)](https://github.com/sxmxc/ThriftyThreadsExpanded/actions/workflows/build.yml)

Spiritual successor to the MoreClothing Schedule I mod that adds eleven NPC clothing items and accessories to Thrifty Threads.

## Requirements

- MelonLoader 0.7.1 or compatible
- S1API 3.1.4 or compatible
- `ThriftyThreadsExpanded_Il2cpp.dll` for the default/`beta` IL2CPP branch, or `ThriftyThreadsExpanded_Mono.dll` for the `alternate`/`alternate-beta` Mono branch

Install only the DLL for the runtime you use.

## Configuration and ModHub

The mod registers standard MelonPreferences under `ThriftyThreadsExpanded`. When ModHub 1.8 or newer is installed, an optional integration renders those same preferences in a dedicated ModHub panel. ModHub is not required for the mod itself. There is a master switch and a separate switch for every clothing item.

These options create purchasable copies of clothing assets already owned by the game and used by NPCs. The game assets are referenced at runtime; they are not included in this project or the release package. Restart the game after changing an option.

## Included clothing

- Police Tactical Vest
- Police Cap
- Respirator
- Hazmat Suit
- Police Utility Belt
- Fast Food Staff Shirt
- Fast Food Staff Cap
- Gas Station Staff Shirt
- Tucked T-Shirt
- Formal Clergy Gown
- Jessi's Shorts (default to muted denim blue, with other colors available in the shop)

Each item has an original store icon embedded in the mod DLL.

## Operator commands

Use PowerShell 7, Git, the .NET SDK and just on Windows. Install just with `scoop install just` if needed. Run `just` to list commands. The PowerShell implementations live in `scripts/`.

| Command | Result |
| --- | --- |
| `just setup` | Detect Steam installations and create the ignored `local.build.props`. Existing settings are preserved. |
| `just build` or `just build Mono` | Compile IL2CPP or Mono into `bin/` with deployment disabled. |
| `just package` | Build IL2CPP and refresh both its ZIP and the tracked DLL in `packages/mods/`. |
| `just package Mono` | Build Mono and refresh both its ZIP and the tracked DLL in `packages/mods/`. |
| `just package-all` | Build and package both runtimes. |
| `just verify` | Check both assembly names, versions, ZIP layouts and DLL bytes. Use `just verify Mono` or `just verify Il2cpp` for one runtime. |
| `just version` | Print the stable semantic version from `Utils/Constants.cs`. |

For separate game installs, use `just setup "D:\Games\Schedule I Alternate" "E:\Games\Schedule I"`. Append `force` to replace existing settings. Append `deploy` after `force` to enable deployment for direct MSBuild builds. The just build and package commands always disable deployment.

## Preparing a release

Choose one bump after committing your source changes.

| Command | Use for | Example |
| --- | --- | --- |
| `just version bump patch` | Compatible fixes | 1.2.3 → 1.2.4 |
| `just version bump minor` | Compatible features | 1.2.3 → 1.3.0 |
| `just version bump major` | Breaking changes | 1.2.3 → 2.0.0 |

Each bump creates a local `chore(release)` commit for `Utils/Constants.cs` only. It stops if that file has pending changes. The mod and assembly use the same version. Bumping leaves packages, tags and remotes alone.

Before pushing, run `just package-all` and `just verify`, then commit both ZIPs and both DLLs in `packages/`. Use that commit for the release tag. A version bump alone leaves the old DLLs in Git and will fail validation.

## GitHub Actions

- **Push or pull request** — `build.yml` runs separate Windows checks for IL2CPP and Mono. Each checks the assembly name and version and confirms the committed ZIP contains only the matching DLL under `mods/`, byte for byte.
- **Published GitHub release** — `release.yml` checks out the release tag and verifies both packages before uploading either ZIP. It replaces assets with matching names. Pushing a tag alone does not publish a release.

Both workflows call the scripts directly. They do not compile the mod or run the game. A stale DLL and matching ZIP with the same version can still pass. Local builds require the game references for each runtime.

The project does not redistribute game assemblies, decompiled source, generated IL2CPP wrappers or game artwork.
