---
responsibility:
  owns: early test evidence, test approach for sprint change scope, removal reasons, no-test decisions, suite run result, code defects found by tests, manual-verification spec (single home — never duplicated in a review file)
  excludes: task breakdown, requirements, review verdicts, code, change surface (derivable from the diff)
  delegates_to: plan.md (tasks), persistent docs (requirements), reviews/impl/wave-<K>/iter-NN/quality.md (verdict)
---

# Test plan — sprint {{SPRINT_ID}}

<!--
test-design initializes this file or impl-test creates it on the legacy route. Preserve Early test evidence and any area-run shell. Omit unused placeholder rows. On re-entry append or update rows without rewriting the plan, keep all Defects, and rotate prior narrative rows to test-plan.entry-NN.md per .asd/rules/artifact-layout.md "Test plan". Use the full or delta diff from asd-phase-impl-test.md step 2 as change surface.
Rules: .asd/workflows/asd-phase-impl-test.md "Rules" and .asd/rules/code-style.md §17.
Keep these routing and parser literals in English: `## Early test evidence`, `### Test-design round N`, `State`, `pending`, `complete`, the `Disposition` column and its values `keep`, `red`, `deferred`, and the implemented outcome `accepted-debt`; `## Entry log`, `## Added tests`, `## Suite run`, `## Defects`; the Entry log columns `Entry`, `HEAD analysed`, `Scope`; `Gap proof`; the Defects columns `Entry`, `Location`, `Symptom`, `Failing test`; and labels `- Line delta:`, `- Allowance:`.
Escape cell pipes as `\|`, even in code spans, and preserve escapes on rotation. Required-column migrations backfill the live plan and rotated segments or expressly exempt older rows by version. Require the column in current rows.
-->

## Early test evidence

Omit on the legacy route. Use the round and plan selected in state. Resume a pending round in place. Keep completed baseline evidence and give any accepted oracle change a dated, sourced supersession. A `red` row for an early addition or extension requires independent `Gap proof` per code-style.md §17. `keep` and `deferred` rows may leave it empty. Leave implemented verification empty until impl-test. For a no-op, replace the table with `No-op: <reason>`.

### Test-design round {{N}}

- State: {{pending \| complete}}
- Accepted plan: {{commit}}
- Baseline: {{production commit before this round's test changes}}
- Carried evidence: {{original round, AC or Task, and exact check identity for each applicable unchanged row, when present}}

| AC or Task and risk | Accepted source and expected observation | Check level and identity | Disposition | Gap proof | Early evidence | Implemented verification |
|---|---|---|---|---|---|---|
| {{AC-N or Task N, material failure mode}} | {{path and anchor, observable result}} | {{level, exact test path/name or proposed check}} | {{keep \| red \| deferred}} | {{red: existing checks green against the same gap or search finding no check of the unit}} | {{keep: coverage rationale; red: test commit, command, nonzero exit, assertion or observation and missing behavior; deferred: reason and later verification}} | {{implemented HEAD, command/check, exit, result and relevant paths; accepted-debt: HEAD, exact skipped test, D-N, decision and stub references; or documented disposition for non-automated verification}} |

## Entry log

Append each entry. `HEAD analysed` fixes the strategy/prune scope and is the next delta's base (`git diff <this sha>...HEAD`).

| Entry | HEAD analysed | Scope |
|---|---|---|
| {{N}} | {{sha}} | {{full change surface \| delta since entry N-1}} |

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| {{file or behaviour}} | {{what can break}} | {{static/arch \| unit/property \| component/contract \| e2e}} | {{add \| keep \| none}} | {{why this is the cheapest reliable check; for `none`: no behaviour added, or which existing check covers it}} |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|
| {{file:name}} | {{trivial \| redundant: survivor <file:name>, branch <what it exercises> \| mock-confirming \| implementation-coupled \| flaky}} | {{yes \| no — user approved <date> \| no — scope AC-N}} |

## Added tests

Record level and AC/risk in the test name or path.

| Test | Gap proof | Regression proof |
|---|---|---|
| {{file:name}} | {{seeded <defect>: <command> → exit 0 (<existing tests of the unit>) \| search <pattern> in <paths>: no test of <unit>}} | {{n/a \| fail-first vs D-N: <command> → exit <code>, <failing test>; runs: <n> \| mutation <what>: <command> → exit <code>, <failing test>; runs: <n> — evidence and run-count bound per code-style.md §17}} |

## Suite run

Record each impl-test entry's **impacted-set** run for its analysed tree. After the last review wave is APPROVE/latched, replace the run lines with one **full-suite** run for `pr`. Retain `Line delta` and `Allowance`. Review-fix records the finding's required check and verified commit per `asd-tester.md` "Rules". Reuse rules: `.asd/rules/sprint-lifecycle.md` "Impacted test set".

- Command: {{`test` from commands.yaml, impacted-scoped or unscoped per Scope below}}
- Scope: {{impacted \| full \| named}} — `full` when every test file ran with no test-name filter, `named` for a named test or name-filtered run (never reused), else `impacted` (`.asd/rules/sprint-lifecycle.md` "Impacted test set" **Scope.**)
- Scope evidence: {{affected paths and safety-valve decision, when evaluating shared infrastructure}}
- Result: {{pass \| fail}} — {{passed/failed/skipped counts}}
- Lint / build: {{pass \| fail}}
- Smoke: {{`smoke` from commands.yaml}} — {{pass \| fail}}; line omitted when the key is absent
- Line delta: {{written by `impl-test-close --green`: tests +A/−R (net N); other +A/−R (net N)}}
- Allowance: {{risks the added test lines cover, when `test-delta` requires it \| line omitted}}
- Slowest tests: {{ten, name and ms, from the `test_durations` run \| line omitted when the key is absent}}
- HEAD: {{sha}} — commit this run was verified at. Leave empty if the run cannot be tied to a committed revision. Reuse rules: `.asd/rules/sprint-lifecycle.md` "Impacted test set".

## Area runs (optional)

For a split first entry only (`asd-phase-impl-test.md` steps 3 and 8). Commit each area result before the next dispatch. Only completed rows verified against the current relevant paths supply evidence for the aggregate. Keep this section as first-entry history on later entries.

| Stage | Area | Command | Relevant paths | State | HEAD | Result |
|---|---|---|---|---|---|---|
| {{pre-strategy \| suite}} | {{area}} | {{exact named-area command}} | {{source, test, dependency and setup paths}} | {{pending \| done}} | {{checked sha}} | {{exit code, counts and first failure line if red}} |

## Defects

One table for suite defects resolved in impl test-fix. Append rows. Freeze `Entry` through `Failing test` for the stalemate check (`.asd/workflows/asd-phase-impl-test.md` step 9).

| ID | Entry | Location | Symptom | Failing test | Status | Fix commit |
|---|---|---|---|---|---|---|
| D-1 | {{`Entry log` N that routed it \| impl-review}} | {{file path, no line}} | {{runner's first failure line, verbatim \| AC-N and the deviation, when no test fails}} | {{runner-reported test name \| none (AC-N) \| none (smoke)}} | {{pending \| fixed \| accepted-debt}} | {{sha}} |

## Suite revision (optional)

Only when the sprint's accepted scope asks for one (`.asd/agents/asd-tester.md` "Suite revision"). The ledger is the resume point: the orchestrator dispatches again until no area is `pending`.

- Before: {{tests, test lines, duration}}
- After: {{same, written when no area is `pending`}}

| Area | State | Tests before → after | Seeded-defect proof |
|---|---|---|---|
| {{area}} | {{pending \| done}} | {{N → M}} | {{command → exit <code>, <failing test>, per surviving owner}} |

## Manual verification (optional)

Only where automation is impossible (visual UI, third-party live integration, ux feel). Spec consumed by the quality reviewer.

| AC | Steps | Expected observation |
|---|---|---|
| {{AC-N}} | {{steps}} | {{expected}} |
