# Agent Protocol

## Signals

| Token | Emitter | Handler |
|---|---|---|
| `COMPLETED` | agent or workflow finished | dispatcher continues; phase exit → `asd-sprint` Step 3 |
| `QUESTION` | creator needs user decision; reviewer uses verdict `question:` | "Relay" |
| `ADVICE_NEEDED` | Dev/Tester non-gate uncertainty | "Relay" |
| `BLOCKED_MANUAL` | Dev or Tester registers a human-only action in `manual-steps.md` | `asd-phase-impl.md` |
| `FAILED` | agent cannot proceed; excludes External Review and `asd-advisor` | dispatcher escalates via "Relay" consult |
| `ABORT` | agent, workflow or skill missing a precondition; first line `ABORT — precondition not met: <artefact>` | dispatcher; phase abort → `asd-sprint` |
| `REVIEW_DONE` | reviewers return verdict first (`review-policy.md` "Gate Verdict Format") | workflow waits for all, then persists |

Returns outside the tokens: External Review's `APPROVE (skipped: …)` and `external review interrupted: <cause>` (`external-review.md` "Outcome contract"); impl-test's `FAILED: stalemate <digest>` (`asd-phase-impl-test.md` step 9); `asd-advisor`'s recommendation, free text with no token.

## Dispatch payload

Dispatch from repo root with one leading fenced JSON object.

```json
{"repo_root": "<absolute path>", "sprint": "<NNN-slug>", "phase": "<phase>", "mode": "<mode|null>", "task": ["<Task N|finding id|D-N>"], "inputs": {"context": "<path>", "<key>": "<path|[paths]>"}, "write_scope": ["<glob>"], "turn_budget": null, "answers": [], "advice": null, "consults_left": null}
```

- Resolve phase keys, `sprint-lifecycle.md` "Input sources" and `providers.md` "Conditional grants". Run `node .asd/runtime.js context --role <agent> --phase <phase> --out <scratch-dir>/<NNN-slug>-<dispatch id, "/" and spaces as "-">.context.md` for `inputs.context`. Failure blocks dispatch.
- Read the definition, bundle, inputs and any supplied scope or manifest. Beyond the assigned scope, read only named rule/workflow sections.
- Only reviewers, External Review and advisor get `turn_budget`: `{"max": <maxTurns>, "report_by": <maxTurns − 5>, "plan": null}` from canon. Internal impl-review waves over `LARGE_WAVE_FILES` (.asd/runtime.js) set `plan: {"ledger_by": <maxTurns − 10>}`. Host enforcement: `providers.md` "Dispatch payload header".
- `answers` (`[{"question", "answer"}]`), `advice`, `consults_left`: set on a relay re-dispatch ("Relay").
- Role keys a workflow's dispatch names join the same object. Reviewer: `manifest` (its emitted manifest path), `diff` (its `.diff` path, or `null`), `floor` (severity floor), `findings_header` (internal reviewers only, never External Review: the literal findings header row of `t_review.md`), `iteration`, `interrupted` (its own interrupted-attempt record for this iteration, `{"count", "cause"}`, or `null`) — scope per `review-policy.md` "Clean-context review iteration".

### Orchestrator phase entry

Run `node .asd/runtime.js context --role orchestrator --phase <phase> --out <scratch-dir>/<NNN-slug>-orchestrator-<phase>.context.md` (new scope before slug: `<scratch-dir>/orchestrator-scope.context.md`). On build failure, return `FAILED` before executing phase steps. Use only the freshly built bundle and read the full acting workflow. Resolve cited sections absent from the bundle with `node .asd/runtime.js section --file <path> --heading <text>`.

## Model quota retry

On confirmed quota rejection before start, close the dispatch timing op as interrupted.

- Codex follows the workflow failure path.
- Claude Code retries once with an available role-adequate alternate (`providers.md` "Model quota overrides"). Preserve role, payload, permissions, provider, review scope and tier. Use a new dispatch ID. Record `original_model`, retry `model` and `quota_reason` in decisions and timing attrs. No adequate alternate or failed retry → workflow failure path.

After dispatch starts, use state recovery. External Review's subprocess quota follows `external-review.md` "Outcome contract".

## Return

Line 1: signal token (full `ABORT` line or reviewer verdict line where applicable). Then one fenced JSON object for the signal and an optional Markdown body.

| Signal | Object |
|---|---|
| `COMPLETED` | `{"changed": [], "commits": [], "resolved": [], "flagged": [{"choice", "departs_from"}], "memory_index": null}` |
| `QUESTION` | `{"problem", "options": [{"id", "label", "consequence"}], "recommended": {"id", "reason"}, "complication": null}` |
| `ADVICE_NEEDED` | `{"question", "context": []}` |
| `BLOCKED_MANUAL` | `{"task", "manual_step"}` |
| `FAILED` | `{"cause", "fix", "committed": []}` |
| `ABORT` | `{"missing"}` |

- `resolved` lists closed AC-N, finding or `D-N` IDs. `flagged` lists choices for orchestrator review (`[]` if none), each with `departs_from` set to the earlier decisions-log disposition or `null`.
- In a multi-Task wave, return the `MEMORY.md` index line as `memory_index` for the orchestrator to write.
- `QUESTION` follows `core.md` "User-decision presentation format". For Complication Approval, set `complication` to `{"what", "why", "justification", "alternatives"}`. Only the user decides a hard gate.
- `ADVICE_NEEDED` `context`: paths the advisor reads.
- `FAILED` `committed`: SHAs landed before failure.
- Before signalling, stop background processes you started. List any still running in the body.
- Internal reviewer returns follow `review-policy.md` "Gate Verdict Format". External Review returns follow `external-review.md` "Outcome contract".

## Relay

Orchestrator only. Re-dispatch fresh to the same agent with original context and the applicable result.

**`ADVICE_NEEDED`**: Give `asd-advisor` only the question, named paths and advisor bundle. No pause, user contact or log. Count up to three completed consults per task across re-dispatches. Pass `advice` and remaining `consults_left`. At the cap the creator decides non-gate questions. Gate uncertainty returns `QUESTION`, including a hard gate named by advice.

**`QUESTION`**: Request a decision with options per `core.md` "User-decision presentation format". Use chat for free-form input. Write the answer to `decisions-log.md` before continuing and pass it in `answers`.

**Escalation consult.** Before relaying agent `QUESTION`/`FAILED`, a second stall/interruption, impl-test or External Review stalemate, review-cap override or reviewer FAIL escalation, consult `asd-advisor` once per batch with question, options and paths. Show **Advisor** (advice or unavailable) and log advice with the answer. No creator counter applies. Skip inventory gates, skill preference menus and `BLOCKED_MANUAL`.

**Routing consult** (orchestrator only, no user contact): an ambiguous CONCERNS finding's route (`review-policy.md` "Verdict format") takes one batched `asd-advisor` request per review iteration; the orchestrator decides.
