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
    private NativeEquipmentManagement? _management;
    private RulesOfEngagement? _roe;

    internal bool Enabled => _management != null;

    internal void Enable(NativeEquipmentManagement management, RulesOfEngagement? roe)
    {
        _management = management;
        _roe = roe;
        if (_loadedWork != null && Scribe.mode == LoadSaveMode.Inactive)
        {
            ResumeWork(_loadedWork);
            _loadedWork = null;
        }
    }

    internal void ExposeData()
    {
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            var work = Enabled ? SavedWork() : _loadedWork;
            Scribe_Collections.Look(ref work, "nativeWork", LookMode.Deep);
        }
        else { Scribe_Collections.Look(ref _loadedWork, "nativeWork", LookMode.Deep); }
    }

    internal void InitializeLoadedWork()
    {
        if (_loadedWork == null) { return; }
        _ = EquipmentManagerMod.GetEquipmentManagement(game);
        if (_loadedWork == null) { return; }
        if (Enabled) { ResumeWork(_loadedWork); }
        _loadedWork = null;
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
            state.SuppressedJobs.RemoveAll(id => !NativeEquipmentManagement.HasLiveJob(pawn, id));
            if (IsCombat(pawn, _roe) || !known || !providerAllowsWork)
            {
                EndWorkWindow(state);
                if (!Live(driver)) { return; }
                if (state.Tool == null && state.SuppressedJobs.Count == 0) { UntrackWork(state); }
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
        if (state == null && _management!.CanAct(pawn)) { _ = TrackWork(pawn); }
        var context = WorkToolCatalog.Context(driver, WorkToolContextExtension.SetupStage, null);
        var effects = WorkToolCatalog.Resolve(context);
        if (effects is { Count: > 0 }) { EnterWork(driver, context.Stage, context.Skill); }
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
        if (!state.HasCustody || !pawn.Spawned || pawn.Dead || pawn.Map.uniqueID != state.MapId)
        {
            ObserveWorkCustodyLoss(state);
            UntrackWork(state);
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
            if (state.Tool == null && pawn.CurJob == null && state.SuppressedJobs.Count == 0)
            {
                UntrackWork(state);
            }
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

    internal void BeforeManualEquip(Pawn pawn, ThingWithComps incoming)
    {
        if (pawn.CurJob is not { playerForced: true } job || job.def != JobDefOf.Equip ||
            job.targetA.Thing != incoming ||
            !_work.TryGetValue(pawn, out var state) || state.Moving || !state.HasCustody ||
            !pawn.Spawned || pawn.Map.uniqueID != state.MapId ||
            incoming.def.equipmentType != EquipmentType.Primary) { return; }
        SuppressJobs(state);
        // The player's Equip job already owns the slot. Free it for the requested item
        // without dropping the temporary tool or re-equipping the old primary first.
        if (MoveWorkPrimary(state, state.Tool, null, pawn.jobs.curDriver, false))
        {
            ForgetWorkTool(state);
        }
    }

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
        // Vanilla cancels a current AttackStatic job when any equipped verb is removed.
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
        if (!Live(driver)) { return; }
        var pawn = driver.pawn;
        _work.TryGetValue(pawn, out var state);
        if (state is { Moving: true }) { return; }
        if (state?.Tool != null && !state.HasCustody)
        {
            ObserveWorkCustodyLoss(state);
            return;
        }
        var job = driver.job;
        if (!_management!.CanAct(pawn) || IsCombat(pawn, _roe) || pawn.IsFormingCaravan() ||
            _roe?.AllowsWork(pawn) == false || state?.SuppressedJobs.Contains(job.loadID) == true)
        {
            if (state != null) { EndWorkWindow(state); }
            return;
        }
        var context = WorkToolCatalog.Context(driver, stage, skill);
        var stamp = new WorkStamp(job.loadID, stage, job.targetA, job.targetB, job.targetC,
            context.Recipe);
        if (state is { Dirty: false } && state.Stamp == stamp) { return; }
        var effects = WorkToolCatalog.Resolve(context);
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

    private static bool Live(JobDriver driver)
    {
        return Scribe.mode == LoadSaveMode.Inactive && !driver.ended && driver.job is { def: not null } &&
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
            if (state.Tool != null && !state.HasCustody) { state.ForgetTool(); }
            state.SuppressedJobs.RemoveAll(id => !NativeEquipmentManagement.HasLiveJob(pawn, id));
            if (state.Tool == null && state.SuppressedJobs.Count == 0) { continue; }
            state.Attach(this);
            _work.Add(pawn, state);
            if (state.Tool == null) { continue; }
            state.Revalidate = true;
            _activeWork.Add(state);
        }
    }

    private List<WorkState> SavedWork()
    {
        return _work.Values.Where(state => state.Tool != null || state.SuppressedJobs.Count != 0)
            .ToList();
    }

    internal bool ShouldRecheckWork(JobDriver driver)
    {
        var job = driver.job;
        return job != null && driver.pawn.CurJob == job &&
            _work.TryGetValue(driver.pawn, out var state) && (state.Dirty ||
                (state.Stamp is { } stamp && (stamp.JobId != job.loadID || stamp.A != job.targetA ||
                    stamp.B != job.targetB || stamp.C != job.targetC)));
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

    internal void WorkJobEnded(JobDriver driver)
    {
        if (!_work.TryGetValue(driver.pawn, out var state) || state.Moving) { return; }
        state.Dirty = true;
        // A new job can start synchronously from a toil's last action. Let its live boundary
        // decide whether the expected item is still useful after all of the old finish callbacks.
        if (state.Tool == null && state.SuppressedJobs.Count == 0) { UntrackWork(state); }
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

        [UsedImplicitly]
        public WorkState() { }

        internal bool HasCustody =>
            Tool is { Destroyed: false, stackCount: 1 } && Pawn?.equipment.Primary == Tool &&
            (!HadPrevious || (Previous is { Destroyed: false, stackCount: 1 } &&
                Previous.holdingOwner == Pawn.inventory.innerContainer));

        internal List<int> SuppressedJobs => _suppressedJobs ??= [];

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
