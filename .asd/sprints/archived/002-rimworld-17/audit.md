---
responsibility:
  owns: brownfield findings for sprint scope
  excludes: requirements, decisions, plan, code
  delegates_to: sprint.md, plan.md
---

# Audit

## Scope reference
[sprint.md](./sprint.md)

## Touched areas
- `Source/EquipmentManager/`, `Source/EquipmentManager.Tests/`, `Source/Directory.Build.props`: build targets, dependency integration, gameplay defects and regression tests.
- `About/`, `1.3/`–`1.6/`, new `1.7/`: version metadata, resource and localization parity, historical release preservation.
- `README.md`, `.asd/project/commands.yaml`, `design/architecture/`: build/test instructions, technology and dependency documentation.
- Local RimWorld installation, original Simple Sidearms, Harmony, LordKuper.Common and available optional mods: compile and runtime integration.

## Existing docs found
- [README](../../../README.md): 1.3–1.6 support, current build/test commands and local dependency paths; its version and path descriptions need updating.
- [Stack](../../../design/architecture/stack.html): existing net48/Mono stack, runtime dependencies and toolchain.
- [ADR 0001](../../../design/architecture/adr/adr-0001-production-nullable-migration.html), [ADR 0002](../../../design/architecture/adr/adr-0002-consume-lordkuper-common.html), [ADR 0003](../../../design/architecture/adr/adr-0003-dependency-integration-pattern.html), [ADR 0004](../../../design/architecture/adr/adr-0004-defect-performance-policy.html): historical nullable migration, shared library integration, dependency boundaries and defect verification.
- Existing technology references: [C# net48](../../../design/architecture/tech-reference/csharp-net48.md), [.NET SDK](../../../design/architecture/tech-reference/dotnet-sdk-10.0.300.md), [RimWorld](../../../design/architecture/tech-reference/rimworld-1.6.md), [Unity](../../../design/architecture/tech-reference/unityengine-modules.md), [Harmony](../../../design/architecture/tech-reference/lib-harmony-2.4.2.md), [Common](../../../design/architecture/tech-reference/lordkuper-common-1.6.md), [Simple Sidearms](../../../design/architecture/tech-reference/simplesidearms-1.6.md), [analyzers](../../../design/architecture/tech-reference/netanalyzers-9.0.0.md), [ReSharper](../../../design/architecture/tech-reference/jetbrains-resharper-cli-2026.1.2.md), [test SDK](../../../design/architecture/tech-reference/microsoft-net-test-sdk-18.6.0.md), [NUnit](../../../design/architecture/tech-reference/nunit-4.6.1.md), [adapter](../../../design/architecture/tech-reference/nunit3testadapter-6.2.0.md), and [assertions](../../../design/architecture/tech-reference/fluentassertions-7.2.2.md).
- [Commands](../../project/commands.yaml): build, test and formatting invocations; ReSharper explicitly points to an older SDK path.

## Existing implementation found
- `Source/EquipmentManager/EquipmentManager.csproj` and `Source/EquipmentManager.Tests/EquipmentManager.Tests.csproj` target net48; production outputs to `1.6/Assemblies`, and dependencies/tool versions are pinned there. `Source/Directory.Build.props` points at the 1.6 managed layout and upstream 1.6 Common.
- `About/About.xml` lists versions 1.3–1.6, requires Harmony and Simple Sidearms, and declares Common for 1.6. Existing version trees hold builds, defs and localization.
- `Source/EquipmentManager/PawnCache.cs:36` excludes drafted and incapacitated pawns but has no busy-stance check; `EquipmentManagerMapComponent.cs:282` can drop unassigned weapons (#9).
- `EquipmentManagerMapComponent.cs:399-406` already clears both assignment dictionaries outside the auto-loadout condition (#2); establish whether any remaining failure is reproducible and add meaningful regression verification.
- `Source/EquipmentManager/Windows/ManageLoadoutsDialog.cs:671-694` falls back from an empty trait label to its defName (#1), rather than using degree labels.
- Searches of test sources for `AssignedWeapons`, `AssignedAmmo`, `Stance`, `Trait`, `RemoveUnassigned`, and `DropSidearm` found no matching regression coverage.
- Installed `RIMWORLD_DIR` contains game build 1.7.5028 rev893 and 1.7 assemblies at the game root. SDK 10.0.405, original Workshop Simple Sidearms 1.6, Workshop Harmony 1.7, and sibling Common 1.7 assembly are present.

## Gaps
- Migrate build/test references from net48 and old Unity modules to local 1.7 net10 assemblies without changing the historical outputs; account for the original Simple Sidearms assembly's referenced framework and game APIs.
- Inventory actual runtime dependency versions, licenses, optional mod availability and all package/tool updates; verify compatibility rather than assuming newest is usable. Coverage tooling is not configured in the current test project or commands.
- Verify localizations and resource parity; record both configuration builds and isolated runtime behavior, including the original Simple Sidearms assumption and optional integrations.
- Investigate each issue against current behavior; the reported #2 change appears present but its complete behavior remains unverified.

## Risks
- Original Simple Sidearms may load on 1.7 but be incompatible at compile time or in individual behaviors: impact=blocked build or integration; mitigation=inspect the actual assembly and exercise it in game before declaring acceptance.
- Common runtime installation or optional mods may differ from the sibling compile reference: impact=runtime mismatch; mitigation=identify loaded paths and versions and test the available dependency matrix.
- Trait display and combat checks affect existing behavior: impact=regression; mitigation=targeted tests and game verification.
- Both configurations write one output directory: impact=one configuration overwrites another; mitigation=verify sequentially and retain evidence for each.

## Documentation migration plan

| Source | Format | Proposed target | Type | Notes |
|---|---|---|---|---|
| `design/architecture/stack.html` and relevant `design/architecture/tech-reference/*.md` | HTML / Markdown | `docs/architecture/stack.html` and `docs/architecture/tech-reference/` | migrated | Reconcile existing facts with the 1.7 runtime and dependency evidence at promotion. |
| `design/architecture/adr/` | HTML | Fold relevant enduring decisions into canonical architecture documents | migrated | Preserve historical context; update dependency integration facts. |
