using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using JetBrains.Annotations;
using RimWorld;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

/// <summary>Read-only inputs for resolving a job's equipment-sensitive work outcomes.</summary>
[PublicAPI]
public sealed record WorkToolContext(JobDriver Driver, string Stage, SkillDef? Skill)
{
    /// <summary>The active job and its targets.</summary>
    public Job Job => Driver.job;

    /// <summary>The pawn performing the work.</summary>
    public Pawn Pawn => Driver.pawn;

    /// <summary>The recipe when the job has one.</summary>
    public RecipeDef? Recipe => Job.RecipeDef;

    /// <summary>The work giver when the job has one.</summary>
    public WorkGiverDef? WorkGiver => Job.workGiverDef;

    /// <summary>The work type, when supplied by the giver or this activity's definition.</summary>
    public WorkTypeDef? WorkType { get; internal init; }
}

/// <summary>
///     Opts a JobDef into contextual tool use. Use exact Toil debug names for execution stages and
///     the SetupStage name only for effects read by the live driver during toil construction.
/// </summary>
[PublicAPI]
public class WorkToolContextExtension : DefModExtension
{
    /// <summary>The stage immediately before the host constructs the live job's toils.</summary>
    public const string SetupStage = "SetupToils";

    /// <summary>Outcomes applicable by semantic stage.</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "RimWorld uses this public field name as an XML key.")]
    public List<WorkToolStage> stages = [];

    /// <summary>Optional work type when the job has no work giver.</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "RimWorld uses this public field name as an XML key.")]
    public WorkTypeDef? workType;

    /// <summary>Returns verified outcomes, or null when the stage is unsupported.</summary>
    public virtual IReadOnlyList<WorkToolEffect>? Resolve(WorkToolContext context)
    {
        return stages.Find(stage => stage.toil == context.Stage)?.effects;
    }
}

/// <summary>Def entry for a named stage and its verified outcomes.</summary>
[PublicAPI]
public sealed class WorkToolStage
{
    /// <summary>Outcomes sampled within the stage.</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "RimWorld uses this public field name as an XML key.")]
    public List<WorkToolEffect> effects = [];

    /// <summary>The exact name passed to the host's ToilMaker, or SetupStage.</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "RimWorld uses this public field name as an XML key.")]
    public string toil = string.Empty;
}

/// <summary>A verified gameplay outcome expressed on a saved rule stat's scale.</summary>
[PublicAPI]
public class WorkToolEffect
{
    /// <summary>Whether decreasing the outcome is beneficial.</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "RimWorld uses this public field name as an XML key.")]
    public bool lowerIsBetter;

    /// <summary>The associated pawn stat and scoring scale.</summary>
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "RimWorld uses this public field name as an XML key.")]
    public StatDef? stat;

    /// <summary>
    ///     Estimates the outcome with a proposed primary item. The default uses the verified
    ///     pawn-stat projection. An override may provide a stat-scale estimate when that projection
    ///     is unavailable. Return null if the outcome cannot be established. Implementations must
    ///     leave equipment, pawn state, caches, and the random stream unchanged.
    /// </summary>
    public virtual float? Estimate(WorkToolContext context, Thing? primary, float? projectedStat)
    {
        return projectedStat;
    }
}
