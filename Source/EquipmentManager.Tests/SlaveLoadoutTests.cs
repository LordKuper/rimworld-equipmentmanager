using System.Reflection;
using LordKuper.EquipmentManager;
using Verse;

namespace EquipmentManager.Tests;

[TestFixture]
public sealed class SlaveLoadoutTests
{
    private const int ProtectedLoadoutId = 7;
    private const int ColonistLoadoutId = 8;
    private const int HighAutomaticPriority = 99;
    private const int SlavePawnId = 10;
    private const int OtherPawnId = 11;

    [Test]
    public void RecalculatingAutoKeepsOnlyThePlayersChoiceExplicit()
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var playerSelectedAuto = new Pawn { thingIDNumber = SlavePawnId };
        var defaultAuto = new Pawn { thingIDNumber = OtherPawnId };
        var candidate = new Loadout(ColonistLoadoutId);

        manager.SetPawnLoadout(playerSelectedAuto, null, true);
        manager.RememberAutomaticLoadout(playerSelectedAuto, candidate);
        manager.RememberAutomaticLoadout(defaultAuto, candidate);

        var selection = manager.GetPawnLoadout(playerSelectedAuto);
        var automatic = manager.GetPawnLoadout(defaultAuto);
        selection.Automatic.Should().BeTrue();
        selection.HasExplicitSelection.Should().BeTrue();
        selection.LoadoutId.Should().Be(candidate.Id);
        automatic.Automatic.Should().BeTrue();
        automatic.HasExplicitSelection.Should().BeFalse();
    }

    [Test]
    public void ImportCollisionPreservesProtectedLoadoutAndExcludesItFromAutoSelection()
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var protectedLoadout = new Loadout(ProtectedLoadoutId)
        {
            Label = "My work tools",
            Priority = HighAutomaticPriority
        };
        var collidingImport = new Loadout(ProtectedLoadoutId) { Label = "Imported" };
        manager.ImportLoadouts([protectedLoadout]);
        // Supply the saved identity without running the game's global Scribe lifecycle.
        typeof(EquipmentManagerGameComponent)
            .GetField("_slaveWorkLoadoutId", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(manager, protectedLoadout.Id);

        manager.DeleteLoadout(protectedLoadout);
        manager.ImportLoadouts([collidingImport]);
        var copy = manager.CopyLoadout(protectedLoadout);

        manager.GetLoadout(ProtectedLoadoutId).Should().BeSameAs(protectedLoadout);
        manager.GetLoadout(ProtectedLoadoutId)!.Label.Should().Be("My work tools");
        collidingImport.Id.Should().NotBe(ProtectedLoadoutId);
        manager.GetAutomaticLoadouts().Should().Contain(new[] { collidingImport, copy })
            .And.NotContain(protectedLoadout);
    }
}
