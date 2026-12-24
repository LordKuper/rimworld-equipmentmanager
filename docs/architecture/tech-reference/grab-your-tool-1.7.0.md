---
responsibility:
  owns: Grab Your Tool! Continued 1.7.0 runtime reference for equipment coordination
  excludes: ownership design and release-verification results
  delegates_to: ../equipment-management.html
---

# Grab Your Tool! (Continued) @ 1.7.0

## Canonical source

- [1.7.0 release](https://github.com/emipa606/GrabYourTool/releases/tag/1.7.0), [toil hook](https://github.com/emipa606/GrabYourTool/blob/44b1dbc54177977a9239dc215161eaad37d88b2b/Source/CM_Grab_Your_Tool/JobDriver_TryActuallyStartNextToil.cs), and [equipment and memory tracker](https://github.com/emipa606/GrabYourTool/blob/44b1dbc54177977a9239dc215161eaad37d88b2b/Source/CM_Grab_Your_Tool/ToolMemoryTracker.cs).
- Last verified: 2026-12-24. Audited release archive SHA-256 `85cd6b7a939c7e68265b70459d5950a45f90ee3dd543f0bd84bcc5408dd870c1`.

## Runtime surface

- The `Mlie.GrabYourTool` package patches the current pawn's next-toil transition. Its work handler can physically equip a carried tool. Draft and no-work-skill cases can call `ClearMemory`, which may restore a previous item still in inventory.
- A memory getter can allocate a record. Use a proven read-only owner signal for handoff observation. The work switch and its restoration stay with GYT in a verified profile.
- For the pinned assembly, `ToolMemoryTracker.toolMemories` holds the existing pawn records. Reading the matching record's `Pawn`, `IsUsingTool` and `PreviousEquipped` members does not allocate or update a record. Revalidate the actual primary and inventory independently. The provider's `ClearMemory(Pawn)` performs its own restore if the previous weapon is still carried, then removes that record. Its direct restore has no check for a later player equip, so verify the handoff before the host replaces the active tool during a manual action.
- Validate current item identity before and after draft, manual equip, interruption, hunting, and restoration across EM, SS, and RoE profiles. These source signatures establish candidate behavior, not passing runtime evidence.
