---
responsibility:
  owns: Combat Extended 1.7 test build identity and observed loadout ownership surfaces
  excludes: release support claims and equipment-provider decisions
  delegates_to: ../equipment-management.html
---

# Combat Extended 17.0 test build

## Canonical source

- [Official 1.7-Test CI run](https://github.com/CombatExtended-Continued/CombatExtended/actions/runs/40142605897) at `677125d2567069fc0a1bdbe433eab3c6b333c0e0` and its [published archive](https://combatextended.lp-programming.com/CombatExtended-40142605897.zip).
- Verified on 2026-12-24 with Steam RimWorld `1.7.5041 rev1065`. The archive identifies itself as `CETeam.CombatExtended` version `17.0`. Its DLL SHA-256 is `d4f58fa40e7ea47542a08228373d52c449b98de70db8d15a83c00f43bc9b3261`. [Runtime evidence](../../../.asd/sprints/004-equipment-architecture/test-plan.md#combat-extended-17-qualification)

## Loadout and ammunition

- `LoadoutManager.AssignedLoadouts` reads the current game's pawn-to-loadout dictionary. Inspect the pawn's existing entry without adding it. A missing entry or an entry whose `Loadout.defaultLoadout` is true leaves the pawn outside CE's explicit loadout management path.
- `JobGiver_UpdateLoadout` reads the pawn's active loadout. Its explicit non-default path can drop excess equipped gear and request a replacement according to CE's own policy. Keep competing equipment writes out of this path and use the read-only assignment lookup to detect it.
- `Settings.EnableAmmoSystem` reflects the player-selected ammunition option. `CompAmmoUser.Props`, `CompProperties_AmmoUser.ammoSet`, `AmmoSetDef.ammoTypes`, and `AmmoLink.ammo` provide the specific weapon's allowed ammunition. `ProjectilePropertiesCE.armorPenetrationSharp` and `armorPenetrationBlunt` are the CE projectile fields used by the existing weapon scoring path.
