using System;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed record EquipmentProviders(
    IEquipmentManagement? Provider,
    bool Native,
    bool MayChangeSlot,
    RulesOfEngagement? Roe = null)
{
    internal IEquipmentManagement? ForGame(EquipmentManagerGameComponent game)
    {
        return Native ? game.EnableNativeGear(MayChangeSlot, Roe) : Provider;
    }

    internal static EquipmentProviders Resolve()
    {
        var mods = LoadedModManager.RunningModsListForReading;
        var gyt = Enabled("Mlie.GrabYourTool");
        var sidearms = Enabled("PeteTimesSix.SimpleSidearms");
        if (mods.FirstOrDefault(mod => RulesOfEngagement.PackageId.Equals(mod.PackageId,
                StringComparison.OrdinalIgnoreCase)) is { } roe)
        {
            if (sidearms || gyt)
            {
                Logger.LogWarning(
                    "Rules of Engagement is enabled with another equipment switching provider. Equipment Manager changes are suspended pending a verified handoff.");
                return new EquipmentProviders(null, false, false);
            }
            return RulesOfEngagement.Bind(roe) is { } integration
                ? new EquipmentProviders(null, true, true, integration)
                : new EquipmentProviders(null, false, false);
        }
        if (sidearms)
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