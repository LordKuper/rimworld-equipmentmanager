using System;
using System.Collections.Generic;
using System.Linq;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed partial class NativeEquipmentManagement
{
    private bool AllowsGearCleanup => canChangeEquipmentSlot && roe == null;

    internal bool IsMovingGear(Pawn pawn)
    {
        return _pawns.TryGetValue(pawn, out var state) && state.Moving;
    }

    private bool WorkOwnsSlot(Pawn pawn)
    {
        return gyt?.OwnsSlot(pawn) == true || game.NativeWork.OwnsSlot(pawn);
    }

    private bool WorkProtects(Pawn pawn, Thing item)
    {
        return gyt?.Protects(pawn, item) == true || game.NativeWork.Protects(pawn, item);
    }

    /// <inheritdoc />
    public void CleanUpUnassignedWeapons(Pawn pawn, IReadOnlyDictionary<Thing, string> assignments,
        Action<string> log)
    {
        var loadout = game.GetLoadout(pawn);
        if (!AllowsGearCleanup || loadout?.DropUnassignedWeapons != true || !CanAct(pawn))
        {
            return;
        }
        var state = GetOrCreateState(pawn, loadout);
        var protectsPrimary = state.Targets.Values.Any(target => target.IsPrimary);
        foreach (var item in GetCarriedEquipment(pawn).ToList())
        {
            if (assignments.ContainsKey(item) || WorkProtects(pawn, item) ||
                (WorkOwnsSlot(pawn) && pawn.equipment.Primary == item) ||
                (state.Applied.TryGetValue(item, out var previous) &&
                    IsRoleEnabled(previous.Target)) ||
                state.Removals.Any(removal => removal.Previous.Item == item) ||
                (protectsPrimary && pawn.equipment.Primary == item) ||
                NativeGearTransfer.GetHolder(pawn, item) is not { } holder) { continue; }
            if (NativeGearTransfer.TryDrop(pawn, holder, item, item.stackCount))
            {
                log($"Dropped {item.LabelCapNoCount} from {pawn.LabelShortCap}'s gear");
            }
        }
    }

    private static bool CanRemove(PawnGear state, Removal removal)
    {
        var old = removal.Previous;
        if (!old.IsHeld || state.Targets.ContainsKey(old.Item)) { return false; }
        return removal.Replacement is { } replacement
            ? replacement.IsHeld
            : !IsRoleEnabled(old.Target);
    }

    private static bool DropHeld(PawnGear state, HeldAssignment gear)
    {
        state.Moving = true;
        try
        {
            if (!gear.IsHeld ||
                !NativeGearTransfer.TryDrop(state.Pawn, gear.Holder, gear.Item, gear.Quantity))
            {
                return false;
            }
            state.Applied.Remove(gear.Item);
            return true;
        }
        finally
        {
            state.Moving = false;
            state.ObserveOwnedChange();
        }
    }

    private PawnGear GetOrCreateState(Pawn pawn, Loadout loadout)
    {
        if (_pawns.TryGetValue(pawn, out var state)) { return state; }
        state = new PawnGear(pawn, loadout);
        _pawns.Add(pawn, state);
        return state;
    }

    /// <summary>Records the carried copy so the work claim survives splitting a stock stack.</summary>
    private void RememberApplied(PawnGear state, EquipmentTarget target, Thing actual)
    {
        var pawn = target.Pawn;
        var holder = NativeGearTransfer.GetHolder(pawn, actual);
        if (holder == null || (target.IsPrimary && pawn.equipment.Primary != actual)) { return; }
        var applied = new HeldAssignment(target with { Item = actual }, holder, actual.stackCount);
        if (AllowsGearCleanup)
        {
            foreach (var old in state.Applied.Values.Where(old =>
                         old.Item != actual && SameRole(old.Target, target)))
            {
                var oldHolder = NativeGearTransfer.GetHolder(pawn, old.Item);
                if (oldHolder == null || old.Item.stackCount != old.Quantity ||
                    state.Removals.Any(removal => removal.Previous.Item == old.Item)) { continue; }
                state.Removals.Add(new Removal(old with { Holder = oldHolder }, applied));
            }
        }
        state.Applied[actual] = applied;
        if (sidearms != null && target.Role == EquipmentRole.Tool)
        {
            state.Targets[actual] = applied.Target;
        }
    }

    private static bool SameRole(EquipmentTarget left, EquipmentTarget right)
    {
        return (left.IsPrimary && right.IsPrimary) || (left.Role == right.Role &&
            left.Rule == right.Rule && left.WorkType == right.WorkType);
    }

    /// <summary>Keeps permanent custody observations in sync around a temporary slot change.</summary>
    internal bool TryMoveWorkPrimary(Pawn pawn, ThingWithComps? expected, ThingWithComps? desired,
        Func<bool> canContinue)
    {
        _pawns.TryGetValue(pawn, out var assignment);
        if (assignment != null) { assignment.Moving = true; }
        try { return NativeGearTransfer.TryChangeHeldPrimary(pawn, expected, desired, canContinue); }
        finally
        {
            if (assignment != null)
            {
                assignment.Moving = false;
                assignment.ObserveOwnedChange();
            }
        }
    }

    private readonly record struct HeldAssignment(
        EquipmentTarget Target,
        ThingOwner Holder,
        int Quantity)
    {
        internal bool IsHeld =>
            !Item.Destroyed && Item.stackCount == Quantity && Holder.Contains(Item);

        internal Thing Item => Target.Item;
    }

    private sealed class PawnGear
    {
        private readonly ThingOwner _equipment;
        private readonly ThingOwner _inventory;
        private Thing? _observedPrimary;

        internal PawnGear(Pawn pawn, Loadout loadout)
        {
            Pawn = pawn;
            Loadout = loadout;
            Map = pawn.Map;
            _equipment = pawn.equipment.GetDirectlyHeldThings();
            _inventory = pawn.inventory.innerContainer;
            _observedPrimary = pawn.equipment.Primary;
            _equipment.OnContentsChanged += ObserveExternalChange;
            _inventory.OnContentsChanged += ObserveExternalChange;
        }

        internal Dictionary<Thing, HeldAssignment> Applied { get; } = new();
        internal Loadout Loadout { get; }
        internal Map Map { get; }
        internal bool Moving { get; set; }

        internal Pawn Pawn { get; }
        internal Dictionary<int, Pickup> Pickups { get; } = new();
        internal int PrimaryRevision { get; private set; }
        internal List<Removal> Removals { get; } = [];
        internal Dictionary<Thing, EquipmentTarget> Targets { get; } = new();

        internal void Detach()
        {
            _equipment.OnContentsChanged -= ObserveExternalChange;
            _inventory.OnContentsChanged -= ObserveExternalChange;
        }

        private void ObserveExternalChange()
        {
            if (Moving) { return; }
            if (_observedPrimary != Pawn.equipment.Primary)
            {
                _observedPrimary = Pawn.equipment.Primary;
                PrimaryRevision++;
                Removals.Clear();
            }
            PruneCustody();
            Removals.RemoveAll(removal => !removal.Previous.IsHeld ||
                removal.Replacement is { IsHeld: false });
        }

        internal void ObserveOwnedChange()
        {
            _observedPrimary = Pawn.equipment.Primary;
            PruneCustody();
        }

        private void PruneCustody()
        {
            if (Applied.Values.Any(gear => !gear.IsHeld))
            {
                foreach (var item in Applied.Values.Where(gear => !gear.IsHeld)
                             .Select(gear => gear.Item).ToList()) { Applied.Remove(item); }
            }
        }
    }

    private readonly record struct Pickup(
        Thing Item,
        int Quantity,
        EquipmentTarget Target,
        bool Ammo,
        int PrimaryRevision);

    private readonly record struct Removal(HeldAssignment Previous, HeldAssignment? Replacement);
}
