using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed partial class SimpleSidearmsManagement : IEquipmentManagement
{
    private GrabYourTool? _gyt;
    private bool _gytIdleGuardBound;
    private bool _gytPresent;
    private bool _missingSecondaryJobReported;
    private bool _reportedGytConflict;
    private JobDef? _secondaryJob;
    private Func<bool>? _toolSwitchEnabled;

    internal bool GytHandoffAvailable
    {
        get
        {
            if (_gytIdleGuardBound && _toolSwitchEnabled?.Invoke() == false) { return true; }
            // Turning it back off cannot remove actions already attached to existing toils.
            _gytIdleGuardBound = false;
            if (!_reportedGytConflict)
            {
                _reportedGytConflict = true;
                Logger.LogWarning(
                    "Simple Sidearms and Grab Your Tool! share work equipment. Disable Simple Sidearms Tool use autoswitch and restart with the verified versions to enable Equipment Manager tool supply, primary changes and gear removals.");
            }
            return false;
        }
    }

    /// <inheritdoc />
    public bool CanCarry(Pawn pawn, Thing item)
    {
        return item is ThingWithComps weapon && _canPickup(weapon, pawn, out _);
    }

    /// <inheritdoc />
    public void CleanUpUnassignedWeapons(Pawn pawn, IReadOnlyDictionary<Thing, string> assignments,
        Action<string> log)
    {
        if (_gytPresent && (!GytHandoffAvailable || _gyt?.OwnsSlot(pawn) == true)) { return; }
        var unassigned = _getCarriedWeapons(pawn, true, true)
            .Where(item => !assignments.ContainsKey(item)).ToList();
        if (unassigned.Count > 0)
        {
            log(
                $"Dropping {string.Join(", ", unassigned.Select(item => item.LabelCapNoCount))} from {pawn.LabelShortCap}'s inventory");
        }
        foreach (var item in unassigned) { DropSidearm(pawn, item); }
        var memory = _getMemory(pawn, true);
        if (memory == null) { return; }
        var remembered = _getRememberedWeapons(memory);
        var assignedPairs = assignments.Keys.Select(_getPair).ToHashSet();
        foreach (var pair in remembered.Cast<object>().Where(pair => !assignedPairs.Contains(pair))
                     .ToList())
        {
            log($"Forgetting {_pairDefinition(pair).LabelCap} for {pawn.LabelShortCap}");
            _forgetSidearm(memory, pair);
        }
        foreach (var pair in remembered.Cast<object>().Distinct().ToList())
        {
            while (remembered.Cast<object>().Count(entry => entry.Equals(pair)) > 1)
            {
                _forgetSidearm(memory, pair);
            }
        }
    }

    /// <inheritdoc />
    public void DropAmmo(Pawn pawn, ThingDef definition, int quantity)
    {
        pawn.inventory.DropCount(definition, quantity, unforbid: true);
    }

    /// <inheritdoc />
    public IEnumerable<Thing> GetCarriedEquipment(Pawn pawn)
    {
        return _getCarriedWeapons(pawn, true, true);
    }

    /// <inheritdoc />
    public Func<Thing, bool> GetEquipEligibility(Pawn pawn, EquipmentRole role)
    {
        return item => CanEquip(pawn, item);
    }

    /// <inheritdoc />
    public Func<Thing, bool> GetRememberedPreference(Pawn pawn)
    {
        var memory = _getMemory(pawn, true);
        return memory == null ? static _ => false : item => _isRemembered(memory, item);
    }

    /// <inheritdoc />
    public IEnumerable<Thing> Reconcile(EquipmentTarget target, IReadOnlyList<Thing> carried,
        bool queueOnlyForWeaponJob)
    {
        var pawn = target.Pawn;
        var item = target.Item;
        var role = target.Role;
        var primary = target.IsPrimary;
        if (primary && _gytPresent && (!GytHandoffAvailable || _gyt?.OwnsSlot(pawn) == true))
        {
            return [];
        }
        if (carried.Contains(item))
        {
            var memory = _getMemory(pawn, true);
            if (memory != null && GetCarriedEquipment(pawn).Contains(item))
            {
                RememberCarriedItem(memory, item, role, primary);
            }
            return [];
        }
        if (item.Destroyed || !item.Spawned || item.Map != pawn.Map || !CanEquip(pawn, item))
        {
            return [];
        }
        var jobDef = primary ? JobDefOf.Equip : GetSecondaryJob();
        if (jobDef == null || HasPickupRequest(pawn, jobDef, item)) { return []; }
        var replaced = primary ? [] : DropInferiorSidearms(pawn, item, carried);
        var queue = queueOnlyForWeaponJob
            ? pawn.CurJob?.def == JobDefOf.Equip || pawn.CurJob?.def == jobDef
            : pawn.CurJob != null;
        _ = pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(jobDef, item), requestQueueing: queue);
        return replaced;
    }

    /// <inheritdoc />
    public void RequestAmmo(Pawn pawn, Thing weapon, Thing stack, int quantity)
    {
        var job = JobMaker.MakeJob(JobDefOf.TakeCountToInventory, stack);
        job.count = quantity;
        _ = pawn.jobs.TryTakeOrderedJob(job, requestQueueing: pawn.CurJob != null);
    }

    /// <inheritdoc />
    public void SetPrimaryMode(Pawn pawn, Loadout.PrimaryWeaponType mode)
    {
        var memory = _getMemory(pawn, true);
        if (memory != null)
        {
            _primaryMode.SetValue(memory,
                mode == Loadout.PrimaryWeaponType.RangedWeapon ? _rangedMode : _meleeMode);
        }
    }

    private static bool CanEquip(Pawn pawn, Thing item)
    {
        if (!EquipmentUtility.CanEquip(item, pawn)) { return false; }
        if (!item.Spawned) { return true; }
        var area = pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap;
        return area == null || area[item.Position];
    }

    private IReadOnlyList<Thing> DropInferiorSidearms(Pawn pawn, Thing replacement,
        IEnumerable<Thing> carried)
    {
        if (_gytPresent && !GytHandoffAvailable) { return []; }
        var inferior = carried.Where(item =>
            item.def == replacement.def && item.Stuff == replacement.Stuff &&
            _gyt?.Protects(pawn, item) != true).ToList();
        if (inferior.Count == 0) { return inferior; }
        var current = GetCarriedEquipment(pawn);
        foreach (var item in inferior.Where(current.Contains))
        {
            DropSidearm(pawn, (ThingWithComps)item);
        }
        return inferior;
    }

    private void DropSidearm(Pawn pawn, ThingWithComps item)
    {
        _dropSidearm(pawn, item, true, true);
        if (item.Spawned) { item.SetForbidden(false, false); }
    }

    private JobDef? GetSecondaryJob()
    {
        _secondaryJob ??= (JobDef?)_equipSecondary.GetValue(null);
        if (_secondaryJob == null && !_missingSecondaryJobReported)
        {
            Logger.LogWarning(
                "Simple Sidearms did not load the EquipSecondary definition. Sidearm pickup requests are suspended.");
            _missingSecondaryJobReported = true;
        }
        return _secondaryJob;
    }

    private static bool HasPickupRequest(Pawn pawn, JobDef jobDef, Thing item)
    {
        return Matches(pawn.CurJob) || pawn.jobs.jobQueue.Any(queued => Matches(queued.job));

        bool Matches(Job? job)
        {
            return job?.def == jobDef && job.targetA.Thing == item;
        }
    }

    private void RememberCarriedItem(object memory, Thing item, EquipmentRole role, bool primary)
    {
        if (!_isRemembered(memory, item))
        {
            if (primary) { _addPrimary(memory, item); }
            else { _addSidearm(memory, item); }
        }
        else if (role == EquipmentRole.PrimaryMelee) { _preferMelee(memory, _getPair(item)); }
        else if (role == EquipmentRole.PrimaryRanged) { _preferRanged(memory, _getPair(item)); }
    }
}
