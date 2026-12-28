---
responsibility:
  owns: original Simple Sidearms 1.6 Workshop payload and EM adapter reference
  excludes: ownership decisions and runtime verification results
  delegates_to: ../equipment-management.html
---

# Simple Sidearms @ original v1.6 payload

## Canonical source

- [Original source](https://github.com/PeteTimesSix/SimpleSidearms) and [Workshop item](https://steamcommunity.com/sharedfiles/filedetails/?id=927155256).
- Last verified: 2026-12-24, from the installed original v1.6 DLL, the existing EM call sites, and the original work hooks.

## Adapter surface

- `Extensions.GetCarriedWeapons` and `StatCalculator.CanPickupSidearmInstance` inspect an explicit pawn and candidate item. Check that the selected read paths leave provider state unchanged.
- `CompSidearmMemory` is scoped to the pawn. Use the existing remembered preference semantics. Separate read-only projection from memory writes, and verify whether a lookup initializes memory.
- `SidearmsDefOf.EquipSecondary` and `WeaponAssingment.DropSidearm` target an explicit pawn and item. They can queue acquisition or move an item and alter its memory or availability. Recheck ownership and actual custody around use.
- `Settings.ToolAutoSwitch` gates SS tool callbacks when a toil is created. Inspect the active setting. The existing player-facing setting is **Tool use autoswitch**. Fixture tests use a fresh game launch after changes and verify independent combat and restore paths.
- `JobGiver_QuicklySwitchWeapons.TryGiveJobStatic(Pawn, bool)` can invoke `WeaponAssingment.equipBestWeaponFromInventoryByPreference` separately from tool autoswitch. The pinned SS + GYT fixture observed SS select the exact work tool again after GYT restored the previous primary with tool autoswitch disabled. Use the actual idle call and exact work item to qualify coordination. Preserve the player's settings, combat choices and stored weapon preferences. [Observed game case](../../../.asd/sprints/004-equipment-architecture/test-plan.md#grab-your-tool-pre-implementation-handoff-probes)

The original package ID is `PeteTimesSix.SimpleSidearms`. Audited DLL SHA-256 `703fda907021f9d76cf6df6941e73b519a7d0a28b022d67acafaed44a40a1f40`. Its metadata advertises RimWorld through 1.6. Prior EM evidence on 1.7 is partial, so repeat the interaction checks on the final 1.7 build.
