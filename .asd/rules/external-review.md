# External Review

External Review contributes a separate CLI verdict in `design-review` and `impl-review`.

## Enablement

`review.external_review: disabled` means no call or log. Otherwise Claude Code wraps Codex. Codex wraps Claude CLI when `review.codex_profile` is empty, or a separate `codex exec` using the selected local profile. Keep the primary session provider and model. An unavailable selected profile produces an availability skip.

## OS-specific invocation

Select the invocation row with `external-preflight`'s wrapper `host` and Node `platform`. Claude Code uses POSIX Bash, including Git Bash on Windows. Codex uses PowerShell on `win32`.

Send only the rendered prompt to stdin. Codex uses a here-string/heredoc without disk writes. For Claude Code, write `<scratch-dir>/<NNN-slug>-external-<phase>-<iteration id, "/" as "-">.prompt.md` next to `payload.inputs.context` with the file-write operation. Redirect it to stdin and delete it on either outcome. This is the invocation's only permitted filesystem write.

Use `preflight.route.command` and literal `preflight.route.args` for a named profile, forced with `-c features.apps=false`. Default routes use the agent's rendered `wraps_invoke_args`. Both specify model, effort and read-only bounds.

`--allowedTools` alone is not a read-only boundary.

| Host, `platform` | Preflight | Review command |
|---|---|---|
| Codex, `win32` | runtime helper with direct arguments or its fixed PowerShell shim | `@'<rendered prompt>'@ \| <resolved-command> <wraps_invoke_args>` (here-string piped to stdin) |
| Claude Code, any | runtime helper with direct arguments (fixed PowerShell shim allowed on `win32`) | `<resolved-command> <wraps_invoke_args> < <prompt file>`, then delete the file |
| Codex, any other (`linux`, `darwin`) | runtime helper with direct arguments | `<resolved-command> <wraps_invoke_args> <<'EOF'` / `<rendered prompt>` / `EOF` (heredoc piped to stdin) |

Capture the wrapped CLI's stdout as the verdict without `-o <out-file>`. Scope reads follow "Phase-scoped payload".

The selected CLI's nonempty `system.tools.codex_command` or `system.tools.claude_command` overrides its default lookup for both probe and review.

## Detection and negative cache

Before wrapper dispatch or scope manifest emission, call `node .asd/runtime.js external-preflight --input <json>`. Supply wrapper `host` (`claude` or `codex`), `codexProfile` from `review.codex_profile`, `codexCommand` and `claudeCommand` from `system.tools`, and `cachePath` (`external-cache.json` under `scratch-dir`). Input may carry a non-secret `authGeneration` or a `credentialPath` for file metadata. Pass the result with `host`, `platform` and `route` to the wrapper unchanged. `route.provider` names the wrapped CLI. A resolved Codex profile also carries `route.model_provider`.

Preflight runs a bounded local `--version` probe, using a fixed PowerShell shim on Windows if direct lookup fails. Default routes also run fixed `codex login status` or `claude auth status --json`. A named profile requires Codex 0.134.0 or later and a readable `<name>.config.toml` in `CODEX_HOME` (default `~/.codex`). Define `model_provider`, `model` and `model_reasoning_effort` as quoted top-level strings in that file. Preflight checks those fields and pins them in the subprocess arguments so project settings cannot shadow them. It reports `profile-unavailable`, `profile-invalid` or `profile-cli-unsupported` when the selected route fails these checks. `local-ready` for a profile confirms the CLI and profile checks only. Credentials, model access, quota and reachability are established on an actual review request. Keep profile credentials in the provider's local credential environment or store.

On a real-request `authentication`, `account-hold`, `quota`, `reachability`, or `command` failure, call `node .asd/runtime.js external-record-failure --input <json>` with the preflight fingerprint and the provider's reported reset as retry-after. The runtime caps retry-after at one hour and uses one hour when no reset was reported. The cache stores only status and retry-after under a fingerprint of the command, model, local auth status and non-secret generation, with profile routing and file metadata for profile routes. Expiry or changed identity restores an attempt. Preflight reruns local checks before honoring a negative cache and sends no inference request.

For an availability skip ("Outcome contract"), persist the skip token and `Unreviewed files` line in that iteration's `external.md` via `persist-review` (`review-policy.md` "Coverage ledger"). Use the dispatched manifest's `files[]` when present, else the same scope assembled with `--scope-only` ("Iteration semantics"). Include the wrapped CLI and, when resolved, its model provider and model in the skip reason alongside the status and cached cause. Log the same reason with sprint/iteration id in `decisions-log.md` and an `F-N` in the friction log. Keep raw provider diagnostics, command arguments and credentials out of those records. Continue without a user prompt and dispatch normally on a later ready preflight.

## Outcome contract

- **Verdict:** the findings over the whole `files[]` begin `[REVIEW-<phase>-external]: APPROVE|CONCERNS|FAIL` (`review-policy.md` "Gate Verdict Format").
- **Availability skip:** `APPROVE (skipped: external review unavailable: <specific status>)` on non-ready preflight (including negative cache) or explicit account hold. Counts for that iteration alone and never creates an APPROVE latch.
- **Account hold:** on a failed invocation with an explicit provider denial that the account is on hold, stop immediately and return `external review interrupted: account-hold`. The orchestrator records `account-hold` against the fingerprint and persists the availability skip with the full manifest scope in that iteration. Neither the CLI invocation nor its wrapper is retried for this denial.
- **Interrupted dispatch:** any other real invocation failure after its one retry returns `external review interrupted: <cause>`. Record recognized provider causes with `external-record-failure` before re-dispatch preflight to surface cached unavailability. Handle retries and empty or unclassified returns via `review-policy.md` "Interrupted dispatch".
- **Missing precondition:** abort before invocation, e.g. on an absent prompt template. Surface the framework defect to the orchestrator.

Run the read-only wrapped CLI once over all `files[]` with at most one retry. Never split or batch the scope. Impl-review waves bound size (`sprint-lifecycle.md` "Review iteration counters"). Run in the foreground with a timeout of at least 10 minutes (`timeout: 600000` on Claude Code Bash) and capture stdout directly ("OS-specific invocation"). Await completion inside the dispatch, including host background completion notifications. Keep PID polling out of payloads and agent memory.

## Phase-scoped payload

Use the reviewer payload per `review-policy.md` "Clean-context review iteration". `node .asd/runtime.js emit-manifest --reviewer external --iteration <N> [--wave <K>]` writes `external.scope.json` per `external-review/t_review-scope.json` and its diff to the review output dir. Impl-review requires `--wave` and a range. No rubric or ledger. Supply the path in payload `manifest`. The prompt names only that path, never the manifest bytes. The wrapped CLI reads the manifest first, then reads `files[]` and the `diff` file from the repo using read-only tools. It never computes a diff.

Manifest fields: `phase`; `iteration`; `wave` (impl-review only); `files[]`; `diff` — the diff file's path, `null` at design-review iteration 1. The diff file sits under `<sprint>/reviews/`, outside every scope below, so the prompt names it as readable context — never a finding location.

The runtime applies these exclusions to the union of `--files` and `--full-files` before writing the list or building its patch, including rename sources. Pass `--self-hosting` in self-hosting impl-review. For an availability skip use the same phase, reviewer, mode and file inputs with `emit-manifest --scope-only`; its stdout supplies `files[]` without writing a manifest or patch.

| Phase | scope (`files[]`) | exclusions |
|---|---|---|
| design-review | sprint design drafts only — `<sprint>/design/**`, minus generated output (only the drafts that exist per `documents.*`) | `c4-full/dist/` |
| impl-review, `self_hosting: disabled` (consumer, default) | changed files anywhere in the repo, minus the exclusions — code and tests in practice | `.asd/**`, `docs/**`, generated provider views (`.claude/{agents,skills,hooks}/**`, `.codex/{agents,hooks}/**`, `.agents/skills/**`) |
| impl-review, `self_hosting: enabled` (this repo) | changed files anywhere in the repo — everything here IS framework source (`sprint-lifecycle.md` "Self-hosting") | `.asd/project/**`, `.asd/sprints/**`, generated provider views per `sprint-lifecycle.md` "Self-hosting" |

Cross-phase reference material (concept, custom rules, accessibility baseline, prd/adr/stack/commands) travels as **paths only** in the rendered prompt (`t_prompt-external-{design,impl}.md` "project context"), never inside the scope manifest, never diffed. design-review scope never names source code; consumer-mode impl-review scope never names design/doc files (a doc-vs-code drift finding belongs to the internal Quality reviewer). The exclusions also keep C4 schemas out of consumer impl-review: likec4 lives under `<sprint>/design/c4-full/` and `docs/architecture/c4/`.

**Generated output is always excluded.** `**/dist/**` (likec4 build), `design-system.html` — both derived from a source the reviewer already sees (`*.c4`, `DESIGN.md`). Review the source, not the build.

Impl-review scope is repo-wide minus exclusions. For memory use `artifact-layout.md` "Agent memory".

## Iteration semantics

`files[]` each iteration = the iteration's scope list — impl-review per the current wave (`sprint-lifecycle.md` "Review iteration counters"); design-review every in-scope draft at iteration 1, then the drafts changed since the previous iteration's snapshot (`asd-phase-design-review.md` step 7 "Draft list") — unioned with the carried-over `Unreviewed files` below. Absent `iteration_heads` key fallback: `sprint-lifecycle.md` "State recovery" (sole SSoT).

**Unreviewed files.** An availability skip's `external.md` records the entire `files[]` in its `Unreviewed files` line (`t_review-report.md`). The next iteration adds these paths to its scope with `--full-files`. In impl-review, serialize the array as JSON on that line and decode it into a NUL-delimited scratch list. Accept older reports in their recorded format. Carry paths only within the same wave and pass `--full-base <base_branch>` to diff them over `<base_branch>...HEAD`. In design-review, read the carried drafts whole.

Dispatch fresh each iteration per `review-policy.md` "Clean-context review iteration".

## Output mapping

Wrapped-CLI severity terms in the captured stdout mapped to ASD severity:

| Wrapped CLI | ASD |
|---|---|
| blocker, critical | critical |
| major | high |
| minor | medium |
| info, suggestion | low |

The wrapper returns every non-nitpick finding regardless of severity. The dispatching workflow writes `reviews/design/iter-NN/external.md` or `reviews/impl/wave-<K>/iter-NN/external.md` with `persist-review --floor <payload floor>`. It drops below-floor rows, counts them as `dropped: <n>` and changes CONCERNS or FAIL to APPROVE when all rows dropped, except stalemate FAIL. Report dropped items as counts only per `t_review-report.md`.

## Stalemate detection

Phase skill supplies the finding set of the latest earlier verdict iteration — skip iterations are skipped; in impl-review of the same wave, by iteration id — as explicit payload input (from iteration 2). Agent compares against that supplied set only — does not read another iteration's review files. The supplied set is the persisted, floored one, so the agent compares its own findings at or above `payload.floor` with it: floored sets on both sides.

If two consecutive verdict iterations produce an identical floored issue set (same files, lines, messages), the agent returns a verdict ("Outcome contract"): first line `[REVIEW-<phase>-external]: FAIL`, plus a `Stalemate: <N> iterations, identical findings` block (`t_review-report.md` `## Stalemate`). The orchestrator asks the user (`core.md` "Request user decision") and applies the choice to the stalemated findings; the review workflows' generic FAIL accept/override bullets do not apply:

- **stop** — accept the current state: the orchestrator records the findings resolved without fix (`sprint-lifecycle.md` "State recovery" user-resolved findings), and routing continues with the rest
- **continue fixing** — the findings stay in the fix set: impl-review routes them to review-fix, design-review to the orchestrator fix and the next iteration
- **abort** — emit ABORT

## Aggregation

When `review.external_review: enabled`, include External Review in the DoD roster and count results per "Outcome contract".
