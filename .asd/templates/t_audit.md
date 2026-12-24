---
responsibility:
  owns: brownfield findings for sprint scope (existing docs, code, gaps incl. dependencies/migration, risks)
  excludes: requirements, decisions, plan, code
  delegates_to: prd.html (requirements), adr.html (decisions), plan.md (tasks)
---

# Audit

Omit an optional section only when its check found nothing. Use no placeholder rows (`.asd/workflows/asd-phase-audit.md` "Rules"). Resolve ambiguity from sources when possible. Route authority or preference to the user.

## Scope reference
[sprint.md](./sprint.md)

## Touched areas
- {{path or area}}: {{what scope touches here}}

## Existing docs found
- [{{title}}]({{path}}): {{quote or summary of relevant part}}

## Contradictions (optional)
- {{source A}} vs {{source B}}: {{conflict}}; winner={{canonical source | unsettled → user: <answer>}}

## Existing implementation found
- {{path}}: {{what scope already covered by current code}}

## Gaps
- {{missing piece needed by scope}}
- External dependency gaps: {{external dep}}: {{usage}}
- Migration gaps: {{what migrates}}: {{from → to}}

## Risks
- {{risk}}: impact={{impact}}, mitigation={{mitigation}}

## Subsystems map (optional, decomposition enabled)
- {{subsystem id from docs/architecture/subsystems.md}}: {{relation to scope}}

## Related open stubs (optional)

List in-scope stubs from `.asd/project/stubs.md` for the plan-phase decision (resolve, defer or migrate).

| Sprint of origin | File:Line | Reason | Owner |
|---|---|---|---|
| {{NNN-slug}} | {{path:N}} | {{why}} | {{agent}} |

## Documentation migration plan

List material outside ASD format or location for promotion into `docs/`. Omit material covered by sprint design drafts. Defer out-of-scope promotions to design-promote. Omit the section when no migration is needed.

| # | Source (path/URL) | Format | Proposed target in `docs/` | Type | Notes |
|---|---|---|---|---|---|
| 1 | {{path}} | {{md/rst/html/wiki/...}} | {{docs/.../*.html}} | {{migrated / reverse-engineered}} | {{notes}} |
