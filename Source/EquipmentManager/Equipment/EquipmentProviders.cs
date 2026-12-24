using System;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed record EquipmentProviders(
    IEquipmentManagement? Provider,
    bool Native,
    bool MayChangeSlot)
{
    internal IEquipmentManagement? ForGame(EquipmentManagerGameComponent game)
    {
        return Native ? game.EnableNativeGear(MayChangeSlot) : Provider;
    }

    internal static EquipmentProviders Resolve()
    {
        var mods = LoadedModManager.RunningModsListForReading;
        if (Enabled("asunib.RulesOfEngagement"))
        {
            Logger.LogWarning(
                "Rules of Engagement is enabled. Equipment changes are suspended until its loadout ownership can be established.");
            return new EquipmentProviders(null, false, false);
        }
        var gyt = Enabled("Mlie.GrabYourTool");
        if (Enabled("PeteTimesSix.SimpleSidearms"))
        {
            if (gyt)
            {
                Logger.LogWarning(
                    "Simple Sidearms and Grab Your Tool are enabled. Equipment changes are suspended until their shared equipment slot can be coordinated.");
                return new EquipmentProviders(null, false, false);
            }
            return new EquipmentProviders(SimpleSidearmsManagement.Bind(), false, false);
        }
        if (gyt)
        {
            Logger.LogWarning(
                "Grab Your Tool is enabled. Equipment Manager can stock inventory. Automatic primary changes and gear removals are suspended.");
        }
        else
        {
            Logger.LogMessage(
                "Equipment Manager supplies equipment management. RimWorld controls combat equipment usage.");
        }
        return new EquipmentProviders(null, true, !gyt);

        bool Enabled(string packageId)
        {
            return mods.Any(mod =>
                packageId.Equals(mod.PackageId, StringComparison.OrdinalIgnoreCase));
        }
    }
}