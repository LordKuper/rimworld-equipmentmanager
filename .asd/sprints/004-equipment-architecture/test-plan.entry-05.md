## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| GYT enemy-target helper and caller guards (wave 1 iter-02 efficiency F-1, AC-4, AC-6, AC-9) | Removing the duplicate combat-job check can move or weaken the condition that prevents SS from replacing an active GYT tool. | Caller-path inspection and exact configured SS + GYT ordinary, draft/combat and forced Equip scenarios. | keep | The helper still identifies enemy targets and both callers retain their combat and player-precedence checks. Exercise exact stocked-tool acquisition, real GYT equip/return, the distinct original SS combat choice and manual Equip in the existing game fixture. |
| Lazy native primary capacity snapshot (wave 1 iter-02 efficiency F-2, AC-1.3, AC-1.5, AC-2.2, AC-9) | Reusing free space during a candidate sweep can reject a feasible primary, allow an overweight choice or carry stale capacity into a queued transfer. | Exact capacity-ranking and reservation/transfer fixtures, plus paired workload replay. | keep | Ranking now shares one lazily obtained free-space value scoped to its pawn and sweep. Request and transfer still query live state and preserve exact identity checks. Reuse the two-pawn heavy/light and original stack/forbid/manual cases. Work and custody still use the real host, so the existing runtime fixtures own the changed behavior. |
| Exact package revalidation after the two efficiency fixes (AC-12, CL-2) | The changed ranker and guards may affect assignment parity, safety during lifecycle changes or the timed workloads. | Full managed suite, exact package matrix and six monitored runs. | keep | The rebuilt DLL and exact stage are pinned below. Retain all earlier paired behavior evidence on its originating package and recapture the same cases against the current candidate. No new test or removal is needed for this delta. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
