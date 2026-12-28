---
responsibility:
  owns: current code, documentation, dependency, and verification findings
  excludes: requirements, design decisions, implementation plan, production code
  delegates_to: design documents, plan.md, test-plan.md
---

# Audit

## Scope reference

[Accepted scope and AC-1–AC-12](sprint.md) · [Research and decisions](research.md) · Baseline source at `591fd22`

## Touched areas

- `Source/EquipmentManager`: assignment, map lifecycle, inventory and equipment jobs, rules and scoring, loadout saves, mod integration, and diagnostics.
- `Source/EquipmentManager.Tests`: scoring and persistence regression oracles, and new seams for isolated operation tests.
- `About/About.xml`, `Source/Directory.Build.props`, the production project, and the 1.7 package: build references and dependency resolution. Historical 1.3–1.6 binary and resource directories form a preservation baseline.
- `README.md`, `docs/product`, `docs/architecture`, and the Workshop listing: product behavior, boundaries, integration contracts, and validated support.

## Existing docs found

- [Product requirements](../../../docs/product/requirements.html) covers assignment, pawn eligibility, and historical version preservation.
- [Technology stack](../../../docs/architecture/stack.html) records the current 1.7 build and existing hard/optional dependencies.
- Runtime and dependency references: [RimWorld 1.7](../../../docs/architecture/tech-reference/rimworld-1.7.md), [.NET 10](../../../docs/architecture/tech-reference/dotnet-10.md), [Harmony](../../../docs/architecture/tech-reference/harmony-3.0.0-rc.11.md), and [LordKuper.Common](../../../docs/architecture/tech-reference/lordkuper-common-1.7.0.0.md).
- Test references: [Microsoft.NET.Test.Sdk](../../../docs/architecture/tech-reference/microsoft-net-test-sdk-18.13.0.md), [NUnit](../../../docs/architecture/tech-reference/nunit-5.0.0.md), and [NUnit3TestAdapter](../../../docs/architecture/tech-reference/nunit3testadapter-6.4.0.md).
- [Player and contributor README](../../../README.md), [About metadata and description](../../../About/About.xml), and [sprint 002 runtime evidence](../archived/002-rimworld-17/test-plan.md) support packaging, setup, and regression comparisons.

## Contradictions

- Custom common rules describe a `net48` production project and 1.6 output. The current [stack](../../../docs/architecture/stack.html#runtime-infrastructure), [properties](../../../Source/Directory.Build.props#L3), and [project output](../../../Source/EquipmentManager/EquipmentManager.csproj#L11) agree that production now targets .NET 10 and 1.7. Use the current stack and project as the baseline.
- The [README](../../../README.md#L31) and [About metadata](../../../About/About.xml#L14) require Simple Sidearms. This accurately describes the existing build and is a planned 1.7 change under AC-2 and AC-3. Keeping the common dependency while removing the 1.7 entry alone could preserve the requirement through fallback. Verify dependency resolution separately for each legacy version and 1.7 before release.

## Existing implementation found

- [Map update pass](../../../Source/EquipmentManager/EquipmentManagerMapComponent.cs#L256) runs on player home maps, checking time every 60 game ticks and scheduling the full assignment pass at six in-game hour intervals. Assignment and equipment mutation share the pass. It ranks stock and carried items, prevents assigning a selected instance to another pawn, uses vanilla primary equip jobs, and calls SS for sidearm inventory, carrying restrictions, memory, jobs, drops, and preferred weapons.
- [Tool rules](../../../Source/EquipmentManager/ToolRule.cs#L33) use Common's work-type stat map and currently start from weapon definitions. [Scoring](../../../Source/EquipmentManager/ToolRule.cs#L119) uses weighted stat deviations, rule limits, filters, and condition. [ToolCache](../../../Source/EquipmentManager/ToolCache.cs#L40) already avoids caching a caller-dependent work-type result. These are reuse points for a contextual work engine.
- [Game initialization](../../../Source/EquipmentManager/EquipmentManagerMod.cs#L17) registers Harmony and detects CE. [CE ammo handling](../../../Source/EquipmentManager/EquipmentManagerMapComponent.cs#L322) and the ranged and melee caches use CE data, while [loadout persistence](../../../Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs#L104) stores deep loadout and pawn-assignment records.
- [Slave loadout tests](../../../Source/EquipmentManager.Tests/SlaveLoadoutTests.cs#L38) exercise loadout/filter defaults, existing data, assignment, serialization, and import. [Work-type tests](../../../Source/EquipmentManager.Tests/WorkTypeThingRuleTests.cs) establish wrapper construction and Common API presence. They do not prove equipment transfers or contextual scoring in a live world.

## Criterion check and gaps

| Criteria | Baseline and remaining evidence |
|---|---|
| AC-1–AC-3 | The [direct assembly reference](../../../Source/EquipmentManager/EquipmentManager.csproj#L65), current coupled map pass, and required metadata confirm the standalone and ownership gaps. No general equipment capability selection or operation handoff exists. Preserve picker rules and job protections while introducing one owner for every equipment write. |
| AC-4 | Original SS is available locally. Its carry/memory/job functions are used in the existing code. Prior 1.7 runtime evidence established startup and earlier-build pickup, with incomplete final-artifact interaction. Repeat with the validated release assembly and cover tool and combat handoffs. |
| AC-5 | Installed RoE is `asunib.RulesOfEngagement`; its 1.7 `AsuRimArmoury.dll` hash begins `23e42234709b89e8`. A read-only assembly scan found `WeaponPolicyDatabase`, `WeaponPolicy` fields for main/off-hand and sidearm definitions, and `WorkGiver_LoadoutGear` performing its own pickup under restrictions. These are version-specific candidate surfaces. A supported service contract, exact-item coordination and physical work-to-combat handoff remain unproven. Preserve original user-owned policies and test CE loadout delegation before claiming support. |
| AC-6 | The [official GYT Continued 1.7.0 release](https://github.com/emipa606/GrabYourTool/releases/tag/1.7.0) is staged in ignored scratch. Its archive SHA-256 matched the published digest. Its confirmed tool hook and SS's work setting support testing single-owner profiles. Restore behavior and precedence in both mixed profiles remain runtime checks. |
| AC-7–AC-9 | EM has no independent work-usage hook. Searched production and test code for job and toil transitions, equipment transfer, stat factors and offsets, and restoration. Found existing scoring and persistence coverage, but no dedicated tests for contextual tool use, mod ownership, or equipment transfer/restore lifecycle. Exact host stat dependencies and timing need a representative catalog and in-game oracles. |
| AC-10 | Save/import tests provide partial regression coverage; compare historical data through the new equipment path and test save/load during a work swap. The 1.3–1.6 directories and existing source/package metadata match the baseline before implementation. CE integration already exists, and a 1.7-ready CE package was not identified in the checked local game and Workshop directories. Obtain a compatible build before runtime regression sign-off. |
| AC-11 | No comparable large-colony performance baseline was found in the prior test plan or current tests. Capture comparable saves, mod lists, tick/update costs, and switch/job counts before implementation and agree on the acceptance threshold. |
| AC-12 | Dependency artifacts are available for the base host, Harmony, Common, original SS, RoE, and GYT Continued. The current build is only the SS-dependent baseline. The six target configurations need isolated profiles, explicit owners and settings, and final-artifact in-game evidence. See fixture status below. |

## Fixture and verification

- Local RimWorld `1.7.5041 rev1065` is installed in the Steam library. Explicit paths were needed because the configured default Steam library path does not exist on this machine. Harmony reports package version `3.0.5.0`; Common is present in the sibling 1.7 build; original SS is the Workshop 1.6 payload.
- Built and tested the baseline in ignored scratch with the installed 1.7 assemblies and original SS. Release test result: **39 passed, 6 existing game-context skips, 0 failures**. Output `LordKuper.EquipmentManager.dll` SHA-256 begins `b7671b49d5bc110f`. The output is separate from tracked package files.
- The core-only quicktest started RimWorld 1.7 in an isolated save-data directory and reached map initialization and an update. The headless run reported missing textures and rendering exceptions. It establishes a launch baseline. The checklist still requires a verified playable colony fixture and dependency matrix before behavior changes.

## Risks

- Two systems can mutate a shared primary slot in different game callbacks. Verify cancellation, failure, a user-initiated equipment change, and combat takeover along with the ordinary work transition. Track actual inventory and equipped item identities.
- RoE can generate autonomous pickup jobs and distinguish desired definitions from particular instances. Verify that projecting EM decisions honors both systems' restrictions and does not create job loops or replace user policy settings.
- Effect metadata is incomplete for arbitrary jobs and mod code. Establish outcome-level tests and extension behavior for unknown contexts. Capture game timings before switching logic is changed.
- The baseline's successful automated suite excludes six cases needing live game data. Keep unit-level success and actual launch/play outcomes distinct.

## Documentation migration plan

| Source | Target | Work |
|---|---|---|
| README, About description, Workshop listing | Existing product requirements and player-facing release surfaces | Document standalone setup, version-specific dependencies, validated combinations and settings, and remaining limitations. |
| Map component, optional integrations, and validated runtime surfaces | Existing stack reference and new architecture documentation and ADRs | Record assignment/management/usage boundaries, stable versus version-specific integration surfaces, supported handoffs and fallback ownership. |
