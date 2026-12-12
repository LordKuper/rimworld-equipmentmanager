---
responsibility:
  owns: Harmony 1.7 compile/runtime reference
  excludes: integration design and release packaging
  delegates_to: stack.html
---

# Lib.Harmony @ 3.0.0-rc.11

## Canonical source
- https://github.com/pardeike/HarmonyRimWorld/blob/master/Harmony-provenance.json
- Last verified: 2026-12-13

## API surface used in project
- `Harmony.PatchAll(Assembly)` and `AccessTools`: patch and bind game/mod methods; target: explicit assembly or named member; mutation: Harmony patches runtime methods or resolves reflection metadata.

## Version-specific notes
- Published and locally installed 1.7 `0Harmony.dll` identifies assembly version 3.0.0.0 and informational version 3.0.0.0-rc.11.

## Deprecations and breaking changes from prior version
- Validate patch signatures and binding when moving from 2.4.2; runtime mod supplies the loaded assembly.

## Project conventions
- Use compile-only references, align to the actual installed runtime payload, and do not bundle a second Harmony copy.

## Known issues and workarounds
- Prerelease versions can change: compare the installed DLL's informational version before selecting a package.
