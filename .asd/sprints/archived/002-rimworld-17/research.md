---
responsibility:
  owns: staged-design research for sprint scope
  excludes: acceptance criteria, technical design, plan, code
  delegates_to: sprint.md, decisions-log.md
---

# Research

## Requirements
- Raw scope: Update the mod for RimWorld 1.7 while preserving content and support for previous versions. Create 1.7 resources and localizations; update metadata and assembly version. Target .NET 10 and RimWorld 1.7 libraries, with Debug and Release output in 1.7/Assemblies. Check and update all dependencies and tools, including game libraries, Harmony, NuGet packages, test frameworks, analyzers and coverage, for current mutually compatible versions, licenses and actual runtime dependencies. Fix API incompatibilities; adapt tests, scripts and documentation. Verify both builds, tests, localizations and preserved older directories; run the game in isolation with required and available optional mod dependencies.
- Problem: The mod needs to support RimWorld 1.7 while retaining earlier version support.
- Actors: Mod players and maintainers.
- Functional requirements: Preserve content and localizations, adapt the mod and its dependencies to RimWorld 1.7, and retain prior supported releases.
- Constraints: Account for licensing and runtime dependency versions; keep older version directories intact.
- Success criteria: Both build configurations, tests, localizations and older directories verified; isolated game launch with required and available optional dependencies.
- User assumption: The original Simple Sidearms version works on RimWorld 1.7. Verify this assumption during the isolated launch; do not silently substitute an unofficial continuation.

## Findings
- RimWorld 1.7 uses Waylith and .NET 10; Ludeon recommends net10.0 and game references to Assembly-CSharp, UnityStubs and Waylith. Its `-mod=` argument isolates the mod list from ModsConfig.xml. Source: https://docs.google.com/document/d/e/2PACX-1vSykw5_DYaaw42nEznI9zmBZVT_Vgg2bxYq_v2XWvAsHC3QSKFuDK2OyiQ5WC9jvVRUcrjpFt7xLLF5/pub
- Harmony's published 1.7 provenance identifies Lib.Harmony 3.0.0-rc.11 and assembly version 3.0.0.0; verify the installed runtime payload before selecting the compile reference. Source: https://github.com/pardeike/HarmonyRimWorld/blob/master/Harmony-provenance.json
- LordKuper.Common publishes a 1.7 folder. Original Simple Sidearms metadata declares support through 1.6; actual installed artifact and behavior require verification, and failure of a required dependency blocks full acceptance. Sources: https://github.com/LordKuper/rimworld-common#readme and https://raw.githubusercontent.com/PeteTimesSix/SimpleSidearms/master/About/About.xml
- An unofficial Simple sidearms 1.7 continuation is published in Steam Workshop; its author reports preserving the package ID and recompiling for .NET 10. Its compatibility and licensing remain to be verified before adoption. Source: https://steamcommunity.com/sharedfiles/filedetails/?id=3852840657
- Check current test, coverage and analyzer packages as a compatible set and verify licenses. FluentAssertions 8+ has commercial-use terms, while version 7 is Apache-2.0. Sources: https://xceed.com/fluent-assertions-faq/ and https://learn.microsoft.com/en-us/dotnet/fundamentals/code-analysis/overview?tabs=net-10
- Do not redistribute game assemblies. Source: https://rimworldgame.com/eula/

## Approaches
- **Local game references**: Add a 1.7 build using installed game assemblies, retaining the existing 1.3–1.6 outputs; closest runtime parity, but requires an installed licensed game for compilation.
- **Pinned reference package**: Use RimRef for portable compilation and an installed game for runtime verification; improves portability but requires reference/runtime parity checks. Source: https://www.nuget.org/packages/Krafs.Rimworld.Ref
- **Active 1.6 and 1.7 builds**: Maintain separate build and test paths from source; enables future patches for both, but increases compatibility and test scope.
- Recommended: Local game references, consistent with the existing project setup and runtime verification requirement.
- Chosen: Local game references for 1.7. The user specified that existing builds and directories for previous game versions remain unchanged.
