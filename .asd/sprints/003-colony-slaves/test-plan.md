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
| 3 | 1911038f | delta since entry 2 |
| 4 | 844b2153 | delta since entry 3 |

Entry 1 evidence is superseded by the amended per-loadout design. See [entry 1](test-plan.entry-01.md) for the historical checks and [entry 2](test-plan.entry-02.md) for the per-loadout and review-fix regression proofs.
[Entry 3](test-plan.entry-03.md) records the first review-fix entry. Entry 4 covers the Pawn Types correction after publication of the category dropdown.

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| Pawn Types toggle and eligible roster, AC-1, AC-2 and AC-4 | A disabled filter could still exclude eligible types or bypass home-map eligibility. An enabled empty filter could match a pawn. | Predicate and persisted auto/manual display tests | add | The previous matrix covered only three nonempty selections. Check disabled, enabled empty and each supported combination. Retain the test for an unspawned colony slave in both toggle states. |
| Legacy migration and new serialization, AC-1 and AC-5 | Old saves or imports can lose a selection. The new save format can conflate an empty enabled filter, an ordinary default and a disabled filter with remembered types. | Verse Scribe read/round-trip and a parser fixture with old and current formats | add | Before the correction there was no game-loader test for a legacy category or a toggle state. Round-trip using Verse's own writer and load path. Keep the existing import equipment-setting assertions. |
| Independent copied filters, AC-3 and AC-5 | A shared mutable selection can make subsequent edits to a copy alter its source. | Extend the existing copy/delete regression to mutate the copy | add | The old enum could not expose aliasing. |
| Pawn Types section, AC-1 and AC-6 | A shared Common widget can render or relayout incorrectly, or preview can fail to reflect a gesture. | Isolated RimWorld editor verification | none | The host UI and scroll layout require live interaction. |
| Shared Scribe setup | The Verse loading context can leak between tests, and an eagerly loaded Verse field can stop discovery before the assembly resolver is ready. | Full NUnit suite with count verification after moving isolation to the shared per-test setup and teardown | keep | The saved data and all existing fixture cases remain covered. Checking discovery and counts prevents a successful runner exit without tests from passing the gate. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
| `SlaveLoadoutTests.cs:PawnFilterMatchesTheSelectedTypes` | Previous enum-based checks covered neither the off state nor an enabled empty set. | In a source copy, make the matching predicate always enforce the allowed set. The disabled, empty case fails. |
| `SlaveLoadoutTests.cs:ReadingALegacySavePreservesItsPawnTypeSelection` | The old tests populated loadouts or read import XML. They did not call Verse loading for a saved category. | In a source copy, translate legacy Both to Colonist only. The Both fixture fails because it loses slave eligibility. |
| `SlaveLoadoutTests.cs:SavingPawnTypesPreservesTheToggleAndSelectedTypes` | No test saved and reloaded the new toggle and selection through Verse. | In a source copy, serialize the toggle as true. The disabled fixture reloads as true and fails. Current fixtures additionally distinguish enabled empty from enabled Slave only. |
| `SlaveLoadoutTests.cs:CopyPreservesTheSlaveFilterAndDeletionDoesNotRecreateTheDefault` | The previous case copied an immutable enum and never edited the copy. | Replace copying with a shared filter reference in a source copy. Clearing the copy's selection invalidates the original and the test fails. |
| `SlaveLoadoutTests.cs:ImportKeepsTheSavedFiltersAndWeaponRemovalSettings` | The original test read only legacy enums and could not distinguish the new toggle or empty set. | In a source copy, pass a missing value to migration for a false imported toggle. The disabled import fails. |
| `SlaveLoadoutTests.cs:HidesAutoForAColonySlaveOutsideHomeMapsButShowsManualSelection` | Prior coverage checked the home roster guard with the category condition only. | Remove the home roster guard in a source copy. Both toggle cases fail. |

## Suite run

The unfiltered pre-change baseline passed at `c12a64f` (29 passed, 6 existing skips). Before the full gate, the final test batch passed all 21 cases selected with `--filter FullyQualifiedName~SlaveLoadoutTests`. The same filter in an isolated source copy produced five expected failures (exit 1). A second isolated run of the serialization, import and roster cases produced four expected failures (exit 1). Both runs used the mutation checks described above.

- Command: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/` with `RIMWORLD_DIR=D:/Games/Steam/steamapps/common/RimWorld` and `LORDKUPER_COMMON_DIR=D:/Projects/rimworld-common`.
- Scope: full
- Scope evidence: the unfiltered run covered the test project. The tracked production, tests, stubs and shipped-artifact paths were clean before and after the run. `HEAD` was unchanged.
- Result: pass — 39 passed, 0 failed, 6 existing skips, exit 0.
- Lint / build: pass — `dotnet format Source/EquipmentManager.slnx --verify-no-changes` passed after the test isolation changes. The Release build at `7d8afc9` had 0 warnings and 0 errors. Production files are unchanged since that build.
- HEAD: cb7f1d1b36d38b50ead2f394a5c6aeac3f2fbc19
- Terminal full-suite reuse: pass — 39 passed, 0 failed, 6 existing skips at cb7f1d1; no code, test, or stub path changed through reviewed HEAD 097681f3c6758dc838ec43c354a0cee5efec549e.
- Line delta: tests +0/−0 (net 0); other +234/−95 (net 139)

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

The Pawn Types UI correction adds a separate live check.

| AC | Steps | Expected observation |
|---|---|---|
| AC-1, AC-5, AC-6 (Pawn Types editor) | Open Manage Loadouts in RimWorld 1.7 with Ideology and inspect the Pawn Types section for a standard colonist loadout and the Slave loadout. Toggle the section off and on and change each checkbox while observing the pawn preview. | The Work Manager-style toggle and separate Colonist and Slave checkboxes replace the old dropdown. Each default starts with the expected type checked. Disabling the filter allows both eligible types and preserves the previous checks on re-enable. Changing the checks updates the preview, and an enabled filter with both unchecked has no candidates. |

- Pawn Types editor observation — on `7d8afc9` in isolated RimWorld 1.7, the agent opened Slave in disposable save `New Arrivals2`. Pawn types started enabled with Colonist unchecked and Slave checked, and the preview showed Skalpez and Hanna. Disabling the section hid both checkboxes and showed the five colonists and two slaves in the preview. Re-enabling restored the previous checkboxes and slave-only preview. Checking Colonist then added all five colonists to the preview. Unchecking both types while the filter remained enabled cleared the preview. In Assault, the section started enabled with Colonist checked and Slave unchecked, and the preview showed only eligible colonists.
- Pawn Types editor — result: pass — user confirmed: «Проверку фильтра подтверждаю, продолжай спринт».
