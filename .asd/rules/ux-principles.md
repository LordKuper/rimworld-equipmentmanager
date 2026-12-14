# UX Principles

Apply to UX-spec and mockup authoring. Verify under UI conformance with `asd-reviewer-quality` (Standard impl-review) or `asd-reviewer-combined` (Standard design-review, Lite impl-review).

## 1. Readability over Decoration

Interface MAY be atmospheric, MUST NOT block user from reading critical data. Decor never reduce contrast, fragment panel shape, or obscure key state.

Use accents, icons, motion and containers where they guide attention, group information or provide feedback. Prefer headings and spacing when they give the same structure. Keep visual choices consistent with the project design system.

Reuse named text styles where the project defines them. Give sustained prose a line length and line spacing suited to the script and reading context. Check rendered line length, spacing and wrapping with representative content at supported widths.

## 2. Visual Hierarchy follow Importance

Most prominent ≠ most pretty. Most prominent = most decision-critical. Order:

1. Critical alerts (irreversible, immediate action)
2. Resource/state shortages blocking user goals
3. Risks to ongoing user work
4. Stopped key processes
5. Important events
6. Current selection
7. Reference info

Show accurate status when it helps users interpret state, compare items or decide what to do. Tie status motion to real activity or feedback.

Make the visual hierarchy, key actions and states clear without hue. Use visible cues such as labels, icons or shapes to convey meaning. Try grayscale when hierarchy or meaning appears to depend on hue.

## 3. Progressive Disclosure

For every alert, empty state or error, show state → reason → consequence → action.

Name actions, outcomes and relevant constraints in the user's terms. Remove redundant labels and implementation details unless they help users decide or act.

## 4. Cross-Theme Consistency

User MUST NOT relearn UI after theme/mode/variant switch. Theme may restyle surface; theme may NOT relocate HUD elements, change hit targets, change interaction patterns, or remap status colors. Enforced by `design-system.md` §9.

## 5. Minimal HUD

Persistent HUD show only what user need always-on or urgently. Do NOT put: detailed tables, long descriptions, secondary settings, rare actions. Push those into panels/menus.

## See also

- `design-system.md` — token rules, theme rules
- `design-principles.md` — engineering-side principles
- `core.md` — Simplicity Default
- `review-policy.md` — UI review checklist
