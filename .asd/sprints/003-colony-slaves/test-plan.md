---
responsibility:
  owns: test approach, evidence, defects, manual verification
  excludes: requirements, task breakdown, production code, review verdicts
  delegates_to: plan.md (tasks), reviews/ (verdicts)
---

# Test plan — sprint 003-colony-slaves

## Entry log

| Entry | HEAD analysed | Scope |
|---|---|---|
| 1 | | full change surface |

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| Protected loadout lifecycle, AC-3 and AC-5 | Deletion, copies or a colliding import can replace the protected entry or inherit its protection. Priority edits must not reintroduce the entry into automatic allocation. | Focused component checks of deletion, copy, import and automatic candidates with an existing saved identity | add | No existing test exercises loadout lifecycle or candidate selection through the game component. Seed minimal pre-existing loadout data and call the normal component methods. Probe host construction outside the game before adding a fixture. |
| Assignment provenance and default, AC-4 | Treating explicit Auto as computed Auto can overwrite player choices. Default assignment and legacy migration depend on actual colony-slave eligibility. | Focused component check of explicit selection versus computed assignment, plus isolated save exercise | add | No existing test covers assignment provenance or transitions. Exercise the component with a minimal pawn when possible and use the game for transitions that require a spawned colony slave. |
| Settings, eligibility and integration, AC-1, AC-2 and AC-6 | A persisted opt-in could be ignored by the Assign tab, scoring roster or map tick. Role changes and in-game equipment behavior depend on Verse and Simple Sidearms. | Static key/host API check and isolated in-game verification | none | Existing APIs, build and key comparison support the static part. A simulated pawn roster does not verify the live engine contract. |
| Existing loadout and tool rules | Shared rules and the build can regress. | Existing NUnit suite | keep | The existing suite exercises skill, stat, passion and work-type rules. Six game-context cases already skip and are tracked in the baseline count. |
| README, About, localized labels and mod version, AC-7 | Changed release information or missing translation keys | Static comparison of assembly version, XML and code references | none | This is deterministic and requires no prose or snapshot test. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
| `SlaveLoadoutTests.cs:RecalculatingAutoKeepsOnlyThePlayersChoiceExplicit` | `rg -n 'GetPawnLoadout\|RememberAutomaticLoadout\|HasExplicitSelection' Source/EquipmentManager.Tests` found no prior assignment provenance coverage, while the existing suite passed 18 tests. | Mutation marking computed selection as explicit in the isolated source copy: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~SlaveLoadoutTests` → exit 1, `RecalculatingAutoKeepsOnlyThePlayersChoiceExplicit` failed because computed Auto became explicit. Runs: 1 shared mutation run, 2 matched tests. |
| `SlaveLoadoutTests.cs:ImportCollisionPreservesProtectedLoadoutAndExcludesItFromAutoSelection` | `rg -n 'ImportLoadouts\|GetAutomaticLoadouts\|IsSlaveWorkLoadout' Source/EquipmentManager.Tests` found no prior lifecycle or candidate coverage, while the existing suite passed 18 tests. | Mutation allowing the protected entry in auto candidates in the isolated source copy: same filtered command → exit 1, `ImportCollisionPreservesProtectedLoadoutAndExcludesItFromAutoSelection` failed because the protected loadout was present. Runs: 1 shared mutation run, 2 matched tests. |

## Suite run

- Pre-strategy Command: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=.asd-test-output/` with `RIMWORLD_DIR=D:/Games/Steam/steamapps/common/RimWorld` and `LORDKUPER_COMMON_DIR=D:/Projects/rimworld-common`.
- Pre-strategy Scope: full. One test project, no name filter, shared loadout and rule paths.
- Pre-strategy Result: pass — 18 passed, 0 failed, 6 existing skips, exit 0.
- Pre-strategy HEAD: 09444a1.
- Command: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/` with the game and Common environment paths above.
- Scope: full
- Scope evidence: shared loadout and rule paths, one test project, no name filter.
- Result: pass — 20 passed, 0 failed, 6 existing skips, exit 0.
- Lint / build: pass — `dotnet format Source/EquipmentManager.slnx --verify-no-changes` and `dotnet build Source/EquipmentManager.slnx -c Release -p:OutputPath=obj/asd-release-output/`; build reported 0 warnings and 0 errors.
- HEAD: a0e7e42098118818d49d2a244e7c7f1070675fc5

## Defects

| ID | Entry | Location | Symptom | Failing test | Status | Fix commit |
|---|---|---|---|---|---|---|

## Manual verification

| AC | Steps | Expected observation |
|---|---|---|
| AC-1, AC-2, AC-6 | In an isolated RimWorld 1.7 profile with Ideology and required dependencies, open Equipment Manager settings before first enable. On a disposable home map with one free colonist, one player-controlled slave, one prisoner and available work tools, exercise off, on and off again; keep the game running long enough for an equipment update. Restart and reopen settings after persisting an enabled state. Repeat launch without Ideology. | Checkout starts unchecked. The label and tooltip render as text. Enabled state persists across restart. The Assign cell and available-pawn preview allow the eligible slave when enabled. The slave receives suitable assigned-work tools and keeps manually held weapons with the initial default. The prisoner stays unmanaged. Disabling stops new slave equip actions. With Ideology disabled the option has no gameplay effect. |
| AC-3, AC-4, AC-6 | Load the disposable 1.7.0.0 save described in Task 1. Enable the option and compare before/after loadouts. Rename the protected loadout, change its tool rule, try to delete it, and save/reload. Change the slave's assignment to another loadout and then to explicit Auto across further save/reloads and toggle changes. Import a different save's loadouts into a disposable copy. | Exactly one dedicated loadout appears, existing custom loadouts survive first enable, and the legacy Auto slave receives the dedicated loadout. The delete menu omits it and reload retains its edits. Explicit selection survives reload and toggles. Import leaves the protected loadout in place and preserves its identity even when a loadout ID collides. |
| AC-2, AC-4, AC-5, AC-6 | In the isolated game, raise the protected loadout's priority and allow automatic assignments for several ordinary colonists. Confirm manual assignment is offered. Test a slave with a default assignment through emancipation and an active rebellion on a disposable scenario. | The protected loadout never appears as an automatic colonist assignment even at high priority. A manual selection is available. The emancipated pawn with only a system default resumes normal colonist selection; active rebellion removes the slave from managed selection. |
