using System;
using System.Collections.Generic;
using System.Linq;
using LordKuper.Common;
using RimWorld;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed class EquipmentAssignment(
    Map map,
    EquipmentManagerGameComponent equipmentManager,
    IEnumerable<PawnCache> pawns,
    RimWorldTime time,
    IEquipmentManagement management,
    NativeEquipmentManagement? toolStock = null)
{
    private IEquipmentManagement ToolManagement => toolStock as IEquipmentManagement ?? management;

    private Thing? AssignPrimary(PawnCache pawn, HashSet<Thing> claims, EquipmentRole role,
        ItemRule rule, IEnumerable<Thing> stock, Func<Thing, bool> eligible,
        Func<Thing, float> score)
    {
        var available = stock.ToList();
        var carried = management.GetCarriedEquipment(pawn.Pawn).Where(eligible).ToList();
        available.AddRange(carried);
        available.RemoveAll(item =>
            claims.Contains(item) || !management.CanEquip(pawn.Pawn, item, role));
        var scores = role == EquipmentRole.PrimaryRanged
            ? available.ToDictionary(item => item, score)
            : null;
        var preferred = management.GetRememberedPreference(pawn.Pawn);
        var best = Rank(available, item => scores == null ? score(item) : scores[item], preferred,
            carried).FirstOrDefault();
        if (best != null) { Claim(pawn, claims, best, role, rule, "primary", carried); }
        return best;
    }

    private void AssignPrimaryMelee(PawnCache pawn, HashSet<Thing> claims)
    {
        management.SetPrimaryMode(pawn.Pawn, Loadout.PrimaryWeaponType.MeleeWeapon);
        if (pawn.AssignedLoadout!.PrimaryMeleeWeaponRuleId is not { } id) { return; }
        var rule = equipmentManager.GetMeleeWeaponRule(id);
        if (rule == null) { return; }
        AssignPrimary(pawn, claims, EquipmentRole.PrimaryMelee, rule,
            rule.GetCurrentlyAvailableItems(map, time), item => rule.IsAvailable(item, time),
            item => rule.GetThingScore(item, time));
    }

    private void AssignPrimaryRanged(PawnCache pawn, HashSet<Thing> claims)
    {
        management.SetPrimaryMode(pawn.Pawn, Loadout.PrimaryWeaponType.RangedWeapon);
        if (pawn.AssignedLoadout!.PrimaryRangedWeaponRuleId is not { } id) { return; }
        var rule = equipmentManager.GetRangedWeaponRule(id);
        if (rule == null) { return; }
        var weapon = AssignPrimary(pawn, claims, EquipmentRole.PrimaryRanged, rule,
            rule.GetCurrentlyAvailableItems(map, time), item => rule.IsAvailable(item, time),
            item => rule.GetThingScore(item, time));
        if (weapon != null) { UpdateAmmo(pawn, weapon, rule); }
    }

    private void AssignSidearms(PawnCache pawn, HashSet<Thing> claims, EquipmentRole role,
        string label, ItemRule rule, ItemRule.WeaponEquipMode mode, IEnumerable<Thing> stock,
        Func<Thing, bool> eligible, Func<Thing, float> score, Action<Thing>? updateAmmo = null,
        Func<Thing, bool>? meleePreference = null)
    {
        var preferred = meleePreference ?? management.GetRememberedPreference(pawn.Pawn);
        var available = stock.ToList();
        if (role == EquipmentRole.MeleeSidearm)
        {
            available.RemoveAll(item => !management.CanCarry(pawn.Pawn, item));
        }
        var carried = management.GetCarriedEquipment(pawn.Pawn).Where(eligible).ToList();
        available.AddRange(carried);
        available.RemoveAll(item =>
            claims.Contains(item) || !management.CanEquip(pawn.Pawn, item, role));
        switch (mode)
        {
            case ItemRule.WeaponEquipMode.BestOne:
                var best = Rank(available.Where(item => CanSelectSidearm(pawn, item, carried)),
                    score, preferred, carried).FirstOrDefault();
                if (best == null || HasAssignedDefinition(pawn, best)) { return; }
                Claim(pawn, claims, best, role, rule, label, carried);
                updateAmmo?.Invoke(best);
                break;
            case ItemRule.WeaponEquipMode.AllAvailable:
                var candidates = available.Where(item =>
                    !HasAssignedDefinition(pawn, item) && CanSelectSidearm(pawn, item, carried));
                if (role == EquipmentRole.RangedSidearm)
                {
                    candidates = candidates.OrderByDescending(score);
                }
                foreach (var item in candidates)
                {
                    Claim(pawn, claims, item, role, rule, label, carried,
                        role == EquipmentRole.MeleeSidearm);
                    updateAmmo?.Invoke(item);
                }
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }
    }

    private void AssignTools(PawnCache pawn, HashSet<Thing> claims, ToolRule rule,
        IReadOnlyCollection<WorkTypeDef> workTypes)
    {
        var bestOne = rule.EquipMode == ItemRule.ToolEquipMode.BestOne;
        var preferred = bestOne ? ToolManagement.GetRememberedPreference(pawn.Pawn) : null;
        (var available, var carried) = GetToolCandidates(pawn, claims, rule, workTypes, false);
        if (bestOne)
        {
            var best = Rank(available.Where(item => CanSelectTool(pawn, item, carried)),
                    item => rule.GetThingScore(item, workTypes, time), preferred!, carried)
                .FirstOrDefault();
            if (best != null && !HasAssignedDefinition(pawn, best))
            {
                Claim(pawn, claims, best, EquipmentRole.Tool, rule, "tool", carried);
            }
            return;
        }
        foreach (var item in available.Where(item =>
                     !HasAssignedDefinition(pawn, item) && CanSelectTool(pawn, item, carried)))
        {
            Claim(pawn, claims, item, EquipmentRole.Tool, rule, "tool", carried);
        }
    }

    private void AssignToolsForWorkTypes(PawnCache pawn, HashSet<Thing> claims, ToolRule rule,
        IReadOnlyCollection<WorkTypeDef> workTypes)
    {
        var preferred = ToolManagement.GetRememberedPreference(pawn.Pawn);
        (var available, var carried) = GetToolCandidates(pawn, claims, rule, workTypes, true);
        foreach (var workType in workTypes)
        {
            var candidates = available.Where(item => CanSelectTool(pawn, item, carried)).ToList();
            var best = Rank(candidates, item => rule.GetThingScore(item, [workType], time),
                preferred, carried).FirstOrDefault();
            if (best == null || HasAssignedDefinition(pawn, best)) { continue; }
            Claim(pawn, claims, best, EquipmentRole.Tool, rule, $"tool_{workType.labelShort}",
                carried, workType: workType);
        }
    }

    private bool CanSelectSidearm(PawnCache pawn, Thing item, List<Thing> carried)
    {
        return carried.Contains(item) || management.CanCarry(pawn.Pawn, item);
    }

    private bool CanSelectTool(PawnCache pawn, Thing item, List<Thing> carried)
    {
        return carried.Contains(item) || ToolManagement.CanCarry(pawn.Pawn, item);
    }

    private void Claim(PawnCache pawn, HashSet<Thing> claims, Thing item, EquipmentRole role,
        ItemRule rule, string label, IReadOnlyList<Thing> carried,
        bool queueOnlyForWeaponJob = false, WorkTypeDef? workType = null)
    {
        pawn.AssignedWeapons.Add(item, label);
        claims.Add(item);
        var owner = role == EquipmentRole.Tool ? ToolManagement : management;
        claims.UnionWith(owner.Reconcile(
            new EquipmentTarget(pawn.Pawn, item, role, pawn.AssignedLoadout!, rule, workType),
            carried, queueOnlyForWeaponJob));
    }

    private IEnumerable<PawnCache> EligiblePawns()
    {
        return pawns.Where(pc => pc.ShouldUpdateEquipment && pc.AssignedLoadout != null);
    }

    private HashSet<Thing> GetExistingClaims()
    {
        return new HashSet<Thing>(pawns.SelectMany(pc => pc.AssignedWeapons.Keys));
    }

    private (List<Thing> Available, List<Thing> Carried) GetToolCandidates(PawnCache pawn,
        HashSet<Thing> claims, ToolRule rule, IReadOnlyCollection<WorkTypeDef> workTypes,
        bool checkStockCarry)
    {
        var available = rule.GetCurrentlyAvailableItems(map, workTypes, time).ToList();
        available.RemoveAll(claims.Contains);
        if (checkStockCarry)
        {
            available.RemoveAll(item => !ToolManagement.CanCarry(pawn.Pawn, item));
        }
        var carried = ToolManagement.GetCarriedEquipment(pawn.Pawn)
            .Where(item => rule.IsAvailable(item, workTypes, time)).ToList();
        available.AddRange(carried);
        var brawler = pawn.Pawn.story.traits.HasTrait(TraitDefOf.Brawler);
        available.RemoveAll(item =>
            (brawler && item.def.IsRangedWeapon) ||
            !ToolManagement.CanEquip(pawn.Pawn, item, EquipmentRole.Tool));
        return (available, carried);
    }

    private static bool HasAssignedDefinition(PawnCache pawn, Thing item)
    {
        return pawn.AssignedWeapons.Keys.Any(assigned => assigned.def == item.def);
    }

    private static IOrderedEnumerable<Thing> Rank(IEnumerable<Thing> candidates,
        Func<Thing, float> score, Func<Thing, bool> preferred, List<Thing> carried)
    {
        return candidates.OrderByDescending(score).ThenByDescending(preferred)
            .ThenByDescending(carried.Contains).ThenBy(item => item.GetHashCode());
    }

    internal void Run()
    {
        UpdatePrimaryWeapons();
        UpdateRangedSidearms();
        UpdateMeleeSidearms();
        UpdateTools();
        foreach (var pawn in pawns.Where(pc => pc.AssignedWeapons.Any()))
        {
            equipmentManager.LogMessage(
                $"Assigned weapons for {pawn.Pawn.LabelShortCap} = {string.Join(", ", pawn.AssignedWeapons.Select(pair => $"{pair.Key.LabelCap} ({pair.Value})"))}");
        }
        foreach (var pawn in EligiblePawns().Where(pc => pc.AssignedLoadout!.DropUnassignedWeapons))
        {
            management.CleanUpUnassignedWeapons(pawn.Pawn, pawn.AssignedWeapons,
                equipmentManager.LogMessage);
        }
    }

    private void UpdateAmmo(PawnCache pawn, Thing weapon, RangedWeaponRule rule)
    {
        if (!CombatExtendedHelper.EnableAmmoSystem) { return; }
        var weaponCache = equipmentManager.GetRangedWeaponCache(weapon, time);
        var ammoDefs = weaponCache.AmmoTypes.ToList();
        var pawnAmmo = pawn.Pawn.inventory.innerContainer.InnerListForReading
            .Where(thing => ammoDefs.Contains(thing.def)).ToList();
        var mapAmmo = ammoDefs.SelectMany(def => map.listerThings.ThingsOfDef(def)).ToList();
        var currentAmmo = pawnAmmo.Sum(thing => thing.stackCount) + pawn.AssignedAmmo
            .Where(pair => ammoDefs.Contains(pair.Key.def)).Sum(pair => pair.Value);
        equipmentManager.LogMessage(
            $"{pawn.Pawn.LabelShortCap}'s ammo count for {weapon.LabelCapNoCount} = {currentAmmo}");
        var targetAmmoCount = weaponCache.IsAmmo ? 5 : rule.AmmoCount;
        if (currentAmmo < targetAmmoCount)
        {
            foreach (var ammoDef in ammoDefs.OrderByDescending(def => def.BaseMarketValue))
            {
                foreach (var ammoStack in mapAmmo.Where(thing => thing.def == ammoDef))
                {
                    if (ammoStack.IsForbidden(pawn.Pawn)) { continue; }
                    var assignedCount = pawns.Sum(pc => pc.AssignedAmmo.TryGetValue(ammoStack));
                    if (assignedCount >= ammoStack.stackCount) { continue; }
                    var countToPickup = Math.Min(ammoStack.stackCount - assignedCount,
                        targetAmmoCount - currentAmmo);
                    if (countToPickup <= 0 || !pawn.Pawn.CanReserve(ammoStack, 10, countToPickup))
                    {
                        continue;
                    }
                    pawn.AssignedAmmo[ammoStack] = pawn.AssignedAmmo.GetValueOrDefault(ammoStack) +
                        countToPickup;
                    currentAmmo += countToPickup;
                    equipmentManager.LogMessage(
                        $"Assigning {countToPickup} of {ammoStack.LabelShortCap} to {pawn.Pawn.LabelShortCap} (ammo count = {currentAmmo})");
                    management.RequestAmmo(pawn.Pawn, weapon, ammoStack, countToPickup);
                }
            }
        }
        else
        {
            while (currentAmmo > targetAmmoCount)
            {
                var ammoStack = pawnAmmo.Where(t => t.stackCount > 0).OrderBy(t => t.MarketValue)
                    .FirstOrDefault();
                if (ammoStack == null) { break; }
                var countToDrop = Math.Min(ammoStack.stackCount, currentAmmo - targetAmmoCount);
                if (countToDrop <= 0) { break; }
                management.DropAmmo(pawn.Pawn, ammoStack.def, countToDrop);
                currentAmmo -= countToDrop;
                equipmentManager.LogMessage(
                    $"Dropping {countToDrop} of {ammoStack.LabelShortCap} from {pawn.Pawn.LabelShortCap}'s inventory (ammo count = {currentAmmo})");
                if (ammoStack.stackCount <= 0) { _ = pawnAmmo.Remove(ammoStack); }
            }
        }
    }

    internal static void UpdateLoadouts(EquipmentManagerGameComponent equipmentManager,
        IReadOnlyCollection<PawnCache> pawns)
    {
        foreach (var loadout in equipmentManager.GetLoadouts()
                     .Where(loadout => loadout.Priority > 0).OrderByDescending(loadout =>
                         loadout.PassionLimits.Count + loadout.PawnCapacityLimits.Count +
                         loadout.PawnCapacityWeights.Count + loadout.PawnTraits.Count +
                         loadout.PawnWorkCapacities.Count + loadout.SkillLimits.Count +
                         loadout.SkillWeights.Count + loadout.StatLimits.Count +
                         loadout.StatWeights.Count).ThenByDescending(loadout => loadout.Priority))
        {
            var availablePawns = pawns.Where(pc => pc.IsAvailable(loadout)).ToList();
            if (availablePawns.Count == 0) { continue; }
            var totalPriority = availablePawns.SelectMany(pc => pc.AvailableLoadouts.Keys)
                .Distinct().Sum(l => l.Priority);
            if (totalPriority == 0) { continue; }
            var priorityShare = (float)loadout.Priority / totalPriority;
            var targetCount = (int)Math.Ceiling(availablePawns.Count * priorityShare);
            var assignedPawnsCount = availablePawns.Count(pc => pc.AssignedLoadout == loadout);
            while (assignedPawnsCount < targetCount)
            {
                var pawn = availablePawns.Where(pc => pc.AssignedLoadout == null && pc.AutoLoadout)
                    .OrderByDescending(pc => pc.AvailableLoadouts[loadout])
                    .ThenBy(pc => pc.Pawn.GetHashCode()).FirstOrDefault();
                if (pawn == null) { break; }
                pawn.AssignedLoadout = loadout;
                assignedPawnsCount++;
            }
        }
        foreach (var pawn in pawns)
        {
            if (pawn.AutoLoadout && pawn.ShouldUpdateEquipment)
            {
                equipmentManager.RememberAutomaticLoadout(pawn.Pawn, pawn.AssignedLoadout);
            }
            pawn.AssignedWeapons.Clear();
            pawn.AssignedAmmo.Clear();
        }
        equipmentManager.LogMessage(
            $"Loadouts: {string.Join(", ", pawns.Where(pc => pc.AssignedLoadout != null).Select(pc => $"{pc.Pawn.LabelShortCap} = {pc.AssignedLoadout!.Label}"))}");
    }

    private void UpdateMeleeSidearms()
    {
        var claims = GetExistingClaims();
        foreach (var pawn in EligiblePawns())
        {
            var preferred = management.GetRememberedPreference(pawn.Pawn);
            foreach (var id in pawn.AssignedLoadout!.MeleeSidearmRules)
            {
                var rule = equipmentManager.GetMeleeWeaponRule(id);
                if (rule == null) { continue; }
                AssignSidearms(pawn, claims, EquipmentRole.MeleeSidearm, "melee sidearm", rule,
                    rule.EquipMode, rule.GetCurrentlyAvailableItems(map, time),
                    item => rule.IsAvailable(item, time), item => rule.GetThingScore(item, time),
                    meleePreference: preferred);
            }
        }
    }

    private void UpdatePrimaryWeapons()
    {
        var claims = GetExistingClaims();
        foreach (var pawn in EligiblePawns())
        {
            var loadout = pawn.AssignedLoadout!;
            switch (loadout.PrimaryRuleType)
            {
                case Loadout.PrimaryWeaponType.None:
                    break;
                case Loadout.PrimaryWeaponType.RangedWeapon:
                    AssignPrimaryRanged(pawn, claims);
                    break;
                case Loadout.PrimaryWeaponType.MeleeWeapon:
                    AssignPrimaryMelee(pawn, claims);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }

    private void UpdateRangedSidearms()
    {
        var claims = GetExistingClaims();
        foreach (var pawn in EligiblePawns())
        {
            foreach (var id in pawn.AssignedLoadout!.RangedSidearmRules)
            {
                var rule = equipmentManager.GetRangedWeaponRule(id);
                if (rule == null) { continue; }
                AssignSidearms(pawn, claims, EquipmentRole.RangedSidearm, "ranged sidearm", rule,
                    rule.EquipMode, rule.GetCurrentlyAvailableItems(map, time),
                    item => rule.IsAvailable(item, time), item => rule.GetThingScore(item, time),
                    item => UpdateAmmo(pawn, item, rule));
            }
        }
    }

    private void UpdateTools()
    {
        var claims = GetExistingClaims();
        foreach (var pawn in EligiblePawns())
        {
            if (pawn.AssignedLoadout!.ToolRuleId is not { } id ||
                equipmentManager.GetToolRule(id) is not { } rule) { continue; }
            var workTypes = WorkTypeDefsUtility.WorkTypeDefsInPriorityOrder;
            switch (rule.EquipMode)
            {
                case ItemRule.ToolEquipMode.OneForEveryWorkType:
                    AssignToolsForWorkTypes(pawn, claims, rule,
                        workTypes.Where(wt => wt.visible && !pawn.Pawn.WorkTypeIsDisabled(wt))
                            .ToList());
                    break;
                case ItemRule.ToolEquipMode.OneForEveryAssignedWorkType:
                    AssignToolsForWorkTypes(pawn, claims, rule,
                        workTypes.Where(wt => wt.visible && pawn.Pawn.workSettings.WorkIsActive(wt))
                            .ToList());
                    break;
                case ItemRule.ToolEquipMode.BestOne:
                case ItemRule.ToolEquipMode.AllAvailable:
                    AssignTools(pawn, claims, rule,
                        workTypes.Where(wt => !pawn.Pawn.WorkTypeIsDisabled(wt)).ToList());
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}