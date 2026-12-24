---
responsibility:
  owns: wrapped-CLI prompt for design-review phase (reviews sprint design drafts)
  excludes: impl-review prompts, output template
  delegates_to: t_prompt-external-impl.md (impl), t_review-report.md (output)
---

# External Review Prompt — Design Phase

Review ASD sprint design drafts.

## Scope manifest

Read this JSON file first: {{SCOPE_MANIFEST_PATH}}

## Inputs

- `files[]` defines scope and valid finding locations. Read listed drafts whole when `diff` is `null` (iteration 1), or when a carried draft has no hunk. Otherwise use the precomputed snapshot diff and inspect current files as needed with read-only tools. Read the actual files. Keep the scope as supplied. The diff and project references are context only.
- Eligible drafts under `<sprint>/design/`: `prd.html`, `ux-spec.html`, `adr.html`, `design-md-delta.yaml`, `c4-full/{model/*.c4, views.c4}` (LikeC4) or `c4-full/subsystems.md` (Mermaid), as enabled by `documents.*`. Exclude generated output, including `dist/`, implementation code and tests.
- project context:
  - docs language: {{LANG_DOCS}}
  - project concept: {{CONCEPT_PATH}}
  - custom rules: {{CUSTOM_RULES_PATH}}
  - accessibility baseline: {{ACCESSIBILITY_PATH}}
  - severity definitions: see review-policy.md
  - iteration: {{ITERATION}}

## Severity floor

Report findings at or above the caller-computed severity floor: {{SEVERITY_FLOOR}}.

## Anti-nitpick (NEVER report)

- Wording polish, stylistic opinions, naming alternatives or suggestions without a defect, speculative future-proofing, and formatting with no effect on parsing or rendering.

## Review rubric

### prd.html
- Clear problem, complete stories (role + want + benefit), atomic and traceable acceptance criteria without ambiguity, and consistency with concept and custom rules.

### ux-spec.html
- Flows cover all user stories, mockups cover every modified screen, and both follow the accessibility baseline and `DESIGN.md` tokens.

### adr.html
- Status `proposed` or `accepted`, sprint-local numbering (`ADR-1`, `ADR-2`, …), context and constraints, concrete decision, adverse consequences, and alternatives for non-trivial choices.
- If present, "Fold target" names an existing doc and a plausible `owns:` clause. The orchestrator verifies the target at design-promote.

### design-md-delta.yaml
- Valid add/update/remove paths, breaking flag for affected existing components, and contrast per the accessibility baseline for color changes.

### c4-full/
- PRD/ADR subsystems appear in the model or draft with IDs matching `docs/architecture/subsystems.md`. Flag new subsystems for approval at promotion. Check diagram references.

## Required verdict format

Exactly one of:

```
APPROVE
CONCERNS: <count>
  - severity={{sev}}, location={{file:section}}, description={{what}}, fix={{how}}
FAIL: <count>
  - severity={{sev}}, location={{file:section}}, description={{what}}, fix={{how}}
```

Map your severity to ASD scale (critical / high / medium / low). See review-policy.md.
FAIL only for a finding whose fix needs a design decision that changes requirements or complicates the architecture; every other finding is CONCERNS, whatever its severity.
