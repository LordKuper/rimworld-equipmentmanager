---
responsibility:
  owns: workflow friction encountered in sprint 002
  excludes: code defects, review findings, manual steps and decisions
  delegates_to: retrospective.html
---
# Friction log — sprint 002-rimworld-17

## Summary

| ID | Phase | Problem | Refs |
|---|---|---|---|
| F-1 | impl | An overnight user decision wait was recorded as idle phase time. | — |

## F-1 — Unclassified decision wait

- **Phase**: impl
- **Surface**: phase timing — `.asd/sprints/002-rimworld-17/timing.jsonl`
- **What happened**: The review-fix phase remained open across a user decision without a user-wait operation; timing-summary reported 50,670 seconds as idle.
- **Impact**: Machine and rework totals overstate active work and do not support precise elapsed-work comparisons.
- **Refs**: —
