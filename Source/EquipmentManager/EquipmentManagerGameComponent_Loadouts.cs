using System;
using System.Collections.Generic;
using System.Linq;
using LordKuper.Common;
using LordKuper.Common.Filters.Limits;
using RimWorld;
using Verse;

namespace LordKuper.EquipmentManager;

internal partial class EquipmentManagerGameComponent
{
    // Populated by Scribe on load (IExposable lifecycle); null when no saved data exists.
    // GetLoadouts() and GetPawnLoadout() guard with ??= to restore defaults.
    private List<Loadout>? _loadouts;
    private List<PawnLoadout>? _pawnLoadouts;
    private int? _slaveWorkLoadoutId;

    public Loadout AddLoadout()
    {
        _ = GetLoadouts(); // ensure list is initialized
        var id = NextLoadoutId(_loadouts!);
        var loadout = new Loadout(id) { Label = $"{id}" };
        _loadouts!.Add(loadout);
        return loadout;
    }

    public void ImportLoadouts(IReadOnlyCollection<Loadout> loadouts)
    {
        _ = GetLoadouts();
        foreach (var loadout in loadouts.Where(loadout => !IsSlaveWorkLoadout(loadout))) { ImportLoadout(loadout); }
        var collision = loadouts.LastOrDefault(IsSlaveWorkLoadout);
        if (collision == null) { return; }
        collision.ReassignImportedId(NextLoadoutId(_loadouts!));
        ImportLoadout(collision);
    }

    private void ImportLoadout(Loadout loadout)
    {
        loadout.NormalizeLegacyCustomStatDefNames();
        var existingLoadout = _loadouts!.FirstOrDefault(l => l.Id == loadout.Id);
        if (existingLoadout != null) { _ = _loadouts!.Remove(existingLoadout); }
        _loadouts!.Add(loadout);
    }

    public Loadout CopyLoadout(Loadout loadout)
    {
        var newLoadout = AddLoadout();
        newLoadout.Label = $"{loadout.Label} 2";
        newLoadout.Priority = loadout.Priority;
        newLoadout.PrimaryRuleType = loadout.PrimaryRuleType;
        newLoadout.PrimaryMeleeWeaponRuleId = loadout.PrimaryMeleeWeaponRuleId;
        newLoadout.PrimaryRangedWeaponRuleId = loadout.PrimaryRangedWeaponRuleId;
        newLoadout.RangedSidearmRules.AddRange(loadout.RangedSidearmRules);
        newLoadout.MeleeSidearmRules.AddRange(loadout.MeleeSidearmRules);
        newLoadout.ToolRuleId = loadout.ToolRuleId;
        newLoadout.DropUnassignedWeapons = loadout.DropUnassignedWeapons;
        foreach (var passionLimit in loadout.PassionLimits)
        {
            newLoadout.PassionLimits.Add(new PassionLimit(passionLimit.SkillDefName) { Value = passionLimit.Value });
        }
        foreach (var pawnCapacityLimit in loadout.PawnCapacityLimits)
        {
            // PawnCapacityDefName is populated by Scribe; non-null by load contract.
            newLoadout.PawnCapacityLimits.Add(new PawnCapacityLimit(pawnCapacityLimit.PawnCapacityDefName!,
                pawnCapacityLimit.MinValue, pawnCapacityLimit.MaxValue));
        }
        foreach (var pawnCapacityWeight in loadout.PawnCapacityWeights)
        {
            newLoadout.PawnCapacityWeights.Add(new PawnCapacityWeight(pawnCapacityWeight.PawnCapacityDefName,
                pawnCapacityWeight.Weight));
        }
        foreach (var pawnTrait in loadout.PawnTraits) { newLoadout.PawnTraits.Add(pawnTrait.Key, pawnTrait.Value); }
        foreach (var pawnWorkCapacity in loadout.PawnWorkCapacities)
        {
            newLoadout.PawnWorkCapacities.Add(pawnWorkCapacity.Key, pawnWorkCapacity.Value);
        }
        foreach (var skillLimit in loadout.SkillLimits)
        {
            // SkillDefName is populated by Scribe; non-null by load contract.
            newLoadout.SkillLimits.Add(new PawnSkillLimit(skillLimit.SkillDefName!, skillLimit.MinValue,
                skillLimit.MaxValue));
        }
        foreach (var skillWeight in loadout.SkillWeights)
        {
            newLoadout.SkillWeights.Add(new SkillWeight(skillWeight.SkillDefName, skillWeight.Weight));
        }
        foreach (var statLimit in loadout.StatLimits)
        {
            // StatDefName is populated by Scribe; non-null by load contract.
            newLoadout.StatLimits.Add(new StatLimit(statLimit.StatDefName!, statLimit.MinValue, statLimit.MaxValue));
        }
        foreach (var statWeight in loadout.StatWeights)
        {
            newLoadout.StatWeights.Add(new StatWeight(statWeight.StatDefName, statWeight.Weight, statWeight.Protected));
        }
        return newLoadout;
    }

    public void DeleteLoadout(Loadout loadout)
    {
        _ = GetLoadouts(); // ensure list is initialized
        if (IsSlaveWorkLoadout(loadout)) { return; }
        _ = GetPawnLoadouts(); // ensure list is initialized
        foreach (var pawnLoadout in _pawnLoadouts!.Where(pl => pl.LoadoutId == loadout.Id))
        {
            pawnLoadout.LoadoutId = null;
        }
        _ = _loadouts!.Remove(loadout);
    }

    private void ExposeData_Loadouts()
    {
        if (Scribe.mode == LoadSaveMode.Saving) { _ = _pawnLoadouts?.RemoveAll(pl => pl.Pawn?.Destroyed ?? true); }
        Scribe_Collections.Look(ref _loadouts, "Loadouts", LookMode.Deep);
        Scribe_Collections.Look(ref _pawnLoadouts, "PawnLoadouts", LookMode.Deep);
        Scribe_Values.Look(ref _slaveWorkLoadoutId, "SlaveWorkLoadoutId");
    }

    public Loadout? GetLoadout(int? id)
    {
        return id == null ? null : GetLoadouts().FirstOrDefault(loadout => loadout.Id == id);
    }

    public Loadout? GetLoadout(Pawn pawn)
    {
        return pawn == null
            ? throw new ArgumentNullException(nameof(pawn))
            : GetLoadout(GetPawnLoadout(pawn).LoadoutId);
    }

    public IEnumerable<Loadout> GetLoadouts()
    {
        _loadouts ??= [.. Loadout.DefaultLoadouts];
        if (EquipmentManagerMod.ManageColonySlaves && !_loadouts.Any(IsSlaveWorkLoadout))
        {
            var loadout = new Loadout(NextLoadoutId(_loadouts))
            {
                Label = Resources.Strings.Loadouts.Default.SlaveWorkTools,
                ToolRuleId = GetAssignedWorkToolRule().Id,
                DropUnassignedWeapons = false
            };
            _loadouts.Add(loadout);
            _slaveWorkLoadoutId = loadout.Id;
        }
        return _loadouts;
    }

    private ToolRule GetAssignedWorkToolRule()
    {
        var toolRule = GetToolRules().FirstOrDefault(rule =>
            rule.EquipMode == ItemRule.ToolEquipMode.OneForEveryAssignedWorkType);
        if (toolRule != null) { return toolRule; }
        toolRule = AddToolRule();
        toolRule.Label = Resources.Strings.WeaponRules.Tools.Default.AssignedWorkTypes;
        return toolRule;
    }

    internal bool IsSlaveWorkLoadout(Loadout loadout)
    {
        return _slaveWorkLoadoutId == loadout.Id;
    }

    internal IEnumerable<Loadout> GetAutomaticLoadouts()
    {
        return GetLoadouts().Where(loadout => !IsSlaveWorkLoadout(loadout));
    }

    internal static IEnumerable<Pawn> GetEligibleColonySlaves(Map map)
    {
        return EquipmentManagerMod.ManageColonySlaves && map.IsPlayerHome
            ? map.mapPawns.SlavesOfColonySpawned.Where(IsEligibleColonySlave)
            : Enumerable.Empty<Pawn>();
    }

    internal static bool CanManageColonySlave(Pawn pawn)
    {
        return EquipmentManagerMod.ManageColonySlaves && pawn.Map?.IsPlayerHome == true && IsEligibleColonySlave(pawn);
    }

    public PawnLoadout GetPawnLoadout(Pawn pawn)
    {
        ArgumentNullException.ThrowIfNull(pawn);
        var pawnLoadout = GetOrCreatePawnLoadout(pawn);
        if (pawnLoadout.HasExplicitSelection) { return pawnLoadout; }
        if (pawnLoadout.Automatic && CanManageColonySlave(pawn))
        {
            _ = GetLoadouts();
            pawnLoadout.LoadoutId = _slaveWorkLoadoutId;
            pawnLoadout.Automatic = false;
        }
        else if (!pawnLoadout.Automatic && _slaveWorkLoadoutId.HasValue &&
                 pawnLoadout.LoadoutId == _slaveWorkLoadoutId && !pawn.IsSlaveOfColony)
        {
            pawnLoadout.LoadoutId = null;
            pawnLoadout.Automatic = true;
        }
        return pawnLoadout;
    }

    private static bool IsEligibleColonySlave(Pawn pawn)
    {
        return pawn.IsSlaveOfColony && pawn.IsColonistPlayerControlled &&
               !pawn.HasExtraHomeFaction() && !pawn.HasExtraMiniFaction();
    }

    private static int NextLoadoutId(List<Loadout> loadouts)
    {
        if (loadouts.Count == 0) { return 0; }
        var maxId = loadouts.Max(loadout => loadout.Id);
        if (maxId < int.MaxValue) { return maxId + 1; }
        var usedIds = loadouts.Select(loadout => loadout.Id).ToHashSet();
        return Enumerable.Range(0, loadouts.Count + 1).First(id => !usedIds.Contains(id));
    }

    private PawnLoadout GetOrCreatePawnLoadout(Pawn pawn)
    {
        var pawnLoadouts = GetPawnLoadouts();
        var pawnLoadout = pawnLoadouts.FirstOrDefault(pl => pl.Pawn?.thingIDNumber == pawn.thingIDNumber);
        if (pawnLoadout != null) { return pawnLoadout; }
        pawnLoadout = new PawnLoadout { Pawn = pawn, Automatic = true };
        pawnLoadouts.Add(pawnLoadout);
        return pawnLoadout;
    }

    private List<PawnLoadout> GetPawnLoadouts()
    {
        _pawnLoadouts ??= [];
        return _pawnLoadouts;
    }

    public void SetPawnLoadout(Pawn pawn, Loadout? loadout, bool automatic)
    {
        ArgumentNullException.ThrowIfNull(pawn);
        var pawnLoadout = GetOrCreatePawnLoadout(pawn);
        pawnLoadout.LoadoutId = loadout?.Id;
        pawnLoadout.Automatic = automatic;
        pawnLoadout.HasExplicitSelection = true;
    }

    internal void RememberAutomaticLoadout(Pawn pawn, Loadout loadout)
    {
        var pawnLoadout = GetOrCreatePawnLoadout(pawn);
        if (pawnLoadout.Automatic) { pawnLoadout.LoadoutId = loadout.Id; }
    }
}
