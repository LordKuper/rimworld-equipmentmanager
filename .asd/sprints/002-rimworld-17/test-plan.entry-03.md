# Test plan evidence — entry 3

## Risk → check decisions

| Change | Material risk | Chosen check | Decision | Reason |
|---|---|---|---|---|
| AC-5: Release artifact verification | A bookkeeping commit can alter the tracked DLL through assembly version metadata or Source Link | static | none | The build-only delta does not change gameplay. Compare rebuilt DLL hashes across real Git revisions with identical production sources, and verify that the Release test build leaves the tracked DLL unchanged. NUnit does not exercise Git-dependent MSBuild metadata. |

## Removed tests

| Test | Reason | In change scope |
|---|---|---|

## Added tests

| Test | Gap proof | Regression proof |
|---|---|---|
