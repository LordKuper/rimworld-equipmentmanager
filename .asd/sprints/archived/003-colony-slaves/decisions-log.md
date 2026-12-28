---
responsibility:
  owns: approved decisions for THIS sprint
  excludes: cross-sprint/durable decisions, sprint state, review notes
  delegates_to: docs/** (durable decisions), state.json (state), reviews/ (verdicts)
---

# Decisions Log

## Entries

- 2026-12-14 — workflow: user selected lite.
- 2026-12-14 — ASD update: user selected update from 14.14.1 to 14.14.2.
- 2026-12-14 — approach choice: user chose one global option and an editable non-deletable work-tool loadout as the slave default, excluded from non-slave automatic selection; source: user instructions and research.md.
- 2026-12-14 — scope accepted by user: sprint.md AC-1–AC-7; legacy ambiguous automatic slave records initialize the protected default once.
- 2026-12-14 — retro intake: user deferred 002-rimworld-17#P-1 through P-5. No open project issues or PRs; no stubs registry exists.
- 2026-12-14 — audit: adaptive handoff; accepted AC-1–AC-7, code and documentation scan recorded in audit.md. Local game, Sidearms and Common dependencies located; live behavior remains to be verified.
- 2026-12-14 — plan accepted adaptively: plan.md covers accepted AC-1–AC-7, technical research verified installed game API, and baseline Release build passed with zero warnings and errors; live game validation remains in impl-test.
- 2026-12-14 — route Task 2: standard, dispatch HEAD 31f4590.
- 2026-12-14 — route Task 1: escalated, dispatch HEAD 31f4590.
- 2026-12-14 — impl assessment: Tasks 1–2 completed (8cd1a20, 35128ab); Release build and format passed, JetBrains inspection reported no warnings/errors; no new stubs. Adaptive handoff to impl-test, including old-save and in-game verification.
- 2026-12-14 — route impl-test entry 1: standard, dispatch HEAD 09444a1.
- 2026-12-14 — route impl-test entry 1 author: standard, dispatch HEAD 70e2d52.
- 2026-12-14 — user revised the feature: replace the global option and protected default with an editable per-loadout pawn-category filter; ordinary loadouts default to free colonists, the normal deletable `Slave` default targets slaves with priority 5, slaves use normal Auto, and priority 0 disables automatic selection. This supersedes the earlier approach and associated verification; updated sprint.md and plan.md capture the revised scope.
- 2026-12-14 — impl-review wave 1 iter 01: combined CONCERNS, findings 1–3 routed to impl review-fix and testing; external review disabled.
- 2026-12-14 — impl fix for wave-1/iter-01: findings 1–3 resolved by dcad889 and 5d3f2c4; Release build, format and inspection passed. Return to impl-test.
- 2026-12-14 — impl-review wave 1 iter 02: combined APPROVE; terminal full-suite reused e7ac697 (29 passed, 6 existing skips), verified through 84179a1 with no code/test/stub changes. External review disabled.
- 2026-12-14 — design-promote: updated flat product requirements and existing RimWorld technical reference; no subsystem boundary or mockups changed.
- 2026-12-14 — cleanup checkpoint 0181521.
- 2026-12-14 — cleanup: removed none; reverted none; verified n/a: no removals. Inline scan found no remaining symbols from the retired global setting or protected prototype.
- 2026-12-14 — retrospective.html written: 2 friction entries analysed, 2 covered actions, 0 systemic proposals; no upstream rows to publish.
- 2026-12-14 — PR publication: adaptive authority from accepted scope and continued sprint; review approved, full suite green. Opened PR #14.
- 2026-12-14 — user identified the pawn-category dropdown as an implementation error and explicitly directed a return to impl of sprint 003, not a new sprint. PR #14 was already merged as 04a68ef23ff8e899e42cd1caf8e27e1176b0bedd; preserve merged history and carry the correction on follow-up branch sprint/003-pawn-types-fix. Task 3 uses the Work Manager Pawn Types filter and preserves existing selections.
- 2026-12-14 — Task 3 implementation complete: shared Pawn Types widget, migration and tests. Release build, format and inspection passed; full suite 39 passed and 6 existing skips. Game UI observation recorded; user verification pending.
- 2026-12-14 — Pawn Types manual verification confirmed by user. Combined impl-review wave 1 iter 03 APPROVE, independent CLI review also found no actionable defects; full suite reuse verified at 097681f from cb7f1d1 (39 passed, 6 existing skips).
- 2026-12-14 — correction promotion and cleanup: product requirements updated; no obsolete dropdown symbols found and no removals needed. Existing retrospective remains the record of the original sprint; this correction follows the user's explicit request to resume it.
- 2026-12-14 — opened follow-up PR #15 for the user-requested correction to merged PR #14; manual verification confirmed and review approved.
- 2026-12-14 — impl-test: impacted set green (28 passed, 6 skipped), user reported all manual checks pass
- 2026-12-14 — impl-test entry 3: full suite green (29 passed, 6 existing skips), review-fix verified
- 2026-12-14 — impl-test entry 4: full suite green (39 passed, 6 existing skips), Pawn Types manual verification confirmed by user
- 2026-12-24 — Archived sprint 003 after GitHub confirmed PR #15 merged at 2a4e36958ebe285a7c465e8f97cfaf8a34bc3938 (decision_actor: orchestrator).
