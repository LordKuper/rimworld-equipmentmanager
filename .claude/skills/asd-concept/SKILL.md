---
# ASD generated. Edit .asd/skills/asd-concept/SKILL.md. source_digest=sha256:f9241703ad4399cc29f96e1a73f2320d6f7d2379f755cc215b73b475fd04d76c content_digest=sha256:4a5b86a2d4d47ab159d2e8a3f9dc1d33971c3d9302a197f1d9b39fa606e94857 asd_version=14.15.0 schema=1
name: asd-concept
description: "Forms or edits the project concept document inline, branching by silent detection into one of four flows (no idea / vague idea / clear vision / brownfield extraction) and converging through a per-section lock-in loop. Use when the user runs /asd-concept, when asd-init detects a missing concept.html and suggests this skill, or when the user asks to define, draft, refine, edit, rewrite, or reverse-engineer the project concept, vision, target users, or value proposition."
allowed-tools: "Read Write Edit Glob Grep Bash AskUserQuestion Task"
---

Operation mapping: see `.asd/rules/providers.md`.

# ASD Concept

## Purpose

Create, edit or reverse-engineer `docs/product/concept.html`, authored by the main orchestrator itself.

## Preconditions

```json
{"requires": [".asd/project/config.yaml exists", "no active sprint required (concept is project-lifetime artefact)"], "else": "run /asd-init first"}
```

## Modes

```json
{"edit": "Phase 1 step 1", "fresh": "Phase 2 variant A|B|C", "reverse-engineered": "Phase 2 variant D"}
```

## Steps

Build the orchestrator bundle first and read it: `node .asd/runtime.js context --role orchestrator --phase concept --out <scratch-dir>/orchestrator-concept.context.md` (`agent-protocol.md` "Dispatch payload").

### Phase 1 — silent detection (NO asking)

Scan in order:
1. `docs/product/concept.html` exists, non-empty → mode = **edit**, skip to Edit-mode flow
2. Brownfield signals: `README*`, `docs/**`, root `*.md`, any source files, recent git commits → brownfield candidate (default variant D)
3. Greenfield (no code, no docs) → greenfield candidate (no default)
4. Continue to Phase 2

### Phase 2 — variant choice (only if Phase 1 did not route to edit)

Request user decision, four options (a brownfield candidate defaults D; the user may override):
- **A** — No idea yet, want to explore
- **B** — Vague idea, need shaping
- **C** — Clear vision, will describe
- **D** — Work already started (brownfield), extract what exists

### Phase 3 — flow per variant

**A — divergent brainstorm**
- Request user input, multi-field one-shot: Lens (Problem-first / User-first / Market-first / Tech-first / Capability-first), Horizon (weeks / months / 1-2 years / multi-year), Maturity (first product / shipped before / domain expert)
- Delegate 3 distinct directions from the lens to `asd-researcher` in local mode; ask the user to pick or regenerate.

**B — seeded brainstorm**
- Delegate 3 directions from the user hint in local mode; ask the user to pick or regenerate.

**C — clear vision**
- Request user input: the concept in the user's own words; draft per `t_concept.html` (required sections first; optional offered per section)

**D — brownfield extraction**
- Scan the repo-search results; draft per template, each filled section tagged `source: <path:line>` or `source: inferred`
- Frontmatter: `provenance: reverse-engineered`, `source: <primary origin>`

### Phase 4 — convergence (universal across variants)

- In create mode, write the `t_concept.html` skeleton with placeholders. In edit mode, use the existing file.
- Prepare, bind and check the page per `artifact-layout.md` "HTML shell wrapping" before showing it.
- Draft each section per `core.md` "Incremental writing". Write in `language.docs`, then share its path and delta summary in `language.chat` per `language-policy.md`.
  - Apply `checkpoints.md`. Lock in adaptively only with authority and evidence for the routine section. Otherwise ask **Lock in / Revise this section / Skip**.
  - Revise in place and re-post. Skip removes the section heading and placeholder.
  - Next section per `t_concept.html` order (required first, then per-optional inclusion choice).

### Phase 5 — final artifact-level gate

- Post the path and combined delta summary per `checkpoints.md` write-then-review-accept. Require `accept`. Revise in place on feedback, re-entering Phase 4 for affected sections as needed.
- emit COMPLETED

### Phase 6 — handoff

- Print in `language.chat`: `docs/architecture/stack.html` absent → "Next: run `/asd-stack` to define the tech stack"; else "Next: run `/asd-sprint` to start a sprint". NO auto-dispatch

### Edit mode (Phase 1 routed here)

- Summarize the existing concept and ask which sections to edit or add per `t_concept.html`.
- Per chosen section enter Phase 4; Phases 5-6 as usual

## Rules

- Researcher dispatch and recovery: `design-principles.md` §11.
- never: mix the multi-field and options request shapes in one request.

## Delegates

```json
{"agents": ["asd-researcher"], "skills": []}
```

## Outputs

```json
["docs/product/concept.html (created, edited, or reverse-engineered)", "docs/ux/html-assets/ (prepared as needed)"]
```

## Return

```
SKILL: asd-concept | MODE: <fresh|edit|reverse-engineered> | VARIANT: <A|B|C|D|edit> | STATUS: <complete|aborted> | NEXT: <suggested-skill-or-sprint>
```

## References

- `.asd/templates/t_concept.html` (required vs optional sections — SSoT)
- `.asd/rules/core.md` (QODDA, Simplicity Default, Incremental writing)
- `.asd/rules/language-policy.md` (chat-vs-docs)
- `.asd/rules/artifact-layout.md` (concept.html path, provenance)
