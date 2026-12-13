---
responsibility:
  owns: NUnit 5 project reference
  excludes: test strategy and release decisions
  delegates_to: stack.html
---

# NUnit @ 5.0.0

## Canonical source
- https://www.nuget.org/packages/NUnit/
- Last verified: 2026-12-13

## API surface used in project
- Test attributes and setup/teardown: discover and isolate tests; target: attributed test methods and fixtures; mutation: user-authored setup and cleanup only.

## Version-specific notes
- NUnit 5 targets modern .NET and is MIT licensed; validate existing test discovery and behavior against the chosen adapter.

## Deprecations and breaking changes from prior version
- Verify NUnit 4 to 5 compatibility through the test suite rather than assuming old runner behavior.

## Project conventions
- Keep static-state isolation and existing assertion style.

## Known issues and workarounds
- Game types require local RimWorld assembly resolution in the test host.
