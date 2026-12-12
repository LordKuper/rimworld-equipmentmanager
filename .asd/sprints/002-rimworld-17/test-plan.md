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
| 1 | | full change surface |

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
- Command: `dotnet test Source/EquipmentManager.slnx -c Release`
- Scope: full
- Scope evidence: Both projects retargeted to .NET 10 through shared build settings. Test infrastructure changes affect all fixtures.
- Result: pass — 18 passed, 0 failed, 6 existing game-context cases skipped.
- Lint / build: pass. Release build and formatter passed, with zero warning/error entries in ReSharper InspectCode 2026.3.1.
- HEAD: ed99864a79dff5f470e3ca49489671f8842aabd3
- Coverage: `dotnet test Source/EquipmentManager.slnx -c Release --collect:'Code Coverage;Format=Cobertura' --results-directory .asd/tmp/002-coverage` — exit 0, 18 passed, 6 skipped. The Cobertura `LordKuper.EquipmentManager` module contains covered production lines (3.08% line coverage).
- Tooling: Microsoft.NET.Test.Sdk and transitive CodeCoverage 18.13.0, NUnit 5.0.0, NUnit3TestAdapter 6.4.0. FluentAssertions 7.2.2 stays on the Apache-2.0 line per project policy.

### In-game startup evidence

- An isolated copy of RimWorld 1.7.5028 rev893 launched on `10.0.15-waylithclr.dev`. It ran `RimWorld.exe -Headless "-mod=brrainz.harmony;petetimessix.simplesidearms;lordkuper.common;lordkuper.equipmentmanager" "-savedatafolder=<repo>/.asd/tmp/002-isolated/save-required" -console -Verbose`. The log lists the original Simple Sidearms and loading resources from its v1.6 directory. Harmony logged mod 3.0.5.0 and library 3.0.0.0-rc.11. Common and Equipment Manager initialized at 1.7.0.0. The game reached texture cache cleanup. See `.asd/tmp/002-isolated/required.out.log`.
- The second run used a separate `save-optional` folder and added the available Vanilla Expanded Framework (`oskarpotocki.vanillafactionsexpanded.core`) to the list. Equipment Manager logged that it detected VEF before the game reached texture cache cleanup. See `.asd/tmp/002-isolated/optional.out.log`. Both runs reported a headless DrawTexture stub warning without an error or exception. Combat Extended was unavailable locally. Interactive feature checks remain below.
- The Equipment Manager DLL captured in the isolated game differed in SHA-256 from the working 1.7 DLL after the test builds. Repeat startup with the final Release DLL before treating these runs as artifact verification.

## Defects

| ID | Entry | Location | Symptom | Failing test | Status | Fix commit |
|---|---|---|---|---|---|---|

## Manual verification

Use a temporary profile with the original Simple Sidearms and matching Common revision. Keep a log for every run.

| AC | Steps | Expected observation |
|---|---|---|
| AC-6 | In the isolated game, open Equipment Manager and configure a colonist's loadout with a usable sidearm in stock. Run the required-mod case, then repeat with available optional mods. | The UI opens and the colonist receives the sidearm. The game log identifies the loaded dependency versions and reports no mod exception. |
| AC-7 | Equip an unassigned weapon, enable removal of unassigned weapons, and let an undrafted colonist aim during an equipment update. Trigger the next eligible update after combat. | The colonist keeps the active weapon while aiming. The later eligible pass processes it according to the loadout. |
| AC-8 | Run two updates for a manually assigned loadout. With a compatible Combat Extended build, use a primary and sidearm with shared ammunition and different target counts, supplied by a single stack. | No stale assignment is reused across passes. Both requests can allocate from the same stack without throwing or exceeding the available quantity. |
| AC-9 | Select a trait with multiple localized degrees, then read the configured row and save/reload the loadout. | The menu and configured row show localized degree labels. The trait rule remains selected after reload. |
