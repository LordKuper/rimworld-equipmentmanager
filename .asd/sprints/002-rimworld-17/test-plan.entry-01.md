# Test plan evidence — entry 1

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| AC-1, AC-5: versioned content | Legacy content or localization overwritten | static | keep | Compare old trees to the base and verify copied XML hashes and unique translation keys. |
| AC-2–AC-5: .NET 10, tools, assemblies | Discovery drops tests, resolver cannot load game types, or coverage is empty | component | keep | Whole existing suite before and after the package update plus Cobertura module evidence and build checks. |
| AC-6: runtime dependencies | Legacy Simple Sidearms or local Common fails to load or equip | e2e | keep | Isolated required-only and available-optional runs verify the actual host and mods. |
| AC-7: equipment during aiming | An active verb can lose its weapon during a scheduled update | e2e | none | Existing tests lack a game-owned pawn, verb and timed pass. Testing a private predicate alone would miss the scheduled removal path. |
| AC-8: manual assignment and shared ammunition | A stale assignment or duplicate stack key prevents equipment updates | e2e | none | Existing tests cover the ammunition setting but lack a live pawn, map reservations and Combat Extended. The original unconditional reset is already present. |
| AC-9: trait display | A trait renders as an internal ID or omits localized degrees | e2e | none | The live menu and configured row are the observable contract. A private formatter-only assertion would miss whether those controls use its labels. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
