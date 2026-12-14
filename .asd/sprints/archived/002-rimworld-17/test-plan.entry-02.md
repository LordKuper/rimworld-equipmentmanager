# Test plan evidence — entry 2

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| AC-9: selected trait row | An entire label fits the menu but shrinks to an unreadable size in the configured row | e2e | keep | Reload the existing test colony and inspect the saved four-degree trait in the live dialog. The changed code is RimWorld UI drawing and layout, which requires the game runtime. |
| AC-5: Release artifact verification | A bookkeeping commit alters the next tracked DLL despite identical production sources | static | keep | Evaluate the .NET SDK assembly informational version target with two revisions on one source tree. Verify the Release DLL used by the game using SHA-256. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
