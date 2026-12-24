using System.Collections.Generic;
using System.Linq;
using LordKuper.Common;
using LordKuper.Common.Cache;
using RimWorld;
using Verse;

namespace LordKuper.EquipmentManager;

internal class PawnCache(Pawn pawn) : TimedCache(6f, true)
{
    private static EquipmentManagerGameComponent? _equipmentManager;
    public readonly Dictionary<Thing, int> AssignedAmmo = new();
    public readonly Dictionary<Thing, string> AssignedWeapons = new();

    // Null when the pawn is on auto-loadout (no manual assignment).
    public Loadout? AssignedLoadout;
    public bool AutoLoadout;
    public bool ShouldUpdateEquipment;
    public Dictionary<Loadout, float> AvailableLoadouts { get; } = new();

    private static EquipmentManagerGameComponent EquipmentManager =>
        _equipmentManager ??= Current.Game.GetComponent<EquipmentManagerGameComponent>();

    public Pawn Pawn { get; } = pawn;

    public bool IsAvailable(Loadout loadout)
    {
        return AvailableLoadouts.ContainsKey(loadout);
    }

    public static void ResetCache()
    {
        _equipmentManager = null;
    }

    public override bool Update(RimWorldTime time)
    {
        var capable = CanUpdateEquipment(Pawn);
        var pawnLoadout = EquipmentManager.GetPawnLoadout(Pawn);
        AutoLoadout = pawnLoadout.Automatic;
        AssignedLoadout = AutoLoadout ? null : EquipmentManager.GetLoadout(pawnLoadout.LoadoutId);
        ShouldUpdateEquipment = capable && base.Update(time);
        AvailableLoadouts.Clear();
        if (!ShouldUpdateEquipment) { return false; }
        foreach (var loadout in EquipmentManager.GetLoadouts().Where(loadout => loadout.Priority > 0))
        {
            if (loadout.IsAvailable(Pawn)) { AvailableLoadouts.Add(loadout, loadout.GetScore(Pawn)); }
        }
        return true;
    }

    internal static bool CanUpdateEquipment(Pawn pawn)
    {
        return pawn is { Dead: false, Downed: false, InMentalState: false, InContainerEnclosed: false, Drafted: false } &&
            !IsInCombat(pawn) &&
            !HealthAIUtility.ShouldSeekMedicalRest(pawn);
    }

    private static bool IsInCombat(Pawn pawn)
    {
        // Dropping a weapon during warmup or cooldown can invalidate its active verb.
        if (pawn.stances?.curStance is Stance_Busy) { return true; }
        var job = pawn.CurJob?.def;
        return job != null && (job == JobDefOf.Hunt || job == JobDefOf.AttackStatic || job == JobDefOf.AttackMelee ||
            job == JobDefOf.Wait_Combat || job == JobDefOf.UseVerbOnThing || job == JobDefOf.UseVerbOnThingStatic);
    }
}
