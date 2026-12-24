# Language Policy

## Matrix

| Artifact type | Language |
|---|---|
| Chat with user | `language.chat` from config |
| User-facing artifacts (PRD, ADR, UX-spec, plan.md, sprint.md, reviews, persistent docs) | `language.docs` from config |
| Machine-readable files (state.json, config.yaml, settings.json, env files) | English, dense, always |
| Workflow infrastructure (rules, agents, skills, hooks, CLAUDE.md) | English, dense imperative prose, always |
| File names, git branches, commit subjects, PR titles | English, always |
| Issue titles, bodies and comments ASD writes to the ASD repo | English, always, whatever `language.chat`/`language.docs` |
| Issue titles, bodies and comments ASD writes on a consumer project's own repository | `language.docs` |
| `DESIGN.md` (Google Labs format) | English, format-mandated YAML + Markdown |
| LikeC4 `.c4` files | English, format-mandated DSL |

## Translate at write time

Render each write in its Matrix language.

## Quote translation

Translate artifact quotes inline to `language.chat` and cite the source path.

## User-decision options

Translate choice `question`, `header`, `label`, `description`, standard controls, decision sections and free-text prompts to `language.chat` at the call site.

Keep signals, return-contract strings and JSON keys in English (`agent-protocol.md`). Gate and answer requirements follow `checkpoints.md`.

## Write-then-review-accept: chat-language self-sufficiency

Summarize changes and rationale in `language.chat`, translating key passages as needed. Keep the full body in the artifact (`checkpoints.md`).
