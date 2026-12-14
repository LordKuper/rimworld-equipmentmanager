using Verse;

namespace LordKuper.EquipmentManager;

internal sealed class EquipmentManagerSettings : ModSettings
{
    public bool ManageColonySlaves;

    public override void ExposeData()
    {
        base.ExposeData();
        Scribe_Values.Look(ref ManageColonySlaves, nameof(ManageColonySlaves));
    }
}