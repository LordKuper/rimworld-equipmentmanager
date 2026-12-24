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
