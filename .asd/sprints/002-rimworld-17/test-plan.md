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
| 2 | 47f167a0 | delta since entry 1 |
| 3 | 1e64f6d5 | delta since entry 2 |
| 4 | 0abb0121 | delta since entry 3 |

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| AC-3 and AC-4: README installation and build instructions | Players may fetch an older Common DLL or point the build at the wrong directory | static | none | The delta changes prose and sprint evidence. Compare the documented game references and output path to the project configuration and the tested Common revision to the instrumented run evidence. Searches of the test project and shared build commands found no README consumer or matching AC-3/AC-4 tags. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|

## Suite run

- Pre-strategy (entry 3): `dotnet test Source/EquipmentManager.slnx -c Release` — exit 0, 18 passed, 0 failed, 6 existing game-context cases skipped. HEAD and source, test, build command and 1.7 content paths were unchanged before and after the run at `f9f2b67ed507f8534280580795aa4e4359a8310f`.
- Release reproducibility (D-2): clean Release builds at `59182a1` and `e0ca897` produced SHA-256 `123F7B84A78E80BEC05198787CCACE49E8D313B887D80CA9033A3B80AB7B2321`. The entry 3 Release test build produced the same hash and retained product version `1.7.0.0`. Version directories `1.3`–`1.6` still match `origin/main`.
- Existing skips: `Loadout_Initialize_CoalescesNullCollections`, `Loadout_Initialize_NormalizesLegacyStatNames`, `Loadout_PrimaryRuleType_SetToMelee_ClearsRangedOnly`, `Loadout_PrimaryRuleType_SetToNone_ClearsWeaponRules`, `Loadout_PrimaryRuleType_SetToRanged_ClearsMeleeOnly`, and `ToolCache_WorkTypeDependentStats_ComputedOnDemandNotCached`. These fixtures require initialized RimWorld state.
- Command: `dotnet test Source/EquipmentManager.slnx -c Release --no-build`
- Scope: full
- Scope evidence: Entry 4's delta contains README prose and sprint evidence only. No test consumes those paths. `Source/`, mod content and output, build commands, and stub paths are clean and unchanged since the full review-fix run.
- Result: pass — 18 passed, 0 failed, 6 existing game-context cases skipped (exit 0). Entry 4 reuses the full review-fix run at the verified HEAD below.
- HEAD: 50eaf470889029c8b7225a7cc40eb8ba707648ed
- Lint / build: pass. Release build and formatter passed, with zero warning/error entries in ReSharper InspectCode 2026.3.1.
- Previous clean suite HEAD (entry 1): `f1c173537aff8c3acd0af6f257f376fde652569f`.
- Coverage: `dotnet test Source/EquipmentManager.slnx -c Release --collect:'Code Coverage;Format=Cobertura' --results-directory .asd/tmp/002-coverage` — exit 0, 18 passed, 6 skipped. The Cobertura `LordKuper.EquipmentManager` module contains covered production lines (3.08% line coverage).
- Tooling: Microsoft.NET.Test.Sdk and transitive CodeCoverage 18.13.0, NUnit 5.0.0, NUnit3TestAdapter 6.4.0. FluentAssertions 7.2.2 stays on the Apache-2.0 line per project policy.
- Entry 3 independent terminal suite: `dotnet test Source/EquipmentManager.slnx -c Release --no-build` — exit 0, 18 passed, 0 failed, 6 existing game-context cases skipped; HEAD `71a57a76f6863afab56ccb414e15a2b748988098`. The Release DLL SHA-256 before and after the run was `123F7B84A78E80BEC05198787CCACE49E8D313B887D80CA9033A3B80AB7B2321`.
- Entry 3 validation: `dotnet format Source/EquipmentManager.slnx --verify-no-changes` — exit 0; `dotnet build Source/EquipmentManager.slnx -c Release` — exit 0, 0 warnings, 0 errors. The resulting tracked Release DLL SHA-256 remains `123F7B84A78E80BEC05198787CCACE49E8D313B887D80CA9033A3B80AB7B2321`.
- Review finding 5 build and content verification: `dotnet build Source/EquipmentManager.slnx -c Debug`, then `dotnet build Source/EquipmentManager.slnx -c Release -t:Rebuild` — both exited 0 with no warnings or errors and wrote the mod to `1.7/Assemblies/`. The final Release SHA-256 matched the tracked artifact (`123F7B84A78E80BEC05198787CCACE49E8D313B887D80CA9033A3B80AB7B2321`). Parsed the English localization and pawn-column Def XML, counted 137 unique English keys, and checked both XML files against their 1.6 SHA-256 hashes. `git diff --exit-code origin/main -- 1.3 1.4 1.5 1.6 Common` exited 0.
- Review finding 5 repeat suite: `dotnet test Source/EquipmentManager.slnx -c Release --no-build` (full) — pass, exit 0, 18 passed, 0 failed, 6 existing skips. Checked HEAD `50eaf470889029c8b7225a7cc40eb8ba707648ed` before and after the run with clean code, test, output, and stub paths.

### In-game startup evidence

- The pre-UI-fix Release DLL and its isolated game copy both had SHA-256 `2411BC23E4EC999DEB2D2F4CD5B2E66F9430DA1999E81B61A1867CB03EA4FC3E`.
- An isolated copy of RimWorld 1.7.5028 rev893 launched on `10.0.15-waylithclr.dev` with `-Headless -console -Verbose`, the required package IDs `brrainz.harmony;petetimessix.simplesidearms;lordkuper.common;lordkuper.equipmentmanager`, and its own save-data directory. The log lists the original Simple Sidearms and resources from its v1.6 directory. Harmony logged mod 3.0.5.0 and library 3.0.0.0-rc.11. Common and Equipment Manager initialized at 1.7.0.0. See `.asd/tmp/002-isolated/required-final.out.log`.
- The second run used a separate save-data directory and added the available Vanilla Expanded Framework (`oskarpotocki.vanillafactionsexpanded.core`). Equipment Manager detected VEF. Both runs reached texture cache cleanup with a headless DrawTexture stub warning and no logged error or exception. See `.asd/tmp/002-isolated/optional-final.out.log`. Combat Extended was unavailable locally. Interactive feature checks remain below.
- Review findings 2–4 retry: the final DLL reached texture cache cleanup with a fresh `save-review-required` profile containing a copy of the test colony. The visible game remained on the loading overlay. Windowed mode with that profile and a separate launch with `-quicktest` reached the same point without reaching a menu or loading a colony (`review-required.out.log`, `review-windowed.out.log`, `review-quicktest.out.log`). The isolated control used `RimWorld.exe -mod=ludeon.rimworld -savedatafolder=<isolated>/save-review-baseline -console -Verbose`; the log lists Core and installed Ludeon DLC only. It also showed the loading overlay after texture cache cleanup at 01:36:33 and was stopped about 40 seconds after launch without further loading progress (`review-baseline.out.log`). The final DLL was never exercised in a colony during these retries. Required and VEF interactive pickup, retention during aiming and removal after aiming, and an observable weapon reassignment between manual passes remain unverified. The accepted AC-8 result records that both passes ran.
- Deterministic AC-7 probe: `new Game()` fails outside RimWorld because the history event definitions have not loaded. A temporary in-process fixture with a partially constructed Game, a TickManager, and an actual `Stance_Warmup` reached `PawnCache.Update`. Switching to `Stance_Mobile` entered `HealthAIUtility.ShouldSeekMedicalRest`, whose `ModsConfig` initialization failed because the game save-data path was unavailable. This fixture could not observe a later eligible update or distinguish the pre-fix aiming regression from an initialization failure. A full scheduled removal also needs a player home map and Simple Sidearms equipment state.
- Deterministic AC-8 assessment: the manual-pawn assignment dictionaries already clear on the pre-fix revision. Changing a rule between passes would add functional verification but would not produce fail-first evidence for this change. Commit `25579c3` changes repeated allocations from one Combat Extended ammunition stack. Its regression needs a loaded map, two requests for that ammunition, and a reservable stack. Combat Extended was unavailable in the isolated game.
- Line delta: tests +0/−0 (net 0); other +626/−169 (net 457)

## Defects

| ID | Entry | Location | Symptom | Failing test | Status | Fix commit |
|---|---|---|---|---|---|---|
| D-1 | 1 | `Source/EquipmentManager/Windows/ManageLoadoutsDialog.cs` | AC-9: In Manage loadouts → Pawn traits, the selected `Beautiful / Pretty / Ugly / Staggeringly ugly` label is squeezed to very small text in the configured row at about 200 px, although the menu item is readable. The configured row uses `Widgets.LabelFit` in a fixed-width column. | none (AC-9) | fixed | `8b6c1fa` |
| D-2 | 2 | `Source/EquipmentManager/EquipmentManager.csproj` | AC-5: The Release build replaces the tracked game-verified DLL after a bookkeeping commit. `git diff --exit-code 8b6c1fa..419a07f -- Source` exits 0. On that same Source tree, invoking the SDK target `AddSourceRevisionToInformationalVersion` with the respective `SourceRevisionId` values produces `1.7.0.0+8b6c1fa…` and `1.7.0.0+419a07f…` because `IncludeSourceRevisionInInformationalVersion=true`. The Release after the no-source-change commit produced SHA-256 `9BBF903C…`, while the DLL verified in the isolated game had `C9E4E434…`. | none (AC-5) | fixed | `6aef457`, `59182a1` |

## Manual verification

Use a temporary profile with the original Simple Sidearms and matching Common revision. Keep a log for every run.

| AC | Steps | Expected observation |
|---|---|---|
| AC-6 | In the isolated game, open Equipment Manager and configure a colonist's loadout with a usable sidearm in stock. Run the required-mod case, then repeat with available optional mods. | The UI opens and the colonist receives the sidearm. The game log identifies the loaded dependency versions and reports no mod exception. |
| AC-7 | Equip an unassigned weapon, enable removal of unassigned weapons, and let an undrafted colonist aim during an equipment update. Trigger the next eligible update after combat. | The colonist keeps the active weapon while aiming. The later eligible pass processes it according to the loadout. |
| AC-8 | Run two updates for a manually assigned loadout. If a compatible Combat Extended build is available, also use a primary weapon and a sidearm with shared ammunition, different target counts, and a single available stack. | The second update uses current assignments. In the conditional Combat Extended case, both requests can allocate from the same stack without throwing or exceeding the available quantity. |
| AC-9 | Select a trait with multiple localized degrees, then read the configured row and save/reload the loadout. | The menu and configured row show localized degree labels. The trait rule remains selected after reload. |

- AC-6 result: fail — required-mod sidearm pickup observed on an earlier build; VEF interactive case and final DLL interaction remain unverified.
- AC-7 result: fail — no equipment update during aiming was observed; failure here denotes incomplete verification, not a reproduced crash.
- AC-8 result: pass — user accepted two observed manual-loadout updates; Combat Extended was unavailable, so its conditional ammunition scenario was not exercised.
- AC-9 result: pass — user accepted the readable and persisted trait selection observed on the previous build; final DLL interaction remains unverified.

### Interactive observations

- AC-6: With the required dependencies, the game reached the interactive main menu and a new colony. The Assign screen opened Manage loadouts and accepted a melee sidearm rule, `Highest DPS`. After the starting knife was allowed on the map, the colony save showed `MeleeWeapon_Knife1718` with material `Plasteel` in Thorgan's equipment. No manual Equip command was issued. Evidence: `.asd/tmp/002-isolated/interactive-required.out.log` and `.asd/tmp/002-isolated/save-interactive-required/Saves/New Arrivals1.rws`. The graphical VEF run remained at its loading overlay after resources loaded. VEF reached texture cache cleanup in headless mode.
- AC-7: No equipment pass during aiming was observed. This scenario remains unverified.
- AC-8: The mod's in-game log showed two successive passes at 12:00 and 18:00 with Thorgan on manually assigned loadout `7`. Both passes marked the pawn as updating. The interactive run logged no Equipment Manager exception. Combat Extended was unavailable for the conditional ammunition case.
- AC-9: The menu displayed `Beautiful / Pretty / Ugly / Staggeringly ugly`. After reloading the saved colony with the D-1 fix, the complete selected label was observed to be readable and the rule remained selected. That game used SHA-256 `C9E4E4346720F1E4578B6243DD7F70F9FC705B49044BDCDD9DEED938E17D3610`; the saved colony remains in the isolated profile. Its interactive log was overwritten by the subsequent launch and cannot independently substantiate this observation.
- Final DLL startup: the staged and tracked DLL both hashed to `123F7B84A78E80BEC05198787CCACE49E8D313B887D80CA9033A3B80AB7B2321`. The required-mod graphical launch initialized the mod but remained at its loading overlay (`interactive-final.out.log`). The VEF headless launch detected VEF and reached texture cache cleanup with a DrawTexture headless warning and no logged error or exception (`optional-stable.out.log`). These runs do not establish interactive behavior for the final DLL.
