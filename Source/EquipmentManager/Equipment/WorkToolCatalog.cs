using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

internal static class WorkToolCatalog
{
    private static readonly HashSet<Type> KnownDriverTypes =
    [
        typeof(JobDriver_Mine), typeof(JobDriver_PlantWork), typeof(JobDriver_PlantSow),
        typeof(JobDriver_ConstructFinishFrame), typeof(JobDriver_Repair),
        typeof(JobDriver_FixBrokenDownBuilding), typeof(JobDriver_Research),
        typeof(JobDriver_TendPatient), typeof(JobDriver_DoBill), typeof(JobDriver_ChatWithPrisoner),
        typeof(JobDriver_Train), typeof(JobDriver_Tame), typeof(JobDriver_GatherAnimalBodyResources)
    ];

    private static readonly AccessTools.FieldRef<Mineable, float> MiningYieldSoFar =
        AccessTools.FieldRefAccess<Mineable, float>("yieldPct");

    private static readonly SimpleCurve ResistanceMoodFactor =
        [new CurvePoint(0f, 0.2f), new CurvePoint(0.5f, 1f), new CurvePoint(1f, 1.5f)];

    private static readonly SimpleCurve ResistanceOpinionFactor =
        [new CurvePoint(-100f, 0.5f), new CurvePoint(0f, 1f), new CurvePoint(100f, 1.5f)];

    private static readonly SimpleCurve TameWildnessFactor =
        [new CurvePoint(0f, 2f), new CurvePoint(0.5f, 1f), new CurvePoint(1f, 0f)];

    private static IReadOnlyList<Effect> Construction(Thing frame)
    {
        var factor = frame.Stuff?.GetStatValueAbstract(StatDefOf.ConstructionSpeedFactor) ?? 1f;
        var speed = Rate(StatDefOf.ConstructionSpeed, factor);
        return TutorSystem.TutorialMode
            ? [speed]
            : [speed, new Effect(StatDefOf.ConstructSuccessChance, Outcome: Mathf.Clamp01)];
    }

    internal static WorkToolContext Context(JobDriver driver, string stage, SkillDef? skill)
    {
        var job = driver.job;
        var workType = job.workGiverDef?.workType ??
            job.def.GetModExtension<WorkToolContextExtension>()?.workType ?? (IsKnown(driver)
                ? DefDatabase<WorkTypeDef>.GetNamedSilentFail(driver switch
                {
                    JobDriver_Mine => "Mining",
                    JobDriver_PlantWork or JobDriver_PlantSow => "Growing",
                    JobDriver_ConstructFinishFrame or JobDriver_Repair
                        or JobDriver_FixBrokenDownBuilding => "Construction",
                    JobDriver_Research => "Research",
                    JobDriver_TendPatient => "Doctor",
                    JobDriver_ChatWithPrisoner => "Warden",
                    JobDriver_Train or JobDriver_Tame or JobDriver_GatherAnimalBodyResources =>
                        "Handling",
                    JobDriver_DoBill => job.RecipeDef?.workSkill?.defName switch
                    {
                        "Cooking" => "Cooking",
                        "Medicine" => "Doctor",
                        _ => "Crafting"
                    },
                    _ => string.Empty
                })
                : null);
        return new WorkToolContext(driver, stage, skill ?? job.RecipeDef?.workSkill)
        {
            WorkType = workType
        };
    }

    private static float FacilityFactor(Thing? table, StatDef? stat)
    {
        return stat != null && table is Building_WorkTable ? ReadStat(table, stat) : 1f;
    }

    internal static bool IsKnown(JobDriver driver)
    {
        return IsKnown(driver.GetType());
    }

    internal static bool IsKnown(Type? driverType)
    {
        if (driverType?.Assembly != typeof(JobDriver).Assembly) { return false; }
        for (var type = driverType; type != null; type = type.BaseType)
        {
            if (KnownDriverTypes.Contains(type)) { return true; }
        }
        return false;
    }

    private static IReadOnlyList<Effect> Mine(Thing? target)
    {
        var speed = new Effect(StatDefOf.MiningSpeed,
            Outcome: value =>
                value > 0f
                    ? JobDriver_Mine.BaseTicksBetweenPickHits / (float)Math.Max(1d,
                        Math.Round(JobDriver_Mine.BaseTicksBetweenPickHits / value))
                    : 0f);
        if (target is not Mineable rock || target.def.building is not
            {
                mineableThing: not null, mineableYieldWasteable: true, mineableDropChance: > 0f
            } building) { return [speed]; }
        var mined = MiningYieldSoFar(rock);
        var remaining = rock.HitPoints / (float)rock.MaxHitPoints;
        var baseYield = Math.Max(1, building.EffectiveMineableYield);
        return
        [
            speed,
            new Effect(StatDefOf.MiningYield,
                Outcome: value =>
                    building.mineableDropChance *
                    Math.Max(1f / baseYield, mined + remaining * value))
        ];
    }

    // Both stochastic rounding steps preserve expected yield. The stat also gates the
    // probability of any harvest below one for plants that can fail.
    private static IReadOnlyList<Effect> PlantWork(Plant plant)
    {
        var speed = Rate(StatDefOf.PlantWorkSpeed, Mathf.Lerp(3.3f, 1f, plant.Growth));
        var properties = plant.def.plant;
        if (properties.harvestedThingDef == null || !plant.CanYieldNow()) { return [speed]; }
        var stat = properties.harvestedThingDef.IsDrug || properties.drugForHarvestPurposes
            ? StatDefOf.DrugHarvestYield
            : StatDefOf.PlantHarvestYield;
        return
        [
            speed,
            new Effect(stat,
                Outcome: value =>
                    Math.Max(1f, value) * (properties.harvestFailable ? Mathf.Clamp01(value) : 1f))
        ];
    }

    private static Effect Probability(StatDef stat, float factor)
    {
        return new Effect(stat, Outcome: value => Mathf.Clamp01(value * factor));
    }

    private static Effect Rate(StatDef stat, float factor)
    {
        return new Effect(stat, Outcome: value => value * factor);
    }

    private static float ReadStat(Thing thing, StatDef stat)
    {
        return stat.Worker.GetValue(StatRequest.For(thing));
    }

    // The host rolls ordinary product quality from skill, inspiration and ideology role.
    private static IReadOnlyList<Effect>? RecipeResult(WorkToolContext context, Thing? table)
    {
        if (context.Recipe is not { } recipe) { return []; }
        if (context.Job.bill is Bill_Medical operation && table is Pawn patient)
        {
            return Surgery(context, patient, operation, recipe);
        }
        var effects = new List<Effect>();
        if (recipe.efficiencyStat is { } efficiency)
        {
            var facility = FacilityFactor(table, recipe.workTableEfficiencyStat);
            var products = recipe.products ?? [];
            var special = SpecialRecipeYield(context);
            if (special == null) { return null; }
            var baseCount = products.Sum(product => product.count) + special.Value;
            if (baseCount > 0f)
            {
                effects.Add(new Effect(efficiency,
                    Outcome: value =>
                        (products.Sum(product =>
                                Mathf.CeilToInt(product.count * value * facility)) +
                            special.Value * value * facility) / baseCount));
            }
        }
        if (recipe.products?.Any(product => product.thingDef.HasComp(typeof(CompFoodPoisonable))) ==
            true)
        {
            var dirty =
                Mathf.Clamp01(context.Pawn.GetRoom()?.GetStat(RoomStatDefOf.FoodPoisonChance) ??
                    RoomStatDefOf.FoodPoisonChance.roomlessScore);
            effects.Add(new Effect(StatDefOf.FoodPoisonChance, true,
                value => dirty + (1f - dirty) * Mathf.Clamp01(value)));
        }
        return effects;
    }

    private static IReadOnlyList<Effect> RecipeWork(WorkToolContext context, Thing? table)
    {
        var recipe = context.Recipe;
        if (recipe?.workSpeedStat is not { } stat) { return []; }
        return [Rate(stat, FacilityFactor(table, recipe.workTableSpeedStat))];
    }

    // Null represents an unsupported activity. An empty list is a known stage with no gear-sensitive work.
    internal static IReadOnlyList<Effect>? Resolve(WorkToolContext context)
    {
        if (context.Job.def.GetModExtension<WorkToolContextExtension>() is { } extension)
        {
            if (extension.Resolve(context) is not { } inputs) { return null; }
            var effects = new List<Effect>(inputs.Count);
            foreach (var input in inputs)
            {
                if (input.stat is not { } stat) { return null; }
                effects.Add(new Effect(stat, input.lowerIsBetter, Extension: input));
            }
            return effects;
        }
        if (!IsKnown(context.Driver)) { return null; }
        var target = context.Job.targetA.Thing;
        return (context.Driver, context.Stage) switch
        {
            (JobDriver_TendPatient, WorkToolContextExtension.SetupStage) =>
            [
                new Effect(StatDefOf.MedicalTendSpeed,
                    Outcome: speed => speed > 0f ? 600f / Math.Max(1, (int)(1f / speed * 600f)) : 0f)
            ],
            (JobDriver_TendPatient, "FinalizeTend") when target is Pawn patient =>
                [TendQuality(context, patient)],
            (JobDriver_Mine, "MakeNewToils") => Mine(target),
            (JobDriver_PlantWork, "MakeNewToils") when target is Plant plant => PlantWork(plant),
            (JobDriver_PlantSow, "MakeNewToils") => [new Effect(StatDefOf.PlantWorkSpeed)],
            (JobDriver_ConstructFinishFrame, "MakeNewToils") when target is Frame frame =>
                Construction(frame),
            (JobDriver_Repair, "MakeNewToils") => [new Effect(StatDefOf.ConstructionSpeed)],
            (JobDriver_FixBrokenDownBuilding, "MakeNewToils") =>
            [
                new Effect(StatDefOf.FixBrokenDownBuildingSuccessChance, Outcome: Mathf.Clamp01)
            ],
            (JobDriver_Research, "MakeNewToils") when target != null &&
                Find.ResearchManager.GetProject() != null =>
                [
                    Rate(StatDefOf.ResearchSpeed, ReadStat(target, StatDefOf.ResearchSpeedFactor))
                ],
            (JobDriver_DoBill, "DoRecipeWork") => RecipeWork(context, target),
            (JobDriver_DoBill, "CheckIfRecipeCanFinishNow" or "FinishRecipeAndStartStoringProduct")
                => RecipeResult(context, target),
            (JobDriver_GatherAnimalBodyResources, "MakeNewToils") =>
            [
                new Effect(StatDefOf.AnimalGatherSpeed),
                new Effect(StatDefOf.AnimalGatherYield, Outcome: Mathf.Clamp01)
            ],
            (JobDriver_Train, "TryTrain") when target is Pawn animal =>
            [
                Probability(StatDefOf.TrainAnimalChance,
                    GenMath.LerpDouble(0f, 1f, 1.5f, 0.5f, ReadStat(animal, StatDefOf.Wildness)))
            ],
            (JobDriver_Tame, "TryRecruit") when target is Pawn animal => Tame(context.Pawn, animal),
            (JobDriver_ChatWithPrisoner, "TryRecruit" or "ConvinceRecruitee") when
                target is Pawn prisoner => Social(context, prisoner),
            _ => []
        };
    }

    private static IReadOnlyList<Effect> Social(WorkToolContext context, Pawn prisoner)
    {
        if (context.Stage == "ConvinceRecruitee") { return []; }
        if (prisoner.guest is not { resistance: > 0f } guest ||
            context.Pawn.InspirationDef == InspirationDefOf.Inspired_Recruitment) { return []; }
        var mood = prisoner.needs.mood?.CurInstantLevelPercentage ?? 1f;
        var opinion = prisoner.relations.OpinionOf(context.Pawn);
        var factor = ResistanceMoodFactor.Evaluate(mood) *
            ResistanceOpinionFactor.Evaluate(opinion);
        return
        [
            new Effect(StatDefOf.NegotiationAbility,
                Outcome: value => Math.Min(guest.resistance, value * factor))
        ];
    }

    private static float? SpecialRecipeYield(WorkToolContext context)
    {
        if (context.Recipe?.specialProducts is not { Count: > 0 } special) { return 0f; }
        var ingredients = context.Job.targetB.Thing is UnfinishedThing unfinished
            ? unfinished.ingredients
            : context.Job.placedThings?.Where(placed => placed.Count > 0)
                .Select(placed => placed.thing).ToList();
        if (ingredients.NullOrEmpty()) { return 0f; }
        var yield = 0f;
        foreach (var ingredient in ingredients!)
        {
            if (ingredient.GetType().Assembly != typeof(Thing).Assembly) { return null; }
            foreach (var mode in special)
            {
                if (mode == SpecialProductType.Smelted) { continue; }
                if (mode == SpecialProductType.StoneBlocks)
                {
                    yield += ingredient.def.butcherProducts?.Sum(product => product.count) ?? 0;
                    continue;
                }
                if (mode != SpecialProductType.Butchery) { return null; }
                var source = ingredient is Corpse corpse ? corpse.InnerPawn : ingredient;
                if (source is Pawn butchered)
                {
                    if (butchered.RaceProps.meatDef != null)
                    {
                        yield += ReadStat(butchered, StatDefOf.MeatAmount);
                    }
                    if (butchered.RaceProps.leatherDef != null)
                    {
                        yield += ReadStat(butchered, StatDefOf.LeatherAmount);
                    }
                }
                yield += (source.def.butcherProducts?.Sum(product => product.count) ?? 0) *
                    Find.Storyteller.difficulty.butcherYieldFactor;
            }
        }
        return yield;
    }

    private static IReadOnlyList<Effect>? Surgery(WorkToolContext context, Pawn patient,
        Bill_Medical bill, RecipeDef recipe)
    {
        var definition = recipe.surgeryOutcomeEffect;
        if (definition?.comps == null || definition.outcomes is not { Count: > 0 } ||
            definition.outcomes[0].GetType() != typeof(SurgeryOutcomeSuccess)) { return null; }
        var doctor = context.Pawn;
        var part = bill.Part;
        var factors = new List<Func<float, float, float>>();
        var readsSurgeon = false;
        foreach (var component in definition.comps)
        {
            var type = component.GetType();
            if (type != typeof(SurgeryOutcomeComp_SurgeonSuccessChance) &&
                type != typeof(SurgeryOutcomeComp_BedAndRoomQuality) &&
                type != typeof(SurgeryOutcomeComp_MedicineQuality) &&
                type != typeof(SurgeryOutcomeComp_RecipeSuccessChance) &&
                type != typeof(SurgeryOutcomeComp_Inspired) &&
                type != typeof(SurgeryOutcomeComp_ClampToRange)) { return null; }
            if (!component.Affects(recipe, doctor, patient, part)) { continue; }
            if (component is SurgeryOutcomeComp_SurgeonSuccessChance)
            {
                if (readsSurgeon) { return null; }
                readsSurgeon = true;
                factors.Add(static (quality, surgeon) => quality * surgeon);
                continue;
            }
            if (component is SurgeryOutcomeComp_ClampToRange clamp)
            {
                var range = clamp.range;
                factors.Add((quality, _) => range.ClampToRange(quality));
                continue;
            }
            var factor = component is SurgeryOutcomeComp_MedicineQuality medicine
                ? medicine.curve.Evaluate(SurgeryMedicinePotency(context.Job, bill))
                : 1f;
            if (component is not SurgeryOutcomeComp_MedicineQuality)
            {
                component.AffectQuality(recipe, doctor, patient, [], part, bill, ref factor);
            }
            factors.Add((quality, _) => quality * factor);
        }
        if (!readsSurgeon) { return []; }
        return
        [
            new Effect(StatDefOf.MedicalSurgerySuccessChance, Outcome: value =>
            {
                var success = 1f;
                foreach (var transform in factors) { success = transform(success, value); }
                return Mathf.Clamp01(success);
            })
        ];
    }

    // The host counts medicine still on the ground when calculating the surgery ingredients.
    private static float SurgeryMedicinePotency(Job job, Bill_Medical bill)
    {
        var count = 0;
        var potency = 0f;
        if (bill.consumedMedicine is { } medicine)
        {
            foreach (var pair in medicine)
            {
                count += pair.Value;
                potency += pair.Key.GetStatValueAbstract(StatDefOf.MedicalPotency) * pair.Value;
            }
        }
        if (job.placedThings is { } ingredients)
        {
            foreach (var ingredient in ingredients)
            {
                if (ingredient.Count <= 0 || !ingredient.thing.def.IsMedicine) { continue; }
                var quantity = Math.Min(ingredient.Count, ingredient.thing.stackCount);
                count += quantity;
                potency += ingredient.thing.def.GetStatValueAbstract(StatDefOf.MedicalPotency) *
                    quantity;
            }
        }
        return count == 0 ? 1f : potency / count;
    }

    private static IReadOnlyList<Effect> Tame(Pawn pawn, Pawn animal)
    {
        if (pawn.InspirationDef == InspirationDefOf.Inspired_Taming) { return []; }
        var wildness = ReadStat(animal, StatDefOf.Wildness);
        var factor = TameWildnessFactor.Evaluate(wildness);
        if (animal.IsPrisonerInPrisonCell()) { factor *= 0.6f; }
        if (pawn.relations.DirectRelationExists(PawnRelationDefOf.Bond, animal)) { factor *= 4f; }
        if (pawn.Ideo?.IsVeneratedAnimal(animal) == true) { factor *= 2f; }
        return [Probability(StatDefOf.TameAnimalChance, factor)];
    }

    private static Effect TendQuality(WorkToolContext context, Pawn patient)
    {
        var medicine = context.Job.targetB.Thing?.def;
        var potency = medicine?.GetStatValueAbstract(StatDefOf.MedicalPotency) ?? 0.3f;
        var cap = medicine?.GetStatValueAbstract(StatDefOf.MedicalQualityMax) ?? 0.7f;
        var offset = patient.CurrentBed() is { } bed
            ? ReadStat(bed, StatDefOf.MedicalTendQualityOffset)
            : 0f;
        var self = patient == context.Pawn ? 0.7f : 1f;
        return new Effect(StatDefOf.MedicalTendQuality,
            Outcome: value => Mathf.Clamp((value * potency + offset) * self, 0f, cap));
    }

    internal sealed record Effect(
        StatDef Stat,
        bool LowerIsBetter = false,
        Func<float, float>? Outcome = null,
        WorkToolEffect? Extension = null);
}
