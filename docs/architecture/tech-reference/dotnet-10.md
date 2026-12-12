---
responsibility:
  owns: .NET 10 build target reference
  excludes: project-specific build commands
  delegates_to: stack.html, commands.yaml
---

# .NET @ 10

## Canonical source
- https://learn.microsoft.com/en-us/dotnet/core/whats-new/dotnet-10/overview
- https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview
- Last verified: 2026-12-13

## API surface used in project
- `net10.0`: target framework for production and tests; target: current project; mutation: changes compiled API and runtime requirements.
- SDK analyzers: build-time diagnostics; target: configured projects; mutation: none to source.
- `IncludeSourceRevisionInInformationalVersion`: controls appending the Git revision to generated informational version; target: current project assembly; mutation: generated assembly metadata. Source: https://learn.microsoft.com/en-us/dotnet/core/project-sdk/msbuild-props#includeSourceRevisionInInformationalVersion
- `EnableSourceLink`: controls generation of the source mapping embedded in symbols; disabling it for Release removes the Git revision from build output while retaining portable PDBs. Source: https://github.com/dotnet/sourcelink/blob/main/docs/README.md#enablesourcelink

## Version-specific notes
- SDK 10.0.405 is installed; SDK-bundled analyzers are an alternative to an explicit analyzer package.

## Deprecations and breaking changes from prior version
- Game 1.7 runs on CoreCLR instead of the prior Unity Mono environment; verify changed APIs and dependency references.

## Project conventions
- Preserve nullable checks and warning-clean builds; validate both Debug and Release.

## Known issues and workarounds
- Older dependency assemblies may expose incompatible Unity references; try the original dependency directly and isolate any necessary binding adaptation.
