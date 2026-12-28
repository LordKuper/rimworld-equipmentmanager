---
responsibility:
  owns: workflow friction for this sprint
  excludes: code defects, artifact findings, manual steps, decisions
  delegates_to: retrospective.html
---

# Friction log — sprint 004-equipment-architecture

## Summary

| ID | Phase | Problem | Refs |
|---|---|---|---|
| F-1 | scope | A legacy retrospective lacked the snapshot digest required for archival. | — |
| F-2 | scope | The host exposes completion notices without a periodic agent progress feed. | — |
| F-3 | scope | The due-stub helper errors when a project has no stub registry. | — |
| F-4 | impl-test | A timed-out Steam scenario left RimWorld running and prevented the rest of the matrix from starting. | — |
| F-5 | impl-test | Whole-game throughput depended on foreground coverage during the Steam benchmark. | CL-1 |
| F-6 | test-design | A named reconfirmation fell outside the recorded interval of its owning phase. | — |
| F-7 | impl-test | Archived helpers or stale probe targets prevented two packaged fixture launches. | F-4 |
| F-8 | impl-test | Three functional launches timed out with background ticking disabled, and an unfocused benchmark stalled. | F-5 |
| F-9 | impl-test | A randomly generated colony had no pawn eligible for the probe. | — |
| F-10 | impl-test | Tester quota interrupted recording after the exact Steam runs completed. | — |
| F-11 | impl-review | A review iteration opened before its parent phase interval. | F-6 |
| F-12 | impl-test | Benchmark receipts lacked effective game-speed observations during the measured interval. | D-5, D-6 |

## F-1 — Missing legacy snapshot digest

- **Phase**: scope
- **Surface**: phase — scope step 1 archive validation
- **What happened**: The first archive move failed its HTML asset check because the prior sprint's CSS snapshot had no `tokens.sha256`. The move was reversed and the digest was calculated from the original token CSS.
- **Impact**: Retried and verified the archive move before recording closure. Archive commit `de13455` contains the added digest.
- **Refs**: —

## F-2 — Limited agent observation

- **Phase**: scope
- **Surface**: provider tool — Codex agent observation
- **What happened**: The host exposed agent status and completion notifications without a periodic progress feed.
- **Impact**: Monitoring relies on completion notices and elapsed dispatch time.
- **Refs**: —

## F-3 — Missing optional stub registry

- **Phase**: scope
- **Surface**: provider tool — `stubs-due`
- **What happened**: The helper returned ENOENT for the absent `.asd/project/stubs.md`.
- **Impact**: Verified the registry is absent. There are no recorded accepted-debt rows to renew.
- **Refs**: —
## F-4 — Steam fixture timeout blocks later cases

- **Phase**: impl-test
- **Surface**: project fixture — native acquisition runner
- **What happened**: The test profile reached map setup and then stopped producing ticks. The runner skipped process cleanup when it timed out. The remaining cases refused to launch while that process was present.
- **Impact**: Closed the identified isolated request, moved timeout cleanup before report validation, and kept the isolated native scenario ticking. Restarted the blocked matrix cases against the same DLL.
- **Refs**: —

## F-5 — Foreground coverage for the Steam benchmark

- **Phase**: impl-test
- **Surface**: project fixture — Steam performance replay
- **What happened**: An uncontrolled release run measured 693.94 TPS. The launch alone did not establish that the game window held focus throughout the sample. The first monitored attempt did not capture the full interval because its observer used unsupported C# syntax for Windows PowerShell.
- **Impact**: Changed the fixture observer to record process focus independently through the entire measured interval and retained the unqualified measurements for comparison.
- **Refs**: CL-1
## F-6 — Reconfirmation recorded outside the phase interval

- **Phase**: test-design
- **Surface**: workflow timing ledger
- **What happened**: `timing-summary` identifies `test-design SS reference reconfirm` as outside the time range of its owning phase.
- **Impact**: The named regression and its result remain recorded. The timing summary cannot attribute that repetition to the phase.
- **Refs**: —

## F-7 — Stale probe prerequisites during packaged replays

- **Phase**: impl-test
- **Surface**: project fixture — Steam profile setup
- **What happened**: The first packaged replay of the Simple Sidearms reference save started without its archived benchmark helper. RimWorld could not restore the fixture's definitions and the runner reached its report deadline. Later, the native benchmark requested the pre-refactor owner of its timing hook and stopped before collecting a sample.
- **Impact**: Restaged the pinned fixture packages from the local archive, closed the isolated process, and separated the retry from the remaining matrix. The runner now closes its owned process before reporting a missing result. Pointed the native probe at the same `CheckWork()` entry point on its current owner and restarted the three samples.
- **Refs**: F-4

## F-8 — Functional replay and benchmark window focus

- **Phase**: impl-test
- **Surface**: project fixture — Steam profile preferences
- **What happened**: The lifecycle and two saved RoE sessions produced no reports before their deadlines. These isolated profiles disabled background ticking. A separately monitored SS benchmark had no focus from launch and stayed stalled after focus returned.
- **Impact**: Retained raw logs. Enabled background ticking only in the functional profiles and retried. The benchmark keeps background ticking disabled and now activates its own isolated game window before measuring, with independent focus coverage required.
- **Refs**: F-5

## F-9 — Random colony lacked a required worker

- **Phase**: impl-test
- **Surface**: project fixture — RoE and GYT conflict scenario
- **What happened**: The randomized colony had no eligible miner. The probe stopped during setup before exercising ownership or stock decisions.
- **Impact**: Retained the setup-failure report and ran the same case on a fresh isolated colony with the same packaged build.
- **Refs**: —

## F-10 — Tester quota interrupted verification recording

- **Phase**: impl-test
- **Surface**: agent host — Tester dispatch
- **What happened**: The Tester could no longer continue the turn after a model quota error. The isolated runners completed and retained their exact-package receipts.
- **Impact**: Recovered interrupted timing operations. A fresh Tester used the retained receipts to finish verification after resumption.
- **Refs**: —

## F-11 — Review iteration opened before its parent phase

- **Phase**: impl-review
- **Surface**: workflow timing ledger
- **What happened**: `wave-1/iter-02` began at 18:47:24.330 UTC. Its parent `impl-review#2` opened at 18:47:31.162 UTC.
- **Impact**: `timing-summary` identifies the out-of-range review iteration. The implementation verdict and review receipts are recorded.
- **Refs**: F-6

## F-12 — Effective speed missing from benchmark receipts

- **Phase**: impl-test
- **Surface**: native Steam performance fixture
- **What happened**: Two foreground-qualified native runs fell below the throughput budget. Their reports contain the requested Ultrafast setting, elapsed wall time and per-tick timings. Later diagnostics captured the effective multiplier throughout the sample and retained the game log alongside the timing record.
- **Impact**: The early receipts leave the cause of the two throughput misses unverified. The final paired confirmation records the effective rate for its adjacent control and all three passing candidate runs. The earlier throughput and p99 failures remain in the test plan.
- **Refs**: D-5, D-6
