---
# ASD generated. Edit .asd/skills/asd-sprint/SKILL.md. source_digest=sha256:36bdb8e26a442029d328ce3f9c5391e6b6d525840cfb467493d0c80ebb944276 content_digest=sha256:8731908fa2b4e47ce1051a00cdb030b4cc5b667c51c2096f2520aa111dafd2a5 asd_version=14.15.0 schema=1
name: asd-sprint
description: "Starts a new ASD sprint or resumes the active one, dispatching the matching asd-phase-* skill and routing phase signals back to the user. Use when the user runs /asd-sprint or asks to start, continue, resume, or work on an ASD sprint."
allowed-tools: "Read Glob Grep Bash AskUserQuestion Skill Task"
---

Operation mapping: see `.asd/rules/providers.md`.

# ASD Sprint

## Purpose

Start a new sprint or resume the active one: dispatch the matching phase skill, route its signal to the user.

## Preconditions

```json
{"requires": ["at most 1 active sprint (Step 1)"], "else": "more than 1 active: Step 1 FAILED", "ops": ["read files: custom-common-rules.md", "run command: git branch --show-current; git fetch, git show, git log, git ls-remote --tags origin, gh release view, gh issue view (release retry check); git status --porcelain, git ls-files, git add/git commit only changed tracked attribution files (Attribution check)", "run command: node .asd/runtime.js workflow-route --state <sprint>/state.json (read-only)", "run command: node .asd/runtime.js attribution-check (writes only attribution and its sync-state record per Attribution check below)", "commit <sprint>/state.json phase and test-design selection in Step 2B or 3 (rollback reset per lifecycle)", "other phase writes belong to the acting phase"]}
```

## Steps

### Step 0: fast-forward the base branch
Read `git-strategy.md` "Branch" and fast-forward local `git.base_branch`. Refusal → ask the user and halt. Unreachable remote → warn and use local state. Before sprint detection, read `providers.md` "Orchestrator branch references" from disk. Use on-disk rules, workflows and skills.

### Step 1: detect active sprint
- Detect `state.json.phase != "done"` in `.asd/sprints/<NNN-slug>/` and the legacy `.asd/sprints/archived/<NNN-slug>/`.
- Each, whatever its `phase`: `gh pr view <pr.number> --json state,mergeCommit` reporting `MERGED` — or, with no `pr.number`, a `MERGED` hit of `gh pr list --head <state.branch> --state all --json number,state,mergeCommit` (`sprint-lifecycle.md` "PR phase" "Merged-unclosed"), its number carried to the closure write — makes it **merged-unclosed**, whatever `pr.state` records (legacy `closure-pending` included) — unless `gh pr list --head chore/finalize-sprint-<NNN-slug> --state all` finds a legacy companion PR: an `OPEN` one is merged per `git-strategy.md` "Merging a PR"; an `OPEN` or `MERGED` one closes the sprint on `git.base_branch`, so it is no longer active and gets no closure write.
- A `CLOSED` head hit counts as absent. Unreachable `gh` on a head lookup outside `phase="pr"` → warn and resume ("Merged-unclosed"). Other `gh` failure → FAILED and remedy (`git-strategy.md` "PR creation").
- 0 active → new-sprint flow
- 1 active, merged-unclosed, `self_hosting: enabled`, its release commit, `v<asd_version>` tag or release missing, or an included issue still open → release retry ("Merged-unclosed"): resolve the effective graph and halt on routing errors as in Step 2B; request user decision, each time — retry dispatches `asd-phase-pr` with the confirmed PR number, its merge mode running only the missing release and issue-close steps; continue takes the route below, carrying that choice
- 1 active, merged-unclosed otherwise → Step 2A with path and verified merged PR number. Exempt it from the one-active limit. Next scope archives it (`sprint-lifecycle.md` "PR phase").
- 1 active otherwise → resume flow; an `OPEN` head-branch hit changes nothing here, pr open mode adopting it at `phase="pr"` only ("Merged-unclosed")
- >1 → emit FAILED "multiple active sprints found, manual cleanup needed"

### Step 2A: new-sprint flow
1. Read `.asd/project/config.yaml`
2. `git status` — if dirty, request user decision: commit / stash / abort
2a. Unless `self_hosting: enabled`: `node "$(git rev-parse --show-toplevel)/.asd/skills/asd-update/update.js" --check-version`. `newer: true` → request user decision (hard, `checkpoints.md` "Gate policy"): update to v<remote> now, then start | continue on v<local>; carry the answer to scope. A warning → continue.
3. Collect scope as a plain chat message; request user decision only to confirm start or abort
4. Delegate to skill `asd-phase-scope` with scope text, any merged-unclosed sprint and the update choice. Scope step 1 resolves workflow, closure and any update.
5. On COMPLETED → "Attribution check", then advance per Step 3

### Step 2B: resume flow
1. Read `.asd/sprints/<NNN-slug>/state.json`. Apply `sprint-lifecycle.md` "Sprint state recovery" where needed. Resolve its effective graph with `node .asd/runtime.js workflow-route --state <sprint>/state.json`. On error or a recorded phase absent from `phases`, emit FAILED before delegating. Run `node .asd/runtime.js timing-recover --ledger <sprint>/timing.jsonl`, then "Attribution check".
2. Show sprint id, workflow, current phase and latest verdict if any. For design-review show `reviews.design.iteration`. For impl-review show `reviews.impl.wave`/`waves.length` and that wave's iteration (legacy flat record: 1/1). See `sprint-lifecycle.md` "Review iteration counters".
3. Request user decision: resume (default) | re-run current phase | re-run earlier phase | abort sprint. Offer only phases from the effective graph's `phases`. Exclude `design`, `design-review` and `design-promote` only under the Standard collapse test (`sprint-lifecycle.md` "Design/design-review/design-promote collapse"), which includes the effective mockup format.
4. Delegate to the matching phase skill. *resume* re-enters `phase`, except `phase="design-promote"` under the collapse test (`standard` only; `sprint-lifecycle.md` "Design/design-review/design-promote collapse"): then dispatch `plan`. *re-run earlier phase* = rollback: its inline state update applies **rollback reset** (`sprint-lifecycle.md` "Review iteration counters"), reading the effective graph's `rollback_reset`.
   Before delegating a rerun or rollback to `test-design`, persist the fresh round and any rollback reset in the phase transition per `sprint-lifecycle.md` "Test-design selection and recovery". A resume keeps the saved selection.

### Attribution check
Run on the sprint branch only (after scope COMPLETED in Step 2A, at Step 2B step 1), so its edit never reaches `git.base_branch` or Step 2A step 2's gate. Silent unless `git.ai_attribution: disabled`. First `git status --porcelain --untracked-files=no -- .claude/settings.json .claude/settings.local.json .asd/sync-state.json`: a listed file is a user change. Run `node .asd/runtime.js attribution-check [-- <listed settings files>]`, which skips those files with a commit-or-revert warning and still handles the rest and the Codex hint, and inserts the owned `attribution` value into `.claude/settings.json` and records it in `.asd/sync-state.json`; relay its fix, hint and warning lines (a warning never blocks). Commit as `chore(sprint): reset AI attribution` (`git-strategy.md` "Commit before review") only the files that were not listed, are tracked (`git ls-files --error-unmatch -- <file>` succeeds) and that a fix line names; an untracked or ignored file, `settings.local.json` typically, is edited but never staged.

### Step 3: phase chain advancement
After any phase skill returns:
- `COMPLETED` → resolve the effective graph as in Step 2B from the current state and validate `NEXT:` against `next[<returned phase>]`. Graph error, missing or disallowed target → relay FAILED and halt. `NEXT: done` leaves archiving to next scope. `NEXT: await-merge` leaves `phase="pr"` for merge-mode resume. Halt for those two targets and dispatch every other allowed target.
- `FAILED` → take the escalation consult (`agent-protocol.md` "Relay"), then relay with the Advisor line, halt
- `QUESTION` → take the escalation consult, then relay per `agent-protocol.md` "Relay" `QUESTION` with the Advisor line; halt until the reply, then re-delegate the phase skill
- `ABORT — precondition not met` → relay, halt

On an allowed `plan → test-design` handoff, persist the selection and target phase together before delegating, per `sprint-lifecycle.md` "Test-design selection and recovery".

## Rules

- must: before a phase-skill delegation run `node .asd/runtime.js rotate-decisions --sprint <sprint> --to <phase>` (condition: `.asd/rules/artifact-layout.md` "Decisions log"); when it prints `"rotated": true`, commit the renamed and recreated files as `chore(sprint): rotate log for <phase>`. None for new-sprint scope (no sprint folder yet).
- must: phase ops (`sprint-lifecycle.md` "Operation timing"): before each phase-skill delegation run `node .asd/runtime.js timing --ledger <sprint>/timing.jsonl --open <phase> --kind phase`, Step 3 closing the returned phase in the same call (`--close <phase>`); on return close it `done` on `COMPLETED`, `--outcome interrupted` on `FAILED`/`ABORT`; a `QUESTION` halt leaves it open: the relayed question opens a `user-wait` (`gate`: short question label) closed once the answer is processed, and the re-delegation reuses the open phase op (a repeat open is skipped). None for new-sprint scope (its step 1 opens its own), when pr open mode ran (it closed its own), for merge mode (resume at `phase="pr"`, `pr.state="open"`) or the release retry.
- must: re-detect state on every invocation; the user may interrupt anytime.
- never: delegate to a skill outside `## Delegates`.

## Delegates

```json
{"agents": ["asd-advisor"], "skills": ["asd-phase-* of the effective workflow graph (workflow-route)", "asd-init sprint-mediated mode: sprint.md-declared settings change (asd-phase-scope.md step 2b), plan-declared one (asd-phase-impl.md step 6)", "asd-update sprint-mediated mode: Step 2A update choice (asd-phase-scope.md step 1)"]}
```

## Outputs

```json
["<sprint>/decisions-log.md rotation (artifact-layout.md Decisions log)", "<sprint>/timing.jsonl phase ops (runtime.js timing)", "<sprint>/state.json test-design phase selection (Step 2B or 3)"]
```

## Return

```
SKILL: asd-sprint | SPRINT: <NNN-slug> | PHASE: <phase> | STATUS: <complete|in-progress|blocked|aborted> | NEXT: <next-phase|await-merge|done|halted-on-question|halted-on-failure>
```

## References
- `.asd/rules/sprint-lifecycle.md` (exit criteria and "Phase table" for on-demand reference)
- `.asd/rules/agent-protocol.md` (signals, relay)
- `.asd/rules/checkpoints.md` (precondition chain, auto-abort)
- `.asd/rules/core.md` (interaction protocol)
