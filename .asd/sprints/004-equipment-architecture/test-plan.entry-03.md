## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| D-2 native work-to-attack transition (AC-9.4, AC-9.6, AC-9.8) | The host can cancel an incoming attack when the equipped verb is removed. A retired or pooled driver can then reach setup with an invalid job. | The same real-host lifecycle fixture before and after the fix, plus the full managed suite. | keep | The refined baseline reproduces the real `AttackStatic` failure with the native mining tool active. The fixed candidate must put the verified original rifle in the slot before the attack begins, preserve both exact items, and avoid swapping during the attack. This is a RimWorld notification-chain regression through `Pawn_JobTracker.StartJob` and `JobDriver.SetupToils`. A standalone mock would bypass the event chain that caused D-2. |
| Repackaged 1.7 DLL after D-2 (AC-10.4–AC-10.6, AC-12, CL-2) | The new Harmony hook or changed work-return boundary can affect other combat/work profiles, with an old DLL inadvertently credited for the new build. | Full suite, byte-identical stage verification and exact-package replay of affected game profiles and performance. | keep | `23480eb6...6025323` changes the two production work paths and the 1.7 DLL. The installed and tracked release hashes agree. Prior matrix, import and performance evidence stays tied to its original artifact while full final-build recapture runs. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
| `Source/EquipmentManager.Tests/SlaveLoadoutTests.cs:ImportReadsSavedToolRuleAndLoadoutAfterNullWorkTypeRules` — extended component regression, AC-10.2, quality F-1 | The original test compared the rule ID, label and loadout link. The prior exact runtime fixture also returned equal IDs, labels and links while ToolRule 1 imported omitted `EquipMode` as 1 instead of the saved default 0. See the [earlier package comparison](#test-design-round-1). | Fail-first on a scratch copy of `90d3ff9` plus the strengthened assertion: `dotnet test .asd/tmp/004-reviewfix-import/baseline/Source/EquipmentManager.slnx -p:OutDir=D:/Projects/rimworld-equipmentmanager/.asd/tmp/004-reviewfix-import/baseline/out/ --results-directory D:/Projects/rimworld-equipmentmanager/.asd/tmp/004-reviewfix-import/baseline/results --logger "trx;LogFileName=baseline.trx" --filter FullyQualifiedName=EquipmentManager.Tests.SlaveLoadoutTests.ImportReadsSavedToolRuleAndLoadoutAfterNullWorkTypeRules` → exit 1, one matched. Runner failure: `ImportReadsSavedToolRuleAndLoadoutAfterNullWorkTypeRules` expected `OneForEveryWorkType` (0), found `OneForEveryAssignedWorkType` (1). The unchanged case passed in the [targeted review-fix run](#wave-1-targeted-verification). Runs: 2. |
