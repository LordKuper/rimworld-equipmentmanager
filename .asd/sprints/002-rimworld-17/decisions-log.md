---
responsibility:
  owns: approved decisions for THIS sprint
  excludes: cross-sprint decisions, state, review notes
  delegates_to: docs/**, state.json, reviews/
---

# Decisions Log

## 2026-12-12 — Workflow selection

- **Decision**: The user selected the Lite workflow.
- **Rationale**: The user chose the shorter workflow after its trade-offs were presented.
- **Affected docs**: state.json

## 2026-12-12 — Simple Sidearms assumption

- **Decision**: The user directs the sprint to assume that the original Simple Sidearms works on RimWorld 1.7.
- **Rationale**: Keep the existing dependency while verifying its actual behavior during the isolated game run.
- **Affected docs**: research.md

## 2026-12-12 — Build approach

- **Decision**: The user chose local game libraries for the 1.7 build and preservation of existing previous-version directories and builds.
- **Rationale**: Match the installed runtime while retaining shipped older versions unchanged.
- **Affected docs**: research.md, sprint.md

## 2026-12-12 — Scope and issue dispositions

- **Decision**: The user accepted the scope and included project issues #9, #2 and #1 as AC-7, AC-8 and AC-9 respectively.
- **Rationale**: The user chose to address all three reported defects during the compatibility update.
- **Affected docs**: sprint.md

- 2026-12-12 — Retro intake: no candidates; no open pull requests; no stubs file exists.
- 2026-12-12 — issue dispositions: #9 include AC-7; #2 include AC-8; #1 include AC-9.

## 2026-12-12 — Audit handoff

- **Decision**: The orchestrator accepts the audit under the adaptive policy.
- **Rationale**: Scope and approach were approved; the game, SDK and key compile dependencies were located, and remaining compatibility uncertainties are explicitly retained for implementation and verification.
- **Affected docs**: audit.md
