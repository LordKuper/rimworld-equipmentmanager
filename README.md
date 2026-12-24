# Equipment Manager

![RimWorld 1.3–1.7](https://img.shields.io/badge/RimWorld-1.3%E2%80%931.7-blue)
[![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-blue?logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=2790435986)

Equipment Manager automatically assigns weapons and work tools to your RimWorld colonists. Set up loadouts for different jobs and combat roles, then let your rules choose the best available equipment for each pawn.

## What it does

- **Loadouts** — combine primary weapons, sidearms, and tools. Assign a loadout manually, let the mod choose based on traits, skills, passions, capacities, and stats, or opt a pawn out.
- **Weapon rules** — rank ranged and melee weapons using stat weights, limits, and item allowlists or blocklists.
- **Work tools** — assign tools to match a pawn's work and prioritize the stats that matter for each work type. Choose how many matching tools to carry.
- **Equipment cleanup and sharing** — choose whether to remove unassigned weapons and export or import loadouts between saves.

### Colony slaves (RimWorld 1.7 with Ideology)

Use the **Pawn Types** filter to choose which loadouts apply automatically to free colonists, colony slaves, or both. Ordinary loadouts default to free colonists.

The standard **Slave** loadout starts with priority 5 and is eligible for colony slaves only. It starts with a rule for tools suited to assigned work, empty primary weapon and sidearm rules, and automatic weapon removal turned off. You can edit, assign, or delete it like any other loadout.

Set a loadout's priority to 0 to exclude it from automatic selection. You can still assign it manually.

## Installation and compatibility

Equipment Manager supports **RimWorld 1.3–1.7**. Subscribe to [Equipment Manager on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2790435986), enable it, and load its required mods first:

- [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077)
- [Simple Sidearms](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256)
- [LordKuper.Common](https://steamcommunity.com/sharedfiles/filedetails/?id=3531352422) for RimWorld 1.6 and 1.7

For manual installation, copy the mod folder into RimWorld's `Mods/` directory and use the same load order. In game, open **Manage loadouts** from the **Assign** tab to get started.

**Combat Extended** is optional. Equipment Manager can manage ammunition targets when CE's ammo system is enabled. Other mods that manage the same pawn's loadout can conflict.

The [Workshop description](WORKSHOP_DESCRIPTION.txt) is also maintained in this repository. For contributor details, see the [product requirements](docs/product/requirements.html) and [technology stack](docs/architecture/stack.html).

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

Current 1.7 assembly version: `1.7.1.1`. Earlier game versions retain their existing builds.

## License

Source code is provided for reference. All rights reserved by LordKuper unless otherwise stated.
