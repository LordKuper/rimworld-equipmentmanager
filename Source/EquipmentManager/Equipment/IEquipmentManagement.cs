using System;
using System.Collections.Generic;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal enum EquipmentRole
{
    PrimaryRanged,
    PrimaryMelee,
    RangedSidearm,
    MeleeSidearm,
    Tool
}

internal readonly record struct EquipmentTarget(
    Pawn Pawn,
    Thing Item,
    EquipmentRole Role,
    Loadout Loadout,
    ItemRule Rule,
    WorkTypeDef? WorkType)
{
    internal bool IsPrimary => Role is EquipmentRole.PrimaryRanged or EquipmentRole.PrimaryMelee;
}

internal interface IEquipmentManagement
{
    /// <summary>Whether this provider can allocate one unit of a stock stack at a time.</summary>
    bool CanShareStockStacks => false;

    /// <summary>Checks the active provider's inventory restrictions for the exact item.</summary>
    bool CanCarry(Pawn pawn, Thing item);

    /// <summary>Checks ordinary equipment and area restrictions.</summary>
    bool CanEquip(Pawn pawn, Thing item, EquipmentRole role);

    /// <summary>Executes the loadout's cleanup option against the pawn's current custody.</summary>
    void CleanUpUnassignedWeapons(Pawn pawn, IReadOnlyDictionary<Thing, string> assignments,
        Action<string> log);

    /// <summary>Drops the excess quantity of the given ammunition definition.</summary>
    void DropAmmo(Pawn pawn, ThingDef definition, int quantity);

    /// <summary>Removes spawned primary candidates that fail additional pickup restrictions.</summary>
    void FilterPrimaryStock(Pawn pawn, List<Thing> candidates) { }

    /// <summary>Returns the provider's ordered view of the pawn's carried and equipped gear.</summary>
    IEnumerable<Thing> GetCarriedEquipment(Pawn pawn);

    /// <summary>Provides the remembered preference used as a tie breaker.</summary>
    Func<Thing, bool> GetRememberedPreference(Pawn pawn);

    /// <summary>Handles the exact target and returns any former items to exclude from the current role pass.</summary>
    IEnumerable<Thing> Reconcile(EquipmentTarget target, IReadOnlyList<Thing> carried,
        bool queueOnlyForWeaponJob);

    /// <summary>Requests the claimed quantity from the given ammunition stack.</summary>
    void RequestAmmo(Pawn pawn, Thing weapon, Thing stack, int quantity);

    /// <summary>Applies the selected primary role independently of whether that role has an available item.</summary>
    void SetPrimaryMode(Pawn pawn, Loadout.PrimaryWeaponType mode);
}
