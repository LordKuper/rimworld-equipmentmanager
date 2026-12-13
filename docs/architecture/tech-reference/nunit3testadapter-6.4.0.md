---
responsibility:
  owns: NUnit adapter version reference
  excludes: test strategy
  delegates_to: stack.html
---

# NUnit3TestAdapter @ 6.4.0

## Canonical source
- https://www.nuget.org/packages/NUnit3TestAdapter/6.4.0
- Last verified: 2026-12-13

## API surface used in project
- VSTest adapter: discovers and runs NUnit fixtures; target: test project; mutation: test process and results only.

## Version-specific notes
- The package supports modern .NET; validate with NUnit 5 and the chosen test SDK.

## Deprecations and breaking changes from prior version
- Verify test discovery counts and execution after the upgrade from 6.2.0.

## Project conventions
- Preserve existing fixture isolation; do not infer success from zero discovered tests.

## Known issues and workarounds
- Runtime dependencies must be resolvable in the test host.
