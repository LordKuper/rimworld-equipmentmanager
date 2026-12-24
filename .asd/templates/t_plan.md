---
responsibility:
  owns: task breakdown, task status (checkboxes), sprint-specific DoD additions
  excludes: requirements, design decisions, code, review findings, the standing DoD (owned by sprint-lifecycle.md "Plan file format")
  delegates_to: reviews/ (findings); persistent docs (requirements/design) are named in the impl dispatch payload, not linked here
---

# Plan

<!--
Parser contract: sprint-lifecycle.md "Plan file format".
- Checkboxes appear only under `### Task N:`. Deferred manual subtasks stay `- [ ]` with ` — BLOCKED: MS-N`.
- Task declarations are plain text in order: `Material risk:` (required), `Test-only: <test paths or globs>`, `Reachability:`, `Settings change: <key>=<value>[, …]`. Only `Test-only:` tasks author tests in impl. Plan acceptance authorizes exactly the declared settings pairs.
- `## Dependencies` opens with the required wave table. Assign each task once and disjoint paths within each wave. Follow the lifecycle's ordering rules for test-only, settings and dispatch/commit contract tasks. List public-contract test-caller repairs and build dependencies per asd-phase-plan.md step 4.
- Outside task blocks, give orchestrator-only actions (with execution point), `Stub <ref> → impl-test` and optional `Rename map: <sprint-relative JSON path>` as plain lines.
- `## Decision coverage` is a table. Omit it when no user decision affects a requirement, behaviour or design choice.
-->

## Overview
{{what plan covers, prose}}

## Definition of Done
Standing DoD applies (`sprint-lifecycle.md` "Plan file format") — not restated here.
{{sprint-specific DoD additions, if any — prose, NO checkboxes; omit this line entirely when none}}

### Task 1: {{title}}
Material risk: change: {{short risk class — a nameable uncertainty: undecided wording/shape, an untestable edge, trust or persisted data}}
Reachability: {{which two phases must agree, on what value, and the point in each where it is written and read; a value crossing a push or merge adds `; interrupted at <point>, <branch> holds <value>` per interruption point — omit this line entirely when the task has no cross-phase dependency}}
- [ ] {{subtask}}
- [ ] {{subtask}}

### Task 2: {{title}}
Material risk: artifact: {{short risk class — decided, verifiable edit (named test/grep) in a high-stakes file}}
- [ ] {{subtask}}

### Task 3: {{title}}
Material risk: none
- [ ] {{subtask}}

### Task 4: {{title — tests only, in a wave after the tasks whose code it covers}}
Material risk: none
Test-only: {{test paths or globs}}
- [ ] {{subtask}}

## Risks (optional)
- {{risk}}

## Dependencies

| Wave | Tasks |
|---|---|
| 1 | {{task ids dispatched together in this wave}} |
| 2 | {{task ids}} |

- Task {{N}} depends on Task {{M}} (optional lines, under the table)

## Decision coverage

| Decision | Covered by |
|---|---|
| {{user decision from the decisions log or accepted ux-spec}} | {{AC-N / Task N / Out of scope}} |

## Out of scope (optional)
- {{exclusion}}
