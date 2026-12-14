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
| 2 | 4cfc8a15 | delta since entry 1 |

Entry 1 evidence is superseded by the amended per-loadout design. See [entry 1](test-plan.entry-01.md) for the historical checks.

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| Per-loadout categories, AC-1 and AC-5 | Free colonists or colony slaves could match a loadout intended for the other category. | Focused category matrix against the production predicate | add | Covers both pawn categories for each allowed filter choice without needing a live pawn roster. |
| Standard loadout initialization and ordinary lifecycle, AC-3 and AC-5 | Old saves can lose existing loadouts, generate duplicate defaults, restore a deleted default, or lose filters when copying. | Component checks with an in-memory legacy loadout list and normal copy/delete operations | add | Covers the established list and one-time initialization without relying on save-file setup. Live Scribe and import need separate coverage. |
| Automatic assignment and import data, AC-4 and AC-5 | An old automatic ID can outlive its candidate. Import can discard an explicit filter. | Component assignment check and in-memory XML against the import parser | add | Tests use normal assignment methods and the reader invoked by the import dialog. Actual equipment jobs and import interactions need a game session. |
| Separate game components and displayed automatic assignments, AC-1, AC-4 and AC-5 | Editing a shared default can affect a new game. An ineligible previous automatic loadout can appear until equipment assignment runs again. | In-process game component checks with two new game components and last Auto/manual assignments | add | Reproduces the default and display contracts directly. Pawn drafting and the rendered Assign cell remain part of the live scenario. |
| Automatic display outside the home roster, AC-2 and AC-4 | A slave leaving the home map may still have a stored automatic assignment. | In-process display check with an unspawned colony slave and a manual assignment control | add | Reproduces the stale Auto display without running a caravan or changing the pawn's saved assignment. |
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
| `SlaveLoadoutTests.cs:ImportKeepsTheSavedFiltersAndWeaponRemovalSettings` | The earlier import test covered category parsing and omitted any assertion about weapon removal in imported records. | Initial category mutation forced parsed categories to default and failed under the prior test name `ImportKeepsTheSavedFilterAndDefaultsOlderLoadoutsToFreeColonists` (1 run, 7 matched tests). Review finding 3 mutation made an omitted weapon-removal value true: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~ImportKeepsTheSavedFiltersAndWeaponRemovalSettings` → exit 1, `ImportKeepsTheSavedFiltersAndWeaponRemovalSettings` received true on records whose field was absent. Runs: 1, 1 matched test for the weapon-removal mutation. |
| `SlaveLoadoutTests.cs:EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame` | Previous component tests populated or edited one component at a time. The existing suite passed on 43ccce2. | Fail-first vs D-1 at 43ccce2: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame` → exit 1, `EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame` found ColonySlaves in the second game. Runs: 1, 1 matched test. |
| `SlaveLoadoutTests.cs:HidesTheLastAutoLoadoutWhenItBecomesIneligible` | The prior Auto regression covered updating the stored ID, without testing display of an old ID before a refresh. The existing suite passed on 43ccce2. | Fail-first vs D-2 at 43ccce2: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~HidesTheLastAutoLoadoutWhenItBecomesIneligible` → exit 1, both parameter cases of `HidesTheLastAutoLoadoutWhenItBecomesIneligible` returned a loadout instead of null. Runs: 1, 2 matched tests. |
| `SlaveLoadoutTests.cs:HidesAutoForAColonySlaveOutsideHomeMapsButShowsManualSelection` | Previous display tests covered priority and category changes for ordinary pawns. An off-map colony slave with a matching stored Auto loadout was untested. | Fail-first for combined.md finding 1 at bb366fd: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~HidesAutoForAColonySlaveOutsideHomeMapsButShowsManualSelection` → exit 1, `HidesAutoForAColonySlaveOutsideHomeMapsButShowsManualSelection` displayed the stored loadout for the off-map slave. Runs: 1, 1 matched test. |

## Suite run

- Command: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/ --filter FullyQualifiedName~SlaveLoadoutTests` with `RIMWORLD_DIR=D:/Games/Steam/steamapps/common/RimWorld` and `LORDKUPER_COMMON_DIR=D:/Projects/rimworld-common`.
- Scope: named
- Scope evidence: review-fix verification of combined.md findings 1–3. The prior full suite at bb366fd had 28 passed, 0 failed and 6 existing skips.
- Result: pass — 11 passed, 0 failed, 0 skipped, exit 0.
- Lint / build: pass — implementation verification on dcad889 used Release build, dotnet format and JetBrains inspection, with 0 warnings and 0 errors.
- HEAD: 5d3f2c41b827e81e4b38c1e8c345baec0e53f039
- Line delta: tests +0/−0 (net 0); other +473/−136 (net 337)

## Defects

| ID | Entry | Location | Symptom | Failing test | Status | Fix commit |
|---|---|---|---|---|---|---|
| D-1 | 2 | Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs | Editing the pawn filter on a stock loadout in one game changed that default in a subsequently initialized game. | EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame | fixed | bb366fd |
| D-2 | 2 | Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs | The last automatic loadout stayed visible after priority 0 or a category mismatch, including while equipment assignment was suspended for a drafted pawn. | HidesTheLastAutoLoadoutWhenItBecomesIneligible | fixed | bb366fd |

## Manual verification

On `bb366fd`, the agent loaded a disposable colony with two controlled slaves in isolated RimWorld 1.7. Agent observations and user-reported results are recorded separately.

- Assignment observation — Hanna displayed `* Slave` with Auto. Skalpez retained the manual Sniper assignment.
- Standard loadout observation — the Slave editor displayed Priority 5, Colony slaves, Primary None, no sidearms, Tools for assigned work types, and Drop unassigned weapons unchecked.
- Category preview observation — Colony slaves displayed only Skalpez and Hanna. Both added five free colonists to the preview. Switching back displayed only the two slaves again.
- Deletion and reload observation — Slave appeared in Delete and was deleted. After saving and reloading the disposable `New Arrivals3` copy, Select loadout no longer contained Slave. The distinct prototype loadout Slave work tools remained present.
- Free-colonist preview observation — standard Assault showed Free colonists. Its preview displayed Coyote, Sayuri, Thorgan and Lane, without Skalpez or Hanna. There was no prisoner in the fixture.

The test save was created with the unreleased prototype and still contained its old Slave work tools loadout. This run does not establish migration from the released version. The priority slider did not change during the attempt to select 0, so no live result was recorded for priority 0.

User-reported checks. Source: the user's chat reply on 2026-12-14, «Я проверил, все ок», in response to the requested pass/fail decision for all manual verification rows. The request specifically called out preparing a prisoner and observing actual work-tool pickup.

| AC | Steps | Expected observation |
|---|---|---|
| AC-2, AC-6 (prisoner exclusion) | Compare loadout eligibility and management with a prisoner present on the home map. | The prisoner stays excluded. |
| AC-2, AC-3, AC-6 (work-tool pickup) | Provide an eligible automatic slave with an available tool for assigned work and observe an equipment cycle. | The slave actually picks up the tool. |

- Prisoner exclusion — result: pass — user reported: «Я проверил, все ок». The agent's preview fixture had no prisoner.
- Work-tool pickup — result: pass — user reported: «Я проверил, все ок». The agent observed the assigned-work tool rule in the editor.

The same user reply covered the additional live checks below.

| AC | Steps | Expected observation |
|---|---|---|
| AC-2, AC-3, AC-4, AC-6 (held weapons, priorities and manual assignment) | Give an automatic slave an existing unassigned weapon and observe an equipment cycle. With ordinary colonists on Auto and other positive-priority loadouts present, change the Slave category and then set its priority to 0. Allow an assignment cycle after each change. Explicitly assign Slave to a slave and to a free colonist. | The slave retains the previously held weapon. Free colonists on Auto cannot receive the slave-only loadout. Only candidates matching the changed category affect distribution. At priority 0 the loadout leaves automatic selection and any now-unmatched Auto assignment clears. Manual assignment rules still apply. |
| AC-3, AC-5, AC-6 (older released save, category reload, copy and import UI) | Load a disposable save from the released version with existing custom loadouts. Inspect the new Slave loadout, change a category, copy the changed loadout, save/reload and import from a separate disposable save. | Existing loadouts retain their identity and default to free colonists when the field was absent. The standard Slave loadout appears once, and edited, copied and imported filters match saved filters. The automated test covers import XML parsing. |
| AC-2, AC-4, AC-6 (pawn status) | Check a controlled home-map slave, then compare the preview and management while that pawn rebels or after emancipation. Observe automatic or explicit assignments across the transition. | Rebelling slaves are excluded. Emancipation makes the pawn eligible under normal free-colonist rules. Explicit assignments behave as they do for a manually assigned colonist. |
| AC-4, AC-6 (automatic display while drafted) | Let a pawn receive an automatic loadout, then draft the pawn and change the loadout category to exclude that pawn or set priority to 0. Open Assign before undrafting. Compare a manual assignment under the same conditions. | Assign does not display the old automatic loadout as current while recomputation is suspended. The manual choice remains visible. |

- Held weapons, priorities and manual assignment — result: pass — user reported: «Я проверил, все ок».
- Older released save, category reload, copy and import UI — result: pass — user reported: «Я проверил, все ок».
- Pawn status — result: pass — user reported: «Я проверил, все ок».
- Automatic display while drafted — result: pass — user reported: «Я проверил, все ок».
