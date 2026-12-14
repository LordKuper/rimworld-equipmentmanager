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
| 1 | a0e7e42098118818d49d2a244e7c7f1070675fc5 | full change surface |
| 2 | | delta since entry 1 |

Entry 1 evidence is superseded by the amended per-loadout design. See [entry 1](test-plan.entry-01.md) for the historical checks.

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| Per-loadout categories, AC-1 and AC-5 | Free colonists or colony slaves could match a loadout intended for the other category. | Focused category matrix against the production predicate | add | Covers both pawn categories for each allowed filter choice without needing a live pawn roster. |
| Standard loadout initialization and ordinary lifecycle, AC-3 and AC-5 | Old saves can lose existing loadouts, generate duplicate defaults, restore a deleted default, or lose filters when copying. | Component checks with an in-memory legacy loadout list and normal copy/delete operations | add | Covers the established list and one-time initialization without relying on save-file setup. Live Scribe and import need separate coverage. |
| Automatic assignment and import data, AC-4 and AC-5 | An old automatic ID can outlive its candidate. Import can discard an explicit filter. | Component assignment check and in-memory XML against the import parser | add | Tests use normal assignment methods and the reader invoked by the import dialog. Actual equipment jobs and import interactions need a game session. |
| Separate game components and displayed automatic assignments, AC-1, AC-4 and AC-5 | Editing a shared default can affect a new game. An ineligible previous automatic loadout can appear until equipment assignment runs again. | In-process game component checks with two new game components and last Auto/manual assignments | add | Reproduces the default and display contracts directly. Pawn drafting and the rendered Assign cell remain part of the live scenario. |
| Eligibility, allocation and equipment, AC-2, AC-4 and AC-6 | A category may be omitted from a real roster, a zero-priority loadout could be chosen automatically, and manual assignment could be accidentally gated by category. | Isolated RimWorld assignment and equipment checks | none | The live map roster, prioritization and equipment jobs depend on the host. The category matrix covers classification independently. |
| Existing item and work rules | Shared rules can regress. | Existing NUnit suite | keep | Existing tests already exercise these rules. |
| README, About, labels and version, AC-7 | Category text or release version could disagree with the mod. | Static version and XML comparison | none | XML check passed. Six category or Slave keys are unique and nonempty. The retired global-setting keys are absent. About describes colony slave support. README and project both report 1.7.1.0. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|
| `SlaveLoadoutTests.cs:RecalculatingAutoKeepsOnlyThePlayersChoiceExplicit` | Tests retired explicit-Auto provenance used only by the previous global-switch design. The existing assignment flow applies to slaves. | yes |
| `SlaveLoadoutTests.cs:ImportCollisionPreservesProtectedLoadoutAndExcludesItFromAutoSelection` | Tests retired special protection and protected-ID remapping. The standard Slave loadout now uses ordinary copy, import and deletion. | yes |

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
| `SlaveLoadoutTests.cs:PawnFilterMatchesTheSelectedCategories` | Previous tests only checked exclusion of a protected loadout, with no category matrix. | Mutation returns false for Both: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~SlaveLoadoutTests` → exit 1, `PawnFilterMatchesTheSelectedCategories("Both",True,True)` failed. Runs: 1 shared mutation run, 7 matched tests. |
| `SlaveLoadoutTests.cs:OlderSavesKeepColonistLoadoutsAndGetOneSlaveWorkLoadout` | Previous tests supplied a protected identity and did not verify creation or the defaults from an existing list. | Mutation sets new Slave priority to 0: same filtered command → exit 1, `OlderSavesKeepColonistLoadoutsAndGetOneSlaveWorkLoadout` found 0 instead of 5. Runs: 1 shared mutation run, 7 matched tests. |
| `SlaveLoadoutTests.cs:CopyPreservesTheSlaveFilterAndDeletionDoesNotRecreateTheDefault` | The old test protected the source from deletion and did not exercise ordinary copy/delete. | Mutation resets initialization after deleting the last slave-only loadout: same filtered command → exit 1, `CopyPreservesTheSlaveFilterAndDeletionDoesNotRecreateTheDefault` found a loadout at the deleted ID. Runs: 1 shared mutation run, 7 matched tests. |
| `SlaveLoadoutTests.cs:LosingAnAutomaticCandidateClearsItsAssignmentAndPreservesManualSelection` | The previous Auto test verified a provenance flag and did not check a disappearing candidate. | Mutation ignores null automatic updates: same filtered command → exit 1, `LosingAnAutomaticCandidateClearsItsAssignmentAndPreservesManualSelection` found stale ID 7. Runs: 1 shared mutation run, 7 matched tests. |
| `SlaveLoadoutTests.cs:ImportKeepsTheSavedFilterAndDefaultsOlderLoadoutsToFreeColonists` | `rg -n 'ReadLoadoutsData\|PawnCategories' Source/EquipmentManager.Tests` found no prior coverage of import parsing. | Mutation forces parsed categories to default: same filtered command → exit 1, `ImportKeepsTheSavedFilterAndDefaultsOlderLoadoutsToFreeColonists` found FreeColonists rather than Both in the second record. Runs: 1 shared mutation run, 7 matched tests. |
| `SlaveLoadoutTests.cs:EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame` | Previous component tests populated or edited one component at a time. The existing suite passed on 43ccce2. | Fail-first vs D-1 at 43ccce2: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame` → exit 1, `EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame` found ColonySlaves in the second game. Runs: 1, 1 matched test. |
| `SlaveLoadoutTests.cs:HidesTheLastAutoLoadoutWhenItBecomesIneligible` | The prior Auto regression covered updating the stored ID, without testing display of an old ID before a refresh. The existing suite passed on 43ccce2. | Fail-first vs D-2 at 43ccce2: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~HidesTheLastAutoLoadoutWhenItBecomesIneligible` → exit 1, both parameter cases of `HidesTheLastAutoLoadoutWhenItBecomesIneligible` returned a loadout instead of null. Runs: 1, 2 matched tests. |

## Suite run

- Command: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/` with `RIMWORLD_DIR=D:/Games/Steam/steamapps/common/RimWorld` and `LORDKUPER_COMMON_DIR=D:/Projects/rimworld-common`.
- Scope: full
- Scope evidence: shared loadout and rule paths, one test project, no name filter.
- Result: pass — 25 passed, 0 failed, 6 existing skips, exit 0.
- Lint / build: pass — `dotnet format Source/EquipmentManager.slnx --verify-no-changes` and `dotnet build Source/EquipmentManager.slnx -c Release -p:OutputPath=obj/asd-release-output/`; build reported 0 warnings and 0 errors.
- HEAD: 43ccce22dbfd101664e552867ac20c7d62b7f181

## Defects

| ID | Entry | Location | Symptom | Failing test | Status | Fix commit |
|---|---|---|---|---|---|---|
| D-1 | 2 | Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs | Editing the pawn filter on a stock loadout in one game changed that default in a subsequently initialized game. | EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame | pending | |
| D-2 | 2 | Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs | The last automatic loadout stayed visible after priority 0 or a category mismatch, including while equipment assignment was suspended for a drafted pawn. | HidesTheLastAutoLoadoutWhenItBecomesIneligible | pending | |

## Manual verification

| AC | Steps | Expected observation |
|---|---|---|
| AC-1, AC-2, AC-6 (category editor and roster) | In an isolated RimWorld 1.7 profile with Ideology, open the loadout editor. Cycle one ordinary loadout through free colonists, colony slaves and both. Compare the available-pawn preview with a free colonist, a controlled slave and a prisoner on the home map. | The localized filter is editable per loadout. Eligible roles follow the selected filter. The prisoner stays unmanaged. |
| AC-2, AC-3, AC-4, AC-6 (default, priority and tools) | In the isolated game, give a slave an available work tool and leave that pawn on Auto. Observe the default Slave loadout selection and equipment. Change its category while other positive-priority loadouts exist, then set its priority to 0 and allow an assignment cycle after each change. Give the same loadout manually to that slave and to an ordinary colonist. | The initial Slave loadout is eligible for the slave and excluded from colonist Auto. The loadout equips assigned-work tools, leaves held unassigned weapons intact and has no weapon or sidearm rule. When the category changes, only candidates matching the new filter affect distribution. At priority 0 the loadout leaves automatic selection and any now-unmatched Auto assignment clears. Manual assignment rules still apply. |
| AC-3, AC-5, AC-6 (older save, reload, copy and import UI) | Load a disposable older save with existing custom loadouts. Inspect the new Slave loadout, change a category, copy the changed loadout, save/reload and import from a separate disposable save. Delete Slave and save/reload again. | Existing loadouts retain their identity and default to free colonists when the field was absent. The standard Slave loadout appears once, copied and imported filters match saved filters, and deletion persists. The automated test covers import XML parsing. |
| AC-2, AC-4, AC-6 (pawn status) | Check a controlled home-map slave, then compare the preview and management while that pawn rebels or after emancipation. Observe automatic or explicit assignments across the transition. | Rebelling slaves are excluded. Emancipation makes the pawn eligible under normal free-colonist rules. Explicit assignments behave as they do for a manually assigned colonist. |
| AC-4, AC-6 (automatic display while drafted) | Let a pawn receive an automatic loadout, then draft the pawn and change the loadout category to exclude that pawn or set priority to 0. Open Assign before undrafting. Compare a manual assignment under the same conditions. | Assign does not display the old automatic loadout as current while recomputation is suspended. The manual choice remains visible. |
