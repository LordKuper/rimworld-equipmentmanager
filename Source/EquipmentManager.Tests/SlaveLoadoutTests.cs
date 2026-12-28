using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Xml;
using LordKuper.Common.Filters;
using LordKuper.EquipmentManager;
using LordKuper.EquipmentManager.Windows;
using RimWorld;
using Verse;

namespace EquipmentManager.Tests;

[TestFixture]
[NonParallelizable]
public sealed class SlaveLoadoutTests : StateIsolationTestBase
{
    private const int LegacyCustomLoadoutId = 7;
    private const int AssignedWorkToolRuleId = 0;
    private const int AutomaticPawnId = 11;
    private const int ManualPawnId = 12;

    [TestCase(false, false, false, true, true)]
    [TestCase(true, false, false, false, false)]
    [TestCase(true, true, false, true, false)]
    [TestCase(true, false, true, false, true)]
    [TestCase(true, true, true, true, true)]
    public void PawnFilterMatchesTheSelectedTypes(bool enabled, bool allowsColonists, bool allowsSlaves,
        bool matchesColonist, bool matchesSlave)
    {
        var loadout = new Loadout(LegacyCustomLoadoutId);
        SetPawnTypes(loadout, enabled, allowsColonists, allowsSlaves);

        loadout.MatchesPawnCategory(false).Should().Be(matchesColonist);
        loadout.MatchesPawnCategory(true).Should().Be(matchesSlave);
    }

    [TestCase("", true, false)]
    [TestCase("<PawnCategories>FreeColonists</PawnCategories>", true, false)]
    [TestCase("<PawnCategories>ColonySlaves</PawnCategories>", false, true)]
    [TestCase("<PawnCategories>Both</PawnCategories>", true, true)]
    public void ReadingALegacySavePreservesItsPawnTypeSelection(string savedCategory, bool matchesColonist,
        bool matchesSlave)
    {
        var loadout = ReadSavedLoadout($"<li><Id>7</Id>{savedCategory}</li>");

        loadout.Id.Should().Be(LegacyCustomLoadoutId);
        loadout.PawnTypes.FilterPawnTypes.Should().BeTrue();
        loadout.MatchesPawnCategory(false).Should().Be(matchesColonist);
        loadout.MatchesPawnCategory(true).Should().Be(matchesSlave);
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    [TestCase(true, true)]
    public void SavingPawnTypesPreservesTheToggleAndSelectedTypes(bool enabled, bool allowsSlaves)
    {
        var original = new Loadout(LegacyCustomLoadoutId);
        SetPawnTypes(original, enabled, false, allowsSlaves);

        var reloaded = ReadSavedLoadout(Scribe.saver.DebugOutputFor(original));

        reloaded.PawnTypes.FilterPawnTypes.Should().Be(enabled);
        reloaded.PawnTypes.AllowedPawnTypes.Should().BeEquivalentTo(original.PawnTypes.AllowedPawnTypes);
        reloaded.MatchesPawnCategory(false).Should().Be(!enabled);
        reloaded.MatchesPawnCategory(true).Should().Be(!enabled || allowsSlaves);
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
        var slave = loadouts.Single(IsSlaveOnly);

        existing.MatchesPawnCategory(false).Should().BeTrue();
        existing.MatchesPawnCategory(true).Should().BeFalse();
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
        var slave = manager.GetLoadouts().Single(IsSlaveOnly);

        var copy = manager.CopyLoadout(slave);
        IsSlaveOnly(copy).Should().BeTrue();
        copy.PawnTypes.AllowedPawnTypes.Clear();
        IsSlaveOnly(slave).Should().BeTrue();
        manager.DeleteLoadout(slave);
        manager.DeleteLoadout(copy);

        copy.Id.Should().NotBe(slave.Id);
        manager.GetLoadout(slave.Id).Should().BeNull();
        manager.GetLoadouts().Where(IsSlaveOnly).Should().BeEmpty();
    }

    [Test]
    public void EditingAStandardLoadoutDoesNotChangeTheDefaultInAnotherGame()
    {
        var firstGame = new EquipmentManagerGameComponent(null!);
        var original = firstGame.GetLoadouts().First(loadout => loadout.MatchesPawnCategory(false));

        try
        {
            SetPawnTypes(original, true, false, true);
            var secondGame = new EquipmentManagerGameComponent(null!);

            var fresh = secondGame.GetLoadout(original.Id)!;
            fresh.MatchesPawnCategory(false).Should().BeTrue();
            fresh.MatchesPawnCategory(true).Should().BeFalse();
        }
        finally
        {
            SetPawnTypes(original, true, true, false);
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
        else { SetPawnTypes(loadout, true, false, true); }

        manager.GetLoadout(automaticPawn).Should().BeNull();
        manager.GetLoadout(manualPawn).Should().BeSameAs(loadout);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void HidesAutoForAColonySlaveOutsideHomeMapsButShowsManualSelection(bool filterEnabled)
    {
        var manager = new EquipmentManagerGameComponent(null!);
        var pawn = CreateUnspawnedColonySlave();
        var loadout = manager.GetLoadouts().Single(IsSlaveOnly);
        loadout.PawnTypes.FilterPawnTypes = filterEnabled;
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
            <li>
                <Loadouts>
                    <li><Label>Existing</Label></li>
                    <li><Label>Slave</Label><PawnCategories>ColonySlaves</PawnCategories></li>
                    <li>
                        <Label>Both categories</Label>
                        <PawnCategories>Both</PawnCategories>
                        <DropUnassignedWeapons>true</DropUnassignedWeapons>
                    </li>
                    <li>
                        <Label>Disabled filter</Label>
                        <FilterPawnTypes>False</FilterPawnTypes>
                        <AllowedPawnTypes><li>Slave</li><li>Prisoner</li></AllowedPawnTypes>
                    </li>
                    <li>
                        <Label>Empty filter</Label>
                        <FilterPawnTypes>True</FilterPawnTypes>
                        <AllowedPawnTypes />
                    </li>
                </Loadouts>
            </li>
            """);
        using var reader = XmlReader.Create(source, new XmlReaderSettings { IgnoreWhitespace = true });
        var dialogType = typeof(ImportLoadoutsDialog);

        _ = reader.MoveToContent();
        dialogType.GetMethod("ReadComponentData", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(dialog, [reader]);

        var imported = (List<Loadout>)dialogType.GetField("_loadouts", BindingFlags.Instance | BindingFlags.NonPublic)!
            .GetValue(dialog)!;
        imported.Select(loadout => (loadout.MatchesPawnCategory(false), loadout.MatchesPawnCategory(true),
            loadout.DropUnassignedWeapons)).Should().Equal(
            (true, false, false),
            (false, true, false),
            (true, true, true),
            (true, true, false),
            (false, false, false));
        imported[3].PawnTypes.FilterPawnTypes.Should().BeFalse();
        imported[3].PawnTypes.AllowedPawnTypes.Should().Equal(PawnType.Slave);
    }

    [Test]
    public void ImportReadsSavedToolRuleAndLoadoutAfterNullWorkTypeRules()
    {
        const int toolRuleId = 21;
        const string toolRuleLabel = "Mining tools";
        const string loadoutLabel = "Miners";
        var dialog = new ImportLoadoutsDialog();
        var dialogType = typeof(ImportLoadoutsDialog);
        const BindingFlags members = BindingFlags.Instance | BindingFlags.NonPublic;
        var savePath = Path.GetTempFileName();
        var importAssertionsPassed = false;

        try
        {
            File.WriteAllText(savePath, $"""
                <savegame>
                    <game>
                        <components>
                            <li Class="{typeof(EquipmentManagerGameComponent).FullName}">
                                <WorkTypeRules IsNull="True" />
                                <ToolRules><li><Id>{toolRuleId}</Id><Label>{toolRuleLabel}</Label></li></ToolRules>
                                <MeleeWeaponRules><li><Id>1</Id></li></MeleeWeaponRules>
                                <RangedWeaponRules><li><Id>2</Id></li></RangedWeaponRules>
                                <Loadouts>
                                    <li><Label>{loadoutLabel}</Label><ToolRuleId>{toolRuleId}</ToolRuleId></li>
                                </Loadouts>
                            </li>
                        </components>
                    </game>
                </savegame>
                """);

            dialogType.GetMethod("ReadSaveGameData", members)!.Invoke(dialog, [savePath]);

            var toolRules = (List<ToolRule>)dialogType.GetField("_toolRules", members)!.GetValue(dialog)!;
            toolRules.Should().ContainSingle(rule => rule.Id == toolRuleId && rule.Label == toolRuleLabel)
                .Which.EquipMode.Should().Be(ItemRule.ToolEquipMode.OneForEveryWorkType);
            var loadouts = (List<Loadout>)dialogType.GetField("_loadouts", members)!.GetValue(dialog)!;
            loadouts.Should().ContainSingle(loadout => loadout.Label == loadoutLabel &&
                loadout.ToolRuleId == toolRuleId);
            importAssertionsPassed = true;
        }
        finally
        {
            try { File.Delete(savePath); }
            catch (IOException) when (!importAssertionsPassed)
            {
                TestContext.WriteLine($"The failed import left the fixture locked: {savePath}");
            }
        }
    }

    private static bool IsSlaveOnly(Loadout loadout)
    {
        return !loadout.MatchesPawnCategory(false) && loadout.MatchesPawnCategory(true);
    }

    private static Loadout ReadSavedLoadout(string xml)
    {
        var document = new XmlDocument();
        document.LoadXml(xml);
        var loadout = new Loadout(0);
        Scribe.mode = LoadSaveMode.LoadingVars;
        Scribe.loader.curXmlParent = document.DocumentElement;
        loadout.ExposeData();
        return loadout;
    }

    private static void SetPawnTypes(Loadout loadout, bool enabled, bool allowsColonists, bool allowsSlaves)
    {
        loadout.PawnTypes.FilterPawnTypes = enabled;
        loadout.PawnTypes.AllowedPawnTypes.Clear();
        if (allowsColonists) { _ = loadout.PawnTypes.AllowedPawnTypes.Add(PawnType.Colonist); }
        if (allowsSlaves) { _ = loadout.PawnTypes.AllowedPawnTypes.Add(PawnType.Slave); }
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
