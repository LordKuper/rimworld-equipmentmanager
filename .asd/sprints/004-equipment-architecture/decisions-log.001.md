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

- 2026-12-24 — Standard workflow explicitly selected by the user. Source requirements supplied in the attached Equipment Manager architecture and compatibility brief.

- 2026-12-24 — The user selected provider resolution by capability and RimWorld 1.7 for the new architecture. Preserve existing RimWorld 1.3–1.6 builds and behavior. See research.md.

- 2026-12-24 — Draft scope has AC-1–AC-12. Review cost for each new criterion is 0 iterations (lower bound) and 0 fix rounds. The sprint adds no new interface requirement, so the proposed mockup format is none. Revisit UI scope if diagnostics require a new player-facing surface.
- 2026-12-24 — Intake checked against `de13455`. The project has no open issues or pull requests and no recorded stubs. Sprint 002's five deferred proposals were rechecked. P-1 has no standing signature-verification rule in custom-coding-rules.md. P-2 has no standing game localization check. P-3's original defect was fixed and two actual revisions rebuilt identically in sprint 002 (test-plan.md, release reproducibility); the preventive check remains unadopted. P-4 has historical runs but no reusable baseline for the six new test configurations. P-5 has individual build and runtime evidence without a standing combined evidence check. The proposed homes are custom-coding-rules.md for P-1 and the reliability checklist for P-2 through P-5. Dispositions await the user's scope decision.

- 2026-12-24 — The user accepted AC-1–AC-12 in one sprint. Retro intake: P-1–P-3 rejected; P-4 and P-5 included as project checklist items CL-1 and CL-2. Advance to audit.

- 2026-12-24 — Audit advanced under the adaptive gate. Verified the baseline source and installed host, Release tests (39 passed, six existing skips), RoE candidate types, official GYT package and preserved legacy artifacts. Design must address the recorded runtime, ownership and performance gaps before claiming full compatibility.

- 2026-12-24 — design/prd.html § User stories locked (explicit user acceptance).

- 2026-12-24 — design/prd.html § Acceptance criteria locked (explicit user acceptance).

- 2026-12-24 — design/prd.html accepted in full by the user. Proceed to ADR design.

- 2026-12-24 — design/adr.html § ADR-1 — Equipment boundaries and provider binding locked (explicit user acceptance).

- 2026-12-24 — design/adr.html § ADR-2 — Equipment ownership and provider handoffs locked (explicit user acceptance).

- 2026-12-24 — design/adr.html § ADR-3 — Work context and the tool lifecycle locked (explicit user acceptance).

- 2026-12-24 — design/adr.html § ADR-4 — Save compatibility, packaging, and release evidence locked (explicit user acceptance).

- 2026-12-24 — design/adr.html accepted in full by the user. PRD and four ADRs advance to design review.

- 2026-12-24 — Design review iter-01 CONCERNS. Addressed findings 1–8: RoE pre-implementation verification, empty-slot restore, player override lifetime, rule-score mapping, cleanup preference, native performance workload, evidence ownership, and HTML shell. Resubmit the revised drafts for independent review.

- 2026-12-24 — Design review iter-02 CONCERNS. Findings 1–3 addressed: authorized removal with an empty target role, RoE evidence for indistinguishable item definitions with distinct identities, and retained return intent when inventory capacity temporarily blocks restoration.

- 2026-12-24 — Design review iter-03 CONCERNS. Findings 1–3 addressed: explicit role-clear intent, differential RoE instance test, and pending return recovery across saves after the job ends.

- 2026-12-24 — Design review iter-04 CONCERNS. Findings 1–2 addressed: preserve manual overrides after reload, and return gear from an expired but still-owned work context.

- 2026-12-24 — Design review iter-05 APPROVE. Prior findings were addressed, shared HTML assets rechecked, and Combined coverage validated. External review disabled in project config. Adaptive green handoff to design-promote.

- 2026-12-24 — The user authorized docs/architecture/equipment-management.html as the permanent home for the approved equipment architecture. Product requirements and stack link to it.

- 2026-12-24 — Promoted the reviewed design into docs/architecture/equipment-management.html and the player requirements. Linked the existing stack reference, kept its current-versus-target dependency distinction, and verified local HTML assets and links. Advance to plan.

- 2026-12-24 — plan.md § Overview locked (explicit user acceptance).

- 2026-12-24 — `.asd/sprints/004-equipment-architecture/plan.md` accepted in full by the user. The six ordered Tasks, dependencies, and sprint-specific Definition of Done advance to test-design.

- 2026-12-24 — route test-design round 1: standard, dispatch HEAD 190ce74fd0da29cd0f8ca4278a8cf27d5d72d547

- 2026-12-24 — Test-design round 1 verified against accepted plan `1fc6620`: 22 risk/check rows, one committed early test reproduced on the production baseline, four existing checks retained and 17 checks deferred with explicit oracles. Production and shipped artifacts are unchanged. Implementation preflight is blocked on CL-1: the 1.7 host reports missing base assets even with only Core and official DLC, so the playable fixture and performance baselines are pending. Record the observations in test-plan.md and request authorization before Steam modifies the installed game through file verification.
