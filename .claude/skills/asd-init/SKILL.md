---
# ASD generated. Edit .asd/skills/asd-init/SKILL.md. source_digest=sha256:9e6c452ec656f3009ef3e7030c2901253f95e5dbc6e5f2658bd66601a754b5b9 content_digest=sha256:5298c3b4eaa75954fd9a3d56bdd74d13e1dfac469abb67d5dd6ac33ea5b15d8e asd_version=14.15.0 schema=1
name: asd-init
description: "Initializes the ASD (Agentic Software Development) workflow in a project, or edits existing ASD settings in diff mode, or applies a settings change an active sprint declares (in its sprint.md at scope or its plan at impl). Auto-detects build commands and external tools, collects config via request user decision, generates .asd/project/config.yaml and seeds infrastructure-only persistent docs; concept, stack, and design system are owned by dedicated skills. Use when the user runs /asd-init or asks to set up, initialize, configure, or change ASD workflow settings."
allowed-tools: "Read Write Edit Glob Grep Bash AskUserQuestion"
---

Operation mapping: see `.asd/rules/providers.md`.

# ASD Init

## Purpose

Initialize ASD or edit its settings in the applicable mode.

## Preconditions

```json
{"requires": ["repo at project root", "infra present: .asd/rules/, .asd/templates/, .claude/"]}
```

## Modes

```json
{"fresh": "no .asd/project/config.yaml: full setup", "re-init": "config exists: diff editor", "sprint-mediated": "apply Settings change: pairs from asd-phase-impl.md step 6 or asd-phase-scope.md step 2b", "update-completion": "offer additions for missing paths when the user opts into asd-init from asd-update step 5"}
```

## Steps

### Always first

Fresh and re-init only.

0. **Determine self-hosting mode** (`self_hosting` field in `.asd/project/config.yaml`; missing, unreadable, or duplicated key → `disabled`, fail closed).
0a. **Sync `AGENTS.md`/`CLAUDE.md` managed blocks** per "AGENTS.md sync" before user choices or aborts.
0b. **Require `gh`**: run `gh --version`, then `gh auth status`. Either fails → stop before any further step, naming the fix: install gh (https://cli.github.com), or run `gh auth login`. `pr` opens and merges every sprint PR through it (`git-strategy.md` "PR creation").

### Fresh

1. Detect greenfield vs brownfield via repo search on source files
2. Batch input on chat/docs language, decomposition, compatibility, external review, self-hosting, `user_gates`, `cleanup`, `safety_valve`, `upstream_issues`, `project.mockup_format` and `documents.*`, with options and defaults from `t_config.yaml`. Under self-hosting propose the default for `upstream_issues`, audit `auto`, other documents disabled, `mockup_format: none` and `diagram_tool: none`. For enabled External Review under Codex ask for `review.codex_profile`, defaulting explicitly to `""`.
3. If decomposition enabled → request user decision: diagram_tool (`none` | `likec4` | `mermaid`); disabled → `none`
4. Detect OS silently for step 12's commands. Omit OS from config.
5. Detect applicable tools silently:
   - `likec4 --version` (only if diagram_tool=likec4)
   - `node --version` and `npm --version` only with `documents.design_system: enabled`. Use `commands.yaml` `designmd-*` entries without requiring a `designmd` binary on PATH. Omit those entries when disabled.
   - With `review.external_review=enabled`, run `node .asd/runtime.js external-preflight --input <path>` with the host and proposed profile/command per `external-review.md` "Detection and negative cache". Omit `cachePath`. Include the resolved command and availability in the proposal.
6. Propose review iteration defaults (low=1 medium=1 high=2 critical=10).
7. Propose git defaults: `base_branch` from `git symbolic-ref refs/remotes/origin/HEAD` or `main`, `branch_pattern` `sprint/<NNN>-<slug>`, and `ai_attribution: enabled`. All are editable in `git`; `disabled` opts out of attribution in commits and PRs.
8. Auto-detect build commands from:
   - manifests: package.json scripts, Cargo.toml, pyproject.toml, go.mod, Makefile
   - code analysis: CI configs (.github/workflows, .gitlab-ci.yml, etc.), Dockerfile RUN lines, README command patterns
   - native affected/changed-test selector (`test_affected` — `sprint-lifecycle.md` "Impacted
     test set"): keyed on the detected test *runner*, never on a command string. package.json
     `devDependencies`/test script naming `jest` → `jest --changedSince=<BASE_REF>`; naming `vitest`
     → `vitest run --changed <BASE_REF>`; pyproject.toml/requirements.txt naming a picked/testmon-
     style pytest plugin → that plugin's ref-based invocation. No runner match, or a matched runner
     with no such flag (e.g. a bare pytest, `dotnet test --filter`'s name-filter, Go package
     selection) → omit the field entirely; never guess a flag for an undetected/unsupported runner —
     the search-derived impacted set is the safe fallback
   - smoke command (`smoke`): a package.json script, Makefile target or `scripts/` file named `smoke`
     (or `smoke:*`/`smoke-test`) → that script's invocation. None → omit the key; never guess one
   - test layout (`test_paths`): the test directories and filename patterns found by repo search
     (`tests/`, `__tests__/`, `*.test.*`, `*_test.go`, `test_*.py`, …) → comma-separated globs.
     None found → omit; the runtime's default list applies
   - duration-reporting test form (`test_durations`): `test` plus the detected runner's flag, its
     targets and options kept — pytest `--durations=10`, jest `--verbose`, go `-v`, node's runner
     as is. No match, a wrapper `test` the flag would not reach, or unsure → omit; never guess
   - gate classes with no command (`## Reference` "Gate-class gaps"): lint or format, type check —
     name each class in which detection found no script, config or tool
    Record results in the consolidated proposal.
8a. **Consolidated proposal & edit gate** — show all settings (inactive and empty values included), OS, tool availability, detected commands and gate-class gaps in one structured `language.chat` block. Request `accept-all` | `edit-section` | `abort`. For `edit-section`, select a section, collect values, rerun affected probes and repeat. Before `accept-all`, resolve required tools: install Node or disable design-system, install LikeC4 or change the diagram tool, and resolve an unavailable External Review route per `external-review.md`. The user can clear `review.codex_profile` for the default route or disable External Review. Write only after acceptance.
9. Validate the complete proposed YAML per "Config check", then write every leaf from `t_config.yaml` with its approved value.
10. Collect free-form common, design and coding rules separately. Write `.asd/project/custom-common-rules.md`, `custom-design-rules.md` and `custom-coding-rules.md` from templates, including template stubs for empty scopes.
11. Write `.asd/project/stubs.md` from `t_stubs.md` (empty registry — downstream phases expect the file to exist)
12. Write `.asd/project/commands.yaml` (from `t_commands.yaml` + detected + OS-specific `custom.designmd-*` only when `documents.design_system: enabled`); `test_affected`, `smoke`, `test_paths` and `test_durations` written only when detected, omitted (not written empty/guessed) otherwise — a `.asd/project/commands.yaml` from an older ASD version without the field keeps working unchanged since the impacted set falls back to the search-derived definition. Seed the context ceilings and add the check: `node .asd/runtime.js context-check --seed` (writes `.asd/project/context-ceilings.json`), then `checks.context: "node .asd/runtime.js context-check"`
13. If decomp enabled: write an empty registry `docs/architecture/subsystems.md` from `t_subsystems.md` (no rows, no diagram) when absent — the main orchestrator fills it (`artifact-layout.md` "Subsystem registry"). Only if `diagram_tool` is not `none`:
    - **likec4 mode**: seed `c4/model/main.c4`, `c4/views.c4` from templates. Seed `commands.yaml` with a `c4-build: "likec4 build docs/architecture/c4 --output docs/architecture/c4/dist"` build-to-view command — `dist/` itself is gitignored, not built here
    - **mermaid mode**: seed nothing more — the diagram lives in `subsystems.md`; no `c4/`, no `c4-build`
14. If decomp and likec4 mode: **seed `.gitignore`** for C4 build output — append (never clobber existing entries; create the file if absent) `docs/architecture/c4/dist/` if not already present
15. **Post-init artefact checks** — suggest dedicated skill for each missing required artefact (do NOT auto-dispatch). Order: concept → stack → design-system:
    - `docs/product/concept.html` absent → suggest `/asd-concept`
    - `docs/architecture/stack.html` absent → suggest `/asd-stack`
    - `docs/ux/DESIGN.md` OR `docs/ux/design-system.html` OR `docs/ux/accessibility.html` absent → suggest `/asd-design-system`
16. Brownfield: request user decision: start a sprint with audit-only scope | skip
17. **Run sync** — run `.asd/sync.js --check` against bundled provider views. Report `stale` or `modified-foreign` results before any apply.
18. **Codex trust warning** — always tell the user to approve trust for the project’s `.codex/hooks.json` in Codex before hooks can run. Never bypass it.
19. Print summary + Return

### Re-init

1. Read current `.asd/project/config.yaml`
2. **Dump full current config to chat** before prompting. In `language.chat`, show every field with its verbatim value in a structured block.
2a. Run "Config check" and propose "Missing settings". Require repair of invalid or duplicate entries. Keep valid values unless the user edits them.
2b. Read `.asd/project/commands.yaml`. For each of `test_paths`, `test_durations` and `checks.context` still absent, run step 8's detection (fresh) and, found, add it to the pending change-set with the shown proposal: `checks.context` also seeds `.asd/project/context-ceilings.json` when that file is absent. Never rewrite a key already present. Then name the gate-class gaps (step 8; "Gate-class gaps")
3. Request user decision (multi-select) on which sections to edit, absent fields included
4. Queue new values by section. Offer all four mockup formats independently of `ux_spec`, preselecting the effective value per `sprint-lifecycle.md` "Optional documents". Write `project.mockup_format` and remove the legacy key if present.
5. Validate the proposed complete config per "Config check". Show the consolidated diff of all pending edits → request user decision: `accept-all` | `edit-section` | `abort`; loop until accepted.
6. Apply diff; write config, and the accepted `commands.yaml` additions of step 2b. Writing config alone leaves `.claude/settings.json` as it was: after a changed `git.ai_attribution`, tell the user `/asd-sync` brings it current under either value, and under `disabled` the next `/asd-sprint` start's attribution check also inserts the owned `attribution` value into `.claude/settings.json` and records it
7. With `review.external_review=enabled`, apply fresh step 5's probe to the final config. Report command, profile if set, and status. Keep the setting if unavailable and report its runtime skip reason.

### Sprint-mediated

Plan acceptance, or the scope gate for a scope invocation, authorizes the declared pairs. Skip the config dump, section prompt and `accept-all`.

1. Read current `.asd/project/config.yaml`
2. Before writes, validate each dotted leaf and its value against `.asd/templates/t_config.yaml` in the working tree, including earlier-wave edits. Check inline enumeration or type. Invalid pair → `FAILED` naming it.
3. Set only declared pairs, taking inline comments from the template when present. A matching value and comment is a no-op.
4. Validate the resulting complete config per "Config check" before writing it. If undeclared fields need repair, return `FAILED` with the paths and direct the user to standalone `/asd-init`.
5. Post the diff in `language.chat`: one `<key>: <old|absent> → <new>` line per pair
6. Re-init step 7 applies when a pair touches `review.external_review`, `review.codex_profile` or `system.tools`

### Update completion

1. Run "Config check" without `--config` before reading the installed config. Exit 2: relay the diagnostic and stop. If no passed path is still missing, stop. Otherwise read the config and template, apply "Missing settings" to those paths and show only the proposed additions.
2. Validate the proposed complete YAML per "Config check". If existing entries still need repair, report their paths and direct the user to standalone `/asd-init`. For a valid proposal request `accept-all` | `edit-missing-values` | `abort`; repeat this step for edits.
3. `accept-all` → rerun the installed config check before writing. On exit 2, relay its diagnostic and stop. If the config or template changed during approval, re-check and obtain approval for the current proposal. Insert only approved `missing` leaves and needed parent mappings. Write only `.asd/project/config.yaml`.

## Rules

- never: dispatch an agent. Only sprint-mediated mode reads sprint input, limited to declared pairs.
- never: produce concept, stack or design system; owned by `/asd-concept`, `/asd-stack`, `/asd-design-system` respectively.

## Delegates

```json
{"agents": [], "skills": []}
```

## Outputs

```json
[".asd/project/config.yaml", "AGENTS.md, CLAUDE.md managed blocks (step 0a)", ".asd/project/custom-common-rules.md, custom-design-rules.md, custom-coding-rules.md, stubs.md", ".asd/project/commands.yaml, .asd/project/context-ceilings.json (step 12)", "docs/architecture/subsystems.md, empty (decomp only)", "docs/architecture/c4/ likec4 seed (decomp + likec4 only)", ".gitignore likec4 build-output entry (step 14)"]
```

## Reference

### Config check

Run `node .asd/runtime.js config-check` on installed config, or add `--config -` and pipe proposed YAML. Accept exit 0 only. Exit 1 lists `missing`, `duplicates` and `invalid` dotted paths. Exit 2 reports command, schema or read failure, including links in the installed config path.

Validate both mockup keys when present. `project.mockup_format` accepts the four template values. A valid legacy-only config remains accepted. Resolve its effective value per `sprint-lifecycle.md` "Optional documents".

### Missing settings

Propose prior effective values for missing document and mockup fields per `sprint-lifecycle.md` "Optional documents". For other missing leaves propose installed template defaults. Offer only values allowed by the template and "Config check".

### AGENTS.md sync

Idempotent, ownership-class **managed block** (`.asd/rules/providers.md` ownership table). Uses the sync engine's managed-block functions (`.asd/sync.js`: `findManagedBlock`, `statusManagedBlock`, `applyManagedBlock`) — do not hand-roll marker parsing.

- `AGENTS.md` at repo root: managed-block body = verbatim contents of `.asd/templates/t_AGENTS.md`. Block delimited by `<!-- asd:begin v=1 -->` / `<!-- asd:end -->`.
- `CLAUDE.md` at repo root: managed-block body = verbatim contents of `.asd/templates/t_CLAUDE.md` (thin — just an `@AGENTS.md` import). Same block markers, same mechanism.

Algorithm (per file, both files every run):

1. Compute status via `statusManagedBlock(targetPath, relKey, templateBody, syncState)` → `missing | modified-foreign | current | stale`.
2. `missing` → `applyManagedBlock` creates the file (or appends the block to an existing foreign file, preserving all its other content byte-for-byte).
3. `stale` → `applyManagedBlock` replaces only the block body, in place, leaving everything outside the markers untouched.
4. `current` → no-op.
5. `modified-foreign` (block exists but `.asd/sync-state.json` holds no matching record, or its recorded digest doesn't match — someone hand-edited inside the block) → STOP, request user decision: `overwrite` (accept sync's version) | `keep-local` (record current content as the new baseline) | `abort`. Never silently overwrite a hand-edit.

Rules:
- Never touch content outside the block markers.
- Record the applied block's digest in `.asd/sync-state.json` after every write (this is what lets step 1 detect a later hand-edit).

### Gate-class gaps

Per deterministic gate class detection found no command for (lint or format; type check), tell the user in `language.chat`: the class is absent, and a sprint whose scope adopts the gates does it, per dev-quality-gates `docs/adopt.md` (https://github.com/mokevnin/dev-quality-gates/blob/main/docs/adopt.md). Init installs nothing and writes no command for the class.

### OS-specific commands written to .asd/project/commands.yaml

Four custom commands emitted only when `documents.design_system: enabled` (else omitted entirely — no design-system gate to serve them). Linter always invoked via `designmd-lint`; `designmd-install` is session-scoped prerequisite on Windows, a no-save install that never changes `package.json` (no-op elsewhere).

**Windows** (run from project root):
- `designmd-install: "npm install --no-save @google/design.md"`
- `designmd-lint: "node_modules\\.bin\\design.md.cmd lint docs\\ux\\DESIGN.md"`
- `designmd-diff: "node_modules\\.bin\\design.md.cmd diff"` (path args supplied at call time)
- `designmd-export: "node_modules\\.bin\\design.md.cmd export --format json-tailwind docs\\ux\\DESIGN.md"`

**Linux/macOS**:
- `designmd-install: ""` (no-op; `npx` fetches on demand)
- `designmd-lint: "npx @google/design.md lint docs/ux/DESIGN.md"`
- `designmd-diff: "npx @google/design.md diff"`
- `designmd-export: "npx @google/design.md export --format json-tailwind docs/ux/DESIGN.md"`

## Return

```
SKILL: asd-init | MODE: <fresh|re-init|sprint-mediated|update-completion> | REPO: <greenfield|brownfield|n/a> | DECOMP: <enabled|disabled> | DIAGRAM: <none|likec4|mermaid|n/a> | TOOLS: likec4=<ok|missing|skip|n/a> node=<ok|missing|skip|n/a> external_review_wrapped_cli=<ok|missing|skip|n/a> | STATUS: <complete|aborted> | NEXT: <asd-concept|asd-stack|asd-design-system|asd-sprint|none>
```

Sprint-mediated and update completion: `REPO` and unprobed `TOOLS` are `n/a`, `NEXT: none`. Read `DECOMP`/`DIAGRAM` from config. Other modes take the first step-15 suggestion, else `asd-sprint`.

Followed by file-creation summary.

## References

- Templates in `.asd/templates/`
- `.asd/rules/core.md`, `.asd/rules/artifact-layout.md`, `.asd/rules/providers.md`
- Google Labs DESIGN.md spec: https://github.com/google-labs-code/design.md
