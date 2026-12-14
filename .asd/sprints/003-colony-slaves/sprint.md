---
responsibility:
  owns: sprint scope, goal, top-level acceptance criteria
  excludes: task breakdown, design decisions, code, audit findings
  delegates_to: plan.md (tasks), design/ docs (decisions), audit.md (audit)
---

# Sprint 003-colony-slaves

## Goal

Extend loadout-based equipment management to controlled colony slaves through per-loadout pawn filters.

## Acceptance

- AC-1: Each loadout has an editable pawn-category filter supporting free colonists, colony slaves, or both. Existing ordinary loadouts default to free colonists, including when loading older saves. No global slave-management setting is introduced.
- AC-2: Controlled colony slaves on player home maps participate in equipment management and relevant display/scoring paths when appropriate, respecting existing game and equipment restrictions. Prisoners, other factions' pawns and uncontrolled or rebelling slaves are excluded.
- AC-3: Provide an ordinary standard loadout named `Slave`, initially restricted to colony slaves, with priority 5, assigned-work tools, no primary or sidearm rules and no automatic dropping of unassigned weapons. It is editable and deletable like other standard loadouts; old saves gain it without overwriting existing loadouts or repeatedly restoring it after deletion.
- AC-4: Slaves use normal automatic loadout selection unless manually assigned. Pawn-category filters restrict automatic eligibility, while manual assignments follow the existing loadout rules. Priority 0 excludes a loadout from automatic selection; positive priorities use ordinary distribution.
- AC-5: Free colonists are excluded from automatic selection of the default `Slave` loadout unless its category filter is changed; enabling slaves for other loadouts is an explicit per-loadout choice. Save/load, imports and copies preserve filter choices and normal assignment behavior.
- AC-6: Verify filters, default loadout lifecycle, automatic and manual assignment, priority 0, persistence, older saves and relevant pawn status changes with automated tests where feasible and recorded game verification where required.
- AC-7: Update user-facing documentation and localization, and increase the mod major version according to project versioning rules.

## Out of scope

- Managing prisoners or other factions' slaves; changing base-game rebellion mechanics.
