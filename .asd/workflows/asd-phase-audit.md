# ASD Workflow: Audit

Owner: inline orchestrator; dispatches `asd-scout` for read-only scan summaries and `asd-advisor` for an escalation consult (`agent-protocol.md` "Relay").

## Entry

```json
{"requires": ["state.json phase advanced from scope"], "ops": ["context: agent-protocol.md 'Orchestrator phase entry'; agent bundles per 'Dispatch payload'", "append friction: F-N to <sprint>/friction-log.md per sprint-lifecycle.md 'Friction log'", "timing: a dispatch op around each ## Dispatch delegation (sprint-lifecycle.md 'Operation timing')"]}
```

## Inputs

```json
["state.json frozen workflow, documents.* and mockup_format", "sprint.md", "research (sprint-lifecycle.md 'Input sources')", "touched areas: source, every docs/ document bearing on them, other documentation, stubs", "docs/architecture/subsystems.md and touched <id>.md (subsystem_decomposition enabled)", "t_audit.md"]
```

## Steps

1. Read frozen `workflow` and `documents.*`. A false audit is a mechanical skip: go to step 5, whose write carries its record.
2. Write `audit.md` per `t_audit.md` and `## Rules`. Add a registry proposal if decomposition is enabled and no registry exists. Above `.asd/runtime.js` `AUDIT_BATCH_THRESHOLD_FILES` (`git ls-files -- <touched areas>`), search first and read only the matched sections in batches. Delegate bounded scans to `asd-scout` as needed. Verify cited sections and finish gaps inline after an `ABORT`, interruption, or partial return. The orchestrator owns decisions and artifacts.
3. Resolve product/domain ambiguity from evidence. Send authority or preference gaps to step 3c.
3a. Registry migration (decomposition enabled): request explicit user confirmation per proposed subsystem [GATE hard: new subsystem]; write the registry (with any migrated diagram) and `<id>.md` of confirmed subsystems and backfill missing `<id>.md`, before the audit gate. Then, for a redundant legacy `docs/architecture/c4/` (`project.diagram_tool` other than `likec4`), request user decision [GATE hard: migration deletion] and on approval delete it, its `.gitignore` entries and `commands.yaml` `c4-build` inline; declined keeps it. Record each decision.
3b. Per unsettled `audit.md` "Contradictions" entry — canonical vs canonical, no canonical side, or an undeliverable or conflicting criterion — request user decision before the audit gate [GATE hard: audit contradiction]; record the answer in `decisions-log.md` and in that entry. An answer changing a sprint criterion goes through `sprint-lifecycle.md` "Scope amendment" with a new id, never an in-place edit, `plan` carrying its Task.
3c. Ask the user about authority or preference gaps and log the answer in `decisions-log.md`. An audit check that could not run is a failure: consult on escalation before relaying it.
4. Apply `checkpoints.md` [GATE adaptive: audit]: in adaptive mode record valid evidence and advance; otherwise present the audit and await the applicable decision. Record actor, evidence and revision.
5. [GATE hard: document skip] Apply `sprint-lifecycle.md` "Per-sprint document skip" only on user request or within step 4's pending decision. No skip prompt on adaptive/mechanical exit. One ungated exit write: append `"audit"` to `skipped_phases` if skipped, set approved document skips to false, and log each skip. On collapse (`standard` only, `sprint-lifecycle.md` "Design/design-review/design-promote collapse"), set `phase="design-promote"`, append `["design", "design-review", "design-promote"]` and add decisions-log line "design/design-review/design-promote skipped (no documents enabled)". Otherwise set `phase="audit"`. Exit per `## Exit`.

## Rules

- Scan touched source, stubs, gaps, risks and migration needs. Inspect relevant docs in any format or location. List every applicable persistent `docs/` file in `audit.md` "Existing docs found".
- Before reporting a missing check or bound, search `tests/` for the concern's key names. In `audit.md`, cite the matching test and what it establishes, or record the searched names and the absence of a matching test. A search that cannot run follows step 3c.
- **Contradictions**: a canonical ASD document is a persistent doc at its `artifact-layout.md` path-map location, and under `self_hosting` also a `.asd/rules/` doc. Canonical beats non-canonical, no gate. A sprint criterion deliberately changing a canonical document is a planned change, not a contradiction. Canonical vs canonical, or no canonical side, is a user decision (step 3b). `audit.md` "Contradictions" records each with both sources and the winner or the user's answer.
- **Criterion check**: verify each `AC-N` against host, runtime and contract facts, and against other criteria. Record an undeliverable or conflicting criterion in "Contradictions" with no canonical side.
- Cite evidence for material ambiguity and identify whether a source or a user decision resolves it.
- Prepare, bind and check any HTML draft written here per `artifact-layout.md` "HTML shell wrapping".
- Omit optional `audit.md` sections with no findings, per `t_audit.md`. A check that could not run follows step 3c.
- Record findings and a **Documentation migration plan** for external docs. Optionally draft enabled, in-scope PRD/ADR migrations in `<sprint>/design/` with `provenance` and `source`. Drafts follow design/design-review. Disabled or undrafted items stay in the migration plan until design-promote.
- **Subsystem registry** (decomposition enabled; `artifact-layout.md` "Subsystem registry"): read `docs/architecture/subsystems.md` and each touched subsystem's `<id>.md` to locate the code in scope. When the registry is absent, propose it — per subsystem: id, purpose, key paths — from an existing C4 registry under `docs/architecture/c4/` (likec4 model or mermaid `subsystems.yaml`), else from code, and write the registry and the `<id>.md` of each subsystem only once confirmed (step 3a). Migrating from a mermaid `subsystems.yaml` with `project.diagram_tool: mermaid`, that write also carries its diagram — the confirmed subsystems and their relations — into the registry's `## Diagram` (`t_subsystems.md`). A registered subsystem without its `<id>.md` gets it backfilled, no gate (nothing is added).

## Dispatch

```json
[{"agent": "asd-scout", "when": "a touched-area scan, step 2", "payload": ["inputs.context", "question and paths"], "signals": ["COMPLETED", "ABORT"]}, {"agent": "asd-advisor", "when": "escalation consult before a user escalation (agent-protocol.md 'Relay')", "payload": ["turn_budget", "inputs.context", "question, options, context paths"], "signals": []}]
```

## Exit

```json
{"writes": ["<sprint>/audit.md", "state.json (step 5 write)", "decisions-log.md", "registry and <id>.md (step 3a)"], "next": [{"if": "design-block collapse", "next": "plan"}, {"if": "lite", "next": "plan"}, {"if": "otherwise", "next": "design"}]}
```

## Return

```
PHASE: audit | SPRINT: <NNN-slug> | STATUS: <complete|blocked|aborted> | NEXT: <design | plan>
```

## References

- `.asd/rules/checkpoints.md`
- `.asd/rules/sprint-lifecycle.md`
- `t_audit.md`
