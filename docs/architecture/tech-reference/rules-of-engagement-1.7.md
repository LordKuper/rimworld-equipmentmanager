---
responsibility:
  owns: observed Rules of Engagement 1.7 adapter candidate surface
  excludes: claimed interoperability and implementation authorization
  delegates_to: ../equipment-management.html, sprint verification evidence
---

# Rules of Engagement @ RimWorld 1.7 Workshop payload

## Canonical source

- [Workshop documentation](https://steamcommunity.com/sharedfiles/filedetails/?id=3809985752) and [maintainer explanation of CE settings](https://steamcommunity.com/workshop/filedetails/discussion/3809985752/581684201210810275/).
- Last verified: 2026-12-24, read-only inspection of installed package `asunib.RulesOfEngagement` and its 1.7 `AsuRimArmoury.dll`. The binary identity is recorded in the [sprint audit](../../../.asd/sprints/004-equipment-architecture/audit.md#criterion-check-and-gaps).

## Candidate surface for the fixture

- `WeaponPolicyDatabase`, `WeaponPolicy` and `CompArsenal` expose policy and tracked weapon state. Target the actual game and pawn. Policy assignment can affect a user's weapon preferences and off-hand state.
- `WorkGiver_LoadoutGear` can apply a policy to a pawn and schedule acquisition. Verify exact-item behavior even when two candidates have matching policy fields. The policy mutation and queued job are separate effects.
- `ArmourySettings.toolSwitching` gates the job-start work-tool path, which can change or restore the main hand. Policy application remains an independent writer. Read the setting supplied by the player.
- `Arsenal.SidearmsStoodDownForCE` reflects a CE stand-down setting and CE activity. Probe combat and loadout ownership separately.
- In the isolated fixture, RoE's normal policy application replaced an independently equipped tool even with Tool switching disabled. Deferring `PolicyApplier.Apply` and `WorkGiver_LoadoutGear.NonScanJob` while the pawn held the exact active tool preserved both the main and off-hand slots. Allowing policy to resume on draft returned the original rifle to the main hand and the tool to inventory. With the tested Combat Extended build, the main-hand policy job remained available with RoE's CE stand-down enabled and disabled. [Observed game cases](../../../.asd/sprints/004-equipment-architecture/test-plan.md#combat-extended-17-qualification)

These are observed implementation members. Bind only the operations proven by the approved runtime probes for the installed payload. Preserve player-owned policies and report unsupported or conflicting operations before enabling a write.
