using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

// Each instance is local to one work decision. The vanilla primary enters the pawn-stat
// calculation at one additive stage. Everything before and after that stage stays read-only.
internal sealed class WorkStatProjection(Pawn pawn)
{
    private static readonly Lazy<bool> BasePipelineIsUnpatched = new(() =>
        Unpatched(AccessTools.Method(typeof(StatWorker), nameof(StatWorker.GetValue),
            [typeof(Thing), typeof(bool), typeof(int)])) &&
        Unpatched(AccessTools.Method(typeof(StatWorker), nameof(StatWorker.GetValueUnfinalized))) &&
        Unpatched(AccessTools.Method(typeof(StatWorker), nameof(StatWorker.FinalizeValue))) &&
        Unpatched(AccessTools.Method(typeof(StatWorker), nameof(StatWorker.StatOffsetFromGear))));

    private readonly Dictionary<StatDef, Sample?> _samples = new();
    private readonly Dictionary<(StatDef Stat, Thing? Primary), float?> _values = new();

    private bool ApplyDependencies(List<StatDef>? dependencies, Thing? primary, ref float value)
    {
        if (dependencies == null) { return true; }
        foreach (var dependency in dependencies)
        {
            if (Get(dependency, primary) is not { } factor) { return false; }
            value *= factor;
        }
        return true;
    }

    private Sample? Capture(StatDef stat)
    {
        if (!BasePipelineIsUnpatched.Value || !Supports(stat) || stat.Worker.IsDisabledFor(pawn))
        {
            return null;
        }
        var request = StatRequest.For(pawn);
        var basis = stat.Worker.GetBaseValueFor(request);
        var laterFactor = 1f;
        if (pawn.skills is not null)
        {
            if (stat.skillNeedOffsets is { } offsets)
            {
                foreach (var offset in offsets)
                {
                    if (offset.GetType().Assembly != typeof(StatWorker).Assembly) { return null; }
                    basis += offset.ValueFor(pawn);
                }
            }
            if (stat.skillNeedFactors is { } factors)
            {
                foreach (var factor in factors)
                {
                    if (factor.GetType().Assembly != typeof(StatWorker).Assembly) { return null; }
                    laterFactor *= factor.ValueFor(pawn);
                }
            }
        }
        else
        {
            basis += stat.noSkillOffset;
            laterFactor *= stat.noSkillFactor;
        }
        if (stat.capacityOffsets is { } capacityOffsets)
        {
            foreach (var offset in capacityOffsets)
            {
                basis += offset.GetOffset(pawn.health.capacities.GetLevel(offset.capacity));
            }
        }
        if (stat.capacityFactors is { } capacityFactors)
        {
            foreach (var capacity in capacityFactors)
            {
                var factor = capacity.GetFactor(pawn.health.capacities.GetLevel(capacity.capacity));
                laterFactor *= Mathf.Lerp(1f, factor, capacity.weight);
            }
        }
        var pawnFactor = 1f;
        if (pawn.story is { } story)
        {
            foreach (var trait in story.traits.allTraits)
            {
                if (trait.Suppressed) { continue; }
                basis += trait.OffsetOfStat(stat);
                pawnFactor *= trait.MultiplierOfStat(stat);
            }
        }
        foreach (var hediff in pawn.health.hediffSet.hediffs)
        {
            if (hediff.CurStage is not { } stage) { continue; }
            basis += HediffStatsUtility.GetStatOffsetForSeverity(stat, stage, pawn,
                hediff.Severity);
            pawnFactor *=
                HediffStatsUtility.GetStatFactorForSeverity(stat, stage, pawn, hediff.Severity);
        }
        if (pawn.Ideo is { } ideology)
        {
            foreach (var precept in ideology.PreceptsListForReading)
            {
                basis += precept.def.statOffsets.GetStatOffsetFromList(stat);
                pawnFactor *= precept.def.statFactors.GetStatFactorFromList(stat);
                if (precept.def.conditionalStatAffecters is not { } conditionals) { continue; }
                foreach (var conditional in conditionals)
                {
                    if (conditional.GetType().Assembly != typeof(StatWorker).Assembly)
                    {
                        return null;
                    }
                    if (!conditional.Applies(request)) { continue; }
                    basis += conditional.statOffsets.GetStatOffsetFromList(stat);
                    pawnFactor *= conditional.statFactors.GetStatFactorFromList(stat);
                }
            }
            if (ideology.GetRole(pawn)?.def.roleEffects is { } effects)
            {
                foreach (var effect in effects)
                {
                    if (effect is RoleEffect_PawnStatOffset offset && offset.statDef == stat)
                    {
                        basis += offset.modifier;
                    }
                    if (effect is RoleEffect_PawnStatFactor factor && factor.statDef == stat)
                    {
                        pawnFactor *= factor.modifier;
                    }
                }
            }
        }
        if (ModsConfig.BiotechActive && pawn.genes is { } genes)
        {
            foreach (var gene in genes.GenesListForReading)
            {
                if (!gene.Active) { continue; }
                basis += gene.def.statOffsets.GetStatOffsetFromList(stat);
                pawnFactor *= gene.def.statFactors.GetStatFactorFromList(stat);
                if (gene.def.conditionalStatAffecters is not { } conditionals) { continue; }
                foreach (var conditional in conditionals)
                {
                    if (conditional.GetType().Assembly != typeof(StatWorker).Assembly)
                    {
                        return null;
                    }
                    if (!conditional.Applies(request)) { continue; }
                    basis += conditional.statOffsets.GetStatOffsetFromList(stat);
                    pawnFactor *= conditional.statFactors.GetStatFactorFromList(stat);
                }
            }
        }
        basis += pawn.ageTracker.CurLifeStage.statOffsets.GetStatOffsetFromList(stat);
        pawnFactor *= pawn.ageTracker.CurLifeStage.statFactors.GetStatFactorFromList(stat);
        if (pawn.apparel is { } apparel)
        {
            foreach (var item in apparel.WornApparel)
            {
                basis += StatWorker.StatOffsetFromGear(item, stat);
            }
        }
        var componentOffset = 0f;
        var componentFactor = 1f;
        foreach (var comp in pawn.AllComps)
        {
            if (comp.GetType().Assembly != typeof(StatWorker).Assembly &&
                (AccessTools.Method(comp.GetType(), nameof(ThingComp.GetStatOffset))
                        .DeclaringType != typeof(ThingComp) ||
                    AccessTools.Method(comp.GetType(), nameof(ThingComp.GetStatFactor))
                        .DeclaringType !=
                    typeof(ThingComp))) { return null; }
            componentOffset += comp.GetStatOffset(stat);
            componentFactor *= comp.GetStatFactor(stat);
        }
        return new Sample(request, basis, pawnFactor, componentOffset, componentFactor, laterFactor,
            pawn.InspirationDef?.statOffsets.GetStatOffsetFromList(stat) ?? 0f,
            pawn.InspirationDef?.statFactors.GetStatFactorFromList(stat) ?? 1f);
    }

    private float? Evaluate(StatDef stat, Sample sample, Thing? primary)
    {
        var value = sample.Basis;
        if (primary != null) { value += StatWorker.StatOffsetFromGear(primary, stat); }
        value *= sample.PawnFactor;
        value += sample.ComponentOffset;
        value *= sample.ComponentFactor;
        if (!ApplyDependencies(stat.statFactors, primary, ref value)) { return null; }
        value *= sample.LaterFactor;
        value += sample.InspirationOffset;
        value *= sample.InspirationFactor;
        if (stat.parts is { } parts)
        {
            foreach (var part in parts) { part.TransformValue(sample.Request, ref value); }
        }
        if (stat.postProcessCurve is { } curve) { value = curve.Evaluate(value); }
        if (!ApplyDependencies(stat.postProcessStatFactors, primary, ref value)) { return null; }
        if (Find.Scenario is { } scenario) { value *= scenario.GetStatFactor(stat); }
        if (Mathf.Abs(value) > stat.roundToFiveOver) { value = Mathf.Round(value / 5f) * 5f; }
        if (stat.roundValue) { value = Mathf.RoundToInt(value); }
        return Mathf.Clamp(value, stat.minValue, stat.maxValue);
    }

    // Cache a null result during evaluation so a cyclic stat dependency stays unverified.
    internal float? Get(StatDef stat, Thing? primary)
    {
        var key = (stat, primary);
        if (_values.TryGetValue(key, out var value)) { return value; }
        _values.Add(key, null);
        if (!_samples.TryGetValue(stat, out var sample))
        {
            sample = Capture(stat);
            _samples.Add(stat, sample);
        }
        value = sample == null ? null : Evaluate(stat, sample, primary);
        _values[key] = value;
        return value;
    }

    private static bool Supports(StatDef stat)
    {
        return stat.workerClass == typeof(StatWorker) && (stat.parts == null ||
            stat.parts.All(part => part.GetType().Assembly == typeof(StatWorker).Assembly &&
                part.GetType().Name is "StatPart_Glow" or "StatPart_Slave"
                    or "StatPart_OverseerStatOffset" or "StatPart_Age" or "StatPart_Trainable" &&
                Unpatched(AccessTools.Method(part.GetType(), nameof(StatPart.TransformValue)))));
    }

    private static bool Unpatched(MethodBase method)
    {
        var patches = Harmony.GetPatchInfo(method);
        return patches == null || patches.Owners.Count == 0;
    }

    private sealed record Sample(
        StatRequest Request,
        float Basis,
        float PawnFactor,
        float ComponentOffset,
        float ComponentFactor,
        float LaterFactor,
        float InspirationOffset,
        float InspirationFactor);
}
