[REVIEW-impl-efficiency]: APPROVE

# Review — efficiency

- **Phase** impl-review
- **Iteration** wave-2/iter-02, medium severity floor, scope HEAD `99a4498`

## Findings

| # | Severity | Location | Description | Suggested fix |
|---|---|---|---|---|

## Evidence

- Both iteration 01 findings are resolved. Setup passes its existing context and effects into selection, and the normal toil path checks the work stamp before resolving effects. The first unmatched candidate builds the work-type membership set once per selection. Remaining candidates and the temporary primary reuse it. The save-load scan runs once after references and maps are ready. Routine toil rechecks filter on the live job, dirty state, stamp, and suppression without rescanning inventory. Task 3 and AC-7–AC-9, AC-11. `Source/EquipmentManager/Equipment/NativeWorkUsage.cs:48`, `:106`, `:278`, `:485`, `Source/EquipmentManager/Equipment/WorkToolSelection.cs:41`, `:111`, `Source/EquipmentManager/ToolRule.cs:203`.
- The test project restores the same Harmony version as production. The clean unfiltered managed run passed 42 tests with six existing game-context skips at `67643cd`. The saved-work probes exercised both missing and invalid ownership records. The resumed jobs retained the exact loaded primary, and only distinct eligible jobs equipped a tool. Task 3 and AC-9. [Entry 7 test evidence](../../../../test-plan.md#suite-run).
- The tracked DLL hash matches the clean Release build and the exact Steam matrix for `ce6261eb4818…`. Across two reports, all 17 scenarios passed, including the dedicated standalone retry after the first ordinary reload fixture had no eligible miner. The release evidence includes 11 lifecycle cases, 16 live stat comparisons, Original SS parity with 104 exact claims, and English job text with the ordered Harmony and Common dependencies. Tasks 1 and 3–6, AC-4–AC-12, and CL-2. [Exact runtime evidence](../../../../test-plan.md#entry-7-exact-release-runtime).
- CL-1 and AC-11 use the playable pre-change fixture and pinned dependency profiles. Each workload used three foreground-qualified runs with 40 colonists, 5,000 warm-up ticks and 45,000 measured ticks. Original SS had higher p99 than its pre-change baseline and remained within the approved limits at 1.8376–1.9812 ms, with a slowest assignment pass of 397.8387 ms against the 400 ms cap. Native work measured 1.1258–1.1509 ms p99 against the 1.60 ms cap, with 3–4 exact equips and 5–6 returns per run. All six runs met their TPS and EM timing limits. D-3 and D-4 retain the qualified SS misses on earlier builds and their cause remains unproven. [Approved limits and baselines](../../../../test-plan.md#large-colony-baseline-measurements), [exact runtime evidence](../../../../test-plan.md#entry-7-exact-release-runtime).

## Coverage

[Manifest](efficiency.manifest.json)

```json
{"manifest_digest":"3d87f07d2e4f22c14ff59f4cec950e379e890df310fab513f0d3c23f0179dcd9","findings":[],"files":[{"i":"1.7/Assemblies/LordKuper.EquipmentManager.dll","s":"checked"},{"i":"1.7/Assemblies/LordKuper.EquipmentManager.xml","s":"checked"},{"i":"Source/EquipmentManager.Tests/EquipmentManager.Tests.csproj","s":"checked"},{"i":"Source/EquipmentManager/Equipment/GrabYourTool.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/NativeWorkUsage.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/RulesOfEngagement.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/SimpleSidearmsManagement.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/SimpleSidearmsManagement_Binding.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkStatProjection.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkToolCatalog.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkToolContextExtension.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkToolSelection.cs","s":"checked"},{"i":"Source/EquipmentManager/Patches/NativeWorkPatches.cs","s":"checked"},{"i":"Source/EquipmentManager/ToolRule.cs","s":"checked"}],"rules":[{"i":"Over-engineering checklist [design-review, impl-review] — critical, undroppable","s":"pass"},{"i":"Structure / cohesion checklist [design-review, impl-review] — critical, undroppable","s":"pass"},{"i":"Complexity-vs-value tradeoff [design-review, impl-review]","s":"pass"},{"i":"Duplication and reuse [design-review, impl-review]","s":"pass"},{"i":"Documentation economy [design-review, impl-review]","s":"pass"},{"i":"Runtime token cost [design-review, impl-review]","s":"pass"},{"i":"Change-size proportionality [design-review, impl-review]","s":"pass"},{"i":"Test-suite cost and check-ladder cost [impl-review]","s":"pass"},{"i":"Perf budget compliance [impl-review]","s":"n/a","p":"no budgets defined"},{"i":"Perf anti-patterns [impl-review]","s":"pass"},{"i":"Algorithmic complexity [impl-review]","s":"pass"},{"i":"Regression detection [impl-review]","s":"pass"},{"i":"Hot path identification [impl-review]","s":"pass"},{"i":".asd/project/custom-common-rules.md","s":"pass"},{"i":".asd/project/custom-coding-rules.md","s":"pass"},{"i":"CL-1","s":"pass"},{"i":"CL-2","s":"pass"}],"sections":[{"i":"Over-engineering checklist [design-review, impl-review] — critical, undroppable","s":"reviewed"},{"i":"Structure / cohesion checklist [design-review, impl-review] — critical, undroppable","s":"reviewed"},{"i":"Complexity-vs-value tradeoff [design-review, impl-review]","s":"reviewed"},{"i":"Duplication and reuse [design-review, impl-review]","s":"reviewed"},{"i":"Documentation economy [design-review, impl-review]","s":"reviewed"},{"i":"Runtime token cost [design-review, impl-review]","s":"reviewed"},{"i":"Change-size proportionality [design-review, impl-review]","s":"reviewed"},{"i":"Test-suite cost and check-ladder cost [impl-review]","s":"reviewed"},{"i":"Perf budget compliance [impl-review]","s":"n/a","p":"no budgets defined"},{"i":"Perf anti-patterns [impl-review]","s":"reviewed"},{"i":"Algorithmic complexity [impl-review]","s":"reviewed"},{"i":"Regression detection [impl-review]","s":"reviewed"},{"i":"Hot path identification [impl-review]","s":"reviewed"}]}
```

## Verdict

APPROVE

## Next action

Efficiency review complete.
