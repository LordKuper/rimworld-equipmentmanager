---
responsibility:
  owns: wrapped-CLI prompt for impl-review phase (reviews code and tests)
  excludes: design-review prompts, output template
  delegates_to: t_prompt-external-design.md (design), t_review-report.md (output)
---

# External Review Prompt — Impl Phase

Review ASD sprint code and tests.

## Scope manifest

Read this JSON file first: {{SCOPE_MANIFEST_PATH}}

## Inputs

- `files[]` defines scope and valid finding locations for this `wave` and `iteration`. Listed agent memory counts as source. Read the precomputed `diff` and inspect actual files as needed with read-only tools. Keep the supplied scope and run no Git commands. The diff and project references are context only.
- Use design references to check acceptance coverage and implementation contracts. Framework mode uses `sprint.md` as the design reference. Exclude design/document wording, drafting and findings that require changing the document to match code.
- project context:
  - docs language: {{LANG_DOCS}}
  - sprint requirements (reference): {{PRD_PATH}}
  - sprint architecture decisions (reference): {{ADR_PATH}}
  - tech stack: {{STACK_PATH}}
  - custom rules: {{CUSTOM_RULES_PATH}}
  - commands: {{COMMANDS_PATH}}
  - backward compat policy: {{BACKWARD_COMPAT}}
  - severity definitions: see review-policy.md
  - iteration: {{ITERATION}}

## Severity floor

Report findings at or above the caller-computed severity floor: {{SEVERITY_FLOOR}}.

## Anti-nitpick (NEVER report)

- Wording polish, stylistic opinions, naming alternatives or suggestions without a defect, speculative future-proofing, and formatting covered by lint.

## Review rubric

### Bugs
- Off-by-one, null/undefined paths, races, unhandled errors, resource leaks, and timezone/locale assumptions.

### Security
- Secrets in code or logs, injection (SQL, command, XSS, path traversal), authentication or authorization bypass, missing trust-boundary validation, and unsafe cryptography (homebrew, weak algorithms, ECB, hardcoded IV).

### Contracts
- Signature changes without migration (`backward_compat != none`), irreversible schema migrations, and public interfaces that diverge from ADRs.

### Tests
- Acceptance criteria or core edge cases without coverage, tests tied to implementation details, and flaky waits or unmocked nondeterministic networks.

### Over-engineering (from review-policy.md checklist)
- Interface with one implementer, generic with one concrete type, factory for fewer than three classes, abstraction with no second use, premature flag, impossible defensive branches, and speculative dead code.

### Structure / cohesion (from review-policy.md checklist)
- Name ≥2 unrelated responsibilities in a type (independent reasons to change rather than line count) and suggest the separation.

### Style (low severity)
- In-file naming consistency and project import order.

## Required verdict format

Exactly one of:

```
APPROVE
CONCERNS: <count>
  - severity={{sev}}, location={{file:line}}, description={{what}}, fix={{how}}
FAIL: <count>
  - severity={{sev}}, location={{file:line}}, description={{what}}, fix={{how}}
```

FAIL only for a finding whose fix needs a design decision that changes requirements or complicates the architecture; every other finding is CONCERNS, whatever its severity.
