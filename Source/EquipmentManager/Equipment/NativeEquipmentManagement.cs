using System;
using System.Collections.Generic;
using System.Linq;
using LordKuper.Common;
using RimWorld;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed partial class NativeEquipmentManagement(
    EquipmentManagerGameComponent game,
    bool canChangeEquipmentSlot,
    RulesOfEngagement? roe = null,
    GrabYourTool? gyt = null,
    SimpleSidearmsManagement? sidearms = null) : IEquipmentManagement
{
    private readonly Dictionary<Pawn, PawnGear> _pawns = new();

    private readonly JobDef? _pickupJob =
        DefDatabase<JobDef>.GetNamedSilentFail("LordKuper_EMAcquireGear");
    private bool _reportedSidearmsIdle;

    private bool CanChangeManagedPrimary =>
        canChangeEquipmentSlot && (gyt == null || roe?.AllowsGytHandoff != false);

    private bool CanSupplyTool =>
        sidearms?.GytHandoffAvailable != false && (gyt == null || roe?.AllowsGytHandoff != false);

    internal bool PickupAvailable => _pickupJob != null;

    /// <inheritdoc />
    public bool CanCarry(Pawn pawn, Thing item)
    {
        return pawn.inventory.innerContainer.CanAcceptAnyOf(item, false) &&
            !MassUtility.WillBeOverEncumberedAfterPickingUp(pawn, item, 1) &&
            sidearms?.CanCarry(pawn, item) != false;
    }

    /// <inheritdoc />
    public bool CanEquip(Pawn pawn, Thing item, EquipmentRole role)
    {
        return IsEquipment(item) && EquipmentUtility.CanEquip(item, pawn) &&
            roe?.AllowsGear(pawn, item, role) != false &&
            (role != EquipmentRole.Tool || (CanSupplyTool &&
                (gyt == null || roe?.AllowsWorkTool(pawn, (ThingWithComps)item) != false))) &&
            (!item.Spawned || CanAccessStock(pawn, item, 1, 1));
    }

    /// <inheritdoc />
    public void DropAmmo(Pawn pawn, ThingDef definition, int quantity)
    {
        if (CanAct(pawn) && roe?.AllowsAmmo(pawn, definition) != false)
        {
            pawn.inventory.DropCount(definition, quantity, unforbid: true);
        }
    }

    /// <inheritdoc />
    public IEnumerable<Thing> GetCarriedEquipment(Pawn pawn)
    {
        if (pawn.equipment.Primary is { } primary) { yield return primary; }
        if (roe?.OffHand(pawn) is { } offHand) { yield return offHand; }
        var inventory = pawn.inventory.innerContainer;
        for (var index = inventory.Count - 1; index >= 0; index--)
        {
            var item = inventory[index];
            if (IsEquipment(item)) { yield return item; }
        }
    }

    /// <inheritdoc />
    public Func<Thing, bool> GetRememberedPreference(Pawn pawn)
    {
        return static _ => false;
    }

    /// <inheritdoc />
    public IEnumerable<Thing> Reconcile(EquipmentTarget target, IReadOnlyList<Thing> carried,
        bool queueOnlyForWeaponJob)
    {
        var pawn = target.Pawn;
        var state = GetOrCreateState(pawn, target.Loadout);
        state.Targets[target.Item] = target;
        if ((target.IsPrimary && (!CanChangeManagedPrimary || WorkOwnsSlot(pawn))) ||
            !CanAct(pawn) || !IsCurrentSelection(state)) { return []; }
        if (!IsEligible(target)) { return []; }
        if (NativeGearTransfer.GetHolder(pawn, target.Item) != null)
        {
            if (target.IsPrimary && pawn.equipment.Primary != target.Item)
            {
                ApplyTransfer(state, target.Item, 1, target);
            }
            else { RememberApplied(state, target, target.Item); }
        }
        else if (target.Item.Spawned) { RequestPickup(state, target.Item, 1, target); }
        return [];
    }

    /// <inheritdoc />
    public void RequestAmmo(Pawn pawn, Thing weapon, Thing stack, int quantity)
    {
        if (_pawns.TryGetValue(pawn, out var state) &&
            state.Targets.TryGetValue(weapon, out var target) && CanAct(pawn) &&
            IsCurrentSelection(state) && roe?.AllowsAmmo(pawn, stack.def) != false)
        {
            RequestPickup(state, stack, quantity, target, true);
        }
    }

    /// <inheritdoc />
    public void SetPrimaryMode(Pawn pawn, Loadout.PrimaryWeaponType mode) { }

    private bool ApplyTransfer(PawnGear state, Thing item, int quantity, EquipmentTarget? target)
    {
        state.Moving = true;
        try
        {
            var moved = NativeGearTransfer.TryMoveToPawn(state.Pawn, item, quantity,
                target is { IsPrimary: true });
            if (moved == null) { return false; }
            if (target is { } gear) { RememberApplied(state, gear, moved); }
            roe?.RecordStockTransfer(state.Pawn, moved, target?.Role);
            return true;
        }
        finally
        {
            state.Moving = false;
            state.ObserveOwnedChange();
        }
    }

    internal void AuthorizeRuleRemoval(Loadout loadout, EquipmentRole role, int ruleId)
    {
        if (!AllowsGearCleanup) { return; }
        foreach (var state in _pawns.Values.Where(state =>
                     state.Loadout == loadout && IsCurrentSelection(state, true)))
        {
            foreach (var held in state.Applied.Values.Where(held =>
                         held.Target.Role == role && held.Target.Rule.Id == ruleId && held.IsHeld))
            {
                if (!state.Removals.Any(removal => removal.Previous == held))
                {
                    state.Removals.Add(new Removal(held, null));
                }
            }
        }
    }

    internal void BeginPass(Map map, IReadOnlyDictionary<Pawn, PawnCache> roster)
    {
        foreach (var state in _pawns.Values.ToList())
        {
            var pawn = state.Pawn;
            if (pawn.Destroyed || pawn.Dead || pawn.Map != state.Map || (state.Map == map &&
                    (!roster.TryGetValue(pawn, out var cache) ||
                        ((cache.ShouldUpdateEquipment || !cache.AutoLoadout) &&
                            cache.AssignedLoadout != state.Loadout)))) { Invalidate(pawn); }
            else if (state.Map == map)
            {
                state.Targets.Clear();
                state.Pickups.RemoveAll(request => !HasLiveJob(pawn, request.Id));
            }
        }
    }

    private static bool CanAccessStock(Pawn pawn, Thing item, int quantity, int maxPawns)
    {
        var area = pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap;
        return quantity > 0 && item.Spawned && item.Map == pawn.Map &&
            item.stackCount >= quantity && !item.IsForbidden(pawn) && !item.IsBurning() &&
            (area == null || area[item.Position]) && pawn.CanReserveAndReach(item,
                PathEndMode.ClosestTouch, Danger.Some, maxPawns, quantity);
    }

    private bool CanAct(Pawn pawn)
    {
        return pawn.Spawned && pawn.IsColonistPlayerControlled && !pawn.IsQuestLodger() &&
            pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation) &&
            PawnCache.CanUpdateEquipment(pawn) && !HasPlayerOrder(pawn) &&
            roe?.BlocksGearChanges(pawn) != true && !BlocksGytGearChanges(pawn);
    }

    internal bool CanRunPickup(Pawn pawn, Job job)
    {
        return !pawn.Drafted && !HasPlayerOrder(pawn) && roe?.HasCombatDemand(pawn) != true &&
            !BlocksGytGearChanges(pawn) &&
            TryGetRequest(pawn, job, out var state, out var request) &&
            RequestIsCurrent(state, request);
    }

    private bool BlocksGytGearChanges(Pawn pawn)
    {
        return gyt != null && (IsCombatJob(pawn.CurJob?.def) ||
            pawn.mindState?.enemyTarget != null);
    }

    internal bool DeferRoePolicy(Pawn pawn)
    {
        if (roe == null || !pawn.Spawned || IsCombat(pawn)) { return false; }
        if (gyt?.OwnsSlot(pawn) == true && roe.AllowsGytHandoff)
        {
            return pawn.CurJob?.def != JobDefOf.Equip;
        }
        if (HasPlayerOrder(pawn)) { return false; }
        if (_work.TryGetValue(pawn, out var work) && work.HasCustody && roe.AllowsWork(pawn))
        {
            return true;
        }
        return _pawns.TryGetValue(pawn, out var state) && state.Pickups.Any(request =>
            !request.Ammo && request.Target.IsPrimary && RequestIsCurrent(state, request) &&
            HasLiveJob(pawn, request.Id) && IsCurrentSelection(state) && CanAct(pawn) &&
            IsEligible(request.Target));
    }

    internal bool DeferSidearmsIdle(Pawn pawn, Thing? item)
    {
        if (sidearms?.GytHandoffAvailable != true) { return false; }
        var defer = gyt?.OwnsSlot(pawn) == true || (item is { Destroyed: false } &&
            pawn.inventory?.innerContainer.Contains(item) == true &&
            _pawns.TryGetValue(pawn, out var state) && pawn.Map == state.Map &&
            IsCurrentSelection(state) && state.Targets.TryGetValue(item, out var target) &&
            target.Role == EquipmentRole.Tool && RuleIsActive(target));
        if (defer && !_reportedSidearmsIdle)
        {
            _reportedSidearmsIdle = true;
            Logger.LogMessage(
                "Simple Sidearms idle weapon switches yield to Grab Your Tool! work equipment.");
        }
        return defer;
    }

    internal void FinishPass(IReadOnlyDictionary<Pawn, PawnCache> roster)
    {
        foreach (var cache in roster.Values)
        {
            if (!_pawns.TryGetValue(cache.Pawn, out var state)) { continue; }
            state.Pawn.jobs.jobQueue.RemoveAll(state.Pawn,
                job => job.def == _pickupJob &&
                    (!TryGetRequest(state.Pawn, job, out _, out var request) ||
                        !RequestIsCurrent(state, request)));
            if (state.Removals.Count == 0 || !cache.ShouldUpdateEquipment ||
                !IsCurrentSelection(state, true)) { continue; }
            var canDrop = CanAct(state.Pawn);
            for (var index = state.Removals.Count - 1; index >= 0; index--)
            {
                var removal = state.Removals[index];
                if (WorkProtects(state.Pawn, removal.Previous.Item) || (WorkOwnsSlot(state.Pawn) &&
                        state.Pawn.equipment.Primary == removal.Previous.Item)) { continue; }
                if (!CanRemove(state, removal) || (canDrop && DropHeld(state, removal.Previous)))
                {
                    state.Removals.RemoveAt(index);
                }
            }
        }
    }

    internal void FinishPickup(Pawn pawn, int jobId)
    {
        if (_pawns.TryGetValue(pawn, out var state))
        {
            state.Pickups.RemoveAll(request => request.Id == jobId);
        }
    }

    private static bool HasLiveJob(Pawn pawn, int jobId)
    {
        return pawn.CurJob?.loadID == jobId ||
            pawn.jobs.jobQueue.Any(entry => entry.job.loadID == jobId);
    }

    private static bool HasPlayerOrder(Pawn pawn)
    {
        return pawn.CurJob?.playerForced == true || pawn.jobs.jobQueue.AnyPlayerForced;
    }

    internal void Invalidate(Pawn pawn)
    {
        WorkSettingsChanged(pawn);
        if (!_pawns.Remove(pawn, out var state)) { return; }
        state.Detach();
        pawn.jobs?.jobQueue.RemoveAll(pawn, job => job.def == _pickupJob);
    }

    private bool IsCurrentSelection(PawnGear state, bool verifyAutomatic = false)
    {
        var selection = game.GetPawnLoadout(state.Pawn);
        return game.GetDisplayedLoadout(selection) == state.Loadout && (!verifyAutomatic ||
            !selection.Automatic || state.Loadout.IsAvailable(state.Pawn));
    }

    private bool IsEligible(EquipmentTarget target)
    {
        var pawn = target.Pawn;
        var item = target.Item;
        if (item.Destroyed || !RuleIsActive(target) || !EquipmentUtility.CanEquip(item, pawn) ||
            roe?.AllowsGear(pawn, item, target.Role) == false ||
            (target.Role != EquipmentRole.Tool && pawn.WorkTagIsDisabled(WorkTags.Violent)))
        {
            return false;
        }
        var time = RimWorldTime.GetMapTime(pawn.Map);
        return target.Rule switch
        {
            RangedWeaponRule ranged => ranged.IsAvailable(item, time),
            MeleeWeaponRule melee => melee.IsAvailable(item, time),
            ToolRule tool => CanSupplyTool && IsEligibleTool(target, tool, time) &&
                (gyt == null || (item is ThingWithComps weapon &&
                    roe?.AllowsWorkTool(pawn, weapon) != false)) &&
                (!item.Spawned || sidearms?.CanCarry(pawn, item) != false),
            _ => false
        };
    }

    private static bool IsEligibleTool(EquipmentTarget target, ToolRule rule, RimWorldTime time)
    {
        var pawn = target.Pawn;
        if (target.Item.def.IsRangedWeapon && pawn.story.traits.HasTrait(TraitDefOf.Brawler))
        {
            return false;
        }
        var workTypes = WorkTypeDefsUtility.WorkTypeDefsInPriorityOrder.Where(wt =>
            rule.EquipMode switch
            {
                ItemRule.ToolEquipMode.OneForEveryAssignedWorkType => wt.visible &&
                    pawn.workSettings.WorkIsActive(wt),
                ItemRule.ToolEquipMode.OneForEveryWorkType => wt.visible &&
                    !pawn.WorkTypeIsDisabled(wt),
                _ => !pawn.WorkTypeIsDisabled(wt)
            }).ToList();
        return (target.WorkType == null || workTypes.Contains(target.WorkType)) &&
            rule.IsAvailable(target.Item, workTypes, time);
    }

    private static bool IsEquipment(Thing item)
    {
        return item is ThingWithComps weapon && item.def.IsWeapon &&
            weapon.GetComp<CompEquippable>() != null;
    }

    private static bool IsRoleEnabled(EquipmentTarget target)
    {
        var loadout = target.Loadout;
        var id = target.Rule.Id;
        return target.Role switch
        {
            EquipmentRole.PrimaryRanged => loadout.PrimaryRuleType ==
                Loadout.PrimaryWeaponType.RangedWeapon && loadout.PrimaryRangedWeaponRuleId == id,
            EquipmentRole.PrimaryMelee => loadout.PrimaryRuleType ==
                Loadout.PrimaryWeaponType.MeleeWeapon && loadout.PrimaryMeleeWeaponRuleId == id,
            EquipmentRole.RangedSidearm => loadout.RangedSidearmRules.Contains(id),
            EquipmentRole.MeleeSidearm => loadout.MeleeSidearmRules.Contains(id),
            EquipmentRole.Tool => loadout.ToolRuleId == id,
            _ => false
        };
    }

    private bool RequestIsCurrent(PawnGear state, Pickup request)
    {
        return state.Targets.TryGetValue(request.Target.Item, out var current) &&
            current == request.Target &&
            (!current.IsPrimary || request.PrimaryRevision == state.PrimaryRevision) &&
            (current.Role != EquipmentRole.Tool || CanSupplyTool) && (request.Ammo ||
                !current.IsPrimary || (CanChangeManagedPrimary && !WorkOwnsSlot(state.Pawn)));
    }

    private void RequestPickup(PawnGear state, Thing item, int quantity, EquipmentTarget target,
        bool ammo = false)
    {
        var pawn = state.Pawn;
        var maxPawns = ammo ? 10 : 1;
        if (_pickupJob == null ||
            state.Pickups.Any(request => request.Item == item && HasLiveJob(pawn, request.Id)) ||
            !CanAccessStock(pawn, item, quantity, maxPawns) ||
            MassUtility.WillBeOverEncumberedAfterPickingUp(pawn, item, quantity)) { return; }
        var job = JobMaker.MakeJob(_pickupJob, item);
        job.count = quantity;
        if (!pawn.Reserve(item, job, maxPawns, quantity, errorOnFailed: false))
        {
            JobMaker.ReturnToPool(job);
            return;
        }
        state.Pickups.Add(new Pickup(job.loadID, item, quantity, target, ammo,
            state.PrimaryRevision));
        pawn.jobs.jobQueue.EnqueueLast(job);
        roe?.RecordStockRequest(pawn, item, ammo ? null : target.Role);
    }

    private bool RuleIsActive(EquipmentTarget target)
    {
        return IsRoleEnabled(target) && target.Role switch
        {
            EquipmentRole.PrimaryRanged or EquipmentRole.RangedSidearm =>
                game.GetRangedWeaponRule(target.Rule.Id) == target.Rule,
            EquipmentRole.PrimaryMelee or EquipmentRole.MeleeSidearm =>
                game.GetMeleeWeaponRule(target.Rule.Id) == target.Rule,
            EquipmentRole.Tool => game.GetToolRule(target.Rule.Id) == target.Rule,
            _ => false
        };
    }

    internal bool TryCompletePickup(Pawn pawn, Job job)
    {
        if (!TryGetRequest(pawn, job, out var state, out var request) || !CanAct(pawn) ||
            !RequestIsCurrent(state, request) || !IsCurrentSelection(state, true) ||
            (pawn.Position != request.Item.Position &&
                !pawn.Position.AdjacentTo(request.Item.Position)) ||
            !CanAccessStock(pawn, request.Item, request.Quantity, request.Ammo ? 10 : 1) ||
            !pawn.HasReserved(request.Item, job) ||
            MassUtility.WillBeOverEncumberedAfterPickingUp(pawn, request.Item, request.Quantity))
        {
            return false;
        }
        var target = request.Target;
        if (!IsEligible(target)) { return false; }
        if (request.Ammo)
        {
            if (!CombatExtendedHelper.EnableAmmoSystem ||
                roe?.AllowsAmmo(pawn, request.Item.def) == false ||
                NativeGearTransfer.GetHolder(pawn, target.Item) == null) { return false; }
            var cache = game.GetRangedWeaponCache(target.Item, RimWorldTime.GetMapTime(pawn.Map));
            if (!cache.AmmoTypes.Contains(request.Item.def)) { return false; }
        }
        return ApplyTransfer(state, request.Item, request.Quantity, request.Ammo ? null : target);
    }

    private bool TryGetRequest(Pawn pawn, Job job, out PawnGear state, out Pickup request)
    {
        if (_pawns.TryGetValue(pawn, out state!) && pawn.Map == state.Map)
        {
            foreach (var pending in state.Pickups)
            {
                if (pending.Id == job.loadID && pending.Item == job.targetA.Thing &&
                    pending.Quantity == job.count)
                {
                    request = pending;
                    return true;
                }
            }
        }
        request = default;
        return false;
    }
}
