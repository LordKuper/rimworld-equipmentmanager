---
responsibility:
  owns: .NET test SDK and coverage version reference
  excludes: test strategy
  delegates_to: stack.html, commands.yaml
---

# Microsoft.NET.Test.Sdk @ 18.13.0

## Canonical source
- https://www.nuget.org/packages/Microsoft.NET.Test.Sdk/18.13.0
- https://learn.microsoft.com/en-us/visualstudio/test/customizing-code-coverage-analysis?view=visualstudio
- Last verified: 2026-12-13

## API surface used in project
- VSTest test host and associated Microsoft.CodeCoverage: target: selected solution test projects; mutation: build outputs, test results and coverage artifacts.

## Version-specific notes
- Compatible modern .NET assets are supplied; validate the exact NUnit adapter and framework set.

## Deprecations and breaking changes from prior version
- Compare discovered and executed test counts when upgrading from 18.6.0.

## Project conventions
- Keep results outside release directories; validate that coverage includes Equipment Manager source lines.

## Known issues and workarounds
- A collector present as a transitive package is not evidence that collection works; run it and inspect output.
