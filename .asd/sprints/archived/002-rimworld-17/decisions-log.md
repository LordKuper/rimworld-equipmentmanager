---
responsibility:
  owns: approved decisions for THIS sprint
  excludes: cross-sprint/durable decisions, sprint state, review notes
  delegates_to: docs/** + adr fold targets (durable design decisions), CHANGELOG.md (releases), .asd/project/stubs.md (standing open defects), .asd/project/retro-backlog.md (retro row dispositions), state.json (state), reviews/ (verdicts)
---

# Decisions Log

Per-sprint, append-only. Never edited or removed. Created at `scope`, rotated at phase entry (`.asd/rules/artifact-layout.md` "Decisions log"), archived with the sprint.

## Entry format

```markdown
## YYYY-MM-DD — <one-line summary>

- **Decision**: <what was decided> (≤3 sentences)
- **Rationale**: <why> (≤3 sentences)
- **Affected docs**: <links> (unrestricted)
```

A no-op skip, other zero-content decision, dispatch routing line or failed-dispatch reconstruction uses the one-line form instead:

```markdown
- YYYY-MM-DD — <phase> skipped: <reason>
- YYYY-MM-DD — route <taskIds>: <tier>, dispatch HEAD <sha>[; risk <declaration>]
- YYYY-MM-DD — reconstruction: landed <ids>; re-dispatched <ids>
- YYYY-MM-DD — stall: <agent> <dispatch ids>
- YYYY-MM-DD — cleanup checkpoint <sha>
- YYYY-MM-DD — cleanup: removed <paths/symbols>; reverted <ids or none>; verified <build, lint, tests @sha>
```

## Durability rule

A decision whose value must survive this sprint's archival is ALSO written into an existing persistent home — a `docs/` fold target, `CHANGELOG.md`, `.asd/project/stubs.md`, or `.asd/project/retro-backlog.md` (retro row dispositions). Never invent a new document type for this. This log records that the decision was made; the persistent home is what a later sprint can still read.

## Entries

<!-- entries appended below this line -->

- 2026-12-13 — route Task 1: standard, dispatch HEAD b0b1f55e569dc94c543fba7e63f407717ca3f519
- 2026-12-13 — route Task 2: escalated, dispatch HEAD 4e24381; risk change: cross-domain
- 2026-12-13 — route Task 3: standard, dispatch HEAD 50657d6; risk change: content compatibility
- 2026-12-13 — route Task 4: standard, dispatch HEAD 50657d6; risk change: behavior correctness

## 2026-12-13 — Implementation assessment

- **Decision**: The orchestrator advances to implementation testing under the adaptive policy.
- **Rationale**: All planned implementation tasks are complete; the combined Release build, formatter and ReSharper inspection pass without warnings. Runtime behavior, dependency updates and tests remain for impl-test.
- **Affected docs**: plan.md

- 2026-12-13 — route impl-test entry 1: standard, dispatch HEAD d7ab4ba
- 2026-12-13 — route impl-test entry 1: runner, dispatch HEAD f1c1735
- 2026-12-13 — route D-1: standard, dispatch HEAD faf64cd; risk change: UI readability
- 2026-12-13 — impl test-fix: defect D-1 fixed in 8b6c1fa; Release build and formatter pass, in-game saved trait label verified readable.
- 2026-12-13 — route impl-test entry 2: standard, dispatch HEAD 72e0c10
- 2026-12-13 — route D-2: standard, dispatch HEAD 98f86be; risk change: build metadata
- 2026-12-12 — impl-test: defects D-1 → impl test-fix (digest a97318cd61e44f413ad049203170f4a2ec7ae77b322d2972fb420de6b983cdae)
- 2026-12-12 — impl-test: defects D-2 → impl test-fix (digest 06cb63008bb381a91722df2f538d1a542dd90c32b4512376398db3320c9baf10)
- 2026-12-13 — impl test-fix: D-2 fixed in 6aef457 and 59182a1; Release builds across actual commits produce identical SHA-256 123F7B84A78E80BEC05198787CCACE49E8D313B887D80CA9033A3B80AB7B2321. Format and InspectCode pass.
- 2026-12-13 — route impl-test entry 3: standard, dispatch HEAD f9f2b67
- 2026-12-13 — route impl-test entry 3: runner, dispatch HEAD 71a57a7
- 2026-12-13 — user accepted manual verification results: AC-6 and AC-7 fail due to incomplete verification, AC-8 and AC-9 pass with the stated evidence and limitations. This is not a claim that the unverified scenarios work.
- 2026-12-13 — impl-review wave-1/iter-01: combined CONCERNS, findings 1–5 routed to impl review-fix; manual verification gaps remain explicitly unverified.
- 2026-12-13 — combined-1: documented the tested Common 1.7 revision and local installation; Workshop 1.7 availability remains a release prerequisite.
- 2026-12-13 — route combined-2 through combined-5: standard, dispatch HEAD 387ad66
- 2026-12-13 — user accepted remaining verification limitations for combined-2, combined-3 and combined-4 and requested continuation; these scenarios remain unverified. Common 1.7 Workshop availability remains a release prerequisite.
- 2026-12-13 — impl fix for wave-1/iter-01: finding 1 addressed by README at 387ad66; finding 5 corrected by 50eaf47; findings 2–4 user-resolved with their verification limitations retained.
- 2026-12-13 — route impl-test entry 4: standard, dispatch HEAD 584a8a3
- 2026-12-13 — impl-test entry 4 reuses full suite at 50eaf470: no source, test, output or command changes; 18 passed and 6 existing skips. Corrected README Combat Extended load order to match About metadata.
- 2026-12-13 — impl-review wave-1/iter-02: combined APPROVE. Terminal full suite reuses 50eaf470 (18 passed, 6 skipped); no relevant source, tests, outputs or commands changed. Manual limitations remain accepted and unverified.
- 2026-12-13 — design-promote: flat project documentation selected under disabled subsystem decomposition; promoted product requirements and current stack from accepted implementation, migrated enduring dependency/build decisions, and retained historical architecture records. HTML assets bound and checked.
- 2026-12-13 — cleanup checkpoint 13c8bc1
- 2026-12-13 — cleanup: removed none; reverted none; verified n/a: no removals. Scout found no proven leftovers in changed code and direct consumers.
- 2026-12-13 — retro: retrospective.html written; 1 friction entry and 5 systemic proposals; non-empty branch. All proposals act on the consumer project; no upstream issue rows.
- 2026-12-13 — PR publication: adaptive authority from the user's approved sprint plan and explicit continuation with accepted verification limits; review approved, full suite and build/lint evidence recorded. Workshop release remains conditional on Common 1.7 availability.
- 2026-12-13 — PR opened: https://github.com/LordKuper/rimworld-equipmentmanager/pull/11
- 2026-12-12 — impl-test: impacted set green (18 passed, 6 skipped), 0/0 tests; manual AC-6 and AC-7 unverified
- 2026-12-13 — impl-test: full suite reused at 50eaf470 (18 passed, 6 skipped), 0/0 tests
- 2026-12-14 — sprint closure: PR #11 merged at db4376a9790085878a156b92ff4387bb48691285; archived at the start of sprint 003.
