# Equipment Manager

![RimWorld 1.3–1.7](https://img.shields.io/badge/RimWorld-1.3%E2%80%931.7-blue)
![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-blue?logo=steam)

Automatically assigns weapons, tools, and loadouts to colonists based on configurable scoring rules. Supports ranged weapons, melee weapons, multi-tool assignments, work-type scoring, and sidearm management via Simple Sidearms.

Current [requirements](docs/product/requirements.html) and [technology stack](docs/architecture/stack.html) describe the 1.7 implementation.

## What it does

- **Loadouts** — define named equipment sets (primary weapon, sidearms, tools) and auto-assign them to colonists by trait, skill, passion, work capacity, or stat thresholds.
- **Ranged / melee weapon rules** — score weapons by stat weights and limits; auto-equip the best available weapon per colonist.
- **Tool rules** — assign work-type tools per work type (e.g. a mining pick for Miners, a chef's knife for Cooks), with equip-mode control.
- **Work-type rules** — configure per-work-type stat weights that drive tool scoring.
- **Simple Sidearms integration** — assign sidearms alongside primary weapons using the same rule system.
- **Combat Extended integration** — optional reflective integration; ammo count targets work when CE is loaded.

### Colony slaves (RimWorld 1.7 with Ideology)

Enable the Equipment Manager option in RimWorld's Mod Settings to manage equipment for colony slaves under your control. The option starts off.

Eligible slaves start with a dedicated loadout that selects tools for their assigned work. Its initial rules leave existing weapons in place and provide no primary weapon or sidearms. You can edit the loadout and assign it manually. The loadout cannot be deleted and is excluded from automatic selection for other colonists.

On first use in an older save, the dedicated loadout becomes the default for slaves with an existing Auto assignment because older saves record the default and a manual choice of Auto the same way. Existing manual loadout assignments and selections made after the update are preserved.

## Dependencies

| Dependency | Required | Notes |
|---|---|---|
| **RimWorld** | Yes | Version 1.3–1.7 (game host) |
| **Harmony** (`brrainz.harmony`) | Yes | Hard runtime dependency; load before this mod |
| **Simple Sidearms** (`petetimessix.simplesidearms`) | Yes | Hard runtime dependency; sidearm assignment requires it |
| **LordKuper.Common** (`LordKuper.Common`) | Yes (1.6 and 1.7) | Shared stat/filter/UI library; 1.7 currently requires the local installation described below |
| **Combat Extended** | No | Optional soft integration via reflection; load before Equipment Manager if used |

## Installing

For versions through 1.6, install via the [Steam Workshop](https://steamcommunity.com/workshop/) and subscribe to the required dependencies (Harmony, Simple Sidearms, LordKuper.Common).

For 1.7, the [Common Workshop item](https://steamcommunity.com/sharedfiles/filedetails/?id=3531352422) currently lists support only through 1.6. Until its 1.7 update is published, install Common separately from the [tested source revision](https://github.com/LordKuper/rimworld-common/tree/e972a9f7e52d57b2b9716fb2320239dbfb6017e8): copy its `About/` and `1.7/` directories into a `LordKuper.Common` directory under RimWorld's `Mods/`, and load it before Equipment Manager. Avoid enabling a second Common copy. The tested Common DLL is version 1.7.0.0, SHA-256 `8FFF38F920B7CE2349C22DC080C13AEC7A57813500988D8082D70AD254D623C5`. Confirm the Workshop item supplies the 1.7 build before publishing this mod's 1.7 release.

For manual installation, copy the mod folder into your RimWorld `Mods/` directory and ensure all required dependencies are also installed and load-ordered before Equipment Manager.

## Building from source

### Prerequisites

- .NET SDK 10.x (`dotnet` on PATH)
- RimWorld 1.7 installed; set `RIMWORLD_DIR` to the game installation directory containing `Assembly-CSharp.dll`
- `rimworld-common` sibling checkout at `..\rimworld-common` (or set `LORDKUPER_COMMON_DIR`)
- Simple Sidearms DLL; set `SIMPLE_SIDEARMS_DIR` to the folder containing `SimpleSidearms.dll`

### Build

```shell
dotnet build Source/EquipmentManager.slnx -c Release
```

Debug and Release output goes to `1.7/Assemblies/LordKuper.EquipmentManager.dll`. Build Release last when preparing the distributed DLL.

### Test

```shell
dotnet test Source/EquipmentManager.slnx
```

### Lint / format

```shell
# Check formatting
dotnet format Source/EquipmentManager.slnx --verify-no-changes

# Apply formatting
dotnet format Source/EquipmentManager.slnx
```

## Version

Current 1.7 assembly version: `1.7.1.0`. Earlier game versions retain their existing builds.

## License

Source code is provided for reference. All rights reserved by LordKuper unless otherwise stated.
