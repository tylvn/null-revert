# Null Revert

[简体中文](README.zh-CN.md) | English

A standalone, in-place balance revert mod for **Slay the Spire 2** (tested on **v0.115.0**).

It changes the vanilla Defect attack card **Null** directly — **no new card is created and the original card is not disabled**. Existing decks, saves, card pools, deck stats, and localization all keep using the same card ID.

## What changes

| | Vanilla | Reverted |
|---|---|---|
| Base Weak applied | 1 | **2** |
| Upgraded Weak applied | 2 | **3** |
| Damage | 10 (13 upgraded) | unchanged |
| Channel Dark | 1 | unchanged |

Because `PowerVar<WeakPower>` is a dynamic variable, the card description updates automatically in **all 17 game languages** — no localization or PCK overrides are shipped.

## Compatibility

- **No framework dependency** (does not require BaseLib / RitsuLib).
- **No PCK** (`has_pck: false`), so it cannot conflict with art/text asset packs.
- Patches the vanilla `MegaCrit.Sts2.Core.Models.Cards.Null` at runtime with Harmony. The type is resolved reflectively with a namespace-independent fallback, so even a class move does not prevent the DLL from loading.
- **Five independent guard layers**, each installed in its own `try/catch`:
  1. `Null.CanonicalVars` getter — sets the canonical `WeakPower` base value to `2` (seeds every fresh instance, clone, downgrade and preview).
  2. `CardModel.DynamicVars` getter (scoped to `Null`) — self-healing check that enforces `2` / `3` based on upgrade level.
  3. `Null.OnUpgrade` postfix — pins the post-upgrade value to `3` even if another mod alters the upgrade step.
  4. `CardModel.UpgradeInternal` postfix (scoped to `Null`) — covers alternative upgrade paths.
  5. `Null.OnPlay` prefix — guarantees the exact amount passed to `PowerCmd.Apply<WeakPower>`.
- If a future game update renames one member, the remaining layers keep the revert active and the log reports which layer failed. `affects_gameplay: true` for multiplayer compatibility checks.

## Installation

1. Subscribe to the mod on the [Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=3866715436) (recommended), **or** manually place `NullRevert.dll` and `NullRevert.json` into:
   ```
   <Steam>/steamapps/common/Slay the Spire 2/mods/NullRevert/
   ```
2. The manifest declares `has_dll: true`, `has_pck: false`, and `min_game_version: "0.115.0"`.
3. Launch the game. Modded saves are stored separately from vanilla saves.

## Building from source

Requirements: .NET SDK 9.0+ and a local copy of Slay the Spire 2 (references `sts2.dll`, `0Harmony.dll`, and `GodotSharp.dll` from the game's `data_sts2_windows_x86_64` folder — those proprietary DLLs are **not** included in this repository).

```bash
dotnet build NullRevert.csproj -c Release -o content
cp NullRevert.json content/
```

Or override the game path:

```bash
dotnet build NullRevert.csproj -c Release -p:Sts2DataDir="D:\Games\Slay the Spire 2\data_sts2_windows_x86_64" -o content
```

The `content/` folder is also the exact payload for Mega Crit's `ModUploader.exe`.

## Files

- `src/ModEntry.cs` — `[ModInitializer]` entry point and guarded Harmony installation.
- `src/NullCardPatches.cs` — the five in-place patches.
- `NullRevert.json` — game mod manifest.
- `design/make_previews.py` — generator for the Workshop preview images.
- `workshop/image.png`, `workshop/previews/` — Workshop preview artwork.

## License

Source code is released under MIT (see `LICENSE`). Slay the Spire 2 assets and game assemblies belong to Mega Crit Games; this mod does not redistribute them.
