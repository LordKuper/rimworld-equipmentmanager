---
responsibility:
  owns: approved decisions for THIS sprint
  excludes: cross-sprint/durable decisions, sprint state, review notes
  delegates_to: docs/** + adr fold targets (durable design decisions), CHANGELOG.md (releases), .asd/project/stubs.md (standing open defects), .asd/project/retro-backlog.md (retro row dispositions), state.json (state), reviews/ (verdicts)
---

# Decisions Log

Append only. Create at `scope`, rotate per `.asd/rules/artifact-layout.md` "Decisions log", and archive with the sprint.

## Entry format

```markdown
## YYYY-MM-DD — <one-line summary>

- **Decision**: <what was decided> (≤3 sentences)
- **Rationale**: <why> (≤3 sentences)
- **Affected docs**: <links> (unrestricted)
```

Use the one-line form for skips, zero-content decisions, routing and failed-dispatch reconstruction.

```markdown
- YYYY-MM-DD — <phase> skipped: <reason>
- YYYY-MM-DD — route <taskIds>: <tier>, dispatch HEAD <sha>[; risk <declaration>]
- YYYY-MM-DD — reconstruction: landed <ids>; re-dispatched <ids>
- YYYY-MM-DD — stall: <agent> <dispatch ids>
- YYYY-MM-DD — cleanup checkpoint <sha>
- YYYY-MM-DD — cleanup: removed <paths/symbols>; reverted <ids or none>; verified <build, lint, tests @sha>
```

## Durability rule

Record decisions that outlive the sprint in an existing persistent home too: the `docs/` fold target, `CHANGELOG.md`, `.asd/project/stubs.md` or `.asd/project/retro-backlog.md`.

## Entries

<!-- entries appended below this line -->

- 2026-12-24 — The user configured the installed Steam game and directed the sprint to use its current configuration and replace the local Equipment Manager package in the Steam game folder for runtime tests and the final candidate. Backed up the existing package and used a copy of the active game configuration and caches for test saves. The locally loaded release DLL matches the tracked baseline. The current Steam profile reached a playable colony; numeric performance baselines and approval remain pending.

- 2026-12-24 — Both 40-colonist baseline workloads completed three 45,000-tick measurements on the Steam installation. Recorded the measured ranges and proposed numerical budgets in test-plan.md. The approved plan requires accepting these budgets before behavior work. Archived the opt-in diagnostic package outside the live Mods directory and verified the locally installed Equipment Manager DLL remains the baseline artifact.

- 2026-12-24 — The user accepted the performance budgets recorded in test-plan.md and authorized implementation. Original SS: TPS ≥840, game p99 ≤2.00 ms/tick, EM mean ≤0.016 ms/tick, and EM assignment pass ≤400 ms. Native standalone: TPS ≥850, game p99 ≤1.60 ms/tick, and EM mean ≤0.040 ms/tick with real tool switches and restores. Apply to each of three matched runs.

- 2026-12-24 — route Task 1: standard, dispatch HEAD 68331eefc52e81aee34854e575044a1b31ba14ad; risk change: original SS behavior and existing assignment priority

- 2026-12-24 — Task 1 source committed at `41fe31a`. The installed candidate matched the original SS replay and passed the build, static, and named dependency checks. The first matched performance repetition passed. Focus interrupted the second; the separate background control on the original release reached 610.95 TPS against the accepted 840 TPS floor, so Task 1 remains gated on two further matching foreground repetitions.

- 2026-12-24 — The user authorized both foreground repetitions and proceeding to native management on pass. Both repetitions passed on installed Task 1 DLL `7ff013d7`; see test-plan.md. The original SS parity gate is satisfied. Begin Task 2.

- 2026-12-24 — route Task 2: standard, dispatch HEAD 8157a1a24e140951ad5579bbcbfeee724f910084; risk change: exact-item custody and precedence during native transfers

- 2026-12-24 — Task 2 source committed at `2b71cdc`. The exact installed DLL `6b9e4a90` loaded without optional mods in Steam, passed the native custody and manual-order fixtures, and matched the original Simple Sidearms replay contract. Archived both diagnostic packages and left the verified Equipment Manager build installed. See test-plan.md for evidence and differences observed in the replay.

- 2026-12-24 — The user authorized continuing through the remaining implementation plan.

- 2026-12-24 — route Task 3: standard, dispatch HEAD e87590269b3a3e7cd0577eda8aaf6d809dab1d2d; risk change: work stat read timing and persisted custody of equipped items

- 2026-12-24 — Task 3 production source committed at `5557d06`. Build, formatting and inspections passed. The isolated final-binary game and performance checks continue against the installed Task 3 DLL independently of the next source task. Its performance subtask remains open. Initial RoE fixtures qualified exact targets, independent policy deferral, off-hand custody and draft handback, and observed CE stand-down in both settings.

- 2026-12-24 — route Task 4: standard, dispatch HEAD 5557d0687f39b92d160e0bd9b89e0bd10d97d466; risk change: external weapon custody and CE ownership during handoff

- 2026-12-24 — Exact Task 3 DLL `d25bc450` passed all three standalone performance repetitions with physical plant tool switches and restores. Seven standalone work and custody scenarios passed on the same DLL in Steam. The focused result closes Task 3. Other work effect groups remain in the release verification matrix.

- 2026-12-24 — Task 4 source committed at `42ec140`. Early production Steam runs verified the exact RoE stock jobs, preservation of policy and off-hand, and work and draft handoff. The final candidate `5d4f46b2` passed build, formatting and inspections. Final RoE/CE runtime checks remain open.

- 2026-12-24 — Task 5 provider qualification isolated the SS idle writer, demonstrated an exact-item veto scoped outside combat, and verified GYT's own restore on normal work, draft and a manual equip. The GYT + RoE fixture preserved both the main work tool and off-hand while deferring independent policy callbacks, then returned the previous weapon on normal work end and on draft. Proceed with provider binding while Task 4 tests continue against its isolated installed DLL.

- 2026-12-24 — route Task 5: standard, dispatch HEAD cf45fc5739fbd209278c02917d8e8a1ec8ac4a30; risk change: provider restore and shared-slot ownership under draft and combat

- 2026-12-24 — Exact Task 4 DLL `5d4f46b2` passed work, draft, real paired-weapon selection and CE per-pawn loadout ownership with RoE stand-down enabled. With CE stand-down disabled, Equipment Manager deferred to the explicit CE kit while independent RoE jobs still competed. Preserve the tested configuration requirement in release materials. The live CE ammo-enabled scene retained weapon stats and reached the exact target quantities.

- 2026-12-24 — Task 5 production source committed at `e71c96f`. Early production Steam runs verified exact stock acquisition and GYT-only equip and restore in all three supported topologies. The final candidate `429312e8` passed build, formatting and inspections. Complete the remaining game checks on the installed Task 5 candidate while preparing the versioned release package from committed source.

- 2026-12-24 — route Task 6: standard, dispatch HEAD e71c96f6ce569dd5b493f9b93ce347812efd3185; risk artifact: version, dependencies, and shipped binary identity via Release build, SHA-256, legacy package comparison and per-version XML metadata.

- 2026-12-24 — Exact Task 5 candidate passed all tested GYT work, stocked identity, draft, hunting, supported combat selection and manual order scenarios. Packaged candidate passed both conflicting-settings stock guards and preserved player settings.

- 2026-12-24 — Task 6 packaged version `1.7.2.0` at `b1c9417` with DLL SHA-256 `7d87ad8c114973b766d94cb762686bef99202126155d96e51a8a508649bfa205`. Reviewed the README, Steam Workshop description and version-scoped in-game description against the tested standalone, SS, RoE, GYT and CE behavior. Verified source identity, reproducible staging build and legacy package bytes. No sprint stubs. Impl assessment approved adaptively under the user's request to complete the approved plan. Begin impl-test with exact-package runtime tests and automated check strategy.

- 2026-12-24 — route Impl test entry 1 strategy: standard, dispatch HEAD 73e6d9a

- 2026-12-24 — route Impl test entry 1 authoring: standard, dispatch HEAD c8992af

- 2026-12-24 — route Impl test entry 1 suite: standard, dispatch HEAD c23aa8f
- 2026-12-24 — impl-test: defects D-1 → impl test-fix (digest 2eef0954e2360c0793045fd6c97b7926968320da49bf2e1c0c85eadbf143d3f8)

- 2026-12-24 — impl test-fix: defects D-1 resolved in source 2942d9b. The unchanged named regression reproduced the legacy import failure against 3bef7bc and passed on 0d986aa. Repackaged 1.7.2.0 at 2ba7efa, DLL SHA-256 20bde2e2fa1f108e7dc783cd016626de568b06e1315c1782c4dac3ffbcbe7aaf. The clean repeat build produced identical DLL, PDB and XML. Proceed to test entry 2 with the pinned Steam candidate.

- 2026-12-24 — The fixed release passed the pinned original Simple Sidearms performance budget in all three fully monitored runs. Observed 879.351–885.050 TPS, 1.4895–1.5531 ms whole-game p99, 0.01180–0.01236 ms EM mean, and 263.6729–278.3482 ms slowest assignment pass. Reports 171409192, 171539903 and 171711998 matched the 40-pawn save with zero foreground losses. The earlier unqualified 693.94 TPS run remains recorded as fixture friction.

- 2026-12-24 — The fixed release also passed all three monitored autonomous performance runs at 895.655–896.590 TPS, 1.1555–1.2040 ms whole-game p99 and 0.004868–0.005091 ms EM mean. Every sample had four exact tool equips, six exact returns and zero loss of focus. Reports 171832262, 171953764 and 172117877. In the packaged Steam matrix, repeats superseded two unobserved scenarios after fixture-only changes. The reserved exact target remained forbidden on the map in acquisition; the original Simple Sidearms and GYT profile passed ordinary work, the separate SS combat choice and manual Equip.
- 2026-12-24 — impl-test: defects D-2 → impl test-fix (digest 6d8b975eea740b920193494e0aa3f21273fadeae28084b9b242f085202b76698)

- 2026-12-24 — impl test-fix: defects D-2 resolved in source 315b228. Preserved fail-first against the prior candidate with actual AttackStatic, and restored the original weapon before the host installs that job. Deferred cleanup while an existing attack owns the slot. The exact Release build and clean rebuild matched. Repackaged 1.7.2.0 at 7830ec4, SHA-256 17790e2693bd01c43c8dffa26629f5f81b6fd30a8430f7755332d9f0aa381c9b. Entry 3 rechecks the affected host behavior and the final candidate.

- 2026-12-24 — The installed DLL 17790e2693bd matched the committed package and passed all six required Steam configurations. Separate exact observations cover stock supply, the Simple Sidearms combat choice and manual Equip in the SS/GYT configuration. The autonomous lifecycle suite verified real AttackStatic with the prior rifle, and the focused flee report captured actual movement with both exact items retained. All six 45,000-tick performance samples passed every agreed threshold with full foreground coverage. Original SS measured 878.207–885.143 TPS, 1.4817–1.6084 ms p99, 0.011317–0.012296 ms mean EM time and at most 276.3699 ms for an assignment pass. Autonomous mode measured 895.092–896.992 TPS, 1.1688–1.2213 ms p99 and 0.004635–0.005103 ms mean EM time, with 2–4 exact equips and 4–6 exact returns per sample. Archived seven isolated test packages and verified the locally installed release and unchanged legacy bytes.
- 2026-12-24 — impl-test: impacted set green (42 passed, 6 existing skips, 0 failed), 0/0 tests in entry 3; final Steam matrix and 6 measured runs passed

- 2026-12-24 — Impl review divided into two waves after measuring 5355 lines, 39 files and 281968 bytes. Wave 1 covers assignment, exact custody and packaging. Wave 2 covers work contexts and optional providers.

- 2026-12-24 — Both wave-1/iter-01 reviewers returned CONCERNS. Grouped overlapping tool-provider findings and routed the ordered implementation chain for existing management/usage separation, exact native allocation and legacy mode preservation. The stricter Steam baseline on 17790e2693bd correctly rejected a legacy all-work-types rule parsed as assigned work types.

- 2026-12-24 — route quality.md F-1, quality.md F-2, quality.md F-3, quality.md F-4, quality.md F-5, quality.md F-8, efficiency.md F-1, efficiency.md F-2, efficiency.md F-3, efficiency.md F-4, efficiency.md F-5: escalated, dispatch HEAD bacee54; risk cross-domain, native custody and saved equipment compatibility

- 2026-12-24 — route quality.md F-6, quality.md F-7, quality.md F-9: standard, dispatch HEAD 90d3ff9

- 2026-12-24 — impl review-fix for wave-1/iter-01: findings resolved in source and verification updates. Importer cc2d10a preserved explicit and omitted Scribe modes in the focused Steam replay. Native code 517fee2 separates work usage, checks capacity before exact claims, bounds stack reservations and suppresses equipment changes during flight. The review fixture reproduced old failures for stack, capacity and automatic gear changes at flee tick 60. Test changes 20f5cd2 and evidence 4385849, current build rule links 90d3ff9. Package e59ad04 SHA-256 259c10bbf25464de7371a494b1ed1c7abf0afc8538b67068e24b6a94c5f97c0d passed a reproducible clean build and format. The final package recapture includes the new scenarios and original standalone acquisition as requested in quality F-6.
- 2026-12-24 — impl-test: entry 4 green with 42 passed and 6 existing skips. Exact package 259c10bbf254 passed 17 release matrix checks, all 11 equipment lifecycle checks, all 16 projected stats, the native capacity/stack/flee regressions and six foreground benchmark runs.

- 2026-12-24 — wave-1/iter-02 quality APPROVE and efficiency CONCERNS. Route efficiency F-1 and F-2 together through review-fix. Keep the two existing combat guards and use one current free-space sample for the native primary candidate sweep with live revalidation at pickup. The approved performance thresholds passed on 259c10bbf254. The new finding concerns the repeated scan inside assignment.

- 2026-12-24 — Review-fix 8aab15e for wave-1/iter-02 reuses the host free-space calculation during the primary candidate sweep and removes the unreachable GYT guard branch. Live pickup revalidation remains. Clean repeat build, format and full-solution InspectCode passed for package 6b1077b with SHA-256 c1543274f63366b100781178d2c1d54c7dcb86dd7df535e60d9e1851c7c9022f.
- 2026-12-24 — impl-test: defects D-3 → impl test-fix (digest f577c97f0de8fe8b3eb26f4bc2b99e06a67ba52ae9d1015a256c63b699808602)

- 2026-12-24 — The c1543274f633 exact candidate passed 17 compatibility scenarios, 11 lifecycle checks, 16 stat projections and all native performance limits. Both complete SS series failed the approved p99 budget. Recorded all raw results and additional matched 259c10bbf254 controls. Restore the former SS eligibility path while retaining native primary capacity checks as the narrow corrective experiment. The cause of the timed-tick tails remains unproven.

- 2026-12-24 — Test-fix 4b27fec restores direct SS eligibility and leaves a native-only stock filter with live revalidation. Matched prior-build controls 193607136, 194246734 and 194417640 all passed. Clean repeat build, format and full-solution InspectCode passed for the exact new release SHA-256 337091782695e225673fcc540949ef41a4598419f22f9ec93210ac25e590bbf4. Run SS performance before broader matrix replay. D-3 stays pending until measured verification.

- 2026-12-24 — Entry 6 first SS series on 337091782695 passed two of three repetitions. The qualified 2.1910 ms result and its failed validator are retained as D-4. The recurrence concerns the same workload and limit as D-3, although the immutable report identities make the automatic stalemate result false. A prior-build control and two candidate diagnostic samples used a separate probe and profile. Removing the measured Equipment Manager map-component time changed candidate whole-game p99 by 0.0035 ms and 0.0024 ms. Those samples do not locate the earlier overrun and cannot satisfy acceptance. Restored the original probe and ran one independent, predeclared series of three matched repetitions under the unchanged limits.
- 2026-12-28 — impl-test: entry 6 green with 42 passed and 6 existing skips. Exact package 337091782695 passed 17 release matrix checks, all 11 equipment lifecycle checks, all 16 projected stats, the native capacity/stack/flee regressions and six foreground benchmark runs.

- 2026-12-24 — Review latch refreshed for quality on 1.7/Assemblies/LordKuper.EquipmentManager.dll, 1.7/Assemblies/LordKuper.EquipmentManager.xml, Source/EquipmentManager/Equipment/EquipmentAssignment.cs, Source/EquipmentManager/Equipment/IEquipmentManagement.cs, Source/EquipmentManager/Equipment/NativeEquipmentManagement.cs.

- 2026-12-28 — Wave 1 implementation review closed with quality and efficiency APPROVE at wave-1/iter-03. Both review findings from iteration 2 were addressed. The package meets the three matched confirmation budgets in each profile. Earlier qualified exceeding samples remain documented and their cause has not been established. Begin wave 2.

- 2026-12-28 — Wave 2 quality and efficiency returned CONCERNS. Route saved-custody AC-9.3/9.5 behavior, source comments, unnecessary naming suppressions, setup resolution duplication and per-candidate fallback scans through review-fix. Keep the approved ownership and runtime budgets. Require an exact saved-custody regression and make no quality waiver without authority.

- 2026-12-28 — The user requested completion of review followed by their local inspection. PR publication awaits fresh authorization after that inspection.

- 2026-12-28 — The user approved a single-path ReSharper InconsistentNaming waiver for the six XML-bound fields stages, workType, effects, toil, lowerIsBetter and stat in Source/EquipmentManager/Equipment/WorkToolContextExtension.cs. Apply field-level exceptions only. Harmony callbacks retain exact binding through explicit argument aliases and require no exception.

- 2026-12-28 — Impl fix for wave-2/iter-01: findings resolved. Reviewed source commits 89798d6, 0ffa074, f2fa34e and field-specific user-approved exception commit 7a00698. The temporary exact prototype passed both custody scenarios, valid reload/manual and the affected SS/GYT and RoE Harmony callbacks. Clean repeat build, format and full-solution InspectCode passed for release SHA-256 ce6261eb4818c8dce74a5b239f8f93a9056834a66ffca2c01162e8804951fb96. Recheck exact shipped package, including both saved-custody scenarios and all approved measured workloads.
- 2026-12-28 — impl-test: entry 7 green with 42 passed and 6 existing skips. Exact package ce6261eb4818 passed 17 release matrix checks, all 11 equipment lifecycle checks, all 16 projected stats, the native capacity, stack and flee regressions, both resumed-job custody regressions and six foreground benchmark runs.

- 2026-12-28 — Wave 2 iteration 2 efficiency approved and quality returned CONCERNS. Route F-1 to the Dev for queued work activation after a saved opportunistic prefix. Route F-2 to the Tester for durable game regressions and keep the original saved-custody behavior and agreed runtime budgets.

- 2026-12-28 — route wave-2/iter-02 quality F-1: standard, dispatch HEAD d5102a8. Pinned host job start, opportunistic enqueue and suspension order verified against installed 1.7.5041 rev1065 and recorded in the RimWorld technical reference.

- 2026-12-28 — route wave-2/iter-02 quality F-2: standard, dispatch HEAD 70d1a82. Retain the Steam regressions and establish fail-first evidence on the previous package for the new queued boundary.

- 2026-12-28 — Retained scenario authoring stopped after writing the source and first receipts. Resume the test-only dispatch from those files, rerun the incomplete suspension and initial fixture precondition cases, then commit the test sources and recorded outcomes.

- 2026-12-28 — Impl fix for wave-2/iter-02: findings resolved. Commit 70d1a82 distinguishes jobs that reached a live toil before suspension from unstarted jobs queued behind an opportunistic prefix. Commit b465cd5 retains both prior saved-custody regressions and two queued controls. The opportunistic case reproduced on ce6261eb4818 and all four cases passed on exact release ffefc39226da. The clean repeat build, format and InspectCode passed for package commit 13879f6. Begin full exact-package recheck and managed suite.

- 2026-12-28 — Initial native benchmark series on ffefc39226da failed at 348.0866 TPS in foreground-qualified measure-20261228-093126702. The elapsed wall interval was 129.279 seconds while measured tick code took 20.034 seconds. No causal mechanism was verified. Preserve all three reports and predeclare an independent three-of-three confirmation with the unchanged fixture and thresholds, using only runs after measure-20261228-093255347.json.

- 2026-12-28 — Predeclare a native rate-matched assessment after measure-20261228-094652882.json against the observed 15× Ultrafast reference measure-20261228-094351051.json. The same saved fixture, foreground coverage, tick range and 850 TPS, 1.60 ms p99 and 0.040 ms EM mean budgets apply. Require three rate-matched qualified runs to pass. Retain all diagnostic and original reports, including the diagnostic p99 of 1.6109 ms and unresolved first two TPS series. The observer reads effective speed and leaves host pacing unchanged.

- 2026-12-28 — Adjacent controls without Equipment Manager recorded 1.1261 and 1.2127 ms p99 at measured 15×. On two candidate diagnostics at the same rate the whole-tick p99 was 1.3505 and 1.4478 ms. Subtracting the measured EM paths yielded 1.3447 and 1.4420 ms respectively. The cause of earlier TPS and p99 misses remains unverified. Predeclare a fresh paired confirmation at the same speed, with a new adjacent no-mod control and three qualified candidate runs after measure-20261228-095828837.json. Keep all earlier failed series and every new out-of-budget result.
- 2026-12-28 — impl-test: entry 8 green with 42 passed and 6 existing skips. Exact package ffefc39226da passed 17 release matrix checks, all 11 equipment lifecycle checks, all 16 projected stats, the native capacity, stack and flee regressions, 4 saved-work custody scenarios and six foreground benchmark runs.

- 2026-12-28 — Review latch refreshed for efficiency on 1.7/Assemblies/LordKuper.EquipmentManager.dll, 1.7/Assemblies/LordKuper.EquipmentManager.xml, Source/EquipmentManager/Equipment/NativeWorkUsage.cs.

- 2026-12-28 — Wave 2 iteration 3 efficiency approved. Quality verified the packaged queue fix and retained regressions and identified one test-structure comment with equivalent rationale in the test plan. Removing this comment preserves both the test assertions and behavior. Route quality.md F-1 for scoped removal and confirm the applicable review path.

- 2026-12-28 — The Advisor confirmed the high comment finding uses the formal review-fix route. The in-place exception is limited to the named checklists. Carry forward b99db1a, which removes exactly one test comment. The recorded behavior, cases, package and oracles are unchanged. Repeat the managed suite and final review against this exact comment-only change.

- 2026-12-28 — Impl fix for wave-2/iter-03: findings resolved at b99db1a. The only test edit deletes the recorded comment. The Release build and format passed in the unchanged source mirror, and the rebuilt DLL matches package ffefc39226da. The exact Steam evidence remains applicable. Start the new managed suite and re-review.
- 2026-12-28 — impl-test: entry 9 green with 42 passed and 6 existing skips. Exact package ffefc39226da passed 17 release matrix checks, all 11 equipment lifecycle checks, all 16 projected stats, the native capacity, stack and flee regressions, 4 saved-work custody scenarios and six foreground benchmark runs.

- 2026-12-28 — Impl-review DoD met. The required quality and efficiency reviews are satisfied for wave-1/iter-03 and wave-2/iter-04. The exact terminal unfiltered suite at 67187fa937c5c8396c68b3237ca0d87ec3c8b064 passed 42 tests with 6 existing game-context skips and 0 failures. The verified source, tests, package and stub content remain identical. Exact installed package ffefc39226da passed the complete Steam matrix, all three original Simple Sidearms samples and all three repetitions with measured stable native Ultrafast pacing. Earlier qualified Simple Sidearms and native misses remain recorded with causal mechanisms unverified.

- 2026-12-28 — cleanup checkpoint f1066abb0cf3e28b3335301c7dbdfe235544b75a
- 2026-12-28 — cleanup: removed none; reverted none; verified n/a: no removals

- 2026-12-28 — Retrospective written to retrospective.html. The populated friction branch has 12 entries, 10 action rows and four systemic proposals. The HTML snapshot and links passed validation. CL-2 received a Last hit stamp. Upstream issue publication remains pending explicit authorization.

- 2026-12-28 — Final local handoff on sprint/004-equipment-architecture. The user reserved PR publication until after their own inspection. Enter the PR checkpoint with pr=null. The Steam Workshop change note remains the post-merge deliverable.

- 2026-12-28 — The user paused PR publication and requested that the bilingual Workshop rule and Russian description be included in this sprint PR. Keep both language versions equivalent and in separate root files for pasting into Steam. Compared the Russian description with the current English description and verified matching BBCode structure and link targets.

- 2026-12-28 — The user authorized opening the sprint PR and merging it after successful checks. Reviewed the English and Russian Workshop descriptions and the README against the release metadata and verified behavior. The final metadata parses, retains the required dependencies for each version, and consolidates seven unique load-order entries. The pre-publication suite passed 42 tests with 6 existing skips and no failures. Subsequent changes were confined to release copy and sprint rules and records. The source, tests, and packaged assemblies remain identical to those covered by review and game verification.

- 2026-12-28 — Opened [PR #17](https://github.com/LordKuper/rimworld-equipmentmanager/pull/17) for the sprint, including the bilingual Workshop rule and Russian description. The user authorized a squash merge after checks.
