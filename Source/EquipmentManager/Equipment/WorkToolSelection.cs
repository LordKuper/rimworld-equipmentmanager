using System;
using System.Collections.Generic;
using System.Linq;
using LordKuper.Common;
using RimWorld;
using UnityEngine;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal static class WorkToolSelection
{
    internal static bool CanUse(Pawn pawn, ThingWithComps item)
    {
        return !item.Destroyed && item.stackCount == 1 &&
            item.def.equipmentType == EquipmentType.Primary && !item.def.destroyOnDrop &&
            item.GetComp<CompEquippable>() != null && item.GetComp<CompBladelinkWeapon>() == null &&
            (!item.def.IsWeapon || !pawn.WorkTagIsDisabled(WorkTags.Violent)) &&
            (!item.def.IsRangedWeapon || pawn.story?.traits.HasTrait(TraitDefOf.Brawler) != true) &&
            EquipmentUtility.CanEquip(item, pawn);
    }

    // The condition curve and item-only preferences rank contenders with an actual
    // outcome gain. The current item remains a valid baseline even if no rule would buy it.
    internal static ThingWithComps? Select(WorkToolContext context, ToolRule rule,
        IReadOnlyList<WorkToolCatalog.Effect> effects, bool temporaryPrimary,
        ThingWithComps? previous, out bool keepTemporary, out string reason,
        Predicate<ThingWithComps>? providerAllows = null)
    {
        var pawn = context.Pawn;
        var primary = pawn.equipment.Primary;
        keepTemporary = false;
        if (context.WorkType is { } workType && !WorkTypeAllowed(pawn, rule, workType))
        {
            reason = "work type excluded by the assigned tool rule";
            return null;
        }
        IReadOnlyCollection<WorkTypeDef> workTypes = context.WorkType is { } type ? [type] : [];
        var time = RimWorldTime.GetMapTime(pawn.Map);
        var stats = effects.Select(effect => effect.Stat).Distinct().ToList();
        HashSet<ThingDef>? workTypeFallback = null;
        var candidates = pawn.inventory.innerContainer.OfType<ThingWithComps>().Where(item =>
                CanUse(pawn, item) && providerAllows?.Invoke(item) != false &&
                rule.IsAvailableForWork(item, workTypes, stats, time, ref workTypeFallback))
            .OrderBy(item => item.thingIDNumber).ToList();
        if (candidates.Count == 0 && !temporaryPrimary)
        {
            reason = "no eligible carried tool";
            return null;
        }
        var projection = new WorkStatProjection(pawn);
        var scores = candidates.Select(item => new Candidate(item)).ToList();
        var currentDeviations = new Dictionary<StatDef, float>();
        var weighted = rule.GetStatWeights().Where(weight => weight.StatDef != null)
            .GroupBy(weight => weight.StatDef!).ToDictionary(weights => weights.Key,
                weights => weights.Sum(weight => weight.Weight));
        var keepGain = 0f;
        foreach (var effect in effects)
        {
            var stat = effect.Stat;
            if (currentDeviations.ContainsKey(stat)) { continue; }
            if (Estimate(projection, context, effect, null) is not { } empty ||
                Estimate(projection, context, effect, primary) is not { } current)
            {
                reason = $"unverified projection for {stat.defName}";
                return null;
            }
            var currentDeviation = current - empty;
            currentDeviations.Add(stat, currentDeviation);
            var oldDeviation = currentDeviation;
            if (temporaryPrimary)
            {
                if (Estimate(projection, context, effect, previous) is not { } old)
                {
                    reason = $"unverified projection for stored primary's {stat.defName}";
                    return null;
                }
                oldDeviation = Mathf.Approximately(old, current) ? currentDeviation : old - empty;
                _ = StatRanges.NormalizeStatValue(stat, oldDeviation);
            }
            _ = StatRanges.NormalizeStatValue(stat, 0f);
            _ = StatRanges.NormalizeStatValue(stat, currentDeviation);
            foreach (var candidate in scores)
            {
                if (Estimate(projection, context, effect, candidate.Item) is not { } outcome)
                {
                    reason =
                        $"unverified projection for {stat.defName} with {candidate.Item.def.defName}";
                    return null;
                }
                var deviation = Mathf.Approximately(outcome, current)
                    ? currentDeviation
                    : outcome - empty;
                candidate.Deviations.Add(stat, deviation);
                _ = StatRanges.NormalizeStatValue(stat, deviation);
            }
            var baseline = StatRanges.NormalizeStatValue(stat, currentDeviation);
            var direction = effect.LowerIsBetter ? -1f : 1f;
            var hasWeight = weighted.TryGetValue(stat, out var weight);
            var importance = hasWeight ? Math.Abs(weight) : 1f;
            keepGain += importance * direction *
                (baseline - StatRanges.NormalizeStatValue(stat, oldDeviation));
            foreach (var candidate in scores)
            {
                var gain = direction *
                    (StatRanges.NormalizeStatValue(stat, candidate.Deviations[stat]) - baseline);
                candidate.MaterialGain += importance * gain;
                if (!hasWeight) { candidate.UnweightedGain += gain; }
            }
        }
        keepTemporary = temporaryPrimary && primary != null && keepGain > 0f &&
            !Mathf.Approximately(keepGain, 0f) && CanUse(pawn, primary) &&
            providerAllows?.Invoke(primary) != false &&
            rule.IsAvailableForWork(primary, workTypes, stats, time, ref workTypeFallback);
        rule.ObserveWorkPreferences(primary, workTypes, time, currentDeviations.Keys);
        foreach (var candidate in scores)
        {
            rule.ObserveWorkPreferences(candidate.Item, workTypes, time, currentDeviations.Keys);
        }
        var bestScore = primary != null
            ? rule.WorkScore(primary, workTypes, time, currentDeviations)
            : 0f;
        ThingWithComps? best = null;
        foreach (var candidate in scores)
        {
            if (candidate.MaterialGain <= 0f || Mathf.Approximately(candidate.MaterialGain, 0f))
            {
                continue;
            }
            var score = candidate.UnweightedGain +
                rule.WorkScore(candidate.Item, workTypes, time, candidate.Deviations);
            if (!float.IsFinite(score) || score <= bestScore ||
                Mathf.Approximately(score, bestScore)) { continue; }
            bestScore = score;
            best = candidate.Item;
        }
        reason = best != null
            ? $"selected {best.def.defName} for a material outcome gain"
            : "no preferred material gain";
        return best;
    }

    private static float? Estimate(WorkStatProjection projection, WorkToolContext context,
        WorkToolCatalog.Effect effect, Thing? item)
    {
        var projected = projection.Get(effect.Stat, item);
        var outcome = effect.Extension != null
            ? effect.Extension.Estimate(context, item, projected)
            : projected is { } value && effect.Outcome != null ? effect.Outcome(value) : projected;
        return outcome is { } result && float.IsFinite(result) ? result : null;
    }

    private static bool WorkTypeAllowed(Pawn pawn, ToolRule rule, WorkTypeDef type)
    {
        return !pawn.WorkTypeIsDisabled(type) && rule.EquipMode switch
        {
            ItemRule.ToolEquipMode.OneForEveryAssignedWorkType => type.visible &&
                pawn.workSettings.WorkIsActive(type),
            ItemRule.ToolEquipMode.OneForEveryWorkType => type.visible,
            _ => true
        };
    }

    private sealed record Candidate(ThingWithComps Item)
    {
        internal readonly Dictionary<StatDef, float> Deviations = new();
        internal float MaterialGain;
        internal float UnweightedGain;
    }
}
