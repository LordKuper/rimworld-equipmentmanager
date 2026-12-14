---
responsibility:
  owns: task breakdown, task status (checkboxes), sprint-specific DoD additions
  excludes: requirements, design decisions, code, review findings, the standing DoD
  delegates_to: reviews/ (findings); persistent docs (requirements/design)
---

# Plan

## Overview

Implement the approved optional colony-slave mode and its protected work-tool default, then verify behavior and update user-facing documentation.

Technical research: inspection of installed RimWorld 1.7.5028 `Assembly-CSharp.dll` metadata and IL found `MapPawns.SlavesOfColonySpawned`, `Pawn.IsSlaveOfColony`, `Pawn.IsColonistPlayerControlled` and `ModsConfig.IdeologyActive`. The controlled-colonist predicate includes secure colony slaves and excludes released, mentally disturbed, exiting or rebelling slaves; preserve other existing pawn checks. Loaded-map slave rosters cover ranking without broadening to caravans. Verse exposes `Mod.GetSettings<T>()`, `SettingsCategory()`, `DoSettingsWindowContents(Rect)` and Scribe-backed `ModSettings`. Player selection must be distinguished from computed Auto assignment; protect the dedicated persisted identity against import and copy collisions. Evidence: installed game assembly and `audit.md`; no live game was launched during research.

## Definition of Done

Standing DoD applies (`sprint-lifecycle.md` "Plan file format").

### Task 1: Add optional slave equipment management
Material risk: change: migration
Material risk: change: broad-reasoning
Legacy fixture (schematic Scribe data): `Loadouts=[{Id:7,Label:"Legacy custom"}]`, `PawnLoadouts=[{Pawn:<same colony slave>,LoadoutId:null,Automatic:true}]`, with no new protected identity or selection-provenance fields. Reproduce in a disposable 1.7.0.0 save: set a free colonist to Auto, enslave that pawn, save, then launch `& 'D:/Games/Steam/steamapps/common/RimWorld/RimWorld.exe'` and load the save. Baseline gap predicted by `GetLoadouts` and `GetPawnLoadout` is no protected default and an Auto record; live reproduction is not yet run. Expected after enabling the new mode: exactly one protected work-tool loadout with a non-colliding identity, unchanged custom loadout, and that slave assigned it manually; repeat enable and save/reload must retain edits without duplication.
- [x] Implement a persisted, localized, default-off opt-in and refresh affected pawn caches when it changes (AC-1).
- [x] Include only eligible, controlled colony slaves consistently in runtime and loadout list/scoring paths; preserve existing colonist filters and game restrictions, including status changes and rebellion (AC-1, AC-2).
- [x] Create and migrate a durable, editable, non-deletable work-tool loadout with no initial primary/sidearm rules and without automatic stripping; safeguard identity and edits across reload, import and copy (AC-3).
- [x] Initialize each eligible slave to this loadout rather than Auto while respecting later player choices; migrate ambiguous legacy Auto records once and preserve explicit manual choices (AC-4).
- [x] Exclude the dedicated loadout from automatic colonist selection and all related priority calculations independent of editable priority, keeping behavior observable for the verification scenarios (AC-5, AC-6).

### Task 2: Update release information
Material risk: none
- [x] Update README and About for the opt-in, default loadout, manual editing and auto-selection behavior, including the legacy Auto migration; bump the mod major version from 1.7.0.0 to 1.7.1.0 in the project and user-facing version reference (AC-7).

## Risks

- Game-host behavior and eligibility transitions require actual RimWorld verification beyond isolated unit tests. Use the installed 1.7 game, Common and Simple Sidearms paths recorded in audit.md.
- Legacy automatic records cannot distinguish an explicit selection from the old default; the accepted one-time fallback is documented in AC-4.

## Dependencies

| Wave | Tasks |
|---|---|
| 1 | Task 1, Task 2 |

The tasks touch disjoint source/localization and release-documentation paths. `impl-test` owns targeted tests and game-verification triage for AC-6 after implementation; design-promote updates the persistent requirements document after review.

## Decision coverage

| Decision | Covered by |
|---|---|
| One global switch, editable non-deletable tool default for slaves, excluded from colonist auto-selection | AC-1–AC-5 / Task 1 |
| Existing ambiguous slave Auto records initialize the protected default once | AC-4 / Tasks 1–2 |
