---
responsibility:
  owns: RimWorld 1.7 platform reference
  excludes: project requirements and task plan
  delegates_to: stack.html
---

# RimWorld @ 1.7

## Canonical source
- Official modder primer: https://docs.google.com/document/d/e/2PACX-1vSykw5_DYaaw42nEznI9zmBZVT_Vgg2bxYq_v2XWvAsHC3QSKFuDK2OyiQ5WC9jvVRUcrjpFt7xLLF5/pub
- Last verified: 2026-12-14 (installed 1.7.5028 rev893 assembly metadata and IL for pawn eligibility and the Assign roster)
- Equipment lifecycle and metadata checked on installed 1.7.5041 rev1065 on 2026-12-24. This is a separate fixture from the earlier pawn eligibility verification.

## API surface used in project
- `Assembly-CSharp.dll`, `UnityStubs.dll`, `Waylith.dll`: locally installed game APIs, Unity compatibility and engine, respectively; default target: installed game directory; mutation: none from referencing.
- `-mod=<packageIds>`: run with the specified mods plus Core and installed DLC; default target: selected game process; mutation: does not read or write ModsConfig.xml. Use a separate verified save-data location for isolation.
- `LoadedModManager.RunningModsListForReading` and `ModContentPack.assemblies.loadedAssemblies` enumerate active packages and their loaded assemblies in the current process. Inspect only the enabled package being bound. The enumeration does not change mod state.
- `ModMetaDataInternal.InitVersionedData` replaces the effective dependency list with the selected versioned list on the installed 1.7.5041 host. Verify parsed lists against the original package on legacy hosts where available.
- `JobDriver.SetupToils`, `TryActuallyStartNextToil`, toil pre-init and finish actions, and `JobDriver.Cleanup` target a specific pawn's current job and toil. Setup also runs during load reconstruction. Attaching callbacks mutates the toil, while equipping changes the pawn and is limited to verified live hooks. Validate the first game read and final outcome for each affected effect.
- On 1.7.5041 rev1065, `Pawn_JobTracker.StartJob` sets `Job.startTick` before it may queue the original job behind an opportunistic prefix. In that case the original driver's `Notify_Starting` and `SetupToils` have yet to run. `SuspendCurrentJob` also queues a job before cleaning up its driver. A saved queue entry retains the job and its timestamp without retaining its prior driver, so a timestamp alone cannot establish that the job began live work.
- `JobDriver.CurToilIndex` starts at `-1`, advances before the first live pre-init and remains available through `Cleanup`. `JobQueue.Contains(Job)` compares the exact job without altering the queue. Together they identify an already-started job while the host suspends it.
- `StatWorker.GetValueUnfinalized`, `StatOffsetFromGear` and `FinalizeValue` describe the installed contribution and post-processing stages. Their inputs are the specific stat request and gear. Use them as evidence for validated read-only projections, keeping candidate comparison outside the live equipment and game stat caches.
- `QualityUtility.GenerateQualityCreatedByPawn(Pawn, SkillDef, bool)` uses skill, creativity inspiration and the active Ideology role's production-quality offset. Vanilla product creation and construction use this helper. The helper has no gear stat read. A mod that adds equipment-sensitive quality needs an explicit estimator for its own calculation. Pawn work stats can read health-derived capacities, while `PawnCapacityUtility` itself derives capacity from the pawn's body and health.
- `JobDriver_Mine.ResetTicksToPickHit` reads `MiningSpeed` in the mining toil, after the approach toil. It rounds `100 / speed` to the next hit interval. Evaluate equipment before the first mining tick and compare the resulting interval when considering a swap.
- `ModMetaDataInternal.InitVersionedData` applies matching entries from `descriptionsByVersion`, `modDependenciesByVersion`, and `loadAfterByVersion` to the effective metadata. Each applicable versioned list replaces its base list. Include all required entries when using a RimWorld 1.7 override and preserve the base fields used by earlier hosts.
- `Pawn_EquipmentTracker.TryTransferEquipmentToContainer`, `AddEquipment`, and `ThingOwner.TryTransferToContainer` target explicit items and holders and can change custody and publish notifications. Confirm resulting slot, identity, and holder after the operation.
- On the installed build, `Thing.SplitOff` returns the original instance when taking the entire stack and removes it from the map or its former holder. A partial split creates a separate piece. Keep the requested quantity explicit and verify the resulting holder. `Pawn.Reserve` and `Pawn.HasReserved` associate a target with a specific job. Check live eligibility and custody at the transfer even if the request has a reservation.
- On 1.7.5041 rev1065, `MassUtility.FreeSpace` returns capacity minus worn, equipped and carried mass, clamped to zero. `MassUtility.WillBeOverEncumberedAfterPickingUp` compares that free space with the item's mass multiplied by the requested count. Both are read-only. Reuse free space within a primary candidate sweep and read it again before queueing and transferring the selected item.
- `Scribe_References.Look` reads and writes load IDs for explicit save references, resolving them later in the host load process. Resolve references to existing items without recreating them. Equipment moves require a separate revalidation in the live game.
- `ModsConfig.IdeologyActive`, `MapPawns.SlavesOfColonySpawned`, `Pawn.IsSlaveOfColony` and `Pawn.IsColonistPlayerControlled`: DLC guard, spawned colony-slave roster, player-faction slave classification and controlled-colonist eligibility. In this build the last predicate includes secure, spawned colony slaves and excludes released, mentally disturbed, exiting or rebelling slaves; other equipment safety checks remain necessary.
- `MainTabWindow_Assign.Pawns` enumerates `PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists` in this build and excludes babies. `Pawn.IsFreeColonist` requires `IsColonist` and a null host faction. Setting `GuestStatus.Slave` clears `HostFaction`, so secure colony slaves can appear in the stock roster. Use explicit slave status when evaluating a loadout's pawn category.

## Version-specific notes
- Waylith hosts .NET 10; local game build identified during audit is 1.7.5028 rev893.

## Deprecations and breaking changes from prior version
- Build target changes from net48 to net10.0 and legacy Unity module references to UnityStubs/Waylith; old dependency signatures can still require incompatible assemblies at compile time.

## Project conventions
- Game DLLs are local compile references and are not shipped with the mod.

## Known issues and workarounds
- Legacy Simple Sidearms declares support through 1.6; inspect its actual loaded DLL and verify in the game.
