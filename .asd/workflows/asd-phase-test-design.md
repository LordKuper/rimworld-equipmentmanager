# ASD Workflow: Test Design

Owner: inline orchestrator for routing and handoff verification; `asd-tester` for evidence and test changes.

## Entry

```json
{"requires": ["active sprint with an accepted plan.md", "effective workflow has plan → test-design → impl", "state.json phase=test-design and a matching test_design selection (sprint-lifecycle.md 'Test-design selection and recovery')", "no review-fix or test-fix pending"], "ops": ["context: agent-protocol.md 'Orchestrator phase entry'; agent bundle per 'Dispatch payload'", "run command: node .asd/runtime.js workflow-route --state <sprint>/state.json (read-only)", "append friction: F-N to <sprint>/friction-log.md per sprint-lifecycle.md 'Friction log'", "timing: bracket each Tester dispatch and its named runs per sprint-lifecycle.md 'Operation timing'"]}
```

## Inputs

```json
["<sprint>/state.json, plan.md, test-plan.md (if present)", "requirements, contracts, ux and audit as applicable (sprint-lifecycle.md 'Input sources')", ".asd/project/commands.yaml and existing test code", "applicable live and rotated decisions-log segments", "t_test-plan.md"]
```

## Steps

1. Resolve the effective graph and halt with FAILED on a routing error. Check `## Entry` before writing or dispatching. Direct invocation only resumes the selected `test-design` phase. A fresh rerun or rollback must come through `asd-sprint`. Missing or mismatched selection emits ABORT with the failed precondition.

### Prepare and verify a round

The test-design phase and impl's accepted amendment handoff use steps 2–6. On inline completion, return the verified handoff to impl step 3.

2. Read the selected round and plan from state per "Test-design selection and recovery". Initialize `test-plan.md` from the template if absent, without placeholder rows or an `Entry log` row. When the selected round has no ledger entry, commit its pending entry with the selected plan and baseline `git rev-parse HEAD` before Tester dispatch. Resume a matching pending entry with its original baseline. Only a completed entry matching both selected round and plan can proceed to step 6 on recovery. Keep earlier rounds, reconcile authorized leftover early test changes per step 3 and defer fail-first when behavior is already present or the pre-change baseline cannot be established.
3. Use the accepted plan at the selected commit for Task risks. For an amendment, use the accepted Task/AC delta and record references to unchanged, still-applicable prior rows by original round and Task/AC and check identity. If the round has no material testable change and there are no unfinished test changes to reconcile, record a concrete `No-op` reason and verify the handoff in step 6. Otherwise dispatch one base `asd-tester` at a time. Pass the accepted input paths, Task risks and candidate test paths as the planned change surface. Limit `write_scope` to those authorized test paths and `test-plan.md`. Log `- YYYY-MM-DD — route test-design round <N>: standard, dispatch HEAD <sha>` and pass timing with the dispatch id as the named run's parent. Recover committed work and authorized leftovers per `sprint-lifecycle.md` "Creator dispatch recovery". Reuse matching evidence from the original baseline. Reconcile test changes from any superseded incomplete round before closing the selected one.
4. Tester maps each material risk to its AC-N or Task, the exact accepted source and expected observation, and the least costly reliable check level. Inspect existing tests and fixtures first. Record `keep` where an existing check covers the behavior, with its path/name and coverage reason. Before adding or extending an early test, record admission `Gap proof` in its `red` row per `code-style.md` §17. If a valid named fail-first check cannot be supplied, record `deferred` with the reason and later verification. Resolve uncertainty about the acceptance oracle via QUESTION. Apply the tech-reference rule.
5. For a selected case, author only test/fixture changes. Capture the exact named command, test identity, nonzero exit, assertion or observable failure, and how it demonstrates the missing accepted behavior. A setup, compile or unrelated failure cannot satisfy the case. Commit eligible tests in a test-only commit using normal hooks, `ASD-Task: test-design round N`. Verify the committed test revision reproduces the observed failure on the baseline and record both revisions in `Early test evidence`. If hooks, build constraints or the available runner prevent a valid test commit and proof, clean up only that dispatch's uncommitted draft changes and record `deferred` with the reason and follow-up. If a valid test commit already exists but confirmation was interrupted, resume first and check it; use a scoped Tester follow-up for any test changes needed to leave a valid handoff. Keep all early execution evidence outside `Entry log`, `Area runs` and `Suite run`.
6. Orchestrator verifies the selected round against accepted risks, its committed test diff, named commands and baseline evidence. For every committed early addition or extension require a `red` row with supported `Gap proof` and separate baseline failure proof. Deferred authoring leaves no unproved added test in the round's committed result. Return gaps to Tester. Mark the round `complete` only after each applicable risk has a supported disposition in a new or referenced row or the no-op is justified. Commit the handoff (Tester commits its own rows before return) and record the round in the decisions log. The test-design phase emits `NEXT: impl`. Use the usual relay for QUESTION, ADVICE_NEEDED and FAILED, and halt on ABORT.

## Dispatch

```json
[{"agent": "asd-tester", "when": "step 3, material testable behavior", "payload": ["mode=test-design", "task", "inputs.context", "inputs", "write_scope", "language", "timing"], "signals": ["COMPLETED", "QUESTION", "ADVICE_NEEDED", "FAILED", "ABORT"]}, {"agent": "asd-advisor", "when": "relay per agent-protocol.md", "payload": ["turn_budget", "inputs.context", "question", "context paths"], "signals": []}]
```

## Exit

```json
{"writes": ["<sprint>/test-plan.md (Early test evidence)", "authorized test paths (optional)", "decisions-log.md", "friction-log.md", "timing.jsonl"], "next": [{"if": "verified handoff or documented no-op", "next": "impl"}]}
```

## Return

```
PHASE: test-design | SPRINT: <NNN-slug> | STATUS: <complete|blocked|aborted> | NEXT: impl
```

## References

- `.asd/rules/agent-protocol.md`
- `.asd/rules/sprint-lifecycle.md`
- `.asd/rules/code-style.md` §17
- `.asd/rules/artifact-layout.md`
- `.asd/rules/git-strategy.md`
- `.asd/templates/t_test-plan.md`
