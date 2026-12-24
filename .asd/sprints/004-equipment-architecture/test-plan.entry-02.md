## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| D-1 legacy importer sections (AC-10.1–AC-10.2) | A null work-type section can terminate parsing and silently remove populated rules and loadouts from import. | Isolated test through the actual save reader, plus packaged Steam import and re-export. | add | The test authored during D-1 test-fix opens a saved component, then checks the exact tool rule and the loadout's rule link. The retained loadout filter test exercises its individual XML section. The pinned real-save comparison covers persisted nonempty data and stable rule links across the complete journey. |
| Repackaged 1.7 DLL after D-1 (AC-10.4–AC-10.6, AC-12, CL-2) | Runtime results can be attributed to the old DLL after the importer changes. | Stage source and hash comparison, full managed suite and packaged fixture replay. | keep | `817ac920...27879c3` changes the importer source, regression fixture and 1.7 DLL. The clean, repeatable release build provides the new identity. Keep hardware, host, settings, dependencies and save pinned while checking the new loaded DLL in Steam. Earlier runtime evidence retains its original SHA. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
| `Source/EquipmentManager.Tests/SlaveLoadoutTests.cs:ImportReadsSavedToolRuleAndLoadoutAfterNullWorkTypeRules` — component, AC-10.1–AC-10.2, D-1 | On a scratch archive of `3bef7bc`, `dotnet test .asd/tmp/004-import-regression/baseline/Source/EquipmentManager.slnx -p:OutDir=D:/Projects/rimworld-equipmentmanager/.asd/tmp/004-import-regression/baseline/out/ --results-directory D:/Projects/rimworld-equipmentmanager/.asd/tmp/004-import-regression/baseline/results --logger "trx;LogFileName=baseline-gap.trx" --filter FullyQualifiedName=EquipmentManager.Tests.SlaveLoadoutTests.ImportKeepsTheSavedFiltersAndWeaponRemovalSettings` → exit 0, one matched. The existing assertion never opens the saved component containing the null work-type section. | Fail-first vs D-1 in the same `3bef7bc` scratch archive with the new test: `dotnet test .asd/tmp/004-import-regression/baseline/Source/EquipmentManager.slnx -p:OutDir=D:/Projects/rimworld-equipmentmanager/.asd/tmp/004-import-regression/baseline/out/ --results-directory D:/Projects/rimworld-equipmentmanager/.asd/tmp/004-import-regression/baseline/results --logger "trx;LogFileName=baseline-final.trx" --filter FullyQualifiedName=EquipmentManager.Tests.SlaveLoadoutTests.ImportReadsSavedToolRuleAndLoadoutAfterNullWorkTypeRules` → exit 1, one matched. `ImportReadsSavedToolRuleAndLoadoutAfterNullWorkTypeRules` found an empty rule collection instead of the exact saved rule. The unchanged named test passed the fixed importer, and the [current suite](#suite-run) records it as Passed at committed HEAD. Both used the suite's RimWorld and Common settings. Reports: `.asd/tmp/004-import-regression/baseline/results/baseline-final.trx`, `.asd/tmp/004-import-regression/candidate/results/candidate.trx`. Runs: 2 for the named fail-first and fixed check. |
