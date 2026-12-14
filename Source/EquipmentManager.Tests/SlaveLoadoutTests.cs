using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using LordKuper.EquipmentManager;
using LordKuper.EquipmentManager.Windows;
using RimWorld;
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
    public void HidesAutoForAColonySlaveOutsideHomeMapsButShowsManualSelection()
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var pawn = CreateUnspawnedColonySlave();
        var loadout = manager.GetLoadouts()
            .Single(candidate => candidate.PawnCategories == Loadout.PawnCategoryFilter.ColonySlaves);
        pawn.IsSlaveOfColony.Should().BeTrue();
        pawn.Map.Should().BeNull();
        manager.RememberAutomaticLoadout(pawn, loadout);

        manager.GetLoadout(pawn).Should().BeNull();

        manager.SetPawnLoadout(pawn, loadout, false);
        manager.GetLoadout(pawn).Should().BeSameAs(loadout);
    }

    [Test]
    public void ImportKeepsTheSavedFiltersAndWeaponRemovalSettings()
    {
        var dialog = new ImportLoadoutsDialog();
        using var source = new StringReader("""
            <Loadouts>
                <li><Label>Existing</Label></li>
                <li><Label>Slave</Label><PawnCategories>ColonySlaves</PawnCategories></li>
                <li>
                    <Label>Both categories</Label>
                    <PawnCategories>Both</PawnCategories>
                    <DropUnassignedWeapons>true</DropUnassignedWeapons>
                </li>
            </Loadouts>
            """);
        using var reader = XmlReader.Create(source, new XmlReaderSettings { IgnoreWhitespace = true });
        var dialogType = typeof(ImportLoadoutsDialog);

        dialogType.GetMethod("ReadLoadoutsData", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(dialog, ["fixture", reader]);

        var imported = (List<Loadout>)dialogType.GetField("_loadouts", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(dialog)!;
        imported.Select(loadout => (loadout.PawnCategories, loadout.DropUnassignedWeapons)).Should().Equal(
            (Loadout.PawnCategoryFilter.FreeColonists, false),
            (Loadout.PawnCategoryFilter.ColonySlaves, false),
            (Loadout.PawnCategoryFilter.Both, true));
    }

    private static Pawn CreateUnspawnedColonySlave()
    {
        var pawn = new Pawn { thingIDNumber = AutomaticPawnId };
        pawn.guest = new Pawn_GuestTracker(pawn) { guestStatusInt = GuestStatus.Slave };
        var playerFaction = new Faction { def = new FactionDef { isPlayer = true } };
        typeof(Thing).GetField("factionInt", BindingFlags.Instance | BindingFlags.NonPublic)!
            .SetValue(pawn, playerFaction);
        return pawn;
    }
}
