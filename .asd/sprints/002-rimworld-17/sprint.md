---
responsibility:
  owns: sprint scope, goal, top-level acceptance criteria
  excludes: task breakdown, design decisions, code, audit findings
  delegates_to: plan.md, audit.md
---

# Sprint 002-rimworld-17

## Goal
Update Equipment Manager for RimWorld 1.7 while preserving content and support for previously shipped versions. Use local game libraries and retain the original Simple Sidearms under the working assumption that it runs on 1.7.

## Acceptance
- AC-1: Add a 1.7 content directory with the necessary resources and localizations; update mod metadata and assembly version for 1.7 while preserving the existing version directories and their shipped builds unchanged.
- AC-2: Build the 1.7 production and test projects on .NET 10 against appropriate local RimWorld 1.7 libraries; Debug and Release production output targets 1.7/Assemblies, without shipping game assemblies.
- AC-3: Inventory and evaluate every used game library, mod dependency, NuGet package, test framework, analyzer and coverage tool for the newest mutually compatible version, license and actual runtime version; update where compatible and document justified exceptions.
- AC-4: Resolve RimWorld 1.7 API and dependency incompatibilities; adapt tests, scripts and documentation while retaining mod content and behavior.
- AC-5: Verify Debug and Release builds, tests, localization integrity and unchanged previous-version directories, with results and any limitations recorded.
- AC-6: Run an isolated RimWorld 1.7 instance with all required dependencies, including the original Simple Sidearms, and test with available optional dependencies; inspect logs and exercise the mod's functionality. Report an unmet criterion if the assumed dependency or environment prevents verification.
- AC-7: Investigate and fix the reported crash when unassigned weapons are dropped during aiming, with appropriate regression verification (issue #9).
- AC-8: Investigate and fix the reported stale weapon and ammunition assignments for manually assigned loadouts, with appropriate regression verification (issue #2).
- AC-9: Investigate and fix the reported trait-selection display problem, with appropriate regression verification (issue #1).

## Out of scope
- Rebuilding or changing the shipped builds in previous-version directories.
- Replacing the original Simple Sidearms with an unofficial continuation without a separate decision.
