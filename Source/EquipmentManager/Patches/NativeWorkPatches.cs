using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using HarmonyLib;
using JetBrains.Annotations;
using LordKuper.EquipmentManager.Equipment;
using RimWorld;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Patches;

[HarmonyPatch, SuppressMessage("ReSharper", "InconsistentNaming",
     Justification = "Harmony binds original instances, results, and private fields by their reserved parameter names.")]
internal static class NativeWorkPatches
{
    [UsedImplicitly, HarmonyPatch(typeof(JobDriver), nameof(JobDriver.Cleanup)), HarmonyPostfix]
    private static void AfterCleanup(JobDriver __instance)
    {
        Guarded(__instance, static (owner, driver) => owner.WorkJobEnded(driver));
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn), nameof(Pawn.DeSpawn)), HarmonyPostfix]
    private static void AfterDespawn(Pawn __instance)
    {
        CurrentNative()?.OnWorkPawnDespawned(__instance);
    }

    [UsedImplicitly,
     HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted),
         MethodType.Setter), HarmonyPostfix]
    private static void AfterDraft(Pawn_DraftController __instance)
    {
        if (__instance.Drafted && CurrentNative() is { } owner)
        {
            try { owner.CheckWorkBeforeCombat(__instance.pawn); }
            catch (Exception exception) { owner.WorkFailure(__instance.pawn.CurJob?.def, "draft", exception); }
        }
    }

    [UsedImplicitly,
     HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.Notify_HediffChanged)),
     HarmonyPostfix]
    private static void AfterHealthChange(Pawn ___pawn)
    {
        MarkDirty(___pawn);
    }

    [UsedImplicitly, HarmonyPatch(typeof(ThingOwner), "NotifyAddedAndMergedWith"), HarmonyPostfix]
    private static void AfterInventoryMerge(ThingOwner __instance)
    {
        if (__instance.Owner is Pawn_InventoryTracker inventory) { MarkDirty(inventory.pawn); }
    }

    [UsedImplicitly, HarmonyPatch(typeof(Thing), nameof(Thing.SplitOff)), HarmonyPostfix]
    private static void AfterInventorySplit(Thing __instance, Thing __result)
    {
        if (__instance != __result &&
            __instance.holdingOwner?.Owner is Pawn_InventoryTracker inventory)
        {
            MarkDirty(inventory.pawn);
        }
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.SetPriority)),
     HarmonyPostfix]
    private static void AfterPriorityChange(Pawn ___pawn)
    {
        MarkDirty(___pawn);
    }

    [UsedImplicitly, HarmonyPatch(typeof(JobDriver), "SetupToils"), HarmonyPostfix]
    private static void AfterSetup(JobDriver __instance, List<Toil> ___toils)
    {
        var job = __instance.job;
        var tracker = __instance.pawn?.jobs;
        if (!EquipmentManagerMod.NativeWorkEnabled || __instance.ended || job?.def is not { } jobDef ||
            (Scribe.mode == LoadSaveMode.Inactive &&
                (tracker == null || tracker.curDriver != __instance || tracker.curJob != job)) ||
            (!WorkToolCatalog.IsKnown(__instance) && jobDef.GetModExtension<WorkToolContextExtension>() == null))
        {
            return;
        }
        foreach (var toil in ___toils)
        {
            var stage = toil.debugName ?? "unnamed";
            toil.preInitActions ??= [];
            toil.preInitActions.Insert(0, () => Enter(__instance, stage, false));
            if (toil.tickAction != null)
            {
                toil.preTickActions ??= [];
                toil.preTickActions.Insert(0, () => Enter(__instance, stage, true));
            }
            if (toil.tickIntervalAction != null)
            {
                toil.preTickIntervalActions ??= [];
                toil.preTickIntervalActions.Insert(0, _ => Enter(__instance, stage, true));
            }
        }
    }

    [UsedImplicitly, HarmonyPatch(typeof(JobDriver), "SetupToils"), HarmonyPrefix]
    private static void BeforeSetup(JobDriver __instance)
    {
        Guarded(__instance, static (owner, driver) => owner.BeforeWorkSetup(driver));
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob)), HarmonyPrefix]
    private static void BeforeStartingAttack(Job? newJob, Pawn ___pawn)
    {
        if (newJob?.def is not { } jobDef || jobDef != JobDefOf.AttackStatic || !EquipmentManagerMod.NativeWorkEnabled ||
            CurrentNative() is not { } owner) { return; }
        try { owner.CheckWorkBeforeAttack(___pawn); }
        catch (Exception exception) { owner.WorkFailure(jobDef, "attack start", exception); }
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.MakeRoomFor),
         [typeof(ThingWithComps)]), HarmonyPrefix]
    private static void BeforeMakeRoom(Pawn_EquipmentTracker __instance, ThingWithComps eq)
    {
        if (CurrentNative() is not { } owner) { return; }
        try { owner.BeforeManualEquip(__instance.pawn, eq); }
        catch (Exception exception) { owner.WorkFailure(__instance.pawn.CurJob?.def, "manual equip", exception); }
    }

    private static NativeWorkUsage? CurrentNative()
    {
        return Scribe.mode == LoadSaveMode.Inactive &&
            Current.Game?.GetComponent<EquipmentManagerGameComponent>()?.NativeWork is { Enabled: true } owner
            ? owner
            : null;
    }

    private static void Enter(JobDriver driver, string stage, bool recheck)
    {
        var owner = GetOwner(driver);
        if (owner == null || (recheck && !owner.ShouldRecheckWork(driver))) { return; }
        try { owner.EnterWork(driver, stage, driver.ActiveSkill); }
        catch (Exception exception) { owner.WorkFailure(driver.job?.def, stage, exception); }
    }

    private static NativeWorkUsage? GetOwner(JobDriver driver)
    {
        if (Scribe.mode != LoadSaveMode.Inactive || !EquipmentManagerMod.NativeWorkEnabled ||
            driver.pawn is not { IsColonistPlayerControlled: true } ||
            Current.Game is not { } game) { return null; }
        var component = game.GetComponent<EquipmentManagerGameComponent>();
        if (component == null) { return null; }
        _ = EquipmentManagerMod.GetEquipmentManagement(component);
        return component.NativeWork.Enabled ? component.NativeWork : null;
    }

    private static void Guarded(JobDriver driver,
        Action<NativeWorkUsage, JobDriver> operation)
    {
        if (GetOwner(driver) is not { } owner) { return; }
        try { operation(owner, driver); }
        catch (Exception exception) { owner.WorkFailure(driver.job?.def, "job boundary", exception); }
    }

    private static void MarkDirty(Pawn pawn)
    {
        CurrentNative()?.WorkInputsChanged(pawn);
    }

}
