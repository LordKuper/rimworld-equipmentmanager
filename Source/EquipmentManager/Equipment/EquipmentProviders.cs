using System;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed record EquipmentProviders(
    SimpleSidearmsManagement? Sidearms,
    bool Native,
    bool MayChangeSlot,
    RulesOfEngagement? Roe = null,
    GrabYourTool? Gyt = null)
{
    internal IEquipmentManagement? ForGame(EquipmentManagerGameComponent game)
    {
        if (!Native) { return Sidearms; }
        var native = game.EnableNativeGear(MayChangeSlot, Roe, Gyt, Sidearms);
        return Sidearms as IEquipmentManagement ?? native;
    }

    private static void ReportGytOwnership()
    {
        Logger.LogMessage(
            "Grab Your Tool! controls work tool switches and restoration. Equipment Manager supplies assigned tools.");
    }

    internal static EquipmentProviders Resolve()
    {
        var mods = LoadedModManager.RunningModsListForReading;
        var gytPackage = FindPackage(GrabYourTool.PackageId);
        var sidearms = FindPackage(SimpleSidearmsManagement.PackageId);
        if (FindPackage(RulesOfEngagement.PackageId) is { } roePackage)
        {
            if (sidearms != null)
            {
                Logger.LogWarning(
                    "Rules of Engagement and Simple Sidearms share weapon management. Equipment Manager gear changes are suspended.");
                return new EquipmentProviders(null, false, false);
            }
            if (RulesOfEngagement.Bind(roePackage) is not { } roe)
            {
                return new EquipmentProviders(null, false, false);
            }
            if (gytPackage == null) { return new EquipmentProviders(null, true, true, roe); }
            var gyt = GrabYourTool.Bind(gytPackage);
            if (gyt != null && roe.AllowsGytHandoff) { ReportGytOwnership(); }
            return new EquipmentProviders(null, true, gyt != null, roe, gyt);
        }
        if (gytPackage != null)
        {
            var gyt = GrabYourTool.Bind(gytPackage);
            if (sidearms != null)
            {
                var management = SimpleSidearmsManagement.Bind(sidearms, true, gyt);
                if (management?.GytHandoffAvailable == true) { ReportGytOwnership(); }
                return new EquipmentProviders(management, management != null, false,
                    Gyt: gyt);
            }
            if (gyt != null) { ReportGytOwnership(); }
            return new EquipmentProviders(null, true, gyt != null, Gyt: gyt);
        }
        if (sidearms != null)
        {
            return new EquipmentProviders(SimpleSidearmsManagement.Bind(sidearms, false, null),
                false, false);
        }
        Logger.LogMessage(
            "Equipment Manager supplies equipment management. RimWorld controls combat equipment usage.");
        return new EquipmentProviders(null, true, true);

        ModContentPack? FindPackage(string packageId)
        {
            return mods.FirstOrDefault(mod =>
                packageId.Equals(mod.PackageId, StringComparison.OrdinalIgnoreCase));
        }
    }
}
