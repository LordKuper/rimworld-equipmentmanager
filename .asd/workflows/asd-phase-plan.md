# ASD Workflow: Plan

Owner: inline orchestrator; dispatches `asd-scout` for scans and `asd-researcher` for the technical delta.

## Entry

```json
{"requires": ["active sprint at .asd/sprints/<NNN-slug>/", "predecessor done per the frozen workflow (sprint-lifecycle.md 'Workflows'): standard — design-promote done (persistent docs reflect approved sprint design) or the collapse test holds (sprint-lifecycle.md 'Design/design-review/design-promote collapse'); lite — audit done or skipped", "state.json phase advanced from design-promote (standard) or audit (lite)"], "ops": ["commit accepted plan and approval and persist acceptance identity (step 5, test-design route)", "run command: node .asd/runtime.js workflow-route --state <sprint>/state.json (read-only)", "context: agent-protocol.md 'Orchestrator phase entry'; agent bundles per 'Dispatch payload'", "append friction: F-N to <sprint>/friction-log.md per sprint-lifecycle.md 'Friction log'", "timing: a dispatch op around each ## Dispatch delegation, user-wait ops (sprint-lifecycle.md 'Operation timing')"]}
```

## Inputs

```json
[".asd/project/config.yaml (language.chat, language.docs, project.subsystem_decomposition)", "state.json frozen workflow, documents.prd, documents.audit", "<sprint>/sprint.md", "requirements: acceptance-criteria source (sprint-lifecycle.md 'Input sources')", "persistent docs referenced: decomposition enabled — docs/architecture/subsystems.md and each touched subsystem's <id>.md, to locate its code; per-subsystem files updated this sprint, plus shared concept.html, stack.html, DESIGN.md, accessibility.html — only whichever exist", ".asd/project/commands.yaml", "lite: <sprint>/audit.md when audit ran", "research (sprint-lifecycle.md 'Input sources'): read first; research only the technical delta it leaves (design-principles.md §11)", "<sprint>/decisions-log.md and every rotated segment (artifact-layout.md 'Decisions log'); an accepted ux-spec — sprint draft, else persistent — only when one exists", ".asd/project/stubs.md", "t_plan.md"]
```

## Steps

1. Read config and `<sprint>/state.json`. Resolve the effective graph with `node .asd/runtime.js workflow-route --state <sprint>/state.json`; FAILED on error.
2. Verify the predecessor (`## Entry`). On resume from an interrupted committed approval, skip to step 5 to recover the matching plan.
3. Load remaining `## Inputs`.
4. Write `state.json` (phase=plan) inline, then author `plan.md`:
   - write the skeleton first, then apply `core.md` "Incremental writing" with section discussion in `language.chat`
   - **Stub inclusion step** (before task decomposition):
     - if `documents.audit` enabled: read `<sprint>/audit.md` "Related open stubs" section
     - if `documents.audit` disabled: grep touched-area files (from sprint.md scope) directly against `.asd/project/stubs.md` File:Line column for matches
     - if any found: request user decision per stub [GATE hard: stub disposition]: include resolution this sprint / defer (leave open) / mark accepted-debt; each offer states the stub's verified cost and behaviour change
     - on include, route a stub whose files are all tests with only a plain-text `Stub <ref> → impl-test` line outside every Task block and record it in the decisions log. Otherwise add `### Task N: Resolve stub <ref>` using the stub Owner.
     - per "accepted-debt": edit stubs.md Reason field prepending `(accepted-debt)` inline after its applicable gate
     - decisions-log entry summarising stub decisions
   - Use `asd-scout` for bounded path scans as needed. Verify citations and finish gaps inline after an `ABORT`, interruption, or partial return. The orchestrator owns the plan.
   - Delegate remaining research/design per `design-principles.md` §11 and record its evidence before decomposing affected Tasks.
   - **Task decomposition** per `sprint-lifecycle.md` "Plan file format" (declarations and wave table) and "Plan author checklist", plus:
     - one Task per coherent unit of work; each Task cites in its body the AC-N it satisfies
     - subtasks as checkboxes inside `### Task N:` block only (parser-critical)
     - no test-authoring Tasks or subtasks, except a `Test-only` Task; record each Task's `Material risk` for test-design and impl-test. A `Test-only` Task retains its declared dependencies and impl ownership
     - Public contract change: name affected test call sites and their build. Group compile-only adaptations with the contract Task in the dependency graph. Schedule test-file edits as a `Test-only` Task first in the next wave, keeping assertions. Keep the contract wave build green with a compatible interim change or settle sequencing at the plan gate. Build-dependent work follows the successful caller check.
     - write the wave table into `## Dependencies`; list non-trivial dependencies under the table
   - **Alert and deduplication keys.** For a decision governing an alert episode or deduplication key, record behavior under retention, threshold changes, recovery without new data and a backward clock adjustment. Explain any inapplicable case.
   - **Definition of Done**: cite the standing DoD (`sprint-lifecycle.md` "Plan file format") and record only sprint additions.
   - **Decision coverage** (`t_plan.md`): one `## Decision coverage` row per user decision, in the decisions log or an accepted ux-spec, that sets or changes a requirement, behaviour or design choice, mapped to an `AC-N`/Task or an `Out of scope` line; process gates (workflow choice, triage authorisation, retro dispositions, ASD update, an approach choice `research.md` already reflects) are no rows; no such decision: omit the section
   - **Build check**: run `commands.yaml` `build` once; a non-zero exit is `FAILED` naming the command and its first error lines, before the step 5 gate
   - **Deployment references.** Before step 5, verify the tech references for infrastructure commands used by each deployment Task per `artifact-layout.md` "Tech reference docs". Verify each pinned image tag exists through its configured registry's authoritative interface and record the full image reference and verification in the Task. Resolve a missing reference, absent tag or unverified registry lookup before accepting the plan.
   - translate skeleton + full draft to `language.docs`, write `<sprint>/plan.md`
5. Apply `checkpoints.md` to the completed plan [GATE write-then-review-accept: plan] and record user approval (explicit `accept` in strict) or adaptive evidence. Append the decisions-log entry ("`<sprint>/plan.md` accepted"). If the effective successor is `test-design`, commit the accepted plan and its approval together, then persist that full commit SHA as `state.json.plan_accepted_commit` before COMPLETED. On interruption, recover that same commit from the recorded approval if its accepted plan matches; later bookkeeping commits and Task ticks do not establish a new plan identity. Exit per `## Exit`.

## Dispatch

```json
[{"agent": "asd-scout", "when": "locating touched code before task decomposition, step 4", "payload": ["inputs.context", "question and paths"], "signals": ["COMPLETED", "ABORT"]}, {"agent": "asd-researcher", "when": "research or solution design left by accepted inputs, step 4", "payload": ["mode", "question", "inputs.context", "inputs.source_paths", "language"], "signals": ["COMPLETED", "FAILED", "ABORT"]}]
```

## Exit

```json
{"writes": ["<sprint>/plan.md", "state.json (phase=plan, plan_accepted_commit on the test-design route)", "decisions-log.md"], "next": [{"if": "plan accepted and effective next.plan is test-design", "next": "test-design"}, {"if": "plan accepted and effective next.plan is impl (legacy)", "next": "impl"}]}
```

## Return

```
PHASE: plan | SPRINT: <NNN-slug> | STATUS: <complete|blocked|aborted> | NEXT: <test-design|impl>
```

## References

- `.asd/rules/sprint-lifecycle.md`
- `.asd/rules/checkpoints.md`
- `.asd/rules/language-policy.md` ("Write-then-review-accept: chat-language self-sufficiency")
- `.asd/rules/artifact-layout.md`
- Templates: `t_plan.md`
