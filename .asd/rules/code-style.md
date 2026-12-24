# Code Style

Dev and Tester follow these rules in `test-design`, `impl` and `impl-test`. Verify them at `impl-review`. Write code in English.

## 1. Engineering Principles

Avoid hidden coupling and global state. Apply both `review-policy.md` checklists (over-engineering, structure/cohesion) and both `artifact-layout.md` iron rules (SSoT, documentation economy).

## 2. Naming

Use one name per concept. Follow language casing, use predicates for booleans and abbreviate only established domain terms. No type prefixes.

## 3. Scope Discipline

Trace every change to the task. Match surrounding style. Remove only code and dependencies introduced by your change.

## 4. Functions and Modules

Use explicit inputs and keep responsibilities local.

## 5. Root Cause Over Patch

- Fix root causes. No temporary workarounds or masked failures.
- Never disable, skip or downgrade a check (lint rule, type check, test, validator) or add an inline suppression to make a change pass. Exception: one path and one rule with a reason, returned as `QUESTION` under the quality-waiver hard gate (`checkpoints.md` "Gate policy").

## 6. Error Handling

- Propagate or handle errors. Empty catches are forbidden.
- Validate input at system boundaries; reject bad state early.
- Errors carry context (what failed, with which inputs).
- Do not use errors/exceptions as control flow for expected cases.

## 7. Comments and Documentation

- Keep function bodies comment-free except registered `// TODO(sprint-<NNN-slug>): <reason>` markers.
- Document every public or exported type and member, including public members of internal types. Use native doc comments to state each type's purpose without repeating member docs and each member's purpose without detailing implementation. Document internal code where names cannot convey intent. Inherit matching base contracts. Keep docs current and state each fact once per `artifact-layout.md` "Documentation economy".
- Remove commented-out and dead code.

## 8. References to Project Documents

Exclude document references, quotes and paraphrases from code, comments and strings. Use standalone rationale. Exceptions: tracked `TODO` references and an `AC-N` identifier in a test name or path per `sprint-lifecycle.md` "Impacted test set".

## 9. Types and Contracts

- Explicit types at boundaries. Untyped escape hatches (`any` and equivalents) only with written justification.
- Make illegal states unrepresentable where the language makes it cheap.
- Honor declared API and interface contracts exactly.

## 10. State

- Prefer immutable, local data. No shared mutable state without explicit synchronization.
- No hidden side effects in functions that look pure.
- Keep variable scope and lifetime minimal.

## 11. Determinism

Keep core logic deterministic unless the task requires otherwise. Isolate intentional nondeterminism and test deterministic behavior separately.

## 12. No Hardcoded Values

- Tuning/configuration values live in external config files, not code.
- UI visual values (color, typography, spacing, radii) bind to design tokens. No raw hex, px, or pt in UI code.

## 13. Dependencies

- A new third-party dependency follows `checkpoints.md` decision policy before use; retain trust-boundary and compatibility checks.
- Prefer the standard library. Pin dependency versions.

## 14. External API Verification

Verify external signatures and behavior against the pinned version's documentation before use.

## 15. Security

- No secrets in code, logs, or commits.
- Validate and sanitize all external input.
- Use parameterized queries/APIs; never build SQL, shell, or other commands by string concatenation.
- Least privilege for every credential, token, access scope.

## 16. Logging

- Logs are structured and carry context.
- Never log secrets or PII.
- Meaningful log levels: error (failures), warn (recoverable anomalies), info (state changes), debug (detail).

## 17. Tests

Tester owns test design and changes. Use `test-design` for selective early checks and `impl-test` for verification against implemented behavior and remaining coverage. In `impl`, only `asd-tester` handles a plan-declared `Test-only` Task (`sprint-lifecycle.md` "Plan file format").

- Cover every acceptance criterion with the cheapest reliable check for its material risk: static/architecture → focused unit or property → component or boundary contract → essential e2e journey. Verify observable behavior. Derive expected results from accepted requirements, contracts, UX or established behavior within scope. Cite the source when changing asserted values, matchers or snapshots, and inspect snapshot diffs against that source. Deriving an expected result from the production path under test cannot establish its correctness. For review scope selection, exercise applicable path cases with the Git-generated file list passed to manifest generation.
- **Hypothetical-risk criterion — single home, governs both authoring and pruning:** require a material risk on the change surface evidenced by actual behavior, a named failure mode or a stated requirement. Hypothetical, already-covered or coverage-only checks are ineligible additions and removal candidates. Prefer repairing a brittle or costly test when it owns distinct risk coverage. Before pruning, identify that risk and show an existing or replacement check catches it, or cite the accepted decision retiring it. Record the reason and any survivor's scenario in `test-plan.md`. Coverage numbers help locate gaps and do not gate or set a quota.
- **Admission:** record `Gap proof` in `Added tests`, or in the `red` row of `Early test evidence` for a test-design addition or extension. Show that existing tests of the unit pass against the same defect or that a search found no test of the unit. With no qualifying gap, record `none` and why in `test-plan.md` (cite any existing test that fails on the defect). Extend the existing test for its contract. Add a function only for an unowned contract.
- Every fixed behaviour defect reproducible by running code leaves a regression test proven against the pre-fix behavior (fail-first run recorded) or an equivalent targeted mutation. A fix to prose, a rule or a document adds a test only when it changes a token a machine parses. The record names the exact command, its non-zero exit code and the runner-reported name of the failing test; a mutation proof records the same for the mutated run. A bare claim ("proved", "fails without the fix") is no proof. A mutation made to prove fail-first is restored before the agent's next tool call. A mutation left on disk is a defect regardless of what the suite reports.
- A sprint adding or changing a deterministic check (a `commands.yaml` command, lint rule, validator) records one run with a seeded violation exiting non-zero, in that record shape, the violation restored as above.
- Deterministic: no `sleep`, wall-clock timing, random seeds, or execution-order reliance.
- Isolate shared state and external effects. Prefer real dependencies when practical for integration coverage, for example temporary files, a per-run seeded database or a controlled loopback service. Control inputs and state, apply bounded timeouts, clean up owned resources and keep parallel runs independent. Use a faithful fake when a real boundary is impractical and a mock for a specific interaction or failure that other checks cannot exercise reliably. Keep routine suites off live external systems, production data and credentials.
- No hardcoded test data: build fixtures from named constants or factories (exception: boundary-value tests where the literal is the point).
- Derive a test or rule's named set from its source when available.
- A content-contract test pins only a changed machine-parsed token. Each added assert gets one representative mutation that must fail. A changed rule's mutation restores the superseded text or removes the new clause while preserving its citation. The entry gets one rewording of the same asserted prose that must pass. Run only the asserting test for each control/mutation using `--filter <substring>` in ASD. Record the matched count and `runs: <n>` in the `Regression proof` cell of `test-plan.md` "Added tests". Count the control in its first content-contract row.
- Test files named `<system>_<feature>_test.<ext>`; test functions `test_<scenario>_<expected>`.
- Name a one-sprint sweep or migration test `temporary(<NNN>): …` with the sprint number. Remove it in a later sprint's prune pass.
- A test mutating global/static state saves and restores it in setup/teardown.
- Structure each test as Arrange — Act — Assert.

## 18. Concurrency

- No data races. Document thread-safety of every shared component.
- Every blocking I/O call has a timeout.
- Keep main/UI threads free: offload CPU-heavy and I/O-bound work. No `sleep`, busy-wait, or synchronous locks on the main/UI thread.

## 19. Formatting

- Follow the project formatter/linter and file style.
- Preserve line endings. Match actual EOL in scripted edits and check diff size before staging.
- Build and lint must pass before any commit; the impacted test set (`sprint-lifecycle.md` "Impacted test set") gates `impl-test`, not each commit — the full suite runs once, at the end of `impl-review`.
- Configure pre-commit lint as `git diff --cached --check` and exempt generated review diff files (`.asd/sprints/**/reviews/**/*.diff`), e.g. via the `-whitespace` gitattribute. `git diff --check` checks unstaged edits alone. Use `git diff --check HEAD` only when the worktree holds exclusively the staged change.

## 20. Per-Language Rules

Language- and stack-specific rules are added below as the project stack is fixed. Empty until then.
