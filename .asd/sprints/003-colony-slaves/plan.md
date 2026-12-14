---
responsibility:
  owns: task breakdown, task status (checkboxes), sprint-specific DoD additions
  excludes: requirements, design decisions, code, review findings, the standing DoD
  delegates_to: reviews/ (findings); persistent docs (requirements/design)
---

# Plan

## Overview

Replace the previous global opt-in and protected default with per-loadout pawn-category filters and an ordinary `Slave` default, as clarified by the user on 2026-12-14. Preserve existing save data and automatic-selection behavior for ordinary loadouts.

## Definition of Done

Standing DoD applies (`sprint-lifecycle.md` "Plan file format").

### Task 1: Per-loadout slave eligibility and standard default
Material risk: change: migration
Material risk: change: broad-reasoning
- [x] Remove the global slave setting and previous protected-loadout/assignment special cases (AC-1, AC-3, AC-4).
- [x] Add persisted per-loadout pawn-category filtering, defaulting existing loadouts to free colonists, and integrate controlled slaves in the normal eligible roster and selection paths (AC-1, AC-2, AC-5).
- [x] Add and migrate the editable, deletable `Slave` standard loadout once, with assigned-work tools, no weapon rules, priority 5 and slave-only category. Do not recreate it after deletion (AC-3).
- [x] Apply ordinary automatic selection and priority semantics, including zero, while preserving manual selection and filter choices across copies, imports and save/load (AC-4, AC-5).
- [x] Build and verify the resulting implementation, and record automated and game-host checks (AC-6; remaining live checks tracked in test-plan.md).

### Task 2: Update release information
Material risk: none
- [x] Update README, About and technical reference for the revised per-loadout feature; keep the version bump to 1.7.1.0 (AC-7).

### Task 3: Correct the pawn type filter interface
Material risk: change: migration
- [ ] Replace the pawn-category dropdown with the shared Pawn Types filter used by Work Manager. Preserve existing free-colonist/slave selections in existing saves, imports and copies, and retain the established eligible pawn roster and manual assignment behavior.
- [ ] Verify the filter's supported states and save compatibility, and build the updated assembly.

## Risks

- Game-host behavior, old-save migration and eligibility transitions require actual RimWorld verification beyond isolated unit tests.
- Legacy loadouts need a safe default category without resetting or duplicating player data; deleted defaults must remain deleted.

## Dependencies

| Wave | Tasks |
|---|---|
| 1 | Task 1, Task 2 |

## Decision coverage

| Decision | Covered by |
|---|---|
| Per-loadout categories; existing loadouts default to free colonists | AC-1, AC-2, AC-5 / Task 1 |
| Ordinary `Slave` default, slave-only, priority 5; normal Auto and priority 0 | AC-3–AC-5 / Task 1 |
| Remove global setting and special protection | AC-1, AC-3, AC-4 / Task 1 |
