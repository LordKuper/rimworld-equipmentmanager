---
responsibility:
  owns: brownfield findings for sprint scope (existing docs, code, gaps incl. dependencies/migration, risks)
  excludes: requirements, decisions, plan, code
  delegates_to: prd.html (requirements), adr.html (decisions), plan.md (tasks)
---

# Audit

## Scope reference

[sprint.md](./sprint.md), AC-1–AC-7; [research.md](./research.md).

## Touched areas

- `Source/EquipmentManager/`: pawn eligibility, automated allocation, loadout persistence and editing, settings and localization access.
- `Source/EquipmentManager.Tests/`: automated coverage of selection, assignment and persistence boundaries where game dependencies permit.
- `1.7/Languages/English/Keyed/`, `README.md`, `About/About.xml`, `docs/product/requirements.html`: user-facing option and loadout documentation.
- `Source/EquipmentManager/EquipmentManager.csproj`: version bump and build output.

## Existing docs found

- `README.md:6–16,23–33,70–72`: documents colonist equipment, dependencies and version 1.7.0.0; notes Common 1.7 Workshop availability is a release prerequisite.
- `About/About.xml:59–66`: describes equipment management for colonists and requires updating for the optional slave mode.
- `docs/product/requirements.html:13–15`: persistent product requirements describe colonist selection and equipment.
- `docs/architecture/stack.html:13–15`: current implementation targets .NET 10 and RimWorld 1.7.5028; previous-version binaries remain in place.
- `docs/architecture/tech-reference/rimworld-1.7.md`: existing game-host API and deployment reference; implementation must verify any new slave-specific APIs against installed assemblies.
- Other package references under `docs/architecture/tech-reference/` cover the SDK, Harmony and test framework, rather than pawn or loadout behavior.

## Existing implementation found

- `Source/EquipmentManager/EquipmentManagerMapComponent.cs:373–404,511–531`: auto-allocation uses loadout priority and map `FreeColonistsSpawned` with faction/guest filters. Protected loadout exclusion must cover both candidates and priority denominator.
- `Source/EquipmentManager/Loadout.cs:22–98,296–317,320–357`: existing defaults include a pacifist tool loadout, while score normalization and available-pawn lists independently use free-colonist sources. Loadout fields are serialized.
- `Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs:17–32,89–104,119–154`: integer IDs, replacement on import, unguarded deletion, default seeding only on a null list and pawn automatic flags govern migration and protection.
- `Source/EquipmentManager/PawnLoadout.cs:5–18` and `PawnColumnWorkers/Loadout.cs:21–38`: persisted automatic/manual selection and explicit player selection currently lack provenance for old Auto records.
- `Source/EquipmentManager/ItemRule.cs:28–76` already persists a protected marker for item rules; loadouts have no equivalent deletion protection.
- `Source/EquipmentManager.Tests/ItemRuleAndLoadoutTests.cs:66–83,113–120`: related loadout tests need game context and include manual-only skipped cases. Searches for `loadout`, `slave`, `persist`, `assign`, `serial`, and `setting` found no tests for slave eligibility or protected-loadout assignment, deletion and migration.
- No existing `ModSettings`, `SettingsCategory`, `DoSettings` or `GetSettings` implementation was found under `Source/`; setting placement and persistence must be established in the plan.

## Gaps

- AC-1–AC-2: no slave opt-in, slave-aware eligibility or matching selection/list cohorts; ownership and rebellion/control rules require verification against the installed 1.7 API.
- AC-3–AC-5: no dedicated protected, editable slave default, no old-save migration, no provenance for ambiguous old automatic choices and no exclusion from colonist auto-priority calculation.
- AC-6: existing game-context test limitations require targeted automated tests and live verification for real game state changes and UI.
- AC-7: current docs, localization and version need updates; feature release requires a mod major increment under project rules.
- Build dependencies exist locally but current defaults do not resolve from this worktree: game assemblies are at `D:/Games/Steam/steamapps/common/RimWorld`, Simple Sidearms at the corresponding Steam workshop 927155256 `v1.6/Assemblies`, and Common at `D:/Projects/rimworld-common/1.7/Assemblies`. Supply `RIMWORLD_DIR` and `LORDKUPER_COMMON_DIR` to build/test; do not alter the external dependency. The game path is confirmed by Steam's libraryfolders file and assembly presence.
- `.asd/project/custom-common-rules.md` describes the pre-port net48/1.6 setup; the actual current build properties and persistent stack documentation establish net10.0/1.7. Treat its layout description as stale factual context, not a requirement to revert the port.

## Risks

- Assignment and serialization changes can override intentional player choices or recreate edits: preserve explicit assignments and test old and new saves.
- A slave can change faction or enter rebellion; eligibility should require actual player control and be refreshed with pawn status rather than relying solely on `IsSlaveOfColony`.
- The protected default must not alter colonist auto-allocation even if priority is edited; tools can themselves be game weapons and are distinct from an assigned primary weapon.
- Live game verification and the Common Workshop 1.7 prerequisite remain release considerations; no in-game execution has yet been performed.
