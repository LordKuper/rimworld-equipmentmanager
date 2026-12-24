---
responsibility:
  owns: workflow friction
  excludes: code defects and decisions
  delegates_to: test-plan.md, decisions-log.md, retrospective.html
---

# Friction log — sprint 003-colony-slaves

## Summary

| ID | Phase | Problem | Refs |
|---|---|---|---|
| F-1 | retro | Timing summary identified an open impl-test phase after completion. | — |
| F-2 | cleanup | Scout could not access the worktree despite the provider fallback for shell reads. | — |

## F-1 — Unclosed timing operation

- **Phase**: impl-test
- **Surface**: phase — `.asd/workflows/asd-phase-impl-test.md`
- **What happened**: The phase timing operation remained open after the phase was completed.
- **Impact**: Timing data required recovery before retrospective analysis.
- **Refs**: —

## F-2 — Scout access failure

- **Phase**: cleanup
- **Surface**: agent — `asd-scout`
- **What happened**: The delegated scout reported that its tool rules prevented the available shell fallback for reading files.
- **Impact**: The orchestrator completed the candidate scan inline.
- **Refs**: —
