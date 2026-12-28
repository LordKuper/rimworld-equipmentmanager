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
- [Production](../../Source/EquipmentManager/EquipmentManager.csproj) builds the active RimWorld 1.7 package. The 1.3–1.6 folders retain their version-specific assemblies. [Technology stack](../../docs/architecture/stack.html)
- [Tests](../../Source/EquipmentManager.Tests/EquipmentManager.Tests.csproj) share the game assembly resolver and static-state isolation fixtures. Use [the configured verification commands](commands.yaml) to run the solution suite.

## Mod identity

- ModId / Harmony id / `About` packageId is `LordKuper.EquipmentManager`. Use the `EquipmentManagerMod.ModId` constant, never a bare string literal.

## Mod versioning

- The mod version uses `<X.Y>.<A>.<B>`. `<X.Y>` always matches the current supported RimWorld version (for example, `1.7` for RimWorld 1.7); `<A>` is the mod's major version and `<B>` its minor version.
- Every sprint changes the mod version. Increment the mod's major version when the sprint adds or removes user-facing features. If the sprint only fixes bugs or makes small changes without changing the feature set, increment the mod's minor version.

## Player-facing release materials

- Keep ready-to-paste Steam Workshop descriptions at the repository root in English (`WORKSHOP_DESCRIPTION.txt`) and Russian (`WORKSHOP_DESCRIPTION_RU.txt`). Use [Steam's supported BBCode](https://steamcommunity.com/comment/Guide/formattinghelp) and keep both language versions identical in meaning.
- Keep an equivalent English player-facing description at the top of `README.md` in GitHub Markdown. All descriptions cover what the mod does, how to get started, supported RimWorld versions, required mods, and relevant compatibility limits. Keep contributor instructions below the player-facing sections.
- Before opening the PR for every sprint, review both Workshop language versions and the README against the release's actual behavior. Update all affected descriptions together and record the review in the sprint decisions log, including when all descriptions are already current.
- After GitHub confirms the sprint PR is merged, prepare an English Steam Workshop change note from the merged changes and the actual mod version. Use Steam BBCode and summarize player-visible additions, changes, fixes, and any required upgrade or compatibility steps. Save ready-to-paste text to `.asd/tmp/workshop-changelog-<mod-version>.txt` and return its path in the sprint handoff. Publishing to Steam requires separate user authorization.

## Upstream dependency

- Consume the public surface of the upstream `LordKuper.Common` integration contract. Keep its implementation in the upstream repository.
- Set up the 1.7 host and Common paths using the [build instructions](../../README.md#building-from-source). [MSBuild path definitions](../../Source/Directory.Build.props)
- RimWorld 1.7 discovers optional providers at runtime. [Per-version package dependencies](../../About/About.xml)
