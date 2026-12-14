using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using LordKuper.EquipmentManager;
using LordKuper.EquipmentManager.Windows;
using Verse;

namespace EquipmentManager.Tests;

[TestFixture]
public sealed class SlaveLoadoutTests
{
    private const int LegacyCustomLoadoutId = 7;
    private const int AssignedWorkToolRuleId = 0;
    private const int AutomaticPawnId = 11;
    private const int ManualPawnId = 12;

    [TestCase(nameof(Loadout.PawnCategoryFilter.FreeColonists), true, false)]
    [TestCase(nameof(Loadout.PawnCategoryFilter.ColonySlaves), false, true)]
    [TestCase(nameof(Loadout.PawnCategoryFilter.Both), true, true)]
    public void PawnFilterMatchesTheSelectedCategories(string filter, bool matchesColonist, bool matchesSlave)
    {
        var loadout = new Loadout(LegacyCustomLoadoutId)
        {
            PawnCategories = Enum.Parse<Loadout.PawnCategoryFilter>(filter)
        };

        loadout.MatchesPawnCategory(false).Should().Be(matchesColonist);
        loadout.MatchesPawnCategory(true).Should().Be(matchesSlave);
    }

    [Test]
    public void OlderSavesKeepColonistLoadoutsAndGetOneSlaveWorkLoadout()
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var existing = new Loadout(LegacyCustomLoadoutId) { Label = "Legacy custom" };
        // Apply the list supplied by a save before the category and initialization fields existed.
        typeof(EquipmentManagerGameComponent)
            .GetField("_loadouts", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(manager, new List<Loadout> { existing });
        var toolRule = new ToolRule(AssignedWorkToolRuleId, true);
        typeof(EquipmentManagerGameComponent)
            .GetField("_toolRules", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(manager, new List<ToolRule> { toolRule });

        var loadouts = manager.GetLoadouts().ToList();
        var slave = loadouts.Single(loadout => loadout.PawnCategories == Loadout.PawnCategoryFilter.ColonySlaves);

        existing.PawnCategories.Should().Be(Loadout.PawnCategoryFilter.FreeColonists);
        manager.GetLoadout(LegacyCustomLoadoutId).Should().BeSameAs(existing);
        slave.Id.Should().NotBe(LegacyCustomLoadoutId);
        slave.Priority.Should().Be(5);
        slave.PrimaryRuleType.Should().Be(Loadout.PrimaryWeaponType.None);
        slave.MeleeSidearmRules.Should().BeEmpty();
        slave.RangedSidearmRules.Should().BeEmpty();
        slave.DropUnassignedWeapons.Should().BeFalse();
        slave.ToolRuleId.Should().Be(toolRule.Id);
        manager.GetLoadouts().Should().BeEquivalentTo(loadouts);
    }

    [Test]
    public void CopyPreservesTheSlaveFilterAndDeletionDoesNotRecreateTheDefault()
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var slave = manager.GetLoadouts()
            .Single(loadout => loadout.PawnCategories == Loadout.PawnCategoryFilter.ColonySlaves);

        var copy = manager.CopyLoadout(slave);
        manager.DeleteLoadout(slave);
        manager.DeleteLoadout(copy);

        copy.PawnCategories.Should().Be(Loadout.PawnCategoryFilter.ColonySlaves);
        copy.Id.Should().NotBe(slave.Id);
        manager.GetLoadout(slave.Id).Should().BeNull();
        manager.GetLoadouts().Should()
            .NotContain(loadout => loadout.PawnCategories == Loadout.PawnCategoryFilter.ColonySlaves);
    }

    [Test]
    public void EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame()
    {
        var firstGame = new EquipmentManagerGameComponent(null!);
        var original = firstGame.GetLoadouts()
            .First(loadout => loadout.PawnCategories == Loadout.PawnCategoryFilter.FreeColonists);

        try
        {
            original.PawnCategories = Loadout.PawnCategoryFilter.ColonySlaves;
            var secondGame = new EquipmentManagerGameComponent(null!);

            secondGame.GetLoadout(original.Id)!.PawnCategories.Should().Be(Loadout.PawnCategoryFilter.FreeColonists);
        }
        finally
        {
            original.PawnCategories = Loadout.PawnCategoryFilter.FreeColonists;
        }
    }

    [Test]
    public void LosingAnAutomaticCandidateClearsItsAssignmentAndPreservesManualSelection()
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var automaticPawn = new Pawn { thingIDNumber = AutomaticPawnId };
        var manualPawn = new Pawn { thingIDNumber = ManualPawnId };
        var loadout = new Loadout(LegacyCustomLoadoutId);
        manager.RememberAutomaticLoadout(automaticPawn, loadout);
        manager.SetPawnLoadout(manualPawn, loadout, false);

        manager.RememberAutomaticLoadout(automaticPawn, null);
        manager.RememberAutomaticLoadout(manualPawn, null);

        var automaticSelection = manager.GetPawnLoadout(automaticPawn);
        automaticSelection.Automatic.Should().BeTrue();
        automaticSelection.LoadoutId.Should().BeNull();
        var manualSelection = manager.GetPawnLoadout(manualPawn);
        manualSelection.Automatic.Should().BeFalse();
        manualSelection.LoadoutId.Should().Be(loadout.Id);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void HidesTheLastAutoLoadoutWhenItBecomesIneligible(bool disableByPriority)
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var automaticPawn = new Pawn { thingIDNumber = AutomaticPawnId };
        var manualPawn = new Pawn { thingIDNumber = ManualPawnId };
        var loadout = manager.AddLoadout();
        loadout.Priority = 1;
        manager.RememberAutomaticLoadout(automaticPawn, loadout);
        manager.SetPawnLoadout(manualPawn, loadout, false);
        manager.GetLoadout(automaticPawn).Should().BeSameAs(loadout);

        if (disableByPriority) { loadout.Priority = 0; }
        else { loadout.PawnCategories = Loadout.PawnCategoryFilter.ColonySlaves; }

        manager.GetLoadout(automaticPawn).Should().BeNull();
        manager.GetLoadout(manualPawn).Should().BeSameAs(loadout);
    }

    [Test]
    public void ImportKeepsTheSavedFilterAndDefaultsOlderLoadoutsToFreeColonists()
    {
        var dialog = new ImportLoadoutsDialog();
        using var source = new StringReader("""
            <Loadouts>
                <li><Label>Existing</Label></li>
                <li><Label>Both categories</Label><PawnCategories>Both</PawnCategories></li>
            </Loadouts>
            """);
        using var reader = XmlReader.Create(source, new XmlReaderSettings { IgnoreWhitespace = true });
        var dialogType = typeof(ImportLoadoutsDialog);

        // Use the dialog's parser without opening a window or reading a save file.
        dialogType.GetMethod("ReadLoadoutsData", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(dialog, ["fixture", reader]);

        var imported = (List<Loadout>)dialogType.GetField("_loadouts", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(dialog)!;
        imported.Select(loadout => loadout.PawnCategories).Should().Equal(
            Loadout.PawnCategoryFilter.FreeColonists, Loadout.PawnCategoryFilter.Both);
    }
}
