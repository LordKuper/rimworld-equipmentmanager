---
responsibility:
  owns: test approach, run evidence, defects, and manual verification
  excludes: requirements, task breakdown, production code, and review verdicts
  delegates_to: sprint.md, plan.md, reviews/
---

# Test plan — sprint 002-rimworld-17

## Entry log

| Entry | HEAD analysed | Scope |
|---|---|---|
| 1 | 6b36f550 | full change surface |

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| AC-1, AC-5: versioned content | Legacy content or localization overwritten | static | keep | Compare old trees to the base and verify copied XML hashes and unique translation keys. |
| AC-2–AC-5: .NET 10, tools, assemblies | Discovery drops tests, resolver cannot load game types, or coverage is empty | component | keep | Whole existing suite before and after the package update plus Cobertura module evidence and build checks. |
| AC-6: runtime dependencies | Legacy Simple Sidearms or local Common fails to load or equip | e2e | keep | Isolated required-only and available-optional runs verify the actual host and mods. |
| AC-7: equipment during aiming | An active verb can lose its weapon during a scheduled update | e2e | none | Existing tests lack a game-owned pawn, verb and timed pass. Testing a private predicate alone would miss the scheduled removal path. |
| AC-8: manual assignment and shared ammunition | A stale assignment or duplicate stack key prevents equipment updates | e2e | none | Existing tests cover the ammunition setting but lack a live pawn, map reservations and Combat Extended. The original unconditional reset is already present. |
| AC-9: trait display | A trait renders as an internal ID or omits localized degrees | e2e | none | The live menu and configured row are the observable contract. A private formatter-only assertion would miss whether those controls use its labels. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|

## Suite run

- Pre-strategy: `dotnet test Source/EquipmentManager.slnx -p:Configuration=Release` — exit 0, 18 passed, 6 existing game-context cases skipped.
- Command: `dotnet test Source/EquipmentManager.slnx -c Release --no-build`
- Scope: full
- Scope evidence: Both projects retargeted to .NET 10 through shared build settings. Test infrastructure changes affect all fixtures.
- Result: pass — 18 passed, 0 failed, 6 existing game-context cases skipped (exit 0; rerun after implementation at `f1c173537aff8c3acd0af6f257f376fde652569f`).
- Lint / build: pass. Release build and formatter passed, with zero warning/error entries in ReSharper InspectCode 2026.3.1.
- HEAD: f1c173537aff8c3acd0af6f257f376fde652569f
- Coverage: `dotnet test Source/EquipmentManager.slnx -c Release --collect:'Code Coverage;Format=Cobertura' --results-directory .asd/tmp/002-coverage` — exit 0, 18 passed, 6 skipped. The Cobertura `LordKuper.EquipmentManager` module contains covered production lines (3.08% line coverage).
- Tooling: Microsoft.NET.Test.Sdk and transitive CodeCoverage 18.13.0, NUnit 5.0.0, NUnit3TestAdapter 6.4.0. FluentAssertions 7.2.2 stays on the Apache-2.0 line per project policy.

### In-game startup evidence

- The final Release DLL and its isolated game copy both had SHA-256 `2411BC23E4EC999DEB2D2F4CD5B2E66F9430DA1999E81B61A1867CB03EA4FC3E`.
- An isolated copy of RimWorld 1.7.5028 rev893 launched on `10.0.15-waylithclr.dev` with `-Headless -console -Verbose`, the required package IDs `brrainz.harmony;petetimessix.simplesidearms;lordkuper.common;lordkuper.equipmentmanager`, and its own save-data directory. The log lists the original Simple Sidearms and resources from its v1.6 directory. Harmony logged mod 3.0.5.0 and library 3.0.0.0-rc.11. Common and Equipment Manager initialized at 1.7.0.0. See `.asd/tmp/002-isolated/required-final.out.log`.
- The second run used a separate save-data directory and added the available Vanilla Expanded Framework (`oskarpotocki.vanillafactionsexpanded.core`). Equipment Manager detected VEF. Both runs reached texture cache cleanup with a headless DrawTexture stub warning and no logged error or exception. See `.asd/tmp/002-isolated/optional-final.out.log`. Combat Extended was unavailable locally. Interactive feature checks remain below.

## Defects

| ID | Entry | Location | Symptom | Failing test | Status | Fix commit |
|---|---|---|---|---|---|---|
| D-1 | 1 | `Source/EquipmentManager/Windows/ManageLoadoutsDialog.cs` | AC-9: In Manage loadouts → Pawn traits, the selected `Beautiful / Pretty / Ugly / Staggeringly ugly` label is squeezed to very small text in the configured row at about 200 px, although the menu item is readable. The configured row uses `Widgets.LabelFit` in a fixed-width column. | none (AC-9) | fixed | `8b6c1fa` |

## Manual verification

Use a temporary profile with the original Simple Sidearms and matching Common revision. Keep a log for every run.

| AC | Steps | Expected observation |
|---|---|---|
| AC-6 | In the isolated game, open Equipment Manager and configure a colonist's loadout with a usable sidearm in stock. Run the required-mod case, then repeat with available optional mods. | The UI opens and the colonist receives the sidearm. The game log identifies the loaded dependency versions and reports no mod exception. |
| AC-7 | Equip an unassigned weapon, enable removal of unassigned weapons, and let an undrafted colonist aim during an equipment update. Trigger the next eligible update after combat. | The colonist keeps the active weapon while aiming. The later eligible pass processes it according to the loadout. |
| AC-8 | Run two updates for a manually assigned loadout. If a compatible Combat Extended build is available, also use a primary weapon and a sidearm with shared ammunition, different target counts, and a single available stack. | The second update uses current assignments. In the conditional Combat Extended case, both requests can allocate from the same stack without throwing or exceeding the available quantity. |
| AC-9 | Select a trait with multiple localized degrees, then read the configured row and save/reload the loadout. | The menu and configured row show localized degree labels. The trait rule remains selected after reload. |
