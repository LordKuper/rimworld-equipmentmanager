using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;
using RimWorld;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed class GrabYourTool
{
    internal const string PackageId = "Mlie.GrabYourTool";
    private static readonly Guid VerifiedModule = new("728fbd21-e6be-4461-a217-3373495c3bcc");
    private static GrabYourTool? _active;
    private readonly MethodInfo _clearMemory;
    private readonly FieldInfo _memories;
    private readonly FieldInfo _pawn;
    private readonly PropertyInfo _previous;
    private readonly Type _tracker;
    private readonly PropertyInfo _usingTool;
    private bool _reportedManualHandoff;
    private bool _reportedManualFailure;

    private GrabYourTool(Assembly assembly)
    {
        _tracker = assembly.GetType("CM_Grab_Your_Tool.ToolMemoryTracker", true)!;
        var memory = assembly.GetType("CM_Grab_Your_Tool.ToolMemory", true)!;
        _memories = AccessTools.DeclaredField(_tracker, "toolMemories");
        _pawn = AccessTools.DeclaredField(memory, "Pawn");
        _previous = AccessTools.DeclaredProperty(memory, "PreviousEquipped");
        _usingTool = AccessTools.DeclaredProperty(memory, "IsUsingTool");
        _clearMemory = AccessTools.DeclaredMethod(_tracker, "ClearMemory", [typeof(Pawn)]);
        if (_memories?.FieldType != typeof(List<>).MakeGenericType(memory) ||
            _pawn?.FieldType != typeof(Pawn) || _previous?.PropertyType != typeof(Thing) ||
            _usingTool?.PropertyType != typeof(bool) || _clearMemory?.ReturnType != typeof(void))
        {
            throw new MissingMemberException("Grab Your Tool! has an unexpected memory API.");
        }
        var makeRoom = AccessTools.DeclaredMethod(typeof(Pawn_EquipmentTracker),
            nameof(Pawn_EquipmentTracker.MakeRoomFor), [typeof(ThingWithComps)]);
        new Harmony(EquipmentManagerMod.ModId).Patch(makeRoom,
            new HarmonyMethod(typeof(GrabYourTool), nameof(BeforeManualEquip)));
    }

    [UsedImplicitly]
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "Harmony binds the original equipment tracker by its reserved name.")]
    private static void BeforeManualEquip(Pawn_EquipmentTracker __instance, ThingWithComps __0)
    {
        var pawn = __instance.pawn;
        if (_active is { } integration && pawn.CurJob is { playerForced: true } job &&
            job.def == JobDefOf.Equip && job.targetA.Thing == __0 && __instance.Primary != __0 &&
            __0.def.equipmentType == EquipmentType.Primary)
        {
            integration.ReleaseForManualEquip(pawn);
        }
    }

    internal static GrabYourTool? Bind(ModContentPack package)
    {
        try
        {
            var assembly = package.assemblies.loadedAssemblies.FirstOrDefault(candidate =>
                candidate.GetName().Name == "CM_Grab_Your_Tool");
            if (assembly?.ManifestModule.ModuleVersionId != VerifiedModule)
            {
                Logger.LogWarning(
                    "Grab Your Tool! is enabled with an unverified assembly. Equipment Manager primary changes and gear removals are suspended.");
                return null;
            }
            return _active = new GrabYourTool(assembly);
        }
        catch (Exception exception) when (exception is ArgumentException or FileNotFoundException
                                              or FileLoadException or InvalidOperationException
                                              or MissingMemberException or TypeLoadException
                                              or HarmonyException)
        {
            Logger.LogWarning(
                "Grab Your Tool! could not be bound. Equipment Manager primary changes and gear removals are suspended.",
                exception);
            return null;
        }
    }

    internal bool OwnsSlot(Pawn pawn)
    {
        return TryReadWork(pawn, out _, out _);
    }

    internal bool Protects(Pawn pawn, Thing item)
    {
        return TryReadWork(pawn, out _, out var previous) &&
            (item == pawn.equipment.Primary || item == previous);
    }

    private void ReleaseForManualEquip(Pawn pawn)
    {
        if (!TryReadWork(pawn, out var tracker, out var previous) || previous == null) { return; }
        var tool = pawn.equipment.Primary;
        try
        {
            _clearMemory.Invoke(tracker, [pawn]);
        }
        catch (TargetInvocationException exception)
        {
            ReportManualFailure(exception);
            return;
        }
        if (pawn.equipment.Primary != previous || !pawn.inventory.innerContainer.Contains(tool))
        {
            ReportManualFailure();
        }
        else if (!_reportedManualHandoff)
        {
            _reportedManualHandoff = true;
            Logger.LogMessage("Grab Your Tool! returned work gear before a player Equip order.");
        }
    }

    private void ReportManualFailure(Exception? exception = null)
    {
        if (_reportedManualFailure) { return; }
        _reportedManualFailure = true;
        Logger.LogWarning(
            "Grab Your Tool! could not return both exact items before a player Equip order.",
            exception);
    }

    private bool TryReadWork(Pawn pawn, out object? tracker, out Thing? previous)
    {
        tracker = null;
        previous = null;
        if (Scribe.mode != LoadSaveMode.Inactive || !pawn.Spawned || pawn.Dead ||
            pawn.equipment?.Primary is not { Destroyed: false } primary ||
            pawn.inventory?.innerContainer is not { } inventory) { return false; }
        tracker = Find.World?.GetComponent(_tracker);
        // The provider getter creates entries. Only inspect the existing pawn record.
        if (tracker == null || _memories.GetValue(tracker) is not IList records) { return false; }
        for (var index = 0; index < records.Count; index++)
        {
            var record = records[index];
            if (record == null || !ReferenceEquals(_pawn.GetValue(record), pawn)) { continue; }
            previous = (Thing?)_previous.GetValue(record);
            return _usingTool.GetValue(record) is true && (previous == null ||
                (!previous.Destroyed && previous != primary && inventory.Contains(previous)));
        }
        return false;
    }
}
