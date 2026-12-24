---
responsibility:
  owns: project-owner custom rules read by all agents in all phases
  excludes: phase-specific rules (design-only, coding-only)
  delegates_to: custom-design-rules.md (design/design-review), custom-coding-rules.md (impl/impl-review), .asd/rules/ (workflow rules)
---

# Custom Common Rules

## What this project is

EquipmentManager is a RimWorld mod that automatically assigns weapons, tools, and loadouts to pawns based on configurable rules (ranged/melee weapon rules, tool rules, work-type rules, stat ranges, passions, skills). It is a downstream consumer of the shared `LordKuper.Common` library (`..\rimworld-common`). Rules here are inherited from that parent library and adapted to EquipmentManager's actual setup; where EquipmentManager diverges, the EquipmentManager wording wins.

## Project layout

- All source lives under `Source/`: the solution `Source/EquipmentManager.slnx`, the shared `Source/Directory.Build.props`, and one folder per project.
- **Production**: `Source/EquipmentManager/` (`EquipmentManager.csproj`). Target framework `net48`. `LangVersion latest`. `Nullable` is NOT yet enabled on the production csproj (it is the target standard — see `custom-coding-rules.md`; the test project already enables it). References RimWorld `Assembly-CSharp` + Unity modules (via `$(RimWorldManagedDir)`), `Lib.Harmony` 2.4.2 (compile-only: `PrivateAssets=all`, `ExcludeAssets=runtime`), `Microsoft.CodeAnalysis.NetAnalyzers` 9.0.0, `LordKuper.Common.dll` and `SimpleSidearms.dll` (compile-only references, `Private=False`). Build output goes to `1.6/Assemblies/`. `InternalsVisibleTo` exposes internals to the test project.
- **Tests**: `Source/EquipmentManager.Tests/` (`EquipmentManager.Tests.csproj`). NUnit 4.x + NUnit3TestAdapter + Microsoft.NET.Test.Sdk + **FluentAssertions 7.x**, `net48`, `Nullable enable`. Real tests already exist (e.g. `SkillWeightTests`, `PassionLimitTests`) with static-state isolation infrastructure (`StateIsolationTestBase`, `RimWorldAssemblyResolverFixture`).

## Mod identity

- ModId / Harmony id / `About` packageId is `LordKuper.EquipmentManager`. Use the `EquipmentManagerMod.ModId` constant, never a bare string literal.

## Mod versioning

- The mod version uses `<X.Y>.<A>.<B>`. `<X.Y>` always matches the current supported RimWorld version (for example, `1.7` for RimWorld 1.7); `<A>` is the mod's major version and `<B>` its minor version.
- Every sprint changes the mod version. Increment the mod's major version when the sprint adds or removes user-facing features. If the sprint only fixes bugs or makes small changes without changing the feature set, increment the mod's minor version.

## Player-facing release materials

- Keep `WORKSHOP_DESCRIPTION.txt` at the repository root as the English, ready-to-paste Steam Workshop description. Use [Steam's supported BBCode](https://steamcommunity.com/comment/Guide/formattinghelp).
- Keep an equivalent English player-facing description at the top of `README.md` in GitHub Markdown. Both descriptions cover what the mod does, how to get started, supported RimWorld versions, required mods, and relevant compatibility limits. Keep contributor instructions below the player-facing sections.
- Before opening the PR for every sprint, review both descriptions against the release's actual behavior and update both wherever player-facing facts changed. Keep their claims aligned and record the review in the sprint decisions log, including when both descriptions are already current.
- After GitHub confirms the sprint PR is merged, prepare an English Steam Workshop change note from the merged changes and the actual mod version. Use Steam BBCode and summarize player-visible additions, changes, fixes, and any required upgrade or compatibility steps. Save ready-to-paste text to `.asd/tmp/workshop-changelog-<mod-version>.txt` and return its path in the sprint handoff. Publishing to Steam requires separate user authorization.

## Upstream dependency

- `LordKuper.Common` is an upstream integration contract, not editable from here. Consume its public surface; do not fork or reimplement what it already provides. Common is resolved at compile time from `$(LordKuperCommonDir)\1.6\Assemblies` (defaults to `..\..\rimworld-common`, overridable via `LORDKUPER_COMMON_DIR`).
- RimWorld build requires `RimWorldManagedDir` / `RIMWORLD_DIR` pointing at RimWorld's `Managed` dir.
- SimpleSidearms build reference resolved via `$(SimpleSidearmsDir)` / `SIMPLE_SIDEARMS_DIR`.
