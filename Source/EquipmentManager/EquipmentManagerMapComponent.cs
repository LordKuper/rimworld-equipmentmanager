using System.Collections.Generic;
using System.Linq;
using JetBrains.Annotations;
using LordKuper.Common;
using LordKuper.EquipmentManager.Equipment;
using RimWorld;
using Verse;

namespace LordKuper.EquipmentManager;

[UsedImplicitly]
internal class EquipmentManagerMapComponent(Map map) : MapComponent(map)
{
    private readonly HashSet<Pawn> _allPawns = [];
    private readonly Dictionary<Pawn, PawnCache> _pawnCache = [];
    private EquipmentManagerGameComponent? _equipmentManager;
    private bool _hasUpdateTime;
    private RimWorldTime _updateTime;

    private EquipmentManagerGameComponent EquipmentManager =>
        _equipmentManager ??= Current.Game.GetComponent<EquipmentManagerGameComponent>();

    public override void MapComponentTick()
    {
        base.MapComponentTick();
        if (!map.IsPlayerHome) { return; }
        if (Find.TickManager.CurTimeSpeed == TimeSpeed.Paused ||
            Find.TickManager.TicksGame % 60 != 0) { return; }
        var mapTime = RimWorldTime.GetMapTime(map);
        var hoursPassed = _hasUpdateTime ? mapTime - _updateTime : float.MaxValue;
        if (hoursPassed < 6f) { return; }
        _updateTime = mapTime;
        _hasUpdateTime = true;
        EquipmentManager.LogMessage(
            $"Updating equipment at year={_updateTime.Year}, day={_updateTime.Day}, hour={_updateTime.Hour:N1} ====================");
        EquipmentManager.PruneDestroyedThingCaches();
        UpdatePawnCache();
        EquipmentAssignment.UpdateLoadouts(EquipmentManager, _pawnCache.Values);
        if (EquipmentManagerMod.GetEquipmentManagement(EquipmentManager) is { } management)
        {
            var native = EquipmentManager.NativeGear;
            native?.BeginPass(map, _pawnCache);
            new EquipmentAssignment(map, EquipmentManager, _pawnCache.Values, _updateTime,
                management, native ?? management).Run();
            native?.FinishPass(_pawnCache);
        }
    }

    private void UpdatePawnCache()
    {
        _allPawns.Clear();
        _allPawns.AddRange(map.mapPawns.FreeColonistsSpawned.Where(pawn =>
            pawn.Faction == Faction.OfPlayer && !pawn.HasExtraHomeFaction() &&
            !pawn.HasExtraMiniFaction() && pawn.GuestStatus == null && !pawn.IsSlave));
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
}
