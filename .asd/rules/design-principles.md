# Design Principles

Apply in design, design-review and design-promote. Verify in impl-review.

## 1. Evidence over Speculation

Validate the user-facing need. An ADR for a new system, layer or module cites concrete usage evidence.

## 2. KISS — Simple Core

Apply `core.md` "Simplicity Default".

## 3. Separation of Concerns

Give natural layers their own modules and ADR contracts. Cross-layer calls use those contracts.

## 4. Loose Coupling / High Cohesion

Group what changes together. Keep replacement effects within the module contract.

## 5. Single Source of Truth

Apply `artifact-layout.md` "Single Source of Truth (iron rule)" to config, schemas and constants.

## 6. Fail Fast on Load

Validate content, data and config at load. Stop on invalid state before any save or silent fallback.

## 7. Observability by Design

Long-lived components ship structured contextual logs, metric counters, traces, health/readiness and inspectable state.

## 8. Backward Compatibility

Version persisted formats, public APIs and wire protocols. Prefer additive changes. Per `config.backward_compat` (`strict` | `migration` | `none`), require an ADR, migration plan and version bump for a breaking change. Provide a migration path for any affected user data and integrations.

## 9. Evolutionary Architecture

Each ADR records reversibility (easy / moderate / hard) and a re-evaluation trigger.

## 10. Over-Engineering & Structure Smells

Apply both `review-policy.md` checklists (over-engineering, structure/cohesion) when drafting ADRs.

## 11. Research Current Best Practices

Verify current best practices for new decisions and reuse applicable evidence. Delegate options to `asd-researcher` with `write_scope: []`, `question`, `mode`, `language` and `inputs.source_paths` (`agent-protocol.md` "Dispatch payload"). Pass accepted research and scope by path. Standalone work uses the skill's phase key and `sprint: null` when applicable. The orchestrator validates and cites the return and owns the drafts and gates. Present material alternatives per `core.md` "Request user decision".

Resume recorded findings or decisions. Before a validated return, interruption retries with a fresh agent and the same inputs under host quota/stall rules. Terminal `FAILED`, `ABORT` or second interruption blocks the dependent step. Report cause and recovery via `agent-protocol.md` "Relay" or the skill's failure path. Scope step 2 handles unavailable web research.

## See also

- `core.md` — Simplicity Default, Complication Approval, QODDA
- `artifact-layout.md` — SSoT iron rule, document responsibility
- `review-policy.md` — over-engineering checklist, structure/cohesion checklist, severity floor
- `external-review.md` — Codex prompts encode several of these as checks
