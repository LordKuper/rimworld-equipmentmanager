---
# ASD generated. Edit .asd/skills/asd-stack/SKILL.md. source_digest=sha256:12c1658aa6553a185a46e763ab6269ea0d988d117184f61556096fd9b3bcd54d content_digest=sha256:25af44441e1ac74148b21d960a0f04a3feb168ad3f5281a34df755a06c361fde asd_version=14.15.0 schema=1
name: asd-stack
description: "Define or edit docs/architecture/stack.html from a clean slate, constraints, a chosen stack or an existing codebase. Delegates version research and solution options, and maintains a tech reference per chosen technology. Use on /asd-stack, when referred by asd-init or asd-concept, or for a stack definition, refresh or extraction."
allowed-tools: "Read Write Edit Glob Grep Task AskUserQuestion Bash(node .asd/runtime.js:*)"
---

Operation mapping: see `.asd/rules/providers.md`.

# ASD Stack

## Purpose

Create or edit `docs/architecture/stack.html` and its tech-reference docs, authored by the main orchestrator itself.

## Preconditions

```json
{"requires": [".asd/project/config.yaml exists", "docs/product/concept.html exists", "no active sprint required"], "else": "no config: run /asd-init first; no concept: run /asd-concept first"}
```

## Modes

```json
{"edit": "Phase 1 step 1", "fresh": "Phase 2 variant A|B|C", "reverse-engineered": "Phase 2 variant D"}
```

## Steps

Build the orchestrator bundle first and read it: `node .asd/runtime.js context --role orchestrator --phase stack --out <scratch-dir>/orchestrator-stack.context.md` (`agent-protocol.md` "Dispatch payload").

### Phase 1 — silent detection (NO asking)

Scan in order:
1. `docs/architecture/stack.html` exists, non-empty → mode = **edit**, skip to Edit-mode flow
2. Manifests / lockfiles / Dockerfile / CI configs detected → brownfield candidate (default variant D)
3. No code, no manifests → greenfield candidate (no default)
4. Continue to Phase 2

### Phase 2 — variant choice (only if Phase 1 did not route to edit)

Request user decision (a brownfield candidate defaults D):
- **A** — Clean slate, propose from the concept
- **B** — I have constraints (language, runtime, hosting, budget)
- **C** — Clear stack, will describe
- **D** — Brownfield, extract from existing code

### Phase 3 — flow per variant

Read product and constraint inputs from `concept.html` first.

**A — clean slate**
- Delegate 2–3 candidate combinations per relevant section to `asd-researcher`; ask the user to pick or request alternatives.

**B — constrained**
- Request user input, multi-field one-shot: primary language, runtime/platform target (web / desktop / mobile / server / cli / embedded), hosting (cloud / self-host / local-only), budget tier (zero-cost / low / standard), each with "no preference"
- Delegate proposals within the constraints.

**C — clear stack**
- Collect the chosen stack. Delegate fit, conflict and gap analysis against the concept; ask the user to approve proposed defaults per `t_stack.html`.

**D — brownfield extraction**
- Extract from package.json / Cargo.toml / pyproject.toml / go.mod / Makefile / Dockerfile / CI configs; frontmatter `provenance: reverse-engineered`, `source: <primary manifest>`

### Phase 4 — convergence (universal across variants)

- In create mode, write the `t_stack.html` skeleton with placeholders. In edit mode, use the existing file.
- Prepare, bind and check the page per `artifact-layout.md` "HTML shell wrapping" before showing it.
- Delegate verification of current versions and flag lagging or leading choices. Draft each section per `core.md` "Incremental writing".
  - Apply `checkpoints.md`. Pass only already-authorized factual content adaptively. New or material stack direction is hard. Otherwise ask **Lock in / Revise this section / Skip**.
  - Revise in place and re-post. Skip removes the section heading and placeholder.
  - Next section per `t_stack.html` order.

### Phase 5 — knowledge gap analysis

Compare each chosen version with the training cutoff: **LOW** predates it, **MEDIUM** is close and **HIGH** follows it. For MEDIUM/HIGH, have the researcher verify breaking changes and deprecations against official release notes and record them in the tech reference.

### Phase 6 — tech-reference creation/update

Per technology create or update `docs/architecture/tech-reference/<tech>-<version>.md` per `t_tech-reference.md` and `artifact-layout.md` "Tech reference docs". Request user decision before each persistent write: approve | revise.

### Phase 7 — final artifact-level gate: stack.html

- Post the path and delta summary, including risk, per `checkpoints.md` write-then-review-accept. Require `accept`. Revise in place and re-enter Phase 4 for affected sections as needed.
- Tech or version feedback reruns Phases 5–6 and per-tech approval before re-posting the summary or returning COMPLETED.
- emit COMPLETED

### Phase 8 — handoff

- Print: "Next: run `/asd-sprint` to start the first sprint". NO auto-dispatch

### Edit mode (Phase 1 routed here)

- Summarize existing stack and version risks. Ask which sections to edit or whether to refresh all versions.
- Per chosen section enter Phase 4; Phases 5-8 as usual

## Rules

- Researcher dispatch and recovery: `design-principles.md` §11. Batch independent research.
- never: guess a version — always verify from external docs
- List only integrated tech. Put speculative additions in stack.html `#considered` (`t_stack.html` "Considered / not adopted") or `.asd/project/stubs.md`.
- must: give every tech in stack a matching tech-reference doc before COMPLETED
- never: mix the multi-field and options request shapes in one request.

## Delegates

```json
{"agents": ["asd-researcher"], "skills": []}
```

## Outputs

```json
["docs/architecture/stack.html (created, edited, or reverse-engineered)", "docs/architecture/tech-reference/<tech>-<version>.md for every chosen tech", "docs/ux/html-assets/ (prepared as needed)"]
```

## Return

```
SKILL: asd-stack | MODE: <fresh|edit|reverse-engineered> | VARIANT: <A|B|C|D|edit> | TECHS: <count> | RISK: <low|medium|high> | STATUS: <complete|aborted> | NEXT: <suggested-skill-or-sprint>
```

## References

- `.asd/templates/t_stack.html` (required vs optional sections — SSoT)
- `.asd/templates/t_tech-reference.md`
- `.asd/rules/core.md`
- `.asd/rules/language-policy.md`
- `.asd/rules/artifact-layout.md` (stack.html path, tech-reference path, provenance)
