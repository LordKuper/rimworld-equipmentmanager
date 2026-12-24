using System;
using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;
using LordKuper.EquipmentManager.Equipment;
using Verse;

namespace LordKuper.EquipmentManager;

/// <summary>
///     Mod entry point. Applies Harmony patches and detects optional integrations on startup.
/// </summary>
[UsedImplicitly]
public class EquipmentManagerMod : Mod
{
    internal const string ModId = "LordKuper.EquipmentManager";

    private static readonly Lazy<EquipmentProviders> Providers = new(EquipmentProviders.Resolve);

    internal static bool NativeWorkEnabled =>
        Providers.Value is { Native: true, MayChangeSlot: true, Gyt: null };

    internal static IEquipmentManagement? GetEquipmentManagement(EquipmentManagerGameComponent game)
    {
        return Providers.Value.ForGame(game);
    }

    /// <summary>Initializes the mod: patches with Harmony and detects compatible mods.</summary>
    /// <param name="content">The mod content pack provided by RimWorld.</param>
    public EquipmentManagerMod(ModContentPack content) : base(content)
    {
        Logger.LogMessage($"Initializing (v.{Assembly.GetExecutingAssembly().GetName().Version})...");
        var harmony = new Harmony(ModId);
        harmony.PatchAll(Assembly.GetExecutingAssembly());
        DetectVanillaFactionsExpandedCore();
        DetectCombatExtended();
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
