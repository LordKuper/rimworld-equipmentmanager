---
# ASD generated. Edit .asd/skills/asd-sync/SKILL.md. source_digest=sha256:6ca39c4c9b5af473b090da68ed6b9478ee91beb1a14044858b495769936ec5d8 content_digest=sha256:0b6571d5855f81820a4d1947fcbbb7591234e9864413d917f92c0e546c6feaa8 asd_version=14.15.0 schema=1
name: asd-sync
description: "Reconciles this project's generated provider views (.claude/, .codex/, .agents/skills/) with the canonical ASD sources (.asd/agents, .asd/skills, .asd/hooks) via .asd/sync.js's check/apply flow: unedited files regenerate with no question, only a hand-edited (modified-foreign or orphan-modified) one is asked about (overwrite or delete, keep, or diff). Use when the user runs /asd-sync, asks to sync, regenerate, or reconcile the Claude/Codex agent and skill files after editing canonical ASD sources, or when asd-update delegates after a real run."
---

Operation mapping: see `.asd/rules/providers.md`.

# asd-sync

## Purpose

Reconcile generated provider views with canonical `.asd/` sources.

## Preconditions

```json
{"requires": [".asd/sync.js in this git repo"]}
```

## Steps

0. Resolve the script from any repo directory: `SYNC="$(git rev-parse --show-toplevel)/.asd/sync.js"`. Use `node "$SYNC" ...`.
1. Run command `node "$SYNC" --check`. Parse its JSON report (`items[]`: `target`, `status` — `current | missing | stale | modified-foreign | foreign | orphan | orphan-modified | orphan-unmarked | ledger-stale`).
2. If every item is `current`, report and stop.
3. Queue `missing`, `stale` and owned, unedited `orphan` for apply. For each `modified-foreign` or `orphan-modified`, ask **overwrite** (**delete** for the orphan), **keep as-is** or **show diff**. Confirmed overwrite/delete discards hand edits and queues `--force`. Keep skips the target. Diff shows the file and canon when present, then re-asks. Report and leave `orphan-unmarked` and `foreign` untouched.
4. Apply in two groups, skipping an empty one:
   - Unedited (`missing`/`stale`/`orphan`): `node "$SYNC" --apply <file...>` (no `--force`).
   - Confirmed `modified-foreign` and `orphan-modified`: `node "$SYNC" --apply <file...> --force`.
   - Apply refreshes release hashes. If the report has `ledger-stale` and no apply ran, apply one `current` generated path without `--force`. If none exists, report drift. Never apply `.asd/release-manifest.json`.
5. Report per-file outcome (applied / kept / still stale / left alone) from the apply result(s) plus a final `node "$SYNC" --check` summary.

## Rules

- never: overwrite a `modified-foreign` file or delete an `orphan-modified` one without a per-file decision.

## Delegates

```json
{"agents": [], "skills": []}
```

## Outputs

```json
["regenerated or deleted generated views: .claude/, .codex/, .agents/skills/", "managed blocks of AGENTS.md and CLAUDE.md", "owned entries in .claude/settings.json, .codex/hooks.json", "refreshed release hash ledgers on apply"]
```

## Return

```
SKILL: asd-sync | STATUS: <complete|aborted> | NEXT: none
```

## References
- `.asd/rules/providers.md` (canonical path -> per-provider path, ownership markers)
