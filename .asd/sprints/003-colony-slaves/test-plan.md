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

Entry 1 evidence is superseded by the amended per-loadout design. See [entry 1](test-plan.entry-01.md) for the historical checks and [entry 2](test-plan.entry-02.md) for the per-loadout and review-fix regression proofs.

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| Home-map slave eligibility in Assign, AC-2 and AC-4 | A stored slave Auto assignment could remain visible after the pawn leaves the eligible roster. Applying the guard to manual assignments could hide a player's explicit choice. | Existing component regression for an unspawned colony slave and a manual assignment control, plus full NUnit suite | keep | The review-fix test already demonstrates failure against the prior display logic. No new test is needed in this entry. |
| XML weapon-removal regression evidence and test style, AC-3 and AC-5 | An imported Slave loadout can change equipment behavior if a missing field is interpreted as true. | Existing import regression with omitted and explicit XML values, plus formatting check | keep | The review fix extended the existing import test and proved the default-value mutation. The parser behavior remains covered without duplicating tests. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|

## Suite run

- Command: `dotnet test Source/EquipmentManager.slnx -p:OutputPath=obj/asd-test-output/` with `RIMWORLD_DIR=D:/Games/Steam/steamapps/common/RimWorld` and `LORDKUPER_COMMON_DIR=D:/Projects/rimworld-common`.
- Scope: full
- Scope evidence: terminal full-suite reuse from `e7ac69703b47a394253b5188efcafd892a51a3af`. The unfiltered run covered the test project. The revision delta contains only sprint bookkeeping. Code, tests, stubs, shipped artifacts and test commands match, and relevant working-tree paths are clean.
- Result: pass — reused from `e7ac69703b47a394253b5188efcafd892a51a3af`, 29 passed, 0 failed, 6 existing skips, exit 0.
- Lint / build: pass — reused from the same revision. `dotnet format Source/EquipmentManager.slnx --verify-no-changes` and `dotnet build Source/EquipmentManager.slnx -c Release -p:OutputPath=obj/asd-release-output/` passed. Build reported 0 warnings and 0 errors.
- HEAD: 84179a139dba493ae3037e153fd71d1824355f71
- Line delta: tests +0/−0 (net 0); other +512/−136 (net 376)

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
