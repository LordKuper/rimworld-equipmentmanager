using System;
using System.Collections.Generic;
using System.Linq;
using LordKuper.Common;
using LordKuper.Common.Filters;
using LordKuper.Common.Filters.Limits;
using LordKuper.EquipmentManager.Equipment;
using RimWorld;
using Verse;

namespace LordKuper.EquipmentManager;

internal partial class EquipmentManagerGameComponent
{
    // Populated by Scribe on load (IExposable lifecycle); null when no saved data exists.
    // GetLoadouts() and GetPawnLoadout() guard with ??= to restore defaults.
    private List<Loadout>? _loadouts;
    private List<PawnLoadout>? _pawnLoadouts;
    private bool _slaveLoadoutInitialized;

    internal void SetPrimaryRuleType(Loadout loadout, Loadout.PrimaryWeaponType type)
    {
        if (type == Loadout.PrimaryWeaponType.None)
        {
            if (loadout.PrimaryRuleType == Loadout.PrimaryWeaponType.RangedWeapon &&
                loadout.PrimaryRangedWeaponRuleId is { } ranged)
            {
                NativeGear?.AuthorizeRuleRemoval(loadout, EquipmentRole.PrimaryRanged, ranged);
            }
            if (loadout.PrimaryRuleType == Loadout.PrimaryWeaponType.MeleeWeapon &&
                loadout.PrimaryMeleeWeaponRuleId is { } melee)
            {
                NativeGear?.AuthorizeRuleRemoval(loadout, EquipmentRole.PrimaryMelee, melee);
            }
        }
        loadout.PrimaryRuleType = type;
    }

    internal void DeleteSidearmFromLoadout(Loadout loadout, EquipmentRole role, int id)
    {
        var rules = role == EquipmentRole.RangedSidearm ? loadout.RangedSidearmRules : loadout.MeleeSidearmRules;
        if (rules.Remove(id) && !rules.Contains(id)) { NativeGear?.AuthorizeRuleRemoval(loadout, role, id); }
    }

    public Loadout AddLoadout()
    {
        _ = GetLoadouts(); // ensure list is initialized
        var id = NextLoadoutId(_loadouts!);
        var loadout = new Loadout(id) { Label = $"{id}" };
        _loadouts!.Add(loadout);
        return loadout;
    }

    public void AddLoadout(Loadout loadout)
    {
        loadout.NormalizeLegacyCustomStatDefNames();
        _ = GetLoadouts(); // ensure list is initialized
        var existingLoadout = _loadouts!.FirstOrDefault(l => l.Id == loadout.Id);
        if (existingLoadout != null) { _ = _loadouts!.Remove(existingLoadout); }
        _loadouts!.Add(loadout);
    }

    public Loadout CopyLoadout(Loadout loadout)
    {
        var newLoadout = AddLoadout();
        newLoadout.Label = $"{loadout.Label} 2";
        newLoadout.Priority = loadout.Priority;
        newLoadout.PawnTypes = loadout.PawnTypes.Copy();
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
        Scribe_Values.Look(ref _slaveLoadoutInitialized, "SlaveLoadoutInitialized");
    }

    public Loadout? GetLoadout(int? id)
    {
        return id == null ? null : GetLoadouts().FirstOrDefault(loadout => loadout.Id == id);
    }

    public Loadout? GetLoadout(Pawn pawn)
    {
        return GetDisplayedLoadout(GetPawnLoadout(pawn));
    }

    internal Loadout? GetDisplayedLoadout(PawnLoadout selection)
    {
        var loadout = GetLoadout(selection.LoadoutId);
        if (loadout == null || !selection.Automatic) { return loadout; }
        if (loadout.Priority <= 0 || selection.Pawn is not { } pawn) { return null; }
        var isSlave = pawn.IsSlave;
        if (isSlave && !IsEligibleColonySlave(pawn)) { return null; }
        return loadout.MatchesPawnCategory(isSlave) ? loadout : null;
    }

    public IEnumerable<Loadout> GetLoadouts()
    {
        _loadouts ??= Loadout.CreateDefaultLoadouts();
        if (_slaveLoadoutInitialized) { return _loadouts; }
        var slaveLoadout = new Loadout(NextLoadoutId(_loadouts))
        {
            Label = Resources.Strings.Loadouts.Default.Slave,
            Priority = 5,
            ToolRuleId = GetAssignedWorkToolRule().Id,
            DropUnassignedWeapons = false
        };
        slaveLoadout.PawnTypes.AllowedPawnTypes = [PawnType.Slave];
        _loadouts.Add(slaveLoadout);
        _slaveLoadoutInitialized = true;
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

    private static int NextLoadoutId(List<Loadout> loadouts)
    {
        if (loadouts.Count == 0) { return 0; }
        var maxId = loadouts.Max(loadout => loadout.Id);
        if (maxId < int.MaxValue) { return maxId + 1; }
        var usedIds = loadouts.Select(loadout => loadout.Id).ToHashSet();
        return Enumerable.Range(0, loadouts.Count + 1).First(id => !usedIds.Contains(id));
    }

    internal static IEnumerable<Pawn> GetEligibleColonySlaves(Map map)
    {
        return ModsConfig.IdeologyActive && map.IsPlayerHome
            ? map.mapPawns.SlavesOfColonySpawned.Where(IsEligibleColonySlave)
            : Enumerable.Empty<Pawn>();
    }

    private static bool IsEligibleColonySlave(Pawn pawn)
    {
        return pawn.Map?.IsPlayerHome == true && ModsConfig.IdeologyActive && pawn.IsSlaveOfColony &&
               pawn.IsColonistPlayerControlled && !pawn.HasExtraHomeFaction() && !pawn.HasExtraMiniFaction();
    }

    public PawnLoadout GetPawnLoadout(Pawn pawn)
    {
        ArgumentNullException.ThrowIfNull(pawn);
        _ = GetPawnLoadouts(); // ensure list is initialized
        var pawnLoadout = _pawnLoadouts!.FirstOrDefault(pl =>
            pl.Pawn != null && pl.Pawn.thingIDNumber == pawn.thingIDNumber);
        if (pawnLoadout != null) { return pawnLoadout; }
        pawnLoadout = new PawnLoadout { Pawn = pawn, LoadoutId = null, Automatic = true };
        _pawnLoadouts!.Add(pawnLoadout);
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
        NativeGear?.Invalidate(pawn);
        _ = GetPawnLoadouts(); // ensure list is initialized
        var pawnLoadout = _pawnLoadouts!.FirstOrDefault(pl =>
            pl.Pawn != null && pl.Pawn.thingIDNumber == pawn.thingIDNumber);
        if (pawnLoadout != null)
        {
            pawnLoadout.LoadoutId = loadout?.Id;
            pawnLoadout.Automatic = automatic;
        }
        else { _pawnLoadouts!.Add(new PawnLoadout { Pawn = pawn, LoadoutId = loadout?.Id, Automatic = automatic }); }
    }

    internal void RememberAutomaticLoadout(Pawn pawn, Loadout? loadout)
    {
        var pawnLoadout = GetPawnLoadout(pawn);
        if (pawnLoadout.Automatic) { pawnLoadout.LoadoutId = loadout?.Id; }
    }
}
