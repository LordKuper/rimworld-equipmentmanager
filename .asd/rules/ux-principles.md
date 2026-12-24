# UX Principles

Apply to UX-spec and mockup authoring. Verify under UI conformance with `asd-reviewer-quality` (Standard impl-review) or `asd-reviewer-combined` (Standard design-review, Lite impl-review).

## 1. Readability over Decoration

Keep critical data legible and key states visible. Use design-system decoration only where it supports attention, grouping or feedback. Preserve contrast and panel integrity.

Reuse named text styles where the project defines them. Give sustained prose a line length and line spacing suited to the script and reading context. Check rendered line length, spacing and wrapping with representative content at supported widths.

## 2. Visual Hierarchy follow Importance

Rank prominence by decision urgency:

1. Critical alerts (irreversible, immediate action)
2. Resource/state shortages blocking user goals
3. Risks to ongoing user work
4. Stopped key processes
5. Important events
6. Current selection
7. Reference info

Show accurate status when it helps users interpret state, compare items or decide what to do. Tie status motion to real activity or feedback.

Make hierarchy, key actions and states clear without hue.

## 3. Progressive Disclosure

For every alert, empty state or error, show state → reason → consequence → action.

Name actions, outcomes and relevant constraints in the user's terms. Remove redundant labels and implementation details unless they help users decide or act.

## 4. Cross-Theme Consistency

Preserve HUD locations, hit targets, interaction patterns and status colors across theme, mode and variant switches (`design-system.md` §9).

## 5. Minimal HUD

Reserve persistent HUD for urgent or always-needed information and actions. Put details and secondary controls in panels or menus.

## See also

- `design-system.md` — token rules, theme rules
- `design-principles.md` — engineering-side principles
- `core.md` — Simplicity Default
- `review-policy.md` — UI review checklist
