using System;
using System.Collections.Generic;
using HarmonyLib;
using JetBrains.Annotations;
using LordKuper.EquipmentManager.Equipment;
using RimWorld;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Patches;

[HarmonyPatch]
internal static class NativeWorkPatches
{
    [UsedImplicitly, HarmonyPatch(typeof(JobDriver), nameof(JobDriver.Cleanup)), HarmonyPostfix]
    private static void AfterCleanup([HarmonyArgument("__instance")] JobDriver instance)
    {
        Guarded(instance, static (owner, driver) => owner.WorkJobEnded(driver));
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn), nameof(Pawn.DeSpawn)), HarmonyPostfix]
    private static void AfterDespawn([HarmonyArgument("__instance")] Pawn pawn)
    {
        CurrentNative()?.OnWorkPawnDespawned(pawn);
    }

    [UsedImplicitly,
     HarmonyPatch(typeof(Pawn_DraftController), nameof(Pawn_DraftController.Drafted),
         MethodType.Setter), HarmonyPostfix]
    private static void AfterDraft([HarmonyArgument("__instance")] Pawn_DraftController controller)
    {
        if (controller.Drafted && CurrentNative() is { } owner)
        {
            try { owner.CheckWorkBeforeCombat(controller.pawn); }
            catch (Exception exception) { owner.WorkFailure(controller.pawn.CurJob?.def, "draft", exception); }
        }
    }

    [UsedImplicitly,
     HarmonyPatch(typeof(Pawn_HealthTracker), nameof(Pawn_HealthTracker.Notify_HediffChanged)),
     HarmonyPostfix]
    private static void AfterHealthChange([HarmonyArgument("___pawn")] Pawn pawn)
    {
        MarkDirty(pawn);
    }

    [UsedImplicitly, HarmonyPatch(typeof(ThingOwner), "NotifyAddedAndMergedWith"), HarmonyPostfix]
    private static void AfterInventoryMerge([HarmonyArgument("__instance")] ThingOwner container)
    {
        if (container.Owner is Pawn_InventoryTracker inventory) { MarkDirty(inventory.pawn); }
    }

    [UsedImplicitly, HarmonyPatch(typeof(Thing), nameof(Thing.SplitOff)), HarmonyPostfix]
    private static void AfterInventorySplit([HarmonyArgument("__instance")] Thing item,
        [HarmonyArgument("__result")] Thing result)
    {
        if (item != result && item.holdingOwner?.Owner is Pawn_InventoryTracker inventory)
        {
            MarkDirty(inventory.pawn);
        }
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn_WorkSettings), nameof(Pawn_WorkSettings.SetPriority)),
     HarmonyPostfix]
    private static void AfterPriorityChange([HarmonyArgument("___pawn")] Pawn pawn)
    {
        MarkDirty(pawn);
    }

    [UsedImplicitly, HarmonyPatch(typeof(JobDriver), "SetupToils"), HarmonyPostfix]
    private static void AfterSetup([HarmonyArgument("__instance")] JobDriver driver,
        [HarmonyArgument("___toils")] List<Toil> toils)
    {
        var job = driver.job;
        var tracker = driver.pawn?.jobs;
        if (!EquipmentManagerMod.NativeWorkEnabled || driver.ended || job?.def is not { } jobDef ||
            (Scribe.mode == LoadSaveMode.Inactive &&
                (tracker == null || tracker.curDriver != driver || tracker.curJob != job)) ||
            (!WorkToolCatalog.IsKnown(driver) && jobDef.GetModExtension<WorkToolContextExtension>() == null))
        {
            return;
        }
        foreach (var toil in toils)
        {
            var stage = toil.debugName ?? "unnamed";
            toil.preInitActions ??= [];
            toil.preInitActions.Insert(0, () => Enter(driver, stage, false));
            if (toil.tickAction != null)
            {
                toil.preTickActions ??= [];
                toil.preTickActions.Insert(0, () => Enter(driver, stage, true));
            }
            if (toil.tickIntervalAction != null)
            {
                toil.preTickIntervalActions ??= [];
                toil.preTickIntervalActions.Insert(0, _ => Enter(driver, stage, true));
            }
        }
    }

    [UsedImplicitly, HarmonyPatch(typeof(JobDriver), "SetupToils"), HarmonyPrefix]
    private static void BeforeSetup([HarmonyArgument("__instance")] JobDriver instance)
    {
        Guarded(instance, static (owner, driver) => owner.BeforeWorkSetup(driver));
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.StartJob)), HarmonyPrefix]
    private static void BeforeStartingAttack(Job? newJob, [HarmonyArgument("___pawn")] Pawn pawn)
    {
        if (newJob?.def is not { } jobDef || jobDef != JobDefOf.AttackStatic || !EquipmentManagerMod.NativeWorkEnabled ||
            CurrentNative() is not { } owner) { return; }
        try { owner.CheckWorkBeforeAttack(pawn); }
        catch (Exception exception) { owner.WorkFailure(jobDef, "attack start", exception); }
    }

    [UsedImplicitly, HarmonyPatch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.MakeRoomFor),
         [typeof(ThingWithComps)]), HarmonyPrefix]
    private static void BeforeMakeRoom([HarmonyArgument("__instance")] Pawn_EquipmentTracker equipment,
        ThingWithComps eq)
    {
        if (CurrentNative() is not { } owner) { return; }
        try { owner.BeforeManualEquip(equipment.pawn, eq); }
        catch (Exception exception) { owner.WorkFailure(equipment.pawn.CurJob?.def, "manual equip", exception); }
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
