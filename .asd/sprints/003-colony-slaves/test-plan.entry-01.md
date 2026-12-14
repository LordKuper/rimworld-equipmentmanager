---
responsibility:
  owns: test approach, evidence, defects, manual verification
  excludes: requirements, task breakdown, production code, review verdicts
  delegates_to: plan.md (tasks), reviews/ (verdicts)
---

# Test plan — sprint 003-colony-slaves

Superseded by the per-loadout pawn filter amendment. These checks cover the retired global option and protected default design. The archived results do not verify the amended behavior.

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
| README, About, localized labels and mod version, AC-7 | Changed release information or missing translation keys | Static comparison of the project version, README and XML | none | PowerShell XML check passed. All five new translation keys are unique and nonempty. About XML parses and describes colony slave support. README and the project both report version 1.7.1.0. |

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
| AC-3, AC-4, AC-6 (default and deletion UI) | Enable the option for two controlled slaves in an isolated RimWorld 1.7 profile. Inspect their assignments, the work loadout's rules and the deletion menu. | Both are assigned the work loadout without Auto. The loadout configures assigned-work tools, leaves unassigned weapons alone, has no primary or sidearm rule, and is omitted from the deletion menu. |
| AC-1, AC-4, AC-6 (assignment persistence and option toggle) | Set one slave to Sniper and the other to Auto. Save/reload, then disable and re-enable the option. | Explicit assignments survive the game save round trip. The disabled option makes the slave rows unchangeable. Re-enabling preserves the selections. |
| AC-5, AC-6 (colonist automatic selection) | Raise the protected loadout priority to 10 and observe ordinary colonists using Auto. | The protected loadout does not appear among their observed assignments. |

The agent observed the expected behavior in these three scenarios. The user has yet to confirm the manual verification results.

- Default and deletion UI observation — Skalpez and Hanna both displayed Slave work tools without Auto. The loadout displayed primary None, no sidearms, assigned-work-types tools and Drop unassigned weapons unchecked. It did not appear in the deletion menu.
- Assignment persistence and option toggle observation — Skalpez's manual Sniper selection and Hanna's explicit Auto survived save/load. Both rows displayed Unchangeable with the setting off. After re-enabling, the rows showed Sniper and `*Support` respectively.
- Colonist automatic selection observation — no ordinary colonist observed with Auto received the protected loadout at priority 10. The component test separately checks candidate exclusion at higher priority.

The following live checks still need results.

| AC | Steps | Expected observation |
|---|---|---|
| AC-1, AC-2, AC-6 (settings lifecycle and rosters) | Check the default on a fresh isolated profile, restart after enabling, and launch separately without Ideology. Exercise the available-pawn preview and include a prisoner in the scenario. | Fresh settings start unchecked and the enabled value survives application restart. The game shows the localized label and tooltip. With Ideology off, the setting has no gameplay effect. The preview includes eligible slaves and the prisoner is excluded. |
| AC-2, AC-3, AC-6 (equipment actions) | Provide an available tool for an assigned work type. Observe a slave taking it, then disable management. | The slave actually picks up the tool, the default leaves already held unassigned weapons in place, and the disabled mode stops new slave-management jobs. |
| AC-3, AC-4, AC-6 (legacy save and loadout edits) | Load the disposable 1.7.0.0 save in Task 1. Enable management, rename or edit the protected loadout, and save/reload. | Exactly one protected loadout appears. Existing custom loadouts survive. A legacy Auto slave receives the protected default once, and the protected loadout retains edits after reload. |
| AC-3, AC-6 (import UI) | Import from a disposable save whose loadout ID collides with the target's protected loadout. | Both loadouts remain with distinct identities and only the original is protected. The component test passed for the exact ID collision, deletion guard and copied loadout eligibility. The in-game import dialog path remains unverified. |
| AC-2, AC-4, AC-5, AC-6 (role changes and manual selection) | Observe emancipation and active rebellion on a disposable colony. Check whether an ordinary colonist can explicitly take the protected loadout. | A former slave with only the system default returns to ordinary Auto. A rebelling slave is excluded. The protected loadout remains manually selectable for a colonist. |
