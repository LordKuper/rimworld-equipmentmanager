using System;
using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using RimWorld;
using RimWorld.Planet;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed class NativeWorkUsage(EquipmentManagerGameComponent game)
{
    private const int WorkMessageLimit = 128;
    private const int WorkStatusInterval = 30;
    private readonly HashSet<WorkState> _activeWork = [];
    private readonly Dictionary<Pawn, WorkState> _work = new();
    private readonly List<WorkState> _workChecks = [];
    private readonly HashSet<(JobDef Job, string Stage, string Reason)> _workMessages = [];
    private List<WorkState>? _loadedWork;
    private bool _loadPending;
    private NativeEquipmentManagement? _management;
    private RulesOfEngagement? _roe;

    internal bool Enabled => _management != null;

    internal void Enable(NativeEquipmentManagement management, RulesOfEngagement? roe)
    {
        _management = management;
        _roe = roe;
    }

    internal void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            var work = Enabled && !_loadPending ? SavedWork() : _loadedWork;
            Scribe_Collections.Look(ref work, "nativeWork", LookMode.Deep);
        }
        else
        {
            if (Scribe.mode == LoadSaveMode.LoadingVars) { _loadPending = true; }
            Scribe_Collections.Look(ref _loadedWork, "nativeWork", LookMode.Deep);
        }
    }

    /// <summary>Restores work ownership after references resolve and all maps finish spawning.</summary>
    internal void InitializeLoadedWork()
    {
        if (!_loadPending || Scribe.mode != LoadSaveMode.Inactive ||
            Current.ProgramState != ProgramState.Playing) { return; }
        if (!Enabled) { _ = EquipmentManagerMod.GetEquipmentManagement(game); }
        if (Enabled)
        {
            if (_loadedWork != null) { ResumeWork(_loadedWork); }
            foreach (var map in Find.Maps)
            {
                foreach (var pawn in map.mapPawns.SpawnedPawnsInFaction(Faction.OfPlayer))
                {
                    HoldResumedJob(pawn);
                }
            }
        }
        _loadedWork = null;
        _loadPending = false;
    }

    internal void BeforeWorkSetup(JobDriver driver)
    {
        if (!Live(driver)) { return; }
        var pawn = driver.pawn;
        var job = driver.job;
        var known = WorkToolCatalog.IsKnown(driver) ||
            job.def.GetModExtension<WorkToolContextExtension>() != null;
        var providerAllowsWork = !known || _roe?.AllowsWork(pawn) != false;
        _work.TryGetValue(pawn, out var state);
        if (state is { Moving: true }) { return; }
        if (state != null && state.MapId != pawn.Map.uniqueID)
        {
            ForgetWorkTool(state);
            UntrackWork(state);
            state = null;
        }
        if (state != null)
        {
            state.PruneEndedJobs();
            if (IsCombat(pawn, _roe) || !known || !providerAllowsWork)
            {
                EndWorkWindow(state);
                if (!Live(driver)) { return; }
                if (!state.NeedsTracking) { UntrackWork(state); }
            }
        }
        if (!providerAllowsWork) { return; }
        if (!known)
        {
            if (job.workGiverDef != null)
            {
                WorkMessage(job.def, WorkToolContextExtension.SetupStage,
                    "unsupported work context");
            }
            return;
        }
        if (state?.SuppressedJobs.Contains(job.loadID) == true) { return; }
        if (state == null && _management!.CanAct(pawn)) { _ = TrackWork(pawn); }
        var context = WorkToolCatalog.Context(driver, WorkToolContextExtension.SetupStage, null);
        var effects = WorkToolCatalog.Resolve(context);
        if (effects is { Count: > 0 })
        {
            if (TryBeginWork(driver, out state)) { EnterWork(context, state, effects); }
        }
        else if (effects == null && job.workGiverDef != null)
        {
            WorkMessage(job.def, context.Stage, "unsupported work context");
        }
    }

    internal void CheckWork()
    {
        if (_activeWork.Count == 0) { return; }
        _workChecks.AddRange(_activeWork);
        try
        {
            foreach (var state in _workChecks)
            {
                if (!_activeWork.Contains(state)) { continue; }
                try { CheckWork(state); }
                catch (Exception exception)
                {
                    WorkFailure(state.Pawn?.CurJob?.def, "return", exception);
                    ObserveWorkCustodyLoss(state);
                }
            }
        }
        finally { _workChecks.Clear(); }
    }

    private void CheckWork(WorkState state)
    {
        var pawn = state.Pawn!;
        if (!pawn.Spawned || pawn.Dead || pawn.Map.uniqueID != state.MapId)
        {
            ForgetWorkTool(state);
            UntrackWork(state);
            return;
        }
        if (!state.HasCustody)
        {
            ObserveWorkCustodyLoss(state);
            if (!state.NeedsTracking) { UntrackWork(state); }
            return;
        }
        if (state.Revalidate)
        {
            state.Revalidate = false;
            if (!state.ReturnPending && pawn.jobs.curDriver is { } driver &&
                state.JobId == driver.job.loadID && state.Stage == driver.CurToilString)
            {
                EnterWork(driver, state.Stage, driver.ActiveSkill);
                return;
            }
            EndWorkWindow(state);
            return;
        }
        if (state.ReturnPending || pawn.CurJob?.loadID != state.JobId || IsCombat(pawn, _roe) ||
            pawn.Downed || pawn.InMentalState || pawn.IsFormingCaravan() ||
            (pawn.IsHashIntervalTick(WorkStatusInterval) &&
                (_roe?.AllowsWork(pawn) == false ||
                    (pawn.stances.curStance is not Stance_Busy && !_management!.CanAct(pawn)))))
        {
            EndWorkWindow(state);
            if (pawn.CurJob == null && !state.NeedsTracking) { UntrackWork(state); }
        }
    }

    internal void CheckWorkBeforeCombat(Pawn pawn)
    {
        if (_work.TryGetValue(pawn, out var state) && pawn.Drafted) { EndWorkWindow(state); }
    }

    internal void CheckWorkBeforeAttack(Pawn pawn)
    {
        if (_work.TryGetValue(pawn, out var state) && pawn.CurJob?.loadID == state.JobId)
        {
            EndWorkWindow(state, true);
        }
    }

    /// <summary>Stows the work tool so the player's Equip job can install the requested primary.</summary>
    internal void BeforeManualEquip(Pawn pawn, ThingWithComps incoming)
    {
        if (pawn.CurJob is not { playerForced: true } job || job.def != JobDefOf.Equip ||
            job.targetA.Thing != incoming ||
            !_work.TryGetValue(pawn, out var state) || state.Moving || !state.HasCustody ||
            !pawn.Spawned || pawn.Map.uniqueID != state.MapId ||
            incoming.def.equipmentType != EquipmentType.Primary) { return; }
        SuppressJobs(state);
        if (MoveWorkPrimary(state, state.Tool, null, pawn.jobs.curDriver, false))
        {
            ForgetWorkTool(state);
        }
    }

    /// <summary>Defers the return during AttackStatic because removing an equipped verb cancels that job.</summary>
    private void EndWorkWindow(WorkState state, bool startingAttack = false)
    {
        if (state.Moving || state.Tool == null || state.Pawn is not { } pawn) { return; }
        if (!state.HasCustody || !pawn.Spawned || pawn.Map.uniqueID != state.MapId || pawn.Dead ||
            pawn.Downed || pawn.InContainerEnclosed || pawn.InMentalState ||
            !pawn.IsColonistPlayerControlled || _roe?.CeOwnsKit(pawn) == true)
        {
            ForgetWorkTool(state);
            return;
        }
        if (_roe?.PlayerHoldsSlot(pawn) == true)
        {
            ObserveWorkCustodyLoss(state);
            return;
        }
        if (pawn.CurJob is { playerForced: true, def: var def } && def == JobDefOf.Equip)
        {
            SuppressJobs(state);
            state.ReturnPending = true;
            return;
        }
        if (pawn.CurJob?.def == JobDefOf.AttackStatic)
        {
            state.ReturnPending = true;
            return;
        }
        var capacity = MassUtility.Capacity(pawn);
        if (state.ReturnPending && state.ReturnAttempted && !state.Dirty &&
            state.LastCapacity.Equals(capacity)) { return; }
        state.ReturnPending = true;
        if (pawn.stances.curStance is Stance_Busy ||
            (NativeEquipmentManagement.HasPlayerOrder(pawn) && !startingAttack && !IsCombat(pawn, _roe)) ||
            !pawn.health.capacities.CapableOf(PawnCapacityDefOf.Manipulation)) { return; }
        if (state.Previous is { } previous && (!EquipmentUtility.CanEquip(previous, pawn) ||
                _roe?.AllowsWorkTool(pawn, previous) == false))
        {
            ForgetWorkTool(state);
            return;
        }
        state.LastCapacity = capacity;
        state.ReturnAttempted = true;
        state.Dirty = false;
        if (MoveWorkPrimary(state, state.Tool, state.Previous, pawn.jobs.curDriver, false))
        {
            ForgetWorkTool(state);
        }
    }

    internal void EnterWork(JobDriver driver, string stage, SkillDef? skill)
    {
        if (!TryBeginWork(driver, out var state)) { return; }
        EnterWork(WorkToolCatalog.Context(driver, stage, skill), state);
    }

    private bool TryBeginWork(JobDriver driver, out WorkState? state)
    {
        state = null;
        if (!Live(driver)) { return false; }
        var pawn = driver.pawn;
        _work.TryGetValue(pawn, out state);
        if (state is { Moving: true }) { return false; }
        if (state?.Tool != null && !state.HasCustody)
        {
            ObserveWorkCustodyLoss(state);
            return false;
        }
        var job = driver.job;
        if (!_management!.CanAct(pawn) || IsCombat(pawn, _roe) || pawn.IsFormingCaravan() ||
            _roe?.AllowsWork(pawn) == false || state?.SuppressedJobs.Contains(job.loadID) == true)
        {
            if (state != null) { EndWorkWindow(state); }
            return false;
        }
        return true;
    }

    private void EnterWork(WorkToolContext context, WorkState? state,
        IReadOnlyList<WorkToolCatalog.Effect>? effects = null)
    {
        var driver = context.Driver;
        var pawn = driver.pawn;
        var job = driver.job;
        var stage = context.Stage;
        var stamp = new WorkStamp(job.loadID, stage, job.targetA, job.targetB, job.targetC,
            context.Recipe);
        if (state is { Dirty: false } && state.Stamp == stamp) { return; }
        effects ??= WorkToolCatalog.Resolve(context);
        if (effects is not { Count: > 0 })
        {
            if (effects == null) { WorkMessage(job.def, stage, "unsupported work context"); }
            if (state != null)
            {
                state.Stamp = stamp;
                state.Dirty = false;
                EndWorkWindow(state);
            }
            return;
        }
        state ??= TrackWork(pawn);
        state.Stamp = stamp;
        state.Dirty = false;
        var selection = game.GetPawnLoadout(pawn);
        var loadout = game.GetDisplayedLoadout(selection);
        if (loadout?.ToolRuleId is not { } ruleId || game.GetToolRule(ruleId) is not { } rule ||
            (selection.Automatic && !loadout.IsAvailable(pawn)))
        {
            EndWorkWindow(state);
            return;
        }
        if (state.ReturnPending) { return; }
        var primary = pawn.equipment.Primary;
        if (primary == pawn.equipment.bondedWeapon && primary != null) { return; }
        var winner = WorkToolSelection.Select(context, rule, effects, state.Tool != null,
            state.Previous, out var keepTemporary, out var reason,
            _roe == null ? null : item => _roe.AllowsWorkTool(pawn, item));
        WorkMessage(job.def, stage, reason);
        if (winner == null)
        {
            if (keepTemporary)
            {
                state.JobId = job.loadID;
                state.Stage = stage;
                state.Revalidate = false;
                return;
            }
            EndWorkWindow(state);
            return;
        }
        var previous = state.Tool == null ? primary : state.Previous;
        if (!MoveWorkPrimary(state, primary, winner, driver, true))
        {
            WorkMessage(job.def, stage, "equipment or inventory rejected the change");
            return;
        }
        if (winner == previous)
        {
            ForgetWorkTool(state);
            return;
        }
        state.Tool = winner;
        state.Previous = previous;
        state.HadPrevious = previous != null;
        state.JobId = job.loadID;
        state.Stage = stage;
        state.Revalidate = false;
        _activeWork.Add(state);
    }

    private void ForgetWorkTool(WorkState state)
    {
        _activeWork.Remove(state);
        state.ForgetTool();
    }

    internal static bool IsCombat(Pawn pawn, RulesOfEngagement? roe)
    {
        return pawn.Drafted || roe?.HasCombatDemand(pawn) == true || IsCombatJob(pawn.CurJob?.def);
    }

    internal static bool IsCombatJob(JobDef? def)
    {
        return def != null &&
            (def == JobDefOf.Hunt || def == JobDefOf.AttackStatic || def == JobDefOf.AttackMelee ||
                def == JobDefOf.Wait_Combat || def == JobDefOf.UseVerbOnThing ||
                def == JobDefOf.UseVerbOnThingStatic || def == JobDefOf.Flee ||
                def == JobDefOf.FleeAndCower || def == JobDefOf.FleeAndCowerShort);
    }

    private bool Live(JobDriver driver)
    {
        if (_loadPending) { InitializeLoadedWork(); }
        return !_loadPending && Scribe.mode == LoadSaveMode.Inactive &&
            !driver.ended && driver.job is { def: not null } &&
            driver.pawn is { Spawned: true } pawn &&
            pawn.CurJob == driver.job && pawn.jobs.curDriver == driver;
    }

    private bool MoveWorkPrimary(WorkState state, ThingWithComps? expected, ThingWithComps? desired,
        JobDriver? driver, bool forWork)
    {
        var pawn = state.Pawn!;
        var job = pawn.CurJob;
        state.Moving = true;
        try
        {
            return _management!.TryMoveWorkPrimary(pawn, expected, desired, CanContinue);
        }
        finally
        {
            state.Moving = false;
            state.ObservedPrimary = pawn.equipment.Primary;
        }

        bool CanContinue()
        {
            return pawn.Spawned && pawn.Map.uniqueID == state.MapId && !pawn.Dead && !pawn.Downed &&
                !pawn.InMentalState && pawn.CurJob == job && pawn.jobs.curDriver == driver &&
                (!forWork || (_management!.CanAct(pawn) && _roe?.AllowsWork(pawn) != false));
        }
    }

    private void ObserveWorkCustodyLoss(WorkState state)
    {
        SuppressJobs(state);
        ForgetWorkTool(state);
    }

    private void ObserveWorkEquipment(WorkState state)
    {
        if (state.Moving || state.Pawn is not { } pawn) { return; }
        state.Dirty = true;
        if (state.ObservedPrimary == pawn.equipment.Primary) { return; }
        state.ObservedPrimary = pawn.equipment.Primary;
        if (_management!.IsMovingGear(pawn)) { return; }
        ObserveWorkCustodyLoss(state);
    }

    internal void OnWorkPawnDespawned(Pawn pawn)
    {
        if (_work.TryGetValue(pawn, out var state) && !state.Moving)
        {
            ForgetWorkTool(state);
            UntrackWork(state);
        }
    }

    private void ResumeWork(IEnumerable<WorkState> saved)
    {
        foreach (var state in saved)
        {
            if (state.Pawn is not { Spawned: true, Dead: false } pawn ||
                pawn.Map.uniqueID != state.MapId || _work.ContainsKey(pawn)) { continue; }
            if (!state.HasCustody)
            {
                var jobId = state.JobId;
                state.ForgetTool();
                if (jobId >= 0) { state.HoldUnverifiedJob(jobId); }
            }
            state.PruneEndedJobs();
            foreach (var id in state.SuspendedJobs) { state.HoldUnverifiedJob(id); }
            if (!state.NeedsTracking) { continue; }
            state.Attach(this);
            _work.Add(pawn, state);
            if (state.Tool == null) { continue; }
            state.Revalidate = true;
            _activeWork.Add(state);
        }
    }

    /// <summary>Holds the primary through the remaining toils of the unverified current job.</summary>
    private void HoldResumedJob(Pawn pawn)
    {
        if (!pawn.IsColonist || pawn.jobs is not { } jobs) { return; }
        if (jobs.curDriver is { ended: false, job: { def: not null, loadID: >= 0 } job } driver &&
            pawn.CurJob == job && (WorkToolCatalog.IsKnown(driver) ||
                job.def.GetModExtension<WorkToolContextExtension>() != null))
        {
            if (!_work.TryGetValue(pawn, out var state)) { state = TrackWork(pawn); }
            state.HoldUnverifiedJob(job.loadID);
        }
    }

    private List<WorkState> SavedWork()
    {
        var saved = new List<WorkState>();
        foreach (var state in _work.Values)
        {
            state.PruneEndedJobs();
            if (state.NeedsTracking) { saved.Add(state); }
        }
        return saved;
    }

    internal bool ShouldRecheckWork(JobDriver driver)
    {
        var job = driver.job;
        return job != null && driver.pawn.CurJob == job &&
            _work.TryGetValue(driver.pawn, out var state) && (state.Dirty ||
                (state.Stamp is { } stamp && (stamp.JobId != job.loadID || stamp.A != job.targetA ||
                    stamp.B != job.targetB || stamp.C != job.targetC))) &&
            !state.SuppressedJobs.Contains(job.loadID);
    }

    private static void SuppressJobs(WorkState state)
    {
        var pawn = state.Pawn!;
        if (state.JobId >= 0 && NativeEquipmentManagement.HasLiveJob(pawn, state.JobId) &&
            !state.SuppressedJobs.Contains(state.JobId)) { state.SuppressedJobs.Add(state.JobId); }
        if (pawn.CurJob is { } current && !state.SuppressedJobs.Contains(current.loadID))
        {
            state.SuppressedJobs.Add(current.loadID);
        }
    }

    private WorkState TrackWork(Pawn pawn)
    {
        var state = new WorkState { Pawn = pawn, MapId = pawn.Map.uniqueID };
        state.Attach(this);
        _work.Add(pawn, state);
        return state;
    }

    private void UntrackWork(WorkState state)
    {
        _work.Remove(state.Pawn!);
        state.Detach();
    }

    internal void WorkInputsChanged(Pawn pawn)
    {
        if (_work.TryGetValue(pawn, out var state) && !state.Moving) { state.Dirty = true; }
    }

    internal void WorkFailure(JobDef? job, string stage, Exception exception)
    {
        if (job != null && _workMessages.Count < WorkMessageLimit &&
            _workMessages.Add((job, stage, exception.GetType().Name)))
        {
            Logger.LogError($"Could not evaluate native tools for {job.defName}/{stage}: {exception.Message}", exception);
        }
    }

    /// <summary>
    ///     Records suspension of a job that reached a live toil. The host queues that same job before cleanup.
    ///     Leaves equipment handoff to the next job's live boundary.
    /// </summary>
    internal void WorkJobEnded(JobDriver driver)
    {
        var pawn = driver.pawn;
        _work.TryGetValue(pawn, out var state);
        if (pawn.Spawned && driver.CurToilIndex >= 0 &&
            driver.job is { def: { } definition, loadID: >= 0 } job && pawn.CurJob == job &&
            pawn.jobs.curDriver == driver && pawn.jobs.jobQueue.Contains(job) &&
            (WorkToolCatalog.IsKnown(driver) ||
                definition.GetModExtension<WorkToolContextExtension>() != null))
        {
            state ??= TrackWork(pawn);
            if (!state.SuspendedJobs.Contains(job.loadID)) { state.SuspendedJobs.Add(job.loadID); }
        }
        if (state == null || state.Moving) { return; }
        state.Dirty = true;
        if (!state.NeedsTracking) { UntrackWork(state); }
    }

    private void WorkMessage(JobDef job, string stage, string reason)
    {
        if (_workMessages.Count >= WorkMessageLimit || !_workMessages.Add((job, stage, reason)))
        {
            return;
        }
        Logger.LogMessage($"Native work: {job.defName}/{stage}: {reason}.");
    }

    internal bool HasCustody(Pawn pawn)
    {
        return _work.TryGetValue(pawn, out var state) && state.HasCustody;
    }

    internal bool OwnsSlot(Pawn pawn)
    {
        return _work.TryGetValue(pawn, out var state) &&
            (state.Tool != null || state.Moving ||
                (pawn.CurJob is { } job && state.SuppressedJobs.Contains(job.loadID)));
    }

    internal bool Protects(Pawn pawn, Thing item)
    {
        return _work.TryGetValue(pawn, out var state) && (item == state.Tool || item == state.Previous);
    }

    internal void WorkSettingsChanged(Pawn pawn)
    {
        if (!_work.TryGetValue(pawn, out var state)) { return; }
        state.Dirty = true;
        if (state.Tool != null) { state.ReturnPending = true; }
    }

    private sealed record WorkStamp(
        int JobId,
        string Stage,
        LocalTargetInfo A,
        LocalTargetInfo B,
        LocalTargetInfo C,
        RecipeDef? Recipe);

    private sealed class WorkState : IExposable
    {
        internal bool Dirty = true;
        internal bool HadPrevious;
        internal int JobId = -1;
        internal float LastCapacity;
        internal int MapId;
        internal bool Moving;
        internal Thing? ObservedPrimary;
        internal Pawn? Pawn;
        internal ThingWithComps? Previous;
        internal bool ReturnAttempted;
        internal bool ReturnPending;
        internal bool Revalidate;
        internal string? Stage;
        internal WorkStamp? Stamp;
        internal ThingWithComps? Tool;
        private ThingOwner? _equipment;

        private ThingOwner? _inventory;
        private NativeWorkUsage? _owner;
        private List<int>? _suppressedJobs = [];
        private List<int>? _suspendedJobs = [];

        [UsedImplicitly]
        public WorkState() { }

        internal bool HasCustody =>
            Tool is { Destroyed: false, stackCount: 1 } && Pawn?.equipment?.Primary == Tool &&
            (HadPrevious
                ? Previous is { Destroyed: false, stackCount: 1, holdingOwner: { } holder } &&
                    holder == Pawn.inventory?.innerContainer
                : Previous == null);

        internal bool NeedsTracking =>
            Tool != null || SuppressedJobs.Count != 0 || SuspendedJobs.Count != 0;

        internal List<int> SuppressedJobs => _suppressedJobs ??= [];

        /// <summary>Evidence for load recovery. Suspension by itself does not hold the current slot.</summary>
        internal List<int> SuspendedJobs => _suspendedJobs ??= [];

        public void ExposeData()
        {
            Scribe_References.Look(ref Pawn, "pawn");
            Scribe_References.Look(ref Tool, "tool");
            Scribe_References.Look(ref Previous, "previous");
            Scribe_Values.Look(ref MapId, "map");
            Scribe_Values.Look(ref JobId, "job", -1);
            Scribe_Values.Look(ref Stage, "stage");
            Scribe_Values.Look(ref HadPrevious, "hadPrevious");
            Scribe_Values.Look(ref ReturnPending, "returnPending");
            Scribe_Collections.Look(ref _suppressedJobs, "suppressedJobs", LookMode.Value);
            Scribe_Collections.Look(ref _suspendedJobs, "suspendedJobs", LookMode.Value);
        }

        internal void HoldUnverifiedJob(int id)
        {
            if (JobId != id && !SuppressedJobs.Contains(id)) { SuppressedJobs.Add(id); }
        }

        internal void PruneEndedJobs()
        {
            if (SuppressedJobs.Count != 0)
            {
                var currentId = Pawn!.CurJob?.loadID;
                SuppressedJobs.RemoveAll(id => id != currentId && !IsQueued(id));
            }
            if (SuspendedJobs.Count != 0) { SuspendedJobs.RemoveAll(id => !IsQueued(id)); }
        }

        internal void Attach(NativeWorkUsage owner)
        {
            var pawn = Pawn!;
            _owner = owner;
            _inventory = pawn.inventory.innerContainer;
            _equipment = pawn.equipment.GetDirectlyHeldThings();
            ObservedPrimary = pawn.equipment.Primary;
            _equipment.OnContentsChanged += ObserveEquipment;
            _inventory.OnContentsChanged += ObserveInventory;
        }

        internal void Detach()
        {
            if (_equipment != null) { _equipment.OnContentsChanged -= ObserveEquipment; }
            if (_inventory != null) { _inventory.OnContentsChanged -= ObserveInventory; }
            _owner = null;
        }

        internal void ForgetTool()
        {
            Tool = null;
            Previous = null;
            HadPrevious = false;
            ReturnPending = false;
            ReturnAttempted = false;
            JobId = -1;
            Stage = null;
        }

        private bool IsQueued(int id)
        {
            return Pawn!.jobs.jobQueue.Any(entry => entry?.job?.loadID == id);
        }

        private void ObserveEquipment()
        {
            _owner!.ObserveWorkEquipment(this);
        }

        private void ObserveInventory()
        {
            if (!Moving) { Dirty = true; }
        }
    }
}
