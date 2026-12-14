---
responsibility:
  owns: task breakdown, task status, sprint-specific completion criteria
  excludes: requirements, design decisions, code, review findings
  delegates_to: reviews/, persistent docs
---

# Plan

## Overview
Update the current source for RimWorld 1.7 using local game libraries. Preserve the existing versioned releases and verify the requested integration and issue fixes.

## Definition of Done
Standing DoD applies (`sprint-lifecycle.md` "Plan file format"). Both configurations, localization integrity, historical artifacts and the isolated game/dependency matrix require recorded verification.

### Task 1: Prepare test project configuration
Material risk: change: build compatibility
Test-only: Source/EquipmentManager.Tests/EquipmentManager.Tests.csproj
- [x] Prepare the test project's target framework to use a shared MSBuild property with the existing net48 value as the initial default; the solution must still build against the current 1.6 baseline at the end of this task (AC-2).

### Task 2: Port build and dependencies to 1.7
Material risk: change: cross-domain
- [x] Inventory every production and test package, analyzer, coverage and build tool, local game library and required or optional mod dependency; record candidate and selected versions, license, runtime source and justified compatibility exceptions (AC-2, AC-3).
- [x] Update shared and production configuration to net10.0 and local 1.7 Assembly-CSharp, UnityStubs and Waylith references; set the shared test target introduced by Task 1 to net10.0; use sibling Common 1.7 and the original installed Simple Sidearms 1.6 DLL, and align Harmony with the installed runtime payload. Keep host and mod DLLs compile-only. Update output to `1.7/Assemblies` for both configurations (AC-2, AC-3, AC-4).
- [x] Update compatible production packages and tools after validating compatibility and licenses without modifying shipped 1.3–1.6 builds (AC-2, AC-3, AC-4).
- [x] Resolve 1.7 compiler and API incompatibilities across production code, preserving behavior. Attempt direct Simple Sidearms references first; if a specific legacy signature prevents compilation, use only a narrowly verified bridge, preserving the original runtime dependency (AC-4).

### Task 3: Add 1.7 content and metadata
Material risk: change: content compatibility
- [x] Copy applicable 1.6 defs, resources and all localizations to `1.7/`, update About metadata for 1.7 and Common dependency, and increment the assembly version (AC-1, AC-4).
- [x] Preserve every tracked 1.3–1.6 file and build unchanged; compare old trees to the sprint base and validate 1.7 content and localization parity (AC-1, AC-5).

### Task 4: Resolve reported behavior defects
Material risk: change: behavior correctness
- [x] Investigate issue #9 across every equipment-drop path and fix the root cause so active combat/aiming does not cause unsafe removal, preserving later reassignment (AC-7).
- [x] Investigate issue #2 on current code; clearing both assignment dictionaries is already outside the auto-loadout condition. Fix any remaining reproducible cause and preserve the existing correct clearing behavior (AC-8).
- [x] Fix issue #1 trait selection and display using appropriate localized degree data, with correct behavior for traits with multiple degrees (AC-9).

Orchestrator actions: before implementation, provide verified references for newly selected technologies and update the commands needed for build and lint at the appropriate transition point; update README and applicable architecture/dependency documentation at promotion (AC-3, AC-4).

## Research and baseline
Ludeon prescribes net10.0 and local `Assembly-CSharp`, `UnityStubs` and `Waylith` references; runtime compatibility of old mods does not guarantee their legacy public signatures compile. First try the original dependency directly and verify the actual loaded DLL. Sources: https://docs.google.com/document/d/e/2PACX-1vSykw5_DYaaw42nEznI9zmBZVT_Vgg2bxYq_v2XWvAsHC3QSKFuDK2OyiQ5WC9jvVRUcrjpFt7xLLF5/pub and https://learn.microsoft.com/en-us/dotnet/csharp/language-reference/compiler-messages/assembly-references. Harmony compile/runtime alignment must use the installed DLL's version and https://github.com/pardeike/HarmonyRimWorld/blob/master/Harmony-provenance.json. The baseline Release solution build succeeded with zero warnings and errors using cached 1.6 libraries, the installed original Simple Sidearms and an isolated temporary output; the ordinary current paths fail against the installed 1.7 layout.

Task 2 inventory: SDK and built-in analyzers 10.0.405 (MIT); ReSharper CLI 2026.3.1 (JetBrains terms); Harmony 3.0.0-rc.11 (MIT, installed Workshop and NuGet hashes identical). RimWorld 1.7.5028, original Simple Sidearms 1.4.6.0 and sibling Common 1.7.0.0 are local; available VEF 1.1.9.0 declares 1.7, while CE was not found. Test candidates for impl-test are Test SDK/CodeCoverage 18.13.0, NUnit 5.0.0 and adapter 6.4.0 (MIT); FluentAssertions 7.2.2 remains Apache-2.0 while 8.x adds commercial terms. Compatibility and coverage collection require execution by Tester. Sources: https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json, https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/18.13.0, https://www.nuget.org/packages/NUnit/5.0.0, https://www.nuget.org/packages/NUnit3TestAdapter/6.4.0, https://xceed.com/fluent-assertions-faq/ and https://www.jetbrains.com/help/resharper/ReSharper_Command_Line_Tools.html.

## Verification
After implementation, the Tester evaluates and updates the test framework, adapter, test SDK, assertion library and coverage tooling for compatible licensed versions; adapts and runs affected tests and adds necessary regression coverage, then the review phase runs the full suite. Verify Debug and Release separately, compare tracked historical directory hashes with the sprint base, validate XML/localization parity, and perform isolated game runs using Ludeon's `-mod=` with required dependencies and then available optional dependencies. Record loaded paths, versions, logs and exercised equipment, combat and trait behavior. Missing or incompatible required dependencies remain explicit unmet criteria, not silent substitutions.

## Dependencies

| Wave | Tasks |
|---|---|
| 1 | Task 1 |
| 2 | Task 2 |
| 3 | Task 3, Task 4 |

Task 1 provides a compatible intermediate with net48 unchanged; Task 2 switches both targets through the shared property and provides the buildable 1.7 target. If callers need compile-only adaptation, schedule it in the immediately following wave and retain the prior buildable intermediate until that adaptation is in place. Tasks 3 and 4 operate on disjoint content/metadata and gameplay paths. Regression tests are handled by impl-test after these tasks.

## Decision coverage

| Decision | Covered by |
|---|---|
| Use local game libraries and preserve previous builds unchanged | AC-1, AC-2; Tasks 2–3 |
| Assume the original Simple Sidearms works and verify it in game | AC-3, AC-6; Task 2 and Verification |
| Include issues #9, #2 and #1 | AC-7–AC-9; Task 4 |

## Out of scope
Rebuilding prior game-version releases or substituting an unofficial Simple Sidearms continuation without a separate user decision.
