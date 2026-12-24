using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using JetBrains.Annotations;
using LordKuper.EquipmentManager.Equipment;
using Verse;

namespace LordKuper.EquipmentManager;

[UsedImplicitly]
internal partial class EquipmentManagerGameComponent : GameComponent
{
    private List<NativeEquipmentManagement.WorkState>? _loadedWork;

    [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Game API")]
    public EquipmentManagerGameComponent(Game game) { }

    internal NativeEquipmentManagement? NativeGear { get; private set; }

    internal NativeEquipmentManagement EnableNativeGear(bool canChangeEquipmentSlot,
        RulesOfEngagement? roe, GrabYourTool? gyt, SimpleSidearmsManagement? sidearms)
    {
        if (NativeGear != null) { return NativeGear; }
        NativeGear = new NativeEquipmentManagement(this, canChangeEquipmentSlot, roe, gyt,
            sidearms);
        if (_loadedWork != null && Scribe.mode == LoadSaveMode.Inactive)
        {
            NativeGear.ResumeWork(_loadedWork);
            _loadedWork = null;
        }
        if (!NativeGear.PickupAvailable)
        {
            Logger.LogWarning(
                "Equipment Manager's pickup job definition is unavailable. Native stock pickups are suspended.");
        }
        return NativeGear;
    }

    public override void ExposeData()
    {
        base.ExposeData();
        ExposeData_WorkTypes();
        ExposeData_ToolRules();
        ExposeData_MeleeWeaponRules();
        ExposeData_RangedWeaponRules();
        ExposeData_Loadouts();
        if (Scribe.mode == LoadSaveMode.Saving)
        {
            var work = NativeGear?.SavedWork() ?? _loadedWork;
            Scribe_Collections.Look(ref work, "nativeWork", LookMode.Deep);
        }
        else { Scribe_Collections.Look(ref _loadedWork, "nativeWork", LookMode.Deep); }
    }

    public override void FinalizeInit()
    {
        base.FinalizeInit();
        MeleeWeaponRule.ResetCache();
        RangedWeaponRule.ResetCache();
        ToolRule.ResetCache();
        PawnCache.ResetCache();
        ToolCache.ResetCache();
        PawnColumnWorkers.Loadout.ResetEquipmentManagerCache();
        foreach (var loadout in GetLoadouts()) { loadout.NormalizeLegacyCustomStatDefNames(); }
        foreach (var rule in GetMeleeWeaponRules()) { rule.NormalizeLegacyCustomStatDefNames(); }
        foreach (var rule in GetRangedWeaponRules()) { rule.NormalizeLegacyCustomStatDefNames(); }
        foreach (var rule in GetToolRules()) { rule.NormalizeLegacyCustomStatDefNames(); }
        foreach (var rule in GetMeleeWeaponRules()) { rule.UpdateGloballyAvailableItems(); }
        foreach (var rule in GetRangedWeaponRules()) { rule.UpdateGloballyAvailableItems(); }
        foreach (var rule in GetToolRules()) { rule.UpdateGloballyAvailableItems(); }
    }

    public override void GameComponentTick()
    {
        if (Scribe.mode != LoadSaveMode.Inactive) { return; }
        InitializeLoadedWork();
        NativeGear?.CheckWork();
    }

    private void InitializeLoadedWork()
    {
        if (_loadedWork != null)
        {
            _ = EquipmentManagerMod.GetEquipmentManagement(this);
            if (_loadedWork != null)
            {
                NativeGear?.ResumeWork(_loadedWork);
                _loadedWork = null;
            }
        }
    }

    public override void LoadedGame()
    {
        base.LoadedGame();
        if (Scribe.mode == LoadSaveMode.Inactive) { InitializeLoadedWork(); }
    }

    /// <summary>
    ///     Removes per-Thing cache entries whose <see cref="Thing" /> key has been destroyed or
    ///     discarded. Called once per assignment pass to prevent unbounded dictionary growth over a
    ///     long session. Def-keyed caches (<c>_rangedWeaponDefsCache</c>, etc.) are bounded by the
    ///     number of <see cref="ThingDef" />s in the game and are not pruned here.
    /// </summary>
    internal void PruneDestroyedThingCaches()
    {
        var destroyedRanged = new List<Thing>();
        foreach (var key in _rangedWeaponsCache.Keys)
        {
            if (key.Destroyed) { destroyedRanged.Add(key); }
        }
        foreach (var key in destroyedRanged) { _ = _rangedWeaponsCache.Remove(key); }
        var destroyedMelee = new List<Thing>();
        foreach (var key in _meleeWeaponsCache.Keys)
        {
            if (key.Destroyed) { destroyedMelee.Add(key); }
        }
        foreach (var key in destroyedMelee) { _ = _meleeWeaponsCache.Remove(key); }
        var destroyedTools = new List<Thing>();
        foreach (var key in _toolCache.Keys)
        {
            if (key.Destroyed) { destroyedTools.Add(key); }
        }
        foreach (var key in destroyedTools) { _ = _toolCache.Remove(key); }
    }
}