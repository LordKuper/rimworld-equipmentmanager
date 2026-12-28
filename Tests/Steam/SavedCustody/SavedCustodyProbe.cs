using System.Security.Cryptography;
using System.Text.Json;
using System.Xml.Linq;
using HarmonyLib;
using LordKuper.EquipmentManager;
using RimWorld;
using Verse;
using Verse.AI;

namespace NativeSavedCustodyFixture;

[StaticConstructorOnStartup]
internal static class SavedCustodyProbe
{
    private const string SaveName = "Saved work custody fixture";
    private static readonly List<EquipmentWrite> Writes = [];
    private static string _mode = null!;
    private static Pawn _pawn = null!;
    private static ThingWithComps _rifle = null!;
    private static ThingWithComps _miningTool = null!;
    private static ThingWithComps? _plantTool;
    private static Snapshot? _beforeSave;
    private static Snapshot? _afterLoad;
    private static Snapshot? _laterEntry;
    private static Snapshot? _laterAfterTicks;
    private static Snapshot? _betweenJobs;
    private static Snapshot? _distinctEntry;
    private static Snapshot? _afterDistinct;
    private static bool _loading;
    private static bool _done;
    private static int _saveAfterTick;
    private static int _nextJobAfterTick;
    private static int _resumedJob;
    private static int _distinctJob = -1;
    private static string? _recordToolBefore;
    private static string? _recordToolAfter;
    private static bool _recordAbsent;
    private static int _prefixJob = -1;
    private static int _setupCount;
    private static int _queuedStartTick = -1;
    private static int _loadedQueuedStartTick = -1;
    private static MiningRead? _beforeSuspension;
    private static MiningRead? _firstMiningRead;
    private static bool _savedSuspension;
    private static bool QueuedCase => _mode is "opportunistic" or "suspended";

    static SavedCustodyProbe()
    {
        if (!GenCommandLine.TryGetCommandLineArg("emsavedcustody", out _mode) ||
            _mode is not ("missing" or "invalid" or "opportunistic" or "suspended") ||
            !GenCommandLine.TryGetCommandLineArg("savedatafolder", out var profile) ||
            !Path.IsPathFullyQualified(profile) ||
            !File.Exists(Path.Combine(profile, "EM-SAVED-CUSTODY-PROBE-OPT-IN"))) return;

        var harmony = new Harmony("lordkuper.equipmentsavedcustodyfixture");
        Patch(typeof(Game), nameof(Game.InitNewGame), nameof(OnReady));
        Patch(typeof(Game), nameof(Game.LoadGame), nameof(OnLoaded));
        Patch(typeof(TickManager), nameof(TickManager.DoSingleTick), nameof(OnTick));
        Patch(typeof(TickManager), nameof(TickManager.TickManagerUpdate), nameof(KeepRunning), true);
        Patch(typeof(Pawn_EquipmentTracker), nameof(Pawn_EquipmentTracker.AddEquipment), nameof(OnEquipmentAdded));
        if (QueuedCase)
        {
            if (_mode == "opportunistic")
                Patch(typeof(Pawn_JobTracker), nameof(Pawn_JobTracker.TryOpportunisticJob), nameof(InjectOpportunisticPrefix));
            Patch(typeof(JobDriver), "SetupToils", nameof(ObserveLiveSetup), true);
            Patch(typeof(JobDriver_Mine), "ResetTicksToPickHit", nameof(ObserveMiningRead));
        }

        void Patch(Type type, string target, string probe, bool prefix = false)
        {
            var method = AccessTools.DeclaredMethod(type, target) ?? throw new MissingMethodException(type.FullName, target);
            var patch = new HarmonyMethod(AccessTools.DeclaredMethod(typeof(SavedCustodyProbe), probe));
            if (prefix) harmony.Patch(method, prefix: patch);
            else harmony.Patch(method, postfix: patch);
        }
    }

    private static void OnReady() => LongEventHandler.ExecuteWhenFinished(() =>
    {
        try
        {
            var map = Find.CurrentMap;
            var owner = Current.Game.GetComponent<EquipmentManagerGameComponent>();
            foreach (var other in map.mapPawns.FreeColonistsSpawned) owner.SetPawnLoadout(other, null, false);
            var anchor = map.mapPawns.FreeColonistsSpawned.First();
            _pawn = Enumerable.Range(0, 20).Select(_ => PawnGenerator.GeneratePawn(PawnKindDefOf.Colonist, Faction.OfPlayer))
                .First(pawn => !pawn.WorkTagIsDisabled(WorkTags.Violent) && !pawn.WorkTypeIsDisabled(WorkTypeDefOf.Mining));
            var cell = GenRadial.RadialCellsAround(anchor.Position, 5, false).First(pos =>
                pos.InBounds(map) && pos.Standable(map) && !pos.Fogged(map) && pos.GetThingList(map).Count == 0);
            GenSpawn.Spawn(_pawn, cell, map);
            _pawn.skills.GetSkill(SkillDefOf.Mining).Level = 12;
            _pawn.workSettings.EnableAndInitializeIfNotAlreadyInitialized();
            _pawn.workSettings.SetPriority(WorkTypeDefOf.Mining, 1);
            if (_pawn.equipment.Primary is { } old &&
                !_pawn.equipment.TryTransferEquipmentToContainer(old, _pawn.inventory.innerContainer))
                throw new InvalidOperationException("Failed to clear generated equipment.");
            _rifle = Make("Gun_BoltActionRifle");
            _pawn.equipment.AddEquipment(_rifle);
            _miningTool = Make("EMBenchmark_MiningTool");
            if (!_pawn.inventory.innerContainer.TryAdd(_miningTool, false))
                throw new InvalidOperationException("Failed to stage the exact mining tool.");
            if (_mode == "invalid")
            {
                // Keep both projected plant-work values above the vanilla stat floor.
                _pawn.skills.GetSkill(SkillDefOf.Plants).Level = 12;
                _plantTool = Make("EMBenchmark_PlantTool");
                if (!_pawn.inventory.innerContainer.TryAdd(_plantTool, false))
                    throw new InvalidOperationException("Failed to stage the exact plant tool.");
            }
            var loadout = owner.AddLoadout();
            loadout.Label = "Saved work custody fixture";
            loadout.DropUnassignedWeapons = false;
            loadout.ToolRuleId = 0;
            owner.SetPawnLoadout(_pawn, loadout, false);
            var job = QueuedCase ? MakeMiningJob() :
                JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("EMSavedCustodyFixture"));
            _resumedJob = job.loadID;
            if (_mode == "opportunistic")
            {
                _pawn.jobs.StartJob(job, JobCondition.InterruptForced, cancelBusyStances: true);
                if (_pawn.CurJob?.loadID != _prefixJob || _prefixJob < 0 || !job.def.allowOpportunisticPrefix)
                    throw new InvalidOperationException("StartJob did not take its opportunistic prefix branch.");
            }
            else StartJob(job);
            _saveAfterTick = Find.TickManager.TicksGame + (_mode == "suspended" ? 400 : 10);
            Find.TickManager.CurTimeSpeed = TimeSpeed.Ultrafast;
        }
        catch (Exception exception) { Complete(exception); }
    });

    private static Job MakeMiningJob()
    {
        var map = _pawn.Map;
        var cell = GenRadial.RadialCellsAround(_pawn.Position, 5, false).First(pos =>
            pos.InBounds(map) && pos.Standable(map) && !pos.Fogged(map) && pos.GetThingList(map).Count == 0 &&
            _pawn.CanReach(pos, PathEndMode.Touch, Danger.None));
        var rock = ThingMaker.MakeThing(DefDatabase<ThingDef>.GetNamed("MineableSteel"));
        GenSpawn.Spawn(rock, cell, map);
        var job = JobMaker.MakeJob(JobDefOf.Mine, rock);
        job.ignoreDesignations = true;
        return job;
    }

    private static void InjectOpportunisticPrefix(Pawn_JobTracker __instance, Job job, ref Job? __result)
    {
        if (_pawn == null || __instance != _pawn.jobs || job.loadID != _resumedJob || _prefixJob >= 0) return;
        var wait = JobMaker.MakeJob(JobDefOf.Wait, _pawn.Position);
        wait.expiryInterval = 120;
        _prefixJob = wait.loadID;
        __result = wait;
    }

    private static void ObserveLiveSetup(JobDriver __instance)
    {
        if (!_loading && __instance.pawn == _pawn && __instance.job.loadID == _resumedJob) _setupCount++;
    }

    private static void ObserveMiningRead(JobDriver_Mine __instance, int ___ticksToPickHit)
    {
        if (_done || _loading || __instance.pawn != _pawn || __instance.job.loadID != _resumedJob) return;
        if (_afterLoad == null && _mode == "suspended" && _beforeSuspension == null)
            _beforeSuspension = Read();
        else if (_afterLoad != null && _firstMiningRead == null)
            _firstMiningRead = Read();

        MiningRead Read() => new(Capture(), _setupCount, ___ticksToPickHit,
            _pawn.GetStatValue(StatDefOf.MiningSpeed, cacheStaleAfterTicks: 0));
    }

    private static int QueuedStartTick()
    {
        var queued = _pawn.jobs.jobQueue.Single(entry => entry.job.loadID == _resumedJob).job;
        if (_pawn.CurJob?.loadID != _prefixJob || queued.def != JobDefOf.Mine || queued.startTick < 0 ||
            _setupCount != (_mode == "suspended" ? 1 : 0) || _pawn.equipment.Primary != _rifle ||
            !_pawn.inventory.innerContainer.Contains(_miningTool))
            throw new InvalidOperationException("Mine did not remain queued with the expected live setup and custody.");
        return queued.startTick;
    }

    private static ThingWithComps Make(string name)
    {
        var def = DefDatabase<ThingDef>.GetNamed(name);
        return (ThingWithComps)ThingMaker.MakeThing(def, def.MadeFromStuff ? GenStuff.DefaultStuffFor(def) : null);
    }

    private static void StartJob(Job job)
    {
        _pawn.jobs.StartJob(job, JobCondition.InterruptForced, cancelBusyStances: true);
        if (_pawn.CurJob != job) throw new InvalidOperationException("The fixture job did not start.");
    }

    private static void KeepRunning(TickManager __instance)
    {
        if (!_done && !_loading && _pawn != null && __instance.CurTimeSpeed != TimeSpeed.Ultrafast)
            __instance.CurTimeSpeed = TimeSpeed.Ultrafast;
    }

    private static void OnTick(TickManager __instance)
    {
        if (_done || _loading || _saveAfterTick == 0) return;
        try
        {
            var tick = __instance.TicksGame;
            if (_mode == "suspended" && _beforeSuspension != null && _prefixJob < 0)
            {
                if (_beforeSuspension.Custody.Primary != _miningTool.ThingID || !_beforeSuspension.Custody.RifleInInventory)
                    throw new InvalidOperationException("The initial live mining read did not use the exact tool.");
                var wait = JobMaker.MakeJob(JobDefOf.Wait, _pawn.Position);
                wait.expiryInterval = 120;
                _prefixJob = wait.loadID;
                _pawn.jobs.StartJob(wait, JobCondition.InterruptForced, resumeCurJobAfterwards: true, cancelBusyStances: true);
                _saveAfterTick = tick + 10;
            }
            if (_beforeSave == null && tick >= _saveAfterTick)
            {
                SaveAndLoad();
                return;
            }
            if (QueuedCase)
            {
                if (_firstMiningRead != null) Complete();
                else if (tick >= _saveAfterTick + 800)
                    throw new InvalidOperationException("The queued Mine did not reach its first mining read.");
                return;
            }
            if (_laterEntry != null && _laterAfterTicks == null && tick >= _laterEntry.Tick + 20)
            {
                _laterAfterTicks = Capture();
                if (_laterAfterTicks.Job != _resumedJob || _laterAfterTicks.Stage != "SavedCustodyLater")
                    throw new InvalidOperationException("The loaded job did not remain in the later toil.");
                var wait = JobMaker.MakeJob(JobDefOf.Wait, _pawn.Position);
                wait.expiryInterval = 120;
                StartJob(wait);
                _nextJobAfterTick = tick + 10;
            }
            if (_nextJobAfterTick != 0 && tick >= _nextJobAfterTick)
            {
                _nextJobAfterTick = 0;
                _betweenJobs = Capture();
                if (_pawn.CurJob?.def != JobDefOf.Wait || _betweenJobs.Primary != _beforeSave?.Primary ||
                    !_betweenJobs.MiningInInventory)
                    throw new InvalidOperationException("The neutral boundary did not settle to the saved equipment before fresh work.");
                var job = JobMaker.MakeJob(DefDatabase<JobDef>.GetNamed("EMSavedCustodyFixture"));
                job.count = 1;
                _distinctJob = job.loadID;
                StartJob(job);
            }
            if (_distinctEntry != null && tick >= _distinctEntry.Tick + 20)
            {
                _afterDistinct = Capture();
                Complete();
                return;
            }
            if (tick >= _saveAfterTick + 800)
                throw new InvalidOperationException("The resumed and distinct job boundaries did not finish in time.");
        }
        catch (Exception exception) { Complete(exception); }
    }

    private static void SaveAndLoad()
    {
        _beforeSave = Capture();
        if (QueuedCase)
        {
            _queuedStartTick = QueuedStartTick();
            _loading = true;
            Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
            GameDataSaveLoader.SaveGame(SaveName);
            if (_mode == "suspended")
            {
                var savePath = GenFilePaths.FilePathForSavedGame(SaveName);
                var state = XDocument.Load(savePath).Descendants("nativeWork").Elements("li")
                    .Single(entry => (string?)entry.Element("pawn") == _pawn.GetUniqueLoadID());
                _savedSuspension = state.Element("suspendedJobs")?.Elements("li")
                    .Any(id => (int?)id == _resumedJob) == true;
                if (!_savedSuspension) throw new InvalidOperationException("The live suspension was not serialized for the exact Mine job.");
            }
            GameDataSaveLoader.LoadGame(SaveName);
            return;
        }
        if (_beforeSave.Job != _resumedJob || _beforeSave.Stage != "SavedCustodyInitial" ||
            _pawn.equipment.Primary != (_plantTool ?? _rifle) ||
            !_pawn.inventory.innerContainer.Contains(_miningTool) ||
            _plantTool != null && !_pawn.inventory.innerContainer.Contains(_rifle))
            throw new InvalidOperationException("The initial toil does not have the requested exact custody.");

        _loading = true;
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
        GameDataSaveLoader.SaveGame(SaveName);
        var path = GenFilePaths.FilePathForSavedGame(SaveName);
        var save = XDocument.Load(path, LoadOptions.PreserveWhitespace);
        var work = save.Descendants("nativeWork").SingleOrDefault();
        if (_plantTool == null)
        {
            if (work?.Elements().Any() == true)
                throw new InvalidOperationException("The missing-record case unexpectedly serialized a work record.");
            work?.Remove();
            _recordAbsent = !save.Descendants("nativeWork").Any();
        }
        else
        {
            var entry = work?.Elements("li").Single(node => (string?)node.Element("pawn") == _pawn.GetUniqueLoadID());
            if ((int?)entry?.Element("job") != _resumedJob ||
                (string?)entry.Element("previous") != _rifle.GetUniqueLoadID() ||
                !string.Equals((string?)entry.Element("hadPrevious"), "true", StringComparison.OrdinalIgnoreCase) ||
                (string?)entry.Element("tool") != _plantTool.GetUniqueLoadID())
                throw new InvalidOperationException("The invalid-record case did not first serialize the valid active swap.");
            var tool = entry.Element("tool")!;
            _recordToolBefore = tool.Value;
            tool.Value = _miningTool.GetUniqueLoadID();
            _recordToolAfter = tool.Value;
        }
        save.Save(path, SaveOptions.DisableFormatting);
        GameDataSaveLoader.LoadGame(SaveName);
    }

    private static void OnLoaded() => LongEventHandler.ExecuteWhenFinished(() =>
    {
        if (!_loading) return;
        try
        {
            var pawn = Find.CurrentMap.mapPawns.FreeColonistsSpawned.Single(item => item.ThingID == _pawn.ThingID);
            var held = pawn.equipment.AllEquipmentListForReading.Concat(pawn.inventory.innerContainer.OfType<ThingWithComps>()).ToArray();
            _rifle = held.Single(item => item.ThingID == _rifle.ThingID);
            _miningTool = held.Single(item => item.ThingID == _miningTool.ThingID);
            if (_plantTool != null) _plantTool = held.Single(item => item.ThingID == _plantTool.ThingID);
            _pawn = pawn;
            _afterLoad = Capture();
            if (QueuedCase) _loadedQueuedStartTick = QueuedStartTick();
            else if (_afterLoad.Job != _resumedJob || _afterLoad.Stage != "SavedCustodyInitial" ||
                _afterLoad.Primary != _beforeSave?.Primary || !_afterLoad.MiningInInventory ||
                _plantTool != null && !_afterLoad.RifleInInventory)
                throw new InvalidOperationException("The loaded job and item references did not match the saved boundary.");
            _loading = false;
            Find.TickManager.CurTimeSpeed = TimeSpeed.Ultrafast;
        }
        catch (Exception exception) { Complete(exception); }
    });

    internal static void ObserveLater(Pawn pawn)
    {
        if (_done || _loading || pawn != _pawn || _afterLoad == null) return;
        if (pawn.CurJob.loadID == _resumedJob) _laterEntry ??= Capture();
        if (pawn.CurJob.loadID == _distinctJob) _distinctEntry ??= Capture();
    }

    private static void OnEquipmentAdded(Pawn_EquipmentTracker __instance, ThingWithComps newEq)
    {
        if (!_done && _beforeSave != null && __instance.pawn.ThingID == _pawn.ThingID && Scribe.mode == LoadSaveMode.Inactive)
            Writes.Add(new EquipmentWrite(Find.TickManager.TicksGame, newEq.ThingID, __instance.pawn.CurJob?.loadID));
    }

    private static Snapshot Capture() => new(Find.TickManager.TicksGame, _pawn.CurJob?.loadID,
        _pawn.jobs.curDriver?.CurToilString, _pawn.equipment.Primary?.ThingID,
        _pawn.inventory.innerContainer.Contains(_miningTool), _pawn.inventory.innerContainer.Contains(_rifle),
        _plantTool != null && _pawn.inventory.innerContainer.Contains(_plantTool));

    private static void Complete(Exception? exception = null)
    {
        _done = true;
        Find.TickManager.CurTimeSpeed = TimeSpeed.Paused;
        var common = AppDomain.CurrentDomain.GetAssemblies().Single(assembly => assembly.GetName().Name == "LordKuper.Common");
        var report = new
        {
            Mode = _mode, Hash = AssemblyHash(typeof(EquipmentManagerGameComponent).Assembly.Location),
            HarmonyHash = AssemblyHash(typeof(Harmony).Assembly.Location), CommonHash = AssemblyHash(common.Location),
            Game = VersionControl.CurrentVersionStringWithRev,
            Providers = LoadedModManager.RunningModsListForReading.Select(mod => mod.PackageIdPlayerFacing).ToArray(),
            Rifle = _rifle?.ThingID, MiningTool = _miningTool?.ThingID, PlantTool = _plantTool?.ThingID,
            RecordAbsent = _recordAbsent, RecordToolBefore = _recordToolBefore, RecordToolAfter = _recordToolAfter,
            BeforeSave = _beforeSave, AfterLoad = _afterLoad, LaterEntry = _laterEntry, LaterAfterTicks = _laterAfterTicks,
            BetweenJobs = _betweenJobs, DistinctEntry = _distinctEntry, AfterDistinct = _afterDistinct,
            QueuedJob = _resumedJob, PrefixJob = _prefixJob, QueuedStartTick = _queuedStartTick,
            LoadedQueuedStartTick = _loadedQueuedStartTick, BeforeSuspension = _beforeSuspension,
            SavedSuspension = _savedSuspension, FirstMiningRead = _firstMiningRead,
            Writes, Error = exception?.ToString(),
        };
        File.WriteAllText(Path.Combine(GenFilePaths.SaveDataFolderPath, "saved-custody.json"),
            JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string AssemblyHash(string path) =>
        Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path))).ToLowerInvariant();

    private sealed record Snapshot(int Tick, int? Job, string? Stage, string? Primary, bool MiningInInventory,
        bool RifleInInventory, bool PlantInInventory);
    private sealed record EquipmentWrite(int Tick, string Item, int? Job);
    private sealed record MiningRead(Snapshot Custody, int SetupCount, int PickTicks, float MiningSpeed);
}

public sealed class JobDriver_SavedCustodyFixture : JobDriver
{
    public override bool TryMakePreToilReservations(bool errorOnFailed) => true;

    protected override IEnumerable<Toil> MakeNewToils()
    {
        if (job.count != 1)
        {
            var initial = ToilMaker.MakeToil("SavedCustodyInitial");
            initial.defaultCompleteMode = ToilCompleteMode.Delay;
            initial.defaultDuration = 120;
            yield return initial;
        }
        var later = ToilMaker.MakeToil("SavedCustodyLater");
        later.initAction = () => SavedCustodyProbe.ObserveLater(pawn);
        later.defaultCompleteMode = ToilCompleteMode.Delay;
        later.defaultDuration = 120;
        yield return later;
    }
}
