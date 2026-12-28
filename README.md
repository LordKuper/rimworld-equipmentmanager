# Equipment Manager

![RimWorld 1.3–1.7](https://img.shields.io/badge/RimWorld-1.3%E2%80%931.7-blue)
[![Steam Workshop](https://img.shields.io/badge/Steam-Workshop-blue?logo=steam)](https://steamcommunity.com/sharedfiles/filedetails/?id=2790435986)

Equipment Manager automatically assigns weapons and work tools to your RimWorld colonists. Set up loadouts for work, combat, or pacifist playstyles, then let your rules choose the best available equipment for each pawn.

## Key Features

- **Automatic loadout assignment** — Match pawns to loadouts using traits, skills, passions, capacities, and stats.
- **Manual control** — Assign a loadout yourself or opt individual pawns out of automatic assignment.
- **Customizable loadouts** — Start with roles such as Assault, Sniper, Support, and Pacifist, or create your own by combining primary weapons, sidearms, and tools.
- **Weapon rules** — Rank ranged and melee weapons using stat weights, limits, and item allowlists or blocklists.
- **Work-type tools** — Match tools to a pawn's work assignments and prioritize the stats that matter for each work type. On RimWorld 1.7, Equipment Manager can temporarily equip a useful carried tool for a supported task and restore the previous equipment when the task ends. This works with just the required mods.
- **Equip modes** — Choose a single best match, all available matches, or one tool per work type where the rule supports it.
- **Loadout cleanup** — Choose whether to automatically unequip weapons outside a pawn's loadout.
- **Cross-save import** — Export and import loadouts between saves.

## Compatibility

Equipment Manager supports **RimWorld 1.3–1.7**. Subscribe to [Equipment Manager on Steam Workshop](https://steamcommunity.com/sharedfiles/filedetails/?id=2790435986), enable it, and load the required mods before Equipment Manager.

- **RimWorld 1.3–1.5** require [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) and [Simple Sidearms](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256).
- **RimWorld 1.6** requires [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077), [Simple Sidearms](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256), and [LordKuper.Common](https://steamcommunity.com/sharedfiles/filedetails/?id=3531352422).
- **RimWorld 1.7** requires [Harmony](https://steamcommunity.com/sharedfiles/filedetails/?id=2009463077) and [LordKuper.Common](https://steamcommunity.com/sharedfiles/filedetails/?id=3531352422).

For manual installation, copy the mod folder into RimWorld's `Mods/` directory and use the same load order. In game, open **Manage loadouts** from the **Assign** tab to get started.

### Optional integrations on RimWorld 1.7

Load any optional mods you use before Equipment Manager.

- **Vanilla Expanded Framework** — Supports equipment rules for shields and melee weapons.
- **Simple Sidearms** handles sidearm and combat switches and uses its own work-tool switching setting.
- **Grab Your Tool!** equips and restores work tools supplied by Equipment Manager. If you also use Simple Sidearms, turn off **Tool use autoswitch** in Simple Sidearms and restart RimWorld.
- **Rules of Engagement** handles combat switching and weapon policies. Turn off **Tool switching** in Rules of Engagement so Equipment Manager, or Grab Your Tool! when active, can switch work tools. Choose either Simple Sidearms or Rules of Engagement as a combat provider.
- **Combat Extended** — Equipment Manager can manage ammunition targets for pawns whose gear it manages when CE's ammo system is enabled. When using Rules of Engagement with CE, enable its CE stand-down setting so CE can manage pawns with explicit CE loadouts.

Other mods that manage the same pawns' loadouts may conflict. Please report compatibility issues in the [Steam Workshop comments](https://steamcommunity.com/sharedfiles/filedetails/?id=2790435986).

## License

Equipment Manager is licensed under [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/). The source code is available in this repository.

## Special Thanks

- PeteTimesSix

## Support the Author

If you'd like to support continued development, you can [donate on Boosty](https://boosty.to/lordkuper/donate).

## Building from source

### Prerequisites

- .NET SDK 10.x (`dotnet` on PATH)
- RimWorld 1.7 installed; set `RIMWORLD_DIR` to the game installation directory containing `Assembly-CSharp.dll`
- `rimworld-common` sibling checkout at `..\rimworld-common` (or set `LORDKUPER_COMMON_DIR`)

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