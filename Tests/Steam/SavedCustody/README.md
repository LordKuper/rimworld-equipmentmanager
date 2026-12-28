# Saved work custody Steam fixture

Run this opt-in test from a Windows checkout with Steam running and RimWorld closed. It needs Node.js, the .NET 10 SDK and the pinned RimWorld `1.7.5041 rev1065` Steam installation. Install Equipment Manager in `RimWorld/Mods/rimworld-equipmentmanager` and pass the expected SHA-256 of its `1.7/Assemblies/LordKuper.EquipmentManager.dll`.

Subscribe to Harmony (Workshop `2009463077`) and LordKuper.Common (Workshop `3531352422`) in the same Steam library as RimWorld. A local `RimWorld/Mods/rimworld-common` installation is also supported. The runner checks both file and loaded DLL hashes against these pins.

| DLL | SHA-256 |
|---|---|
| `0Harmony.dll` | `14f05294c3d35ea3e45b15e73de5ada2e5ffe61c6a867dcefd07dadcea517981` |
| `LordKuper.Common.dll` | `8fff38f920b7ce2349c22dc080c13aec7a57813500988d8082d70ad254d623c5` |

Set `RIMWORLD_DIR` to the RimWorld installation directory and `STEAM_EXE` to the full path of `steam.exe`. Then run each case sequentially with a fresh run identifier.

```powershell
node Tests/Steam/SavedCustody/run.mjs <expected-dll-sha256> missing <run-id>
node Tests/Steam/SavedCustody/run.mjs <expected-dll-sha256> invalid <run-id>
node Tests/Steam/SavedCustody/run.mjs <expected-dll-sha256> opportunistic <run-id>
node Tests/Steam/SavedCustody/run.mjs <expected-dll-sha256> suspended <run-id>
```

The runner builds against the installed package and stages only the fixture mod under `RimWorld/Mods/EquipmentManager-SavedCustodyFixture`. `EquipmentManager.Tests.dll` uses the project's existing friend assembly name to set up a deterministic pawn loadout. The mod activates only with the explicit fixture argument and an opt-in marker in its save-data directory. Each run generates its own config, build, save, result and copied Steam game log under `.asd/tmp/saved-custody/profile-<mode>-<run-id>/`. The runner reads Steam's game log to identify and close only the process it started. The Equipment Manager DLL and the normal player config and saves stay untouched.

| Case | Expected observation |
|---|---|
| `missing` | The save has no `nativeWork` node. The same loaded job retains the exact rifle and issues zero equipment adds through its later toil. After a neutral wait, a distinct eligible job equips the exact carried mining tool. |
| `invalid` | The save starts with a genuine plant-tool swap and changes only the serialized exact tool reference to the carried mining tool. The same loaded job retains the exact plant tool, keeps the rifle and mining tool carried, and issues zero equipment adds through its later toil. After a neutral wait, a distinct eligible job equips the exact carried mining tool. |
| `opportunistic` | `StartJob` takes its actual queue branch using a deterministic temporary prefix for the fixture's exact `Mine`. That Mine has a nonnegative `startTick` and zero live setups before save. It is still queued after load and first equips the exact carried tool for its first mining read. |
| `suspended` | A real `Mine` reaches its first mining read with the exact tool before suspension puts that same job back on the queue. The save records the exact suspended job ID. After load, the resumed Mine's first mining read retains the saved primary without equipment adds. |

Exit `0` means the case passed. Exit `1` means the expected regression was observed. Exit `2` means a prerequisite, runner or fixture failure prevented a verdict. Read `saved-custody.json` and `saved-custody.log` in the run's profile for the exact build, job IDs, item custody and write observations.
