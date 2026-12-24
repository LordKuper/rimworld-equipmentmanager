using System;
using RimWorld;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal static class NativeGearTransfer
{
    internal static ThingOwner? GetHolder(Pawn pawn, Thing item)
    {
        if (pawn.equipment.Primary == item) { return pawn.equipment.GetDirectlyHeldThings(); }
        var inventory = pawn.inventory.innerContainer;
        return inventory.Contains(item) ? inventory : null;
    }

    internal static bool TryChangeHeldPrimary(Pawn pawn, ThingWithComps? expected,
        ThingWithComps? desired, Func<bool> canContinue)
    {
        var equipment = pawn.equipment;
        var inventory = pawn.inventory.innerContainer;
        if (!ReferenceEquals(equipment.Primary, expected) || ReferenceEquals(expected, desired) ||
            expected is { Destroyed: true } or { stackCount: not 1 } ||
            (desired != null && (desired.Destroyed || desired.stackCount != 1 ||
                !inventory.Contains(desired))) || !canContinue() ||
            MassUtility.IsOverEncumbered(pawn)) { return false; }
        if (desired != null && !inventory.Remove(desired)) { return false; }
        try
        {
            if (!canContinue() || !ReferenceEquals(equipment.Primary, expected)) { return false; }
            if (expected != null && (!equipment.GetDirectlyHeldThings()
                        .TryTransferToContainer(expected, inventory, false) ||
                    !inventory.Contains(expected))) { return false; }
            if (!canContinue() || equipment.Primary != null) { return false; }
            if (desired is { Destroyed: false, holdingOwner: null })
            {
                equipment.AddEquipment(desired);
            }
            return equipment.Primary == desired &&
                (expected == null || inventory.Contains(expected));
        }
        finally
        {
            if (equipment.Primary == null && desired != null && canContinue() && expected != null &&
                inventory.Remove(expected)) { equipment.AddEquipment(expected); }
            if (desired is { Destroyed: false, holdingOwner: null } && !desired.Spawned)
            {
                _ = inventory.TryAdd(desired, false);
            }
        }
    }

    internal static bool TryDrop(Pawn pawn, ThingOwner holder, Thing item, int quantity)
    {
        var map = pawn.Map;
        var area = pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap;
        if (!holder.TryDrop(item, pawn.Position, map, ThingPlaceMode.Near, quantity,
                out var dropped, nearPlaceValidator: SafeCell)) { return false; }
        dropped?.SetForbidden(false, false);
        return true;

        bool SafeCell(IntVec3 cell)
        {
            return cell.Standable(map) && (area == null || area[cell]) && !cell.GetThingList(map)
                .Any(existing => existing.def == item.def || existing.def == ThingDefOf.Fire);
        }
    }

    internal static Thing? TryMoveToPawn(Pawn pawn, Thing item, int quantity, bool equip)
    {
        var source = GetHolder(pawn, item);
        if (item.Destroyed || item.stackCount < quantity || (source == null && !item.Spawned))
        {
            return null;
        }
        var inventory = pawn.inventory.innerContainer;
        var equipment = pawn.equipment;
        var previous = equipment.Primary;
        if (equip)
        {
            if (item is not ThingWithComps || item.def.equipmentType != EquipmentType.Primary)
            {
                return null;
            }
            if (previous == item) { return item; }
            if (previous != null && !equipment.GetDirectlyHeldThings()
                    .TryTransferToContainer(previous, inventory, false)) { return null; }
        }
        else if (!inventory.CanAcceptAnyOf(item, false)) { return null; }
        var origin = item.PositionHeld;
        var map = item.MapHeld;
        var moving = item.SplitOff(quantity);
        if (equip)
        {
            equipment.AddEquipment((ThingWithComps)moving);
            if (equipment.Primary == moving) { return moving; }
        }
        else if (inventory.TryAdd(moving, false)) { return moving; }
        if (moving.holdingOwner == null && source?.TryAdd(moving, false) != true)
        {
            GenSpawn.Spawn(moving, origin, map ?? pawn.Map);
        }
        if (equip && previous != null && equipment.Primary == null && inventory.Remove(previous))
        {
            equipment.AddEquipment(previous);
        }
        return null;
    }
}
