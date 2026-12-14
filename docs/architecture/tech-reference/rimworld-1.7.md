---
responsibility:
  owns: RimWorld 1.7 platform reference
  excludes: project requirements and task plan
  delegates_to: stack.html
---

# RimWorld @ 1.7

## Canonical source
- Official modder primer: https://docs.google.com/document/d/e/2PACX-1vSykw5_DYaaw42nEznI9zmBZVT_Vgg2bxYq_v2XWvAsHC3QSKFuDK2OyiQ5WC9jvVRUcrjpFt7xLLF5/pub
- Last verified: 2026-12-14 (installed 1.7.5028 rev893 assembly metadata and IL for the slave/settings APIs below)

## API surface used in project
- `Assembly-CSharp.dll`, `UnityStubs.dll`, `Waylith.dll`: locally installed game APIs, Unity compatibility and engine, respectively; default target: installed game directory; mutation: none from referencing.
- `-mod=<packageIds>`: run with the specified mods plus Core and installed DLC; default target: selected game process; mutation: does not read or write ModsConfig.xml. Use a separate verified save-data location for isolation.
- `Mod.GetSettings<T>()`, `SettingsCategory()`, `DoSettingsWindowContents(Rect)`, `ModSettings.ExposeData()` and `Listing_Standard.CheckboxLabeled()`: settings lifecycle and checkbox UI; persisted fields use Scribe.
- `ModsConfig.IdeologyActive`, `MapPawns.SlavesOfColonySpawned`, `Pawn.IsSlaveOfColony` and `Pawn.IsColonistPlayerControlled`: DLC guard, spawned colony-slave roster, player-faction slave classification and controlled-colonist eligibility. In this build the last predicate includes secure, spawned colony slaves and excludes released, mentally disturbed, exiting or rebelling slaves; other equipment safety checks remain necessary.
- `MainTabWindow_Assign.Pawns`: in this build enumerates `PawnsFinder.AllMapsCaravansAndTravellingTransporters_Alive_FreeColonists`, excluding babies. `Pawn.IsFreeColonist` requires `IsColonist` and a null host faction; setting `GuestStatus.Slave` clears `HostFaction`, so secure colony slaves can already appear in the stock roster. Preserve vanilla roster and filtering; no roster patch is required to expose them.

## Version-specific notes
- Waylith hosts .NET 10; local game build identified during audit is 1.7.5028 rev893.

## Deprecations and breaking changes from prior version
- Build target changes from net48 to net10.0 and legacy Unity module references to UnityStubs/Waylith; old dependency signatures can still require incompatible assemblies at compile time.

## Project conventions
- Game DLLs are local compile references and are not shipped with the mod.

## Known issues and workarounds
- Legacy Simple Sidearms declares support through 1.6; inspect its actual loaded DLL and verify in the game.
