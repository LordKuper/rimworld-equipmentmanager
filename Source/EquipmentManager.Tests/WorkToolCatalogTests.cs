using LordKuper.EquipmentManager.Equipment;
using RimWorld;
using Verse;
using Verse.AI;

namespace EquipmentManager.Tests;

[TestFixture]
public class WorkToolCatalogTests
{
    [Test]
    public void ExtensionDecliningVanillaSowingStagePreventsFallback()
    {
        const string vanillaSowingStage = "MakeNewToils";
        const string extensionStage = "CustomSowingStage";
        var jobDef = new JobDef();
        var driver = new JobDriver_PlantSow { job = new Job { def = jobDef } };
        var context = new WorkToolContext(driver, vanillaSowingStage, null);

        WorkToolCatalog.Resolve(context).Should().ContainSingle();

        jobDef.modExtensions =
        [
            new WorkToolContextExtension
            {
                stages = [new WorkToolStage { toil = extensionStage }]
            }
        ];

        WorkToolCatalog.Resolve(context).Should().BeNull(
            "a registered extension owns the decision to leave a vanilla stage unsupported");
    }
}
