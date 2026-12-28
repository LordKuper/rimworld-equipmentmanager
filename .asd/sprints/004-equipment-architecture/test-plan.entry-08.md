## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| Queued and resumed work custody (AC-9.2, AC-9.3, AC-9.5) | A timestamp alone can cause an unstarted Mine to inherit a slot hold. A started and suspended Mine still needs its hold after reload. | Retained Steam checks for newly queued, suspended, missing-record and wrong-tool-reference jobs. | keep | The four checks observe the exact job and item references through the pinned host save, load and first work boundary. The original fail-first and packaged controls are retained in [entry 7](test-plan.entry-07.md#added-tests) and [the exact package recheck](test-plan.md#wave-2-iteration-02-saved-work-custody). |
| Native work suspension and release integration (AC-7, AC-8, AC-9, AC-10, AC-11, AC-12, CL-1, CL-2) | The changed suspension bookkeeping shares job and toil lifecycle entry points. Package mismatch and runtime timing changes can hide regressions on provider, custody and assignment paths. | Clean full managed solution, exact profile matrix, equipment lifecycle replay, stat projection, native acquisition and matched Original SS and native benchmarks. | keep | The existing checks cover actual holder transitions and provider settings. Reuse their accepted workload and budgets on the packaged DLL. D-3 and D-4 retain their historical outcomes. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
