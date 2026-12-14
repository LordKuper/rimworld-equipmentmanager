---
responsibility:
  owns: sprint scope, goal, top-level acceptance criteria
  excludes: task breakdown, design decisions, code, audit findings
  delegates_to: plan.md (tasks), design/ docs (decisions), audit.md (audit)
---

# Sprint 003-colony-slaves

## Goal

Add an optional capability to extend the mod's functionality to colony slaves.

## Acceptance

- AC-1: A single persisted, localized option enables equipment management for eligible player-controlled colony slaves; it defaults off, and the original colonist behavior remains unchanged while disabled.
- AC-2: When enabled, eligible colony slaves participate consistently in the relevant equipment-management, loadout display and scoring paths, respecting game control, eligibility, equipment and work restrictions; prisoners, other factions' pawns and uncontrolled slaves are excluded.
- AC-3: Provide a dedicated loadout, initially configured for assigned-work tools with no primary weapon or sidearms and no automatic removal of already held unassigned weapons. It is editable but cannot be deleted; edits and identity survive save/reload, imports and copies cannot unintentionally replace or inherit its protection, and it is added to existing saves without resetting other loadouts.
- AC-4: Eligible slaves default to this loadout rather than automatic selection; explicit manual assignments and subsequent selections are respected and persist across updates and reloads. For legacy slave records whose automatic setting does not distinguish an explicit Auto choice from the old default, initialize the protected default once and document that ambiguity.
- AC-5: The dedicated loadout is excluded from automatic selection for non-slave colonists and from the associated priority calculations, even after its priority is edited; manual assignment remains possible.
- AC-6: Verify first enable, disabling, save/reload, editing and deletion protection, assignment overrides, import/copy behavior, and relevant pawn status changes with automated tests where feasible and recorded game verification where required.
- AC-7: Update the mod's user-facing documentation and localizations, and increase the mod major version according to project versioning rules.

## Out of scope

- Managing prisoners or other factions' slaves; changing base-game rebellion mechanics.
