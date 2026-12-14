using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using LordKuper.Common;
using PeteTimesSix.SimpleSidearms.Utilities;
using RimWorld;
using SimpleSidearms.rimworld;
using Verse;
using Verse.AI;
// The legacy Contains(Rect, ...) extension needs UnityEngine.CoreModule during overload resolution.
using SidearmExtensions = PeteTimesSix.SimpleSidearms.Extensions;

namespace LordKuper.EquipmentManager;

[UsedImplicitly]
internal class EquipmentManagerMapComponent(Map map) : MapComponent(map)
{
    private readonly HashSet<Pawn> _allPawns = [];
    private readonly Dictionary<Pawn, PawnCache> _pawnCache = [];
    private EquipmentManagerGameComponent? _equipmentManager;
    private bool _hasUpdateTime;
    private bool _managedColonySlaves;
    private RimWorldTime _updateTime;

    private EquipmentManagerGameComponent EquipmentManager =>
        _equipmentManager ??= Current.Game.GetComponent<EquipmentManagerGameComponent>();

    private void AssignAllTools(PawnCache pawn, ToolRule rule, HashSet<Thing> assignedByOthers)
    {
        var workTypes = WorkTypeDefsUtility.WorkTypeDefsInPriorityOrder.Where(wt => !pawn.Pawn.WorkTypeIsDisabled(wt))
            .ToList();
        var availableWeapons = rule.GetCurrentlyAvailableItems(map, workTypes, _updateTime).ToList();
        _ = availableWeapons.RemoveAll(assignedByOthers.Contains);
        var carriedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
            .Where(thing => rule.IsAvailable(thing, workTypes, _updateTime)).ToList();
        availableWeapons.AddRange(carriedWeapons);
        _ = availableWeapons.RemoveAll(thing => !EquipmentUtility.CanEquip(thing, pawn.Pawn) || (thing.Spawned &&
            pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap != null &&
            !pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap[thing.Position]));
        if (pawn.Pawn.story.traits.HasTrait(TraitDefOf.Brawler))
        {
            _ = availableWeapons.RemoveAll(thing => thing.def.IsRangedWeapon);
        }
        foreach (var weapon in availableWeapons.Where(weapon =>
                     pawn.AssignedWeapons.Keys.All(thing => thing.def != weapon.def) &&
                     (carriedWeapons.Contains(weapon) ||
                         StatCalculator.CanPickupSidearmInstance((ThingWithComps)weapon, pawn.Pawn, out _))))
        {
            pawn.AssignedWeapons.Add(weapon, "tool");
            _ = assignedByOthers.Add(weapon);
            if (carriedWeapons.Contains(weapon))
            {
                var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
                if (!sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(weapon)))
                {
                    sidearmMemory.InformOfAddedSidearm(weapon);
                }
            }
            else
            {
                var defPair = SidearmExtensions.toThingDefStuffDefPair(weapon);
                var inferiorCarried = carriedWeapons.Where(w => SidearmExtensions.toThingDefStuffDefPair(w) == defPair).ToList();
                foreach (var inferior in inferiorCarried)
                {
                    WeaponAssingment.DropSidearm(pawn.Pawn, (ThingWithComps)inferior, true, true);
                    if (inferior.Spawned) { inferior.SetForbidden(false, false); }
                    _ = assignedByOthers.Add(inferior);
                }
                _ = pawn.Pawn.jobs.TryTakeOrderedJob(
                    JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, (LocalTargetInfo)weapon),
                    requestQueueing: ShouldRequestQueueing(pawn));
            }
        }
    }

    private void AssignBestTool(PawnCache pawn, ToolRule rule, HashSet<Thing> assignedByOthers)
    {
        var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
        var workTypes = WorkTypeDefsUtility.WorkTypeDefsInPriorityOrder.Where(wt => !pawn.Pawn.WorkTypeIsDisabled(wt))
            .ToList();
        var availableWeapons = rule.GetCurrentlyAvailableItems(map, workTypes, _updateTime).ToList();
        _ = availableWeapons.RemoveAll(assignedByOthers.Contains);
        var carriedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
            .Where(thing => rule.IsAvailable(thing, workTypes, _updateTime)).ToList();
        availableWeapons.AddRange(carriedWeapons);
        if (pawn.Pawn.story.traits.HasTrait(TraitDefOf.Brawler))
        {
            _ = availableWeapons.RemoveAll(thing => thing.def.IsRangedWeapon);
        }
        _ = availableWeapons.RemoveAll(thing => !EquipmentUtility.CanEquip(thing, pawn.Pawn) || (thing.Spawned &&
            pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap != null &&
            !pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap[thing.Position]));
        var bestWeapon = availableWeapons
            .Where(thing => carriedWeapons.Contains(thing) ||
                StatCalculator.CanPickupSidearmInstance((ThingWithComps)thing, pawn.Pawn, out _))
            .OrderByDescending(thing => rule.GetThingScore(thing, workTypes, _updateTime))
            .ThenByDescending(thing => sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(thing)))
            .ThenByDescending(carriedWeapons.Contains).ThenBy(thing => thing.GetHashCode()).FirstOrDefault();
        if (bestWeapon == null) { return; }
        if (pawn.AssignedWeapons.Keys.Any(thing => thing.def == bestWeapon.def)) { return; }
        pawn.AssignedWeapons.Add(bestWeapon, "tool");
        _ = assignedByOthers.Add(bestWeapon);
        if (carriedWeapons.Contains(bestWeapon))
        {
            if (!sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(bestWeapon)))
            {
                sidearmMemory.InformOfAddedSidearm(bestWeapon);
            }
        }
        else
        {
            var defPair = SidearmExtensions.toThingDefStuffDefPair(bestWeapon);
            var inferiorCarried = carriedWeapons.Where(w => SidearmExtensions.toThingDefStuffDefPair(w) == defPair).ToList();
            foreach (var inferior in inferiorCarried)
            {
                WeaponAssingment.DropSidearm(pawn.Pawn, (ThingWithComps)inferior, true, true);
                if (inferior.Spawned) { inferior.SetForbidden(false, false); }
                _ = assignedByOthers.Add(inferior);
            }
            _ = pawn.Pawn.jobs.TryTakeOrderedJob(
                JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, (LocalTargetInfo)bestWeapon),
                requestQueueing: ShouldRequestQueueing(pawn));
        }
    }

    private void AssignPrimaryMeleeWeapon(PawnCache pawn, HashSet<Thing> assignedByOthers)
    {
        var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
        sidearmMemory.primaryWeaponMode = Enums.PrimaryWeaponMode.Melee;
        if (pawn.AssignedLoadout!.PrimaryMeleeWeaponRuleId == null) { return; }
        var rule = EquipmentManager.GetMeleeWeaponRule((int)pawn.AssignedLoadout.PrimaryMeleeWeaponRuleId);
        if (rule == null) { return; }
        var availableWeapons = rule.GetCurrentlyAvailableItems(map, _updateTime).ToList();
        var carriedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
            .Where(weapon => rule.IsAvailable(weapon, _updateTime)).ToList();
        availableWeapons.AddRange(carriedWeapons);
        _ = availableWeapons.RemoveAll(assignedByOthers.Contains);
        _ = availableWeapons.RemoveAll(thing => !EquipmentUtility.CanEquip(thing, pawn.Pawn) || (thing.Spawned &&
            pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap != null &&
            !pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap[thing.Position]));
        var bestWeapon = availableWeapons.OrderByDescending(thing => rule.GetThingScore(thing, _updateTime))
            .ThenByDescending(thing => sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(thing)))
            .ThenByDescending(carriedWeapons.Contains).ThenBy(thing => thing.GetHashCode()).FirstOrDefault();
        if (bestWeapon == null) { return; }
        pawn.AssignedWeapons.Add(bestWeapon, "primary");
        _ = assignedByOthers.Add(bestWeapon);
        if (carriedWeapons.Contains(bestWeapon))
        {
            var defPair = SidearmExtensions.toThingDefStuffDefPair(bestWeapon);
            if (sidearmMemory.RememberedWeapons.Contains(defPair))
            {
                sidearmMemory.SetMeleeWeaponTypeAsPreferred(defPair);
            }
            else { sidearmMemory.InformOfAddedPrimary(bestWeapon); }
        }
        else
        {
            _ = pawn.Pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Equip, (LocalTargetInfo)bestWeapon),
                requestQueueing: ShouldRequestQueueing(pawn));
        }
    }

    private void AssignPrimaryRangedWeapon(PawnCache pawn, HashSet<Thing> assignedByOthers)
    {
        var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
        sidearmMemory.primaryWeaponMode = Enums.PrimaryWeaponMode.Ranged;
        if (pawn.AssignedLoadout!.PrimaryRangedWeaponRuleId == null) { return; }
        var rule = EquipmentManager.GetRangedWeaponRule((int)pawn.AssignedLoadout.PrimaryRangedWeaponRuleId);
        if (rule == null) { return; }
        var availableWeapons = rule.GetCurrentlyAvailableItems(map, _updateTime).ToList();
        var carriedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
            .Where(weapon => rule.IsAvailable(weapon, _updateTime)).ToList();
        availableWeapons.AddRange(carriedWeapons);
        _ = availableWeapons.RemoveAll(assignedByOthers.Contains);
        _ = availableWeapons.RemoveAll(thing => !EquipmentUtility.CanEquip(thing, pawn.Pawn) || (thing.Spawned &&
            pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap != null &&
            !pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap[thing.Position]));
        var weaponScores = availableWeapons.ToDictionary(thing => thing,
            thing => rule.GetThingScore(thing, _updateTime));
        var bestWeapon = availableWeapons.OrderByDescending(thing => weaponScores[thing])
            .ThenByDescending(thing => sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(thing)))
            .ThenByDescending(carriedWeapons.Contains).ThenBy(thing => thing.GetHashCode()).FirstOrDefault();
        if (bestWeapon == null) { return; }
        pawn.AssignedWeapons.Add(bestWeapon, "primary");
        _ = assignedByOthers.Add(bestWeapon);
        if (carriedWeapons.Contains(bestWeapon))
        {
            var defPair = SidearmExtensions.toThingDefStuffDefPair(bestWeapon);
            if (sidearmMemory.RememberedWeapons.Contains(defPair))
            {
                sidearmMemory.SetRangedWeaponTypeAsDefault(defPair);
            }
            else { sidearmMemory.InformOfAddedPrimary(bestWeapon); }
        }
        else
        {
            _ = pawn.Pawn.jobs.TryTakeOrderedJob(JobMaker.MakeJob(JobDefOf.Equip, (LocalTargetInfo)bestWeapon),
                requestQueueing: ShouldRequestQueueing(pawn));
        }
        UpdateAmmo(pawn, bestWeapon, rule);
    }

    private void AssignToolsForWorkTypes(PawnCache pawn, ToolRule rule, List<WorkTypeDef> workTypes,
        HashSet<Thing> assignedByOthers)
    {
        var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
        var availableWeapons = rule.GetCurrentlyAvailableItems(map, workTypes, _updateTime).ToList();
        _ = availableWeapons.RemoveAll(assignedByOthers.Contains);
        _ = availableWeapons.RemoveAll(thing =>
            !StatCalculator.CanPickupSidearmInstance((ThingWithComps)thing, pawn.Pawn, out _));
        var carriedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
            .Where(thing => rule.IsAvailable(thing, workTypes, _updateTime)).ToList();
        availableWeapons.AddRange(carriedWeapons);
        if (pawn.Pawn.story.traits.HasTrait(TraitDefOf.Brawler))
        {
            _ = availableWeapons.RemoveAll(thing => thing.def.IsRangedWeapon);
        }
        _ = availableWeapons.RemoveAll(thing => !EquipmentUtility.CanEquip(thing, pawn.Pawn) || (thing.Spawned &&
            pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap != null &&
            !pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap[thing.Position]));
        foreach (var workType in workTypes)
        {
            var things = availableWeapons.Where(thing => carriedWeapons.Contains(thing) ||
                StatCalculator.CanPickupSidearmInstance((ThingWithComps)thing, pawn.Pawn, out _)).ToList();
            var bestWeapon = things.OrderByDescending(thing => rule.GetThingScore(thing, [workType], _updateTime))
                .ThenByDescending(thing => sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(thing)))
                .ThenByDescending(carriedWeapons.Contains).ThenBy(thing => thing.GetHashCode()).FirstOrDefault();
            if (bestWeapon == null) { continue; }
            if (pawn.AssignedWeapons.Keys.Any(thing => thing.def == bestWeapon.def)) { continue; }
            pawn.AssignedWeapons.Add(bestWeapon, $"tool_{workType.labelShort}");
            _ = assignedByOthers.Add(bestWeapon);
            if (carriedWeapons.Contains(bestWeapon))
            {
                if (!sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(bestWeapon)))
                {
                    sidearmMemory.InformOfAddedSidearm(bestWeapon);
                }
            }
            else
            {
                var defPair = SidearmExtensions.toThingDefStuffDefPair(bestWeapon);
                var inferiorCarried = carriedWeapons.Where(w => SidearmExtensions.toThingDefStuffDefPair(w) == defPair).ToList();
                foreach (var inferior in inferiorCarried)
                {
                    WeaponAssingment.DropSidearm(pawn.Pawn, (ThingWithComps)inferior, true, true);
                    if (inferior.Spawned) { inferior.SetForbidden(false, false); }
                    _ = assignedByOthers.Add(inferior);
                }
                _ = pawn.Pawn.jobs.TryTakeOrderedJob(
                    JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, (LocalTargetInfo)bestWeapon),
                    requestQueueing: ShouldRequestQueueing(pawn));
            }
        }
    }

    public override void MapComponentTick()
    {
        base.MapComponentTick();
        if (!map.IsPlayerHome) { return; }
        if (Find.TickManager.CurTimeSpeed == TimeSpeed.Paused || Find.TickManager.TicksGame % 60 != 0) { return; }
        var mapTime = RimWorldTime.GetMapTime(map);
        var hoursPassed = _hasUpdateTime ? mapTime - _updateTime : float.MaxValue;
        var manageColonySlaves = EquipmentManagerMod.ManageColonySlaves;
        if (hoursPassed < 6f && _managedColonySlaves == manageColonySlaves) { return; }
        if (_managedColonySlaves != manageColonySlaves) { _pawnCache.Clear(); }
        _updateTime = mapTime;
        _hasUpdateTime = true;
        _managedColonySlaves = manageColonySlaves;
        EquipmentManager.LogMessage(
            $"Updating equipment at year={_updateTime.Year}, day={_updateTime.Day}, hour={_updateTime.Hour:N1} ====================");
        EquipmentManager.PruneDestroyedThingCaches();
        UpdatePawnCache();
        UpdateLoadouts();
        UpdatePrimaryWeapons();
        UpdateRangedSidearms();
        UpdateMeleeSidearms();
        UpdateTools();
        foreach (var pawn in _pawnCache.Values.Where(pc => pc.AssignedWeapons.Any()))
        {
            EquipmentManager.LogMessage(
                $"Assigned weapons for {pawn.Pawn.LabelShortCap} = {string.Join(", ", pawn.AssignedWeapons.Select(pair => $"{pair.Key.LabelCap} ({pair.Value})"))}");
        }
        RemoveUnassignedWeapons();
    }

    private void RemoveUnassignedWeapons()
    {
        foreach (var pawn in _pawnCache.Values.Where(pc =>
                     pc.ShouldUpdateEquipment && (pc.AssignedLoadout?.DropUnassignedWeapons ?? false)))
        {
            var unassignedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
                .Where(weapon => !pawn.AssignedWeapons.ContainsKey(weapon)).ToList();
            if (unassignedWeapons.Any())
            {
                EquipmentManager.LogMessage(
                    $"Dropping {string.Join(", ", unassignedWeapons.Select(thing => thing.LabelCapNoCount))} from {pawn.Pawn.LabelShortCap}'s inventory");
            }
            foreach (var weapon in unassignedWeapons)
            {
                WeaponAssingment.DropSidearm(pawn.Pawn, weapon, true, true);
                if (weapon.Spawned) { weapon.SetForbidden(false, false); }
            }
            var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
            foreach (var weapon in sidearmMemory.RememberedWeapons.Where(weapon =>
                         pawn.AssignedWeapons.Keys.All(thing => SidearmExtensions.toThingDefStuffDefPair(thing) != weapon)).ToList())
            {
                EquipmentManager.LogMessage($"Forgetting {weapon.thing.LabelCap} for {pawn.Pawn.LabelShortCap}");
                sidearmMemory.ForgetSidearmMemory(weapon);
            }
            foreach (var rememberedWeapon in sidearmMemory.RememberedWeapons.Distinct().ToList())
            {
                while (sidearmMemory.RememberedWeapons.Count(w => w == rememberedWeapon) > 1)
                {
                    sidearmMemory.ForgetSidearmMemory(rememberedWeapon);
                }
            }
        }
    }

    private static bool ShouldRequestQueueing(PawnCache pawn)
    {
        return pawn.Pawn.CurJob != null;
    }

    private void UpdateAmmo(PawnCache pawn, Thing weapon, RangedWeaponRule rule)
    {
        if (!CombatExtendedHelper.EnableAmmoSystem) { return; }
        var weaponCache = EquipmentManager.GetRangedWeaponCache(weapon, _updateTime);
        var ammoDefs = weaponCache.AmmoTypes.ToList();
        var pawnAmmo = pawn.Pawn.inventory.innerContainer.InnerListForReading
            .Where(thing => ammoDefs.Contains(thing.def)).ToList();
        var mapAmmo = ammoDefs.SelectMany(def => map.listerThings.ThingsOfDef(def)).ToList();
        var currentAmmo = pawnAmmo.Sum(thing => thing.stackCount) + pawn.AssignedAmmo
            .Where(pair => ammoDefs.Contains(pair.Key.def)).Sum(pair => pair.Value);
        EquipmentManager.LogMessage(
            $"{pawn.Pawn.LabelShortCap}'s ammo count for {weapon.LabelCapNoCount} = {currentAmmo}");
        var targetAmmoCount = weaponCache.IsAmmo ? 5 : rule.AmmoCount;
        if (currentAmmo < targetAmmoCount)
        {
            foreach (var ammoDef in ammoDefs.OrderByDescending(def => def.BaseMarketValue))
            {
                foreach (var ammoStack in mapAmmo.Where(thing => thing.def == ammoDef))
                {
                    if (ammoStack.IsForbidden(pawn.Pawn)) { continue; }
                    var assignedCount = _pawnCache.Values.Sum(pc => pc.AssignedAmmo.TryGetValue(ammoStack));
                    if (assignedCount >= ammoStack.stackCount) { continue; }
                    var countToPickup = Math.Min(ammoStack.stackCount - assignedCount, targetAmmoCount - currentAmmo);
                    if (countToPickup <= 0 || !pawn.Pawn.CanReserve(ammoStack, 10, countToPickup)) { continue; }
                    pawn.AssignedAmmo[ammoStack] = pawn.AssignedAmmo.GetValueOrDefault(ammoStack) + countToPickup;
                    currentAmmo += countToPickup;
                    EquipmentManager.LogMessage(
                        $"Assigning {countToPickup} of {ammoStack.LabelShortCap} to {pawn.Pawn.LabelShortCap} (ammo count = {currentAmmo})");
                    var job = JobMaker.MakeJob(JobDefOf.TakeCountToInventory, ammoStack);
                    job.count = countToPickup;
                    _ = pawn.Pawn.jobs.TryTakeOrderedJob(job, requestQueueing: ShouldRequestQueueing(pawn));
                }
            }
        }
        else
        {
            while (currentAmmo > targetAmmoCount)
            {
                var ammoStack = pawnAmmo.Where(t => t.stackCount > 0).OrderBy(t => t.MarketValue).FirstOrDefault();
                if (ammoStack == null) { break; }
                var countToDrop = Math.Min(ammoStack.stackCount, currentAmmo - targetAmmoCount);
                if (countToDrop <= 0) { break; }
                pawn.Pawn.inventory.DropCount(ammoStack.def, countToDrop, unforbid: true);
                currentAmmo -= countToDrop;
                EquipmentManager.LogMessage(
                    $"Dropping {countToDrop} of {ammoStack.LabelShortCap} from {pawn.Pawn.LabelShortCap}'s inventory (ammo count = {currentAmmo})");
                if (ammoStack.stackCount <= 0) { _ = pawnAmmo.Remove(ammoStack); }
            }
        }
    }

    private void UpdateLoadouts()
    {
        foreach (var loadout in EquipmentManager.GetAutomaticLoadouts().Where(loadout => loadout.Priority > 0)
                     .OrderByDescending(loadout => loadout.PassionLimits.Count + loadout.PawnCapacityLimits.Count +
                         loadout.PawnCapacityWeights.Count + loadout.PawnTraits.Count +
                         loadout.PawnWorkCapacities.Count + loadout.SkillLimits.Count + loadout.SkillWeights.Count +
                         loadout.StatLimits.Count + loadout.StatWeights.Count)
                     .ThenByDescending(loadout => loadout.Priority))
        {
            var availablePawns = _pawnCache.Values.Where(pc => pc.IsAvailable(loadout)).ToList();
            if (availablePawns.Count == 0) { continue; }
            var totalPriority = availablePawns.SelectMany(pc => pc.AvailableLoadouts.Keys).Distinct()
                .Sum(l => l.Priority);
            if (totalPriority == 0) { continue; }
            var priorityShare = (float)loadout.Priority / totalPriority;
            var targetCount = (int)Math.Ceiling(availablePawns.Count * priorityShare);
            var assignedPawnsCount = availablePawns.Count(pc => pc.AssignedLoadout == loadout);
            while (assignedPawnsCount < targetCount)
            {
                var pawn = availablePawns.Where(pc => pc.AssignedLoadout == null && pc.AutoLoadout)
                    .OrderByDescending(pc => pc.AvailableLoadouts[loadout]).ThenBy(pc => pc.Pawn.GetHashCode())
                    .FirstOrDefault();
                if (pawn == null) { break; }
                pawn.AssignedLoadout = loadout;
                assignedPawnsCount++;
            }
        }
        foreach (var pawn in _pawnCache.Values)
        {
            if (pawn.AutoLoadout && pawn.AssignedLoadout != null)
            {
                EquipmentManager.RememberAutomaticLoadout(pawn.Pawn, pawn.AssignedLoadout);
            }
            pawn.AssignedWeapons.Clear();
            pawn.AssignedAmmo.Clear();
        }
        EquipmentManager.LogMessage(
            $"Loadouts: {string.Join(", ", _pawnCache.Values.Where(pc => pc.AssignedLoadout != null).Select(pc => $"{pc.Pawn.LabelShortCap} = {pc.AssignedLoadout!.Label}"))}");
    }

    private void UpdateMeleeSidearms()
    {
        var assignedByOthers = new HashSet<Thing>(_pawnCache.Values.SelectMany(pc => pc.AssignedWeapons.Keys));
        foreach (var pawn in _pawnCache.Values.Where(pc => pc.ShouldUpdateEquipment && pc.AssignedLoadout != null))
        {
            var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
            foreach (var rule in pawn.AssignedLoadout!.MeleeSidearmRules.Select(EquipmentManager.GetMeleeWeaponRule)
                         .Where(rule => rule != null))
            {
                var availableWeapons = rule!.GetCurrentlyAvailableItems(map, _updateTime).ToList();
                _ = availableWeapons.RemoveAll(thing =>
                    !StatCalculator.CanPickupSidearmInstance((ThingWithComps)thing, pawn.Pawn, out _));
                var carriedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
                    .Where(weapon => rule.IsAvailable(weapon, _updateTime)).ToList();
                availableWeapons.AddRange(carriedWeapons);
                _ = availableWeapons.RemoveAll(assignedByOthers.Contains);
                _ = availableWeapons.RemoveAll(thing => !EquipmentUtility.CanEquip(thing, pawn.Pawn) ||
                    (thing.Spawned && pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap != null &&
                        !pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap[thing.Position]));
                switch (rule.EquipMode)
                {
                    case ItemRule.WeaponEquipMode.BestOne:
                        var bestWeapon = availableWeapons
                            .Where(thing => carriedWeapons.Contains(thing) ||
                                StatCalculator.CanPickupSidearmInstance((ThingWithComps)thing, pawn.Pawn, out _))
                            .OrderByDescending(thing => rule.GetThingScore(thing, _updateTime))
                            .ThenByDescending(thing =>
                                sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(thing)))
                            .ThenByDescending(carriedWeapons.Contains).ThenBy(thing => thing.GetHashCode())
                            .FirstOrDefault();
                        if (bestWeapon == null) { continue; }
                        if (pawn.AssignedWeapons.Keys.Any(thing => thing.def == bestWeapon.def)) { continue; }
                        pawn.AssignedWeapons.Add(bestWeapon, "melee sidearm");
                        assignedByOthers.Add(bestWeapon);
                        if (carriedWeapons.Contains(bestWeapon))
                        {
                            if (!sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(bestWeapon)))
                            {
                                sidearmMemory.InformOfAddedSidearm(bestWeapon);
                            }
                        }
                        else
                        {
                            var meleeBestDefPair = SidearmExtensions.toThingDefStuffDefPair(bestWeapon);
                            var meleeInferiorCarried = carriedWeapons
                                .Where(w => SidearmExtensions.toThingDefStuffDefPair(w) == meleeBestDefPair).ToList();
                            foreach (var inferior in meleeInferiorCarried)
                            {
                                WeaponAssingment.DropSidearm(pawn.Pawn, (ThingWithComps)inferior, true, true);
                                if (inferior.Spawned) { inferior.SetForbidden(false, false); }
                                _ = assignedByOthers.Add(inferior);
                            }
                            _ = pawn.Pawn.jobs.TryTakeOrderedJob(
                                JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, (LocalTargetInfo)bestWeapon),
                                requestQueueing: ShouldRequestQueueing(pawn));
                        }
                        break;
                    case ItemRule.WeaponEquipMode.AllAvailable:
                        foreach (var weapon in availableWeapons.Where(weapon =>
                                     pawn.AssignedWeapons.Keys.All(thing => thing.def != weapon.def) &&
                                     (carriedWeapons.Contains(weapon) ||
                                         StatCalculator.CanPickupSidearmInstance((ThingWithComps)weapon, pawn.Pawn,
                                             out _))))
                        {
                            pawn.AssignedWeapons.Add(weapon, "melee sidearm");
                            assignedByOthers.Add(weapon);
                            if (carriedWeapons.Contains(weapon))
                            {
                                if (!sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(weapon)))
                                {
                                    sidearmMemory.InformOfAddedSidearm(weapon);
                                }
                            }
                            else
                            {
                                var meleeAllDefPair = SidearmExtensions.toThingDefStuffDefPair(weapon);
                                var meleeAllInferiorCarried = carriedWeapons
                                    .Where(w => SidearmExtensions.toThingDefStuffDefPair(w) == meleeAllDefPair).ToList();
                                foreach (var inferior in meleeAllInferiorCarried)
                                {
                                    WeaponAssingment.DropSidearm(pawn.Pawn, (ThingWithComps)inferior, true, true);
                                    if (inferior.Spawned) { inferior.SetForbidden(false, false); }
                                    _ = assignedByOthers.Add(inferior);
                                }
                                _ = pawn.Pawn.jobs.TryTakeOrderedJob(
                                    JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, (LocalTargetInfo)weapon),
                                    requestQueueing: new[] { JobDefOf.Equip, SidearmsDefOf.EquipSecondary }.Contains(
                                        pawn.Pawn.CurJob?.def));
                            }
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }
    }

    private void UpdatePawnCache()
    {
        _allPawns.Clear();
        _allPawns.AddRange(map.mapPawns.FreeColonistsSpawned.Where(pawn =>
            pawn.Faction == Faction.OfPlayer && !pawn.HasExtraHomeFaction() && !pawn.HasExtraMiniFaction() &&
            pawn.GuestStatus == null));
        _allPawns.AddRange(EquipmentManagerGameComponent.GetEligibleColonySlaves(map));
        foreach (var pawn in _pawnCache.Keys.Where(p => !_allPawns.Contains(p)).ToList())
        {
            _ = _pawnCache.Remove(pawn);
        }
        foreach (var pawn in _allPawns)
        {
            if (!_pawnCache.TryGetValue(pawn, out var pawnCache))
            {
                pawnCache = new PawnCache(pawn);
                _pawnCache[pawn] = pawnCache;
            }
            pawnCache.Update(_updateTime);
        }
        EquipmentManager.LogMessage(
            $"Pawns: {string.Join("; ", _pawnCache.Values.Select(pc => $"{pc.Pawn.LabelShortCap} ({pc.AssignedLoadout?.Label ?? "None"}, {(pc.AutoLoadout ? "auto" : "manual")}) [{(pc.ShouldUpdateEquipment ? "updating" : "not updating")}]"))}");
    }

    private void UpdatePrimaryWeapons()
    {
        var assignedByOthers = new HashSet<Thing>(_pawnCache.Values.SelectMany(pc => pc.AssignedWeapons.Keys));
        foreach (var pawn in _pawnCache.Values.Where(pc => pc.ShouldUpdateEquipment && pc.AssignedLoadout != null))
        {
            switch (pawn.AssignedLoadout!.PrimaryRuleType)
            {
                case Loadout.PrimaryWeaponType.None:
                    break;
                case Loadout.PrimaryWeaponType.RangedWeapon:
                    AssignPrimaryRangedWeapon(pawn, assignedByOthers);
                    break;
                case Loadout.PrimaryWeaponType.MeleeWeapon:
                    AssignPrimaryMeleeWeapon(pawn, assignedByOthers);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }

    private void UpdateRangedSidearms()
    {
        var assignedByOthers = new HashSet<Thing>(_pawnCache.Values.SelectMany(pc => pc.AssignedWeapons.Keys));
        foreach (var pawn in _pawnCache.Values.Where(pc => pc.ShouldUpdateEquipment && pc.AssignedLoadout != null))
        {
            foreach (var rule in pawn.AssignedLoadout!.RangedSidearmRules.Select(EquipmentManager.GetRangedWeaponRule)
                         .Where(rule => rule != null))
            {
                var sidearmMemory = CompSidearmMemory.GetMemoryCompForPawn(pawn.Pawn);
                var availableWeapons = rule!.GetCurrentlyAvailableItems(map, _updateTime).ToList();
                var carriedWeapons = SidearmExtensions.GetCarriedWeapons(pawn.Pawn, true, true)
                    .Where(weapon => rule.IsAvailable(weapon, _updateTime)).ToList();
                availableWeapons.AddRange(carriedWeapons);
                _ = availableWeapons.RemoveAll(assignedByOthers.Contains);
                _ = availableWeapons.RemoveAll(thing => !EquipmentUtility.CanEquip(thing, pawn.Pawn) ||
                    (thing.Spawned && pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap != null &&
                        !pawn.Pawn.playerSettings.EffectiveAreaRestrictionInPawnCurrentMap[thing.Position]));
                switch (rule.EquipMode)
                {
                    case ItemRule.WeaponEquipMode.BestOne:
                        var bestWeapon = availableWeapons
                            .Where(thing => carriedWeapons.Contains(thing) ||
                                StatCalculator.CanPickupSidearmInstance((ThingWithComps)thing, pawn.Pawn, out _))
                            .OrderByDescending(thing => rule.GetThingScore(thing, _updateTime))
                            .ThenByDescending(thing =>
                                sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(thing)))
                            .ThenByDescending(carriedWeapons.Contains).ThenBy(thing => thing.GetHashCode())
                            .FirstOrDefault();
                        if (bestWeapon == null || pawn.AssignedWeapons.Keys.Any(thing => thing.def == bestWeapon.def))
                        {
                            continue;
                        }
                        pawn.AssignedWeapons.Add(bestWeapon, "ranged sidearm");
                        assignedByOthers.Add(bestWeapon);
                        if (carriedWeapons.Contains(bestWeapon))
                        {
                            if (!sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(bestWeapon)))
                            {
                                sidearmMemory.InformOfAddedSidearm(bestWeapon);
                            }
                        }
                        else
                        {
                            var rangedBestDefPair = SidearmExtensions.toThingDefStuffDefPair(bestWeapon);
                            var rangedInferiorCarried = carriedWeapons
                                .Where(w => SidearmExtensions.toThingDefStuffDefPair(w) == rangedBestDefPair).ToList();
                            foreach (var inferior in rangedInferiorCarried)
                            {
                                WeaponAssingment.DropSidearm(pawn.Pawn, (ThingWithComps)inferior, true, true);
                                if (inferior.Spawned) { inferior.SetForbidden(false, false); }
                                _ = assignedByOthers.Add(inferior);
                            }
                            _ = pawn.Pawn.jobs.TryTakeOrderedJob(
                                JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, (LocalTargetInfo)bestWeapon),
                                requestQueueing: ShouldRequestQueueing(pawn));
                        }
                        UpdateAmmo(pawn, bestWeapon, rule);
                        break;
                    case ItemRule.WeaponEquipMode.AllAvailable:
                        foreach (var weapon in availableWeapons.Where(weapon =>
                                         pawn.AssignedWeapons.Keys.All(thing => thing.def != weapon.def) &&
                                         (carriedWeapons.Contains(weapon) ||
                                             StatCalculator.CanPickupSidearmInstance((ThingWithComps)weapon, pawn.Pawn,
                                                 out _)))
                                     .OrderByDescending(thing => rule.GetThingScore(thing, _updateTime)))
                        {
                            pawn.AssignedWeapons.Add(weapon, "ranged sidearm");
                            assignedByOthers.Add(weapon);
                            if (carriedWeapons.Contains(weapon))
                            {
                                if (!sidearmMemory.RememberedWeapons.Contains(SidearmExtensions.toThingDefStuffDefPair(weapon)))
                                {
                                    sidearmMemory.InformOfAddedSidearm(weapon);
                                }
                            }
                            else
                            {
                                var rangedAllDefPair = SidearmExtensions.toThingDefStuffDefPair(weapon);
                                var rangedAllInferiorCarried = carriedWeapons
                                    .Where(w => SidearmExtensions.toThingDefStuffDefPair(w) == rangedAllDefPair).ToList();
                                foreach (var inferior in rangedAllInferiorCarried)
                                {
                                    WeaponAssingment.DropSidearm(pawn.Pawn, (ThingWithComps)inferior, true, true);
                                    if (inferior.Spawned) { inferior.SetForbidden(false, false); }
                                    _ = assignedByOthers.Add(inferior);
                                }
                                _ = pawn.Pawn.jobs.TryTakeOrderedJob(
                                    JobMaker.MakeJob(SidearmsDefOf.EquipSecondary, (LocalTargetInfo)weapon),
                                    requestQueueing: ShouldRequestQueueing(pawn));
                            }
                            UpdateAmmo(pawn, weapon, rule);
                        }
                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }
        }
    }

    private void UpdateTools()
    {
        var assignedByOthers = new HashSet<Thing>(_pawnCache.Values.SelectMany(pc => pc.AssignedWeapons.Keys));
        foreach (var pawn in _pawnCache.Values.Where(pc => pc.ShouldUpdateEquipment && pc.AssignedLoadout != null))
        {
            if (pawn.AssignedLoadout!.ToolRuleId == null) { continue; }
            var rule = EquipmentManager.GetToolRule((int)pawn.AssignedLoadout.ToolRuleId);
            if (rule == null) { continue; }
            switch (rule.EquipMode)
            {
                case ItemRule.ToolEquipMode.OneForEveryWorkType:
                    AssignToolsForWorkTypes(pawn, rule,
                        WorkTypeDefsUtility.WorkTypeDefsInPriorityOrder
                            .Where(wt => wt.visible && !pawn.Pawn.WorkTypeIsDisabled(wt)).ToList(), assignedByOthers);
                    break;
                case ItemRule.ToolEquipMode.OneForEveryAssignedWorkType:
                    AssignToolsForWorkTypes(pawn, rule,
                        WorkTypeDefsUtility.WorkTypeDefsInPriorityOrder.Where(wt =>
                            wt.visible && pawn.Pawn.workSettings.WorkIsActive(wt)).ToList(), assignedByOthers);
                    break;
                case ItemRule.ToolEquipMode.BestOne:
                    AssignBestTool(pawn, rule, assignedByOthers);
                    break;
                case ItemRule.ToolEquipMode.AllAvailable:
                    AssignAllTools(pawn, rule, assignedByOthers);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }
    }
}
