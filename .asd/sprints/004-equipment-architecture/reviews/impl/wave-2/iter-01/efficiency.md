[REVIEW-impl-efficiency]: CONCERNS

# Review — efficiency

Wave 2, iteration 01. Low severity floor. Reviewed the manifest diff from main to `1e26b55`.

## Findings

| # | Severity | Location | Description | Suggested fix |
|---|---|---|---|---|
| 1 | low | Source/EquipmentManager/Equipment/NativeWorkUsage.cs:93 | A setup stage with effects builds the work context and resolves the catalog before calling `EnterWork`, which rebuilds the same context at line 253 and resolves it again at line 257. A registered resolver is called twice for one eligible setup decision, including for built-in tending setup where the two calls also produce separate effect collections. | Pass the context and resolved effects to the existing selection path. Keep setup's handling of unsupported and known-empty stages and the normal toil path's stamp check. |
| 2 | medium | Source/EquipmentManager/ToolRule.cs:202 | For each carried candidate without a direct match to the current effect stats, the work-type fallback rebuilds the work-type stat set and walks the global tool definitions until it finds that candidate. `WorkToolSelection` uses the same work type for the entire sweep. With I unmatched carried items and D global definitions, the fallback can traverse O(I × D) definitions and perform I identical work-type set allocations at a decision boundary. | Materialize the work-type fallback definitions into a membership set once on first use in the current selection. Reuse it for carried candidates and temporary-primary checks, preserving the existing whitelist, effect, and limit behavior. |

## Evidence

- Tasks 1 and 4–5, AC-3–AC-6 and AC-9. Exact DLL `337091782695…` matched the SS baseline on 104 ordered claims, 65 synchronous jobs and end custody. The pinned release matrix covers native, SS, RoE, GYT, both GYT overlaps, conflict settings, CE and VEF. Its initial RoE/GYT run failed and the exact-package dedicated retry passed.
- Task 3, AC-7–AC-9. The 42-pass managed suite includes the isolated extension-decline check (3.3 ms). The exact Steam evidence adds 16 stat comparisons and 11 lifecycle checks through real host callbacks. The test-plan segments record distinct risks and the control or mutation evidence for the isolated check.
- AC-11, CL-1 and CL-2. The recorded pre-change fixture and dependency matrix pin the 40-colonist saves and 5,000/45,000 tick windows. The three prior `259c10bbf254…` foreground controls passed. Exact `337091782695…` then had a 2.1910 ms SS p99 in a 2/3 first series. The separately predeclared confirmation passed 3/3 with the unchanged 2.00 ms ceiling (1.7583–1.9253 ms observed), and exact native passed 3/3 at 1.0766–1.0965 ms with actual equips and returns. D-3 and D-4 remain pending with cause unproven. The raw timing receipts, build hash, managed suite and final Steam results support these distinctions.

## Coverage

[Manifest](efficiency.manifest.json)

```json
{"manifest_digest":"f14566bea4eb20b038ef1f2f25a2e0e67641dec59741284a18dc9598c322b923","findings":["1","2"],"files":[{"i":"Source/EquipmentManager.Tests/WorkToolCatalogTests.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/EquipmentProviders.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/GrabYourTool.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/NativeWorkUsage.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/RulesOfEngagement.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/SimpleSidearmsManagement.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/SimpleSidearmsManagement_Binding.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkStatProjection.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkToolCatalog.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkToolContextExtension.cs","s":"checked"},{"i":"Source/EquipmentManager/Equipment/WorkToolSelection.cs","s":"checked"},{"i":"Source/EquipmentManager/Patches/NativeWorkPatches.cs","s":"checked"},{"i":"Source/EquipmentManager/ToolRule.cs","s":"checked"}],"rules":[{"i":"Over-engineering checklist [design-review, impl-review] — critical, undroppable","s":"pass"},{"i":"Structure / cohesion checklist [design-review, impl-review] — critical, undroppable","s":"pass"},{"i":"Complexity-vs-value tradeoff [design-review, impl-review]","s":"pass"},{"i":"Duplication and reuse [design-review, impl-review]","s":"finding","f":"1"},{"i":"Documentation economy [design-review, impl-review]","s":"pass"},{"i":"Runtime token cost [design-review, impl-review]","s":"pass"},{"i":"Change-size proportionality [design-review, impl-review]","s":"pass"},{"i":"Test-suite cost and check-ladder cost [impl-review]","s":"pass"},{"i":"Perf budget compliance [impl-review]","s":"n/a","p":"no budgets defined"},{"i":"Perf anti-patterns [impl-review]","s":"finding","f":"2"},{"i":"Algorithmic complexity [impl-review]","s":"finding","f":"2"},{"i":"Regression detection [impl-review]","s":"pass"},{"i":"Hot path identification [impl-review]","s":"pass"},{"i":".asd/project/custom-common-rules.md","s":"pass"},{"i":".asd/project/custom-coding-rules.md","s":"pass"},{"i":"CL-1","s":"pass"},{"i":"CL-2","s":"pass"}],"sections":[{"i":"Over-engineering checklist [design-review, impl-review] — critical, undroppable","s":"reviewed"},{"i":"Structure / cohesion checklist [design-review, impl-review] — critical, undroppable","s":"reviewed"},{"i":"Complexity-vs-value tradeoff [design-review, impl-review]","s":"reviewed"},{"i":"Duplication and reuse [design-review, impl-review]","s":"reviewed"},{"i":"Documentation economy [design-review, impl-review]","s":"reviewed"},{"i":"Runtime token cost [design-review, impl-review]","s":"reviewed"},{"i":"Change-size proportionality [design-review, impl-review]","s":"reviewed"},{"i":"Test-suite cost and check-ladder cost [impl-review]","s":"reviewed"},{"i":"Perf budget compliance [impl-review]","s":"n/a","p":"no budgets defined"},{"i":"Perf anti-patterns [impl-review]","s":"reviewed"},{"i":"Algorithmic complexity [impl-review]","s":"reviewed"},{"i":"Regression detection [impl-review]","s":"reviewed"},{"i":"Hot path identification [impl-review]","s":"reviewed"}]}
```

## Verdict

CONCERNS: 2

## Next action

Reuse setup resolution and bound the work-type fallback to one definition scan per decision.
