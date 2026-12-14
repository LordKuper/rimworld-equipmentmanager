using System;
using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;
using Verse;

namespace LordKuper.EquipmentManager;

/// <summary>
///     Mod entry point. Applies Harmony patches and detects optional integrations on startup.
/// </summary>
[UsedImplicitly]
public class EquipmentManagerMod : Mod
{
    internal const string ModId = "LordKuper.EquipmentManager";
    private static EquipmentManagerSettings? _settings;

    /// <summary>Initializes the mod: patches with Harmony and detects compatible mods.</summary>
    /// <param name="content">The mod content pack provided by RimWorld.</param>
    public EquipmentManagerMod(ModContentPack content) : base(content)
    {
        _settings = GetSettings<EquipmentManagerSettings>();
        Logger.LogMessage($"Initializing (v.{Assembly.GetExecutingAssembly().GetName().Version})...");
        var harmony = new Harmony(ModId);
        harmony.PatchAll(Assembly.GetExecutingAssembly());
        DetectVanillaFactionsExpandedCore();
        DetectCombatExtended();
    }

    internal static bool ManageColonySlaves =>
        _settings?.ManageColonySlaves == true && ModsConfig.IdeologyActive;

    /// <inheritdoc />
    public override void DoSettingsWindowContents(Rect inRect)
    {
        var listing = new Listing_Standard();
        listing.Begin(inRect);
        listing.CheckboxLabeled(Resources.Strings.Settings.ManageColonySlaves, ref _settings!.ManageColonySlaves,
            Resources.Strings.Settings.ManageColonySlavesTooltip);
        listing.End();
    }

    /// <inheritdoc />
    public override string SettingsCategory()
    {
        return Resources.Strings.Settings.Category;
    }

    private static void DetectCombatExtended()
    {
        if (!LoadedModManager.RunningModsListForReading.Any(m =>
                "CETeam.CombatExtended".Equals(m.PackageId, StringComparison.OrdinalIgnoreCase))) { return; }
        Logger.LogMessage("CombatExtended detected.");
        CombatExtendedHelper.CombatExtended = true;
        CombatExtendedHelper.Initialize();
    }

    private static void DetectVanillaFactionsExpandedCore()
    {
        if (!LoadedModManager.RunningModsListForReading.Any(m =>
                "OskarPotocki.VanillaFactionsExpanded.Core".Equals(m.PackageId, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }
        Logger.LogMessage("VanillaFactionsExpanded.Core detected.");
        MeleeWeaponRule.UsableWithShieldsMethod =
            AccessTools.MethodDelegate<MeleeWeaponRule.UsableWithShieldsDelegate>(
                AccessTools.Method(AccessTools.TypeByName("VEF.Apparels.ShieldUtility"), "UsableWithShields"));
    }
}
