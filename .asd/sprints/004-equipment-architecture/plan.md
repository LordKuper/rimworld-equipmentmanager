---
responsibility:
  owns: implementation task breakdown, task status, and sprint-specific completion checks
  excludes: requirements, architecture decisions, code, and review findings
  delegates_to: design/ for decisions, test-plan.md for verification, reviews/ for findings
---

# Plan

## Overview

Deliver the reviewed Equipment Manager architecture for RimWorld 1.7. Preserve the existing package and behavior for RimWorld 1.3–1.6. Use the approved equipment architecture, sprint requirements, and installed-build audit as inputs for the tasks.

1. Establish a playable original Simple Sidearms baseline, isolated profiles for the six configurations, and a repeatable large-colony measurement. Record the shared Simple Sidearms parity workload and the native-work workload with thresholds agreed before behavior changes. Qualify runtime evidence separately from the automated build.
2. Extract assignment, management, and equipment usage at the existing control points. Compare original Simple Sidearms behavior before introducing standalone management. Preserve loadout rules, item claims, cleanup preferences and existing Combat Extended and Vanilla Expanded Framework behavior.
3. Implement native work selection and guarded restoration against verified effect timing. Carry the minimum necessary save references. Verify manual overrides, combat takeovers and an interrupted return after reload.
4. Prove the Rules of Engagement exact-item and handoff contract before implementing its affected paths. Verify Grab Your Tool! handoffs and settings with standalone management and with both supported external weapon providers. A confirmed scope gap goes to the user before the affected implementation.
5. Validate the release build and all required configurations, preserve legacy artifacts and existing player data, and update the player descriptions for the verified release. Produce the Steam Workshop change note after the sprint PR is confirmed merged.

Baseline planning build: Release succeeded with 0 warnings and 0 errors on the installed RimWorld 1.7 environment and the original SS 1.6 assembly. Output was written to ignored scratch instead of the release directory. The working colony fixture and native-work measurements remain open.

## Definition of Done

Standing DoD applies (sprint-lifecycle.md, "Plan file format").

- CL-1: Record a playable RimWorld 1.7 baseline, pinned dependency payloads, and isolated configurations before changing behavior. Agree measurement thresholds before implementation and verify the original SS parity and active native work workloads against their documented comparators.
- CL-2: Record the Release build, test and localization results, and in-game evidence tied to the exact candidate DLL. Cover all six configurations and the CE and VEF regression cases. Exercise an existing save and verify legacy artifact bytes and dependency resolution. Resolve failures or return an affected compatibility claim for a scope decision.
- Before the PR, synchronize the verified player-facing dependency and compatibility information in `README.md`, `WORKSHOP_DESCRIPTION.txt`, and the applicable in-game description. After confirmed merge, prepare the Steam Workshop change note from the merged changes and version.

## Tasks

### Task 1: Extract the equipment boundaries with original SS parity
Material risk: change: original SS behavior and existing assignment priority

Paths: `EquipmentManagerMapComponent.cs`, the provider binding in `EquipmentManagerMod.cs`, and new internal equipment contracts and SS adapter under `Source/EquipmentManager/`; compile references in `EquipmentManager.csproj` and `Source/Directory.Build.props`.

- [ ] Extract the ordered assignment flow, preserving loadouts, ranking, stable instance claims, and explicit removal intent. Route transfers through management and leave usage with the resolved owner. Keep CE ammo and VEF entry points working. AC-1, AC-3, AC-10.
- [ ] Bind the original SS operations at the integration boundary using the pinned [SS reference](../../../docs/architecture/tech-reference/simple-sidearms-1.6.md). Preserve its restrictions, memory, restore, combat switching, and work switching when configured. Remove the direct SS build reference and compare the extracted path against the playable baseline before enabling native behavior. AC-3, AC-4, AC-10, AC-12.

### Task 2: Enable native equipment management on RimWorld 1.7
Material risk: change: exact-item custody and precedence during native transfers

Paths: native management and ownership binding under `Source/EquipmentManager/`, the map component's management calls, and `About/About.xml` 1.7 dependency override.

- [ ] Add host-backed equip, inventory, replacement, and removal operations. Validate exact identity, ownership, eligibility and carry limits at execution; preserve combat and manual actions. Authorize cleanup only for the existing intents and preferences. Keep vanilla combat usage in the standalone profile. AC-1, AC-2, AC-3, AC-9.
- [ ] Enable the standalone profile and native fallback per operation. Report owner and capability failures with bounded diagnostics. Remove the SS requirement only from the 1.7 dependency override and check build and loading with Harmony and LordKuper.Common and without optional equipment mods. AC-2, AC-3, AC-10, AC-11.

### Task 3: Implement native work selection and the tool lifecycle
Material risk: change: work stat read timing and persisted custody of equipped items

Paths: native work usage under `Source/EquipmentManager/`, job/toil hooks, `ToolRule.cs`, `ToolCache.cs`, and `EquipmentManagerGameComponent*.cs` for lifecycle persistence.

- [ ] Resolve work context from the verified [RimWorld 1.7 host](../../../docs/architecture/tech-reference/rimworld-1.7.md) at the job or toil boundary at which stats are consumed. Cover the approved effect groups and extension contract, including an explicit unsupported outcome. Score the equipped and eligible carried items with the same rule weights as assignment, applying pawn baselines, limits, and positive and negative modifiers. A switch requires material benefit. AC-7, AC-8.
- [ ] Equip for the effect window and return through management when safe. Handle interruption, combat, player override, an originally empty slot, custody loss, and capacity-limited returns. Persist the minimum active and pending state with exact item references and revalidate on load; retain established save and import/export contracts. AC-2, AC-9, AC-10.
- [ ] Bound reevaluation to meaningful changes and capture diagnostic reasons without inventory or stat scans every tick. Compare the active large-colony workload to the agreed native-work baseline. AC-8, AC-11, AC-12.

### Task 4: Integrate Rules of Engagement after the handoff is proven
Material risk: change: external weapon custody and CE ownership during handoff

Paths: RoE adapter and provider binding under `Source/EquipmentManager/`, with only the management and work entry points required for the proven handoff.

- [ ] Follow the proven [RoE contract](../../../docs/architecture/tech-reference/rules-of-engagement-1.7.md) to deliver exact assigned instances, preserve restrictions and custody, and keep EM work tools in inventory when idle. Restore or hand control back to RoE after work and yield to combat according to active RoE and CE ownership settings. AC-3, AC-5, AC-9, AC-10.
- [ ] Verify EM + RoE with pinned settings and evidence for the assigned instance, queued job, slot ownership, and combat takeover. AC-5, AC-12.

### Task 5: Integrate Grab Your Tool! across all three profiles
Material risk: change: provider restore and shared-slot ownership under draft and combat

Paths: GYT adapter and owner binding under `Source/EquipmentManager/`, plus the applicable work and management handoff points.

- [ ] Supply assigned tools while GYT owns work usage. Preserve GYT's equip and restore authority, honor player and combat precedence, and disable competing work paths through verified ownership and settings. AC-3, AC-6, AC-9.
- [ ] Verify GYT alone and alongside SS and RoE on the pinned [GYT package](../../../docs/architecture/tech-reference/grab-your-tool-1.7.0.md). Record the settings and observed boundaries for both overlaps, including draft transitions, interrupted work, and conflicting ownership. AC-4, AC-5, AC-6, AC-12.

### Task 6: Prepare and verify the RimWorld 1.7 release package
Material risk: artifact: version, dependencies, and shipped binary identity
Reachability: impl writes the candidate DLL and records its SHA-256 at packaging; impl-test reads it before running the runtime matrix; pr checks it against the branch submitted for merge; interrupted at push, the local sprint branch holds the candidate DLL and recorded hash and pr rechecks the remote revision after retry

Paths: release package and version metadata, player-facing descriptions, and persistent architecture and release documentation if validation requires a correction.

- [ ] Apply the established feature-sprint version rule. Build the final 1.7 DLL from final source and retain its SHA-256 with the build evidence. Verify legacy package bytes and per-version dependency resolution. AC-10, AC-12.
- [ ] Reflect the validated dependency and compatibility matrix consistently in the README, the Workshop-formatted description, and the in-game description. Check against the persistent architecture page and approved ADRs. AC-10, AC-12.

## Dependencies

| Wave | Tasks |
|---|---|
| 1 | 1 |
| 2 | 2 |
| 3 | 3 |
| 4 | 4 |
| 5 | 5 |
| 6 | 6 |

- Each wave builds on the previous one. Serial waves keep shared map-component, owner-binding, and release edits under one active task at a time. Wave 2 requires original SS parity from Wave 1. Waves 4 and 5 depend on their provider evidence even when the previous wave passes.
- Keep the existing test callers building: `ItemRuleAndLoadoutTests.cs` (CE ammo), `SlaveLoadoutTests.cs` (pawn type serialization and import), `WorkTypeThingRuleTests.cs` (Common work-type mapping), and `StateIsolationTestBase.cs` (static state). The plan expects compatible contracts for these callers. Run the existing test project build before work that depends on a changed contract.
- Before behavior implementation, the orchestrator and tester establish a playable isolated baseline and qualify the exact mod payloads, settings and workload. Use controlled paired original SS runs before and after the extraction. For native work, compare a standalone large colony that exercises real tool switches and restores against matched runs on the same host and mandatory dependencies without the native work engine. Fix warm-up, equal tick windows spanning multiple six-hour passes, repetitions and settings. Record EM time per tick, upper-tail cost, TPS, and job or item switches. Obtain approval of numeric thresholds for both workloads before behavior changes.
- Before the affected RoE and GYT implementation, the orchestrator qualifies the necessary handoffs using pinned packages and isolated probes, including policy-only versus exact-item RoE claims, and GYT work restore under draft and overlap settings. Establish whether the relevant CE artifact is compatible with the target game. Return a confirmed compatibility gap for a scope decision before implementing the affected behavior.
- After final packaging and before the PR, the tester verifies the candidate matrix and records evidence against the packaged DLL. After GitHub confirms the sprint PR is merged, the orchestrator prepares `.asd/tmp/workshop-changelog-<mod-version>.txt` from the merged diff in Steam Workshop format and hands it to the user.

## Decision coverage

| Decision | Covered by |
|---|---|
| Select providers by capability. Apply the architecture only on RimWorld 1.7 and preserve 1.3–1.6 builds and behavior. | AC-3, AC-10; Tasks 1, 2, 4–6 |
| Deliver all 12 approved requirements in this sprint. | AC-1–AC-12; Tasks 1–6 |
| ADR-1: Keep assignment, management, and usage separate, with independent capability binding. | AC-1–AC-4; Tasks 1–5 |
| ADR-2: Give each equipment operation one owner, with exact-item handoff and combat and player precedence. | AC-3–AC-6, AC-9; Tasks 1–5 |
| ADR-3: Resolve work at job and toil boundaries, score material effects, and restore the slot safely. | AC-7–AC-9, AC-11; Task 3 |
| ADR-4: Preserve saves and legacy packages, scope dependencies by game version, and bind release evidence to the candidate DLL. | AC-10–AC-12; Tasks 2, 3, 6 |
| Give the equipment architecture a dedicated permanent page. | AC-12; already promoted to `docs/architecture/equipment-management.html`; Task 6 checks consistency |
| Keep GitHub and Steam Workshop descriptions current each sprint and prepare the Workshop changelog after merge. | AC-12; Task 6 and post-merge handoff |

## Out of scope

- A new combat AI, SS and RoE coexistence, and a port of this architecture to RimWorld 1.3–1.6.
