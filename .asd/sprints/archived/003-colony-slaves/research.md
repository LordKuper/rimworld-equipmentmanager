---
responsibility:
  owns: staged-design research for sprint scope (functional requirements, best-practice findings with sources, conceptual approaches and the chosen one)
  excludes: acceptance criteria, technical design, plan, code
  delegates_to: sprint.md (AC-N), design/ docs or plan.md (technical detail), decisions-log.md (decisions)
---

# Research

## Requirements

- Raw scope: Add an optional capability to extend the mod's functionality to colony slaves.
- Problem: The mod selects free colonists, excluding colony slaves from equipment management.
- Actors: The player managing a colony and its eligible colonists and slaves.
- Functional requirements: One switch enables optional slave participation. Provide an editable, non-deletable loadout initially selecting work tools without a primary weapon. Assign that loadout to slaves by default instead of automatic loadout selection.
- Constraints: Preserve existing behavior when the option is disabled; respect game restrictions and existing integration contracts; protect the dedicated loadout from deletion while allowing modification; exclude it from automatic loadout selection for non-slave colonists.
- Material assumptions: The option defaults off; target colony-owned slaves rather than prisoners or slaves of other factions. Players may explicitly change a slave's assignment and edit the protected loadout.
- Success criteria: The player can enable or disable slave participation; eligible slaves default to the protected work-tool loadout rather than automatic selection; existing free-colonist behavior remains intact when the option is disabled.

## Findings

- Map automation and loadout scoring/available-pawn lists use separate free-colonist sources. Include eligible slaves consistently while preserving the original colonist filters when disabled. [Map roster](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/EquipmentManagerMapComponent.cs#L511), [loadout scoring](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/Loadout.cs#L320).
- The existing Pacifist loadout has separate eligibility and auto-selection behavior. A dedicated initial loadout needs the assigned-work-types tool rule, no primary or sidearm rules, and no automatic removal of existing unassigned weapons. [Stock loadouts](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/Loadout.cs#L89), [tools](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/ToolRule.cs#L52), [weapon removal](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/EquipmentManagerMapComponent.cs#L283).
- Exclusion from automatic selection must also cover priority calculations and remain effective if the player changes the loadout's priority. Existing save lists do not inherit newly added stock defaults, and imports replace matching IDs; persistent identity, migration, deletion protection, copy and import behavior require care. [Automatic selection](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/EquipmentManagerMapComponent.cs#L373), [save and deletion](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs#L17).
- Existing pawn records do not distinguish generated auto assignments from explicit Auto choices. Preserve explicit overrides going forward; legacy ambiguous records need a documented fallback. Test reload, toggle and pawn-status changes. [Pawn assignment](https://github.com/LordKuper/rimworld-equipmentmanager/blob/bf6b325/Source/EquipmentManager/EquipmentManagerGameComponent_Loadouts.cs#L125).
- Slaves can work and be armed, and rebellion changes eligibility. A work tool may itself be classified as a weapon by the game. Confirm actual game API and control behavior during implementation. [Ludeon Ideology](https://store.steampowered.com/app/1392840/RimWorld/), [1.7.5021 pawn classification notes](https://forgejo.blax.at/blax-software/rimworld-blax-defaults/commit/9cf8a9ad85124bd7ec2eb444c29a8c96896eee8d).

## Approaches

- **Protected per-save loadout with role-based default**: Reuse the loadout editor, tool rule and assignment pipeline; default eligible slaves to the dedicated editable loadout and exclude it from automatic selection for colonists. Pros: matches the specified behavior and integrates with existing controls. Cons: requires persistent identity and careful migration.
- **Implicit tools-only behavior**: Avoid a normal loadout, but requires a separate editing mechanism and does not directly provide the requested persistent editable loadout. Reusing the existing Pacifist loadout would alter its existing semantics and deletion behavior.
- Recommended and chosen: protected per-save loadout with role-based default, based on the user's explicit selection and subsequent requirements on 2026-12-14.
