using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;
using RimWorld;
using Verse;

namespace LordKuper.EquipmentManager.Equipment;

[SuppressMessage("ReSharper", "InconsistentNaming",
    Justification = "Harmony binds original arguments and patch state by reserved names.")]
internal sealed class RulesOfEngagement
{
    internal const string PackageId = "asunib.RulesOfEngagement";
    private static readonly HashSet<string> ReportedOwners = [];
    private static readonly Guid VerifiedCeModule = new("bc6c71a5-d084-4422-a06e-7bac8212f47d");

    // The policy guards are scoped to the binary whose independent writers were verified.
    private static readonly Guid VerifiedModule = new("674668da-faad-4710-9f30-d4b43943de2c");
    [ThreadStatic] private static Pawn? _manualEquipPawn;
    private readonly FieldInfo _ammo;
    private readonly Func<Pawn, object?> _arsenal;
    private readonly Func<Pawn, Thing, bool> _canAutoWield;
    private readonly Func<Pawn, bool> _canCarryWeapons;
    private readonly Func<Pawn, ThingWithComps, ThingWithComps, bool> _canHoldPair;
    private readonly Func<Pawn, bool> _ceOwnsLoadout;
    private readonly MethodInfo _declined;
    private readonly FieldInfo _forcedUnarmed;
    private readonly FieldInfo _mainDef;
    private readonly FieldInfo _mainMinQuality;
    private readonly MethodInfo _mainPending;
    private readonly FieldInfo _mainStuff;
    private readonly MethodInfo _manualHold;
    private readonly Func<Pawn, ThingWithComps?> _offHand;
    private readonly FieldInfo _policy;
    private readonly Action<Pawn, Thing> _remember;
    private readonly HashSet<EquipmentRole> _reportedRequests = [];
    private readonly HashSet<EquipmentRole> _reportedTransfers = [];
    private readonly FieldInfo _sidearmSystem;
    private readonly FieldInfo _slotDef;
    private readonly Func<bool> _stoodDownForCe;
    private readonly FieldInfo _toolSwitching;

    private RulesOfEngagement(Assembly assembly)
    {
        var arsenal = Type("Arsenal");
        var component = Type("CompArsenal");
        var rules = Type("ArsenalRules");
        var policy = Type("WeaponPolicy");
        var recovery = Type("KitRecovery");
        var settings = Type("ArmourySettings");
        _canCarryWeapons = RequireMethod(arsenal, "CanCarryWeapons", typeof(Pawn))
            .CreateDelegate<Func<Pawn, bool>>();
        _canAutoWield = RequireMethod(rules, "CanAutoWield", typeof(Pawn), typeof(Thing))
            .CreateDelegate<Func<Pawn, Thing, bool>>();
        _canHoldPair = RequireMethod(rules, "CanHoldPair", typeof(Pawn), typeof(ThingWithComps),
                typeof(ThingWithComps))
            .CreateDelegate<Func<Pawn, ThingWithComps, ThingWithComps, bool>>();
        _offHand = RequireMethod(arsenal, "OffHand", typeof(Pawn))
            .CreateDelegate<Func<Pawn, ThingWithComps?>>();
        _remember = RequireMethod(Type("ArsenalActions"), "Remember", typeof(Pawn), typeof(Thing))
            .CreateDelegate<Action<Pawn, Thing>>();
        _arsenal = RequireMethod(component, "For", typeof(Pawn))
            .CreateDelegate<Func<Pawn, object?>>();
        _policy = RequireField(component, "policy");
        _forcedUnarmed = RequireField(component, "forcedUnarmed");
        _manualHold = RequireMethod(Type("RangeDirector"), "ManualHold", component);
        _declined = RequireMethod(recovery, "Declined", component, typeof(Thing));
        _mainPending = RequireMethod(recovery, "MainPending", typeof(Pawn), component);
        _mainDef = RequireField(policy, "mainDef");
        _mainStuff = RequireField(policy, "mainStuff");
        _mainMinQuality = RequireField(policy, "mainMinQuality");
        _ammo = RequireField(policy, "ammo");
        _slotDef = RequireField(Type("LoadoutSlot"), "def");
        _toolSwitching = RequireField(settings, "toolSwitching");
        _sidearmSystem = RequireField(settings, "sidearmSystemEnabled");
        _stoodDownForCe = RequireMethod(arsenal, "get_SidearmsStoodDownForCE")
            .CreateDelegate<Func<bool>>();
        _ceOwnsLoadout = BindCeLoadout();
        var apply = RequireMethod(Type("PolicyApplier"), "Apply", typeof(Pawn), policy,
            typeof(bool));
        var gearJob = RequireMethod(Type("WorkGiver_LoadoutGear"), "NonScanJob", typeof(Pawn));
        var manualEquip = RequireMethod(Type("Gizmo_LoadoutPanel"), "Equip",
            Type("Gizmo_LoadoutPanel+Slot"));
        var harmony = new Harmony(EquipmentManagerMod.ModId);
        try
        {
            harmony.Patch(apply, Patch(nameof(BeforeApply)));
            harmony.Patch(gearJob, Patch(nameof(BeforeGearJob)));
            harmony.Patch(manualEquip, Patch(nameof(BeforeManualEquip)),
                finalizer: Patch(nameof(AfterManualEquip)));
        }
        catch
        {
            harmony.Unpatch(apply, HarmonyPatchType.All, EquipmentManagerMod.ModId);
            harmony.Unpatch(gearJob, HarmonyPatchType.All, EquipmentManagerMod.ModId);
            harmony.Unpatch(manualEquip, HarmonyPatchType.All, EquipmentManagerMod.ModId);
            throw;
        }
        return;

        static HarmonyMethod Patch(string name)
        {
            return new HarmonyMethod(typeof(RulesOfEngagement), name);
        }

        Type Type(string name)
        {
            return assembly.GetType("AsuRim.Armoury." + name, true)!;
        }
    }

    internal bool AllowsGytHandoff
    {
        get
        {
            if (!ToolSwitching) { return true; }
            ReportOwner(
                "Rules of Engagement and Grab Your Tool! share work equipment. Disable Rules of Engagement Tool switching to enable Equipment Manager tool supply and primary changes.");
            return false;
        }
    }

    private bool RoEStocksPolicyGear => (bool)_sidearmSystem.GetValue(null)! && !_stoodDownForCe();

    private bool ToolSwitching => (bool)_toolSwitching.GetValue(null)!;

    [UsedImplicitly]
    private static void AfterManualEquip(Pawn? __state)
    {
        _manualEquipPawn = __state;
    }

    internal bool AllowsAmmo(Pawn pawn, ThingDef definition)
    {
        if (CeOwnsKit(pawn)) { return false; }
        if (!RoEStocksPolicyGear || _arsenal(pawn) is not { } comp ||
            _policy.GetValue(comp) is not { } policy || _ammo.GetValue(policy) is not IList slots)
        {
            return true;
        }
        return !slots.Cast<object?>().Any(slot => slot != null &&
            ReferenceEquals(_slotDef.GetValue(slot), definition));
    }

    internal bool AllowsGear(Pawn pawn, Thing item, EquipmentRole role)
    {
        if (CeOwnsKit(pawn)) { return false; }
        if (role == EquipmentRole.Tool) { return true; }
        if (item is not ThingWithComps weapon || weapon.stackCount != 1 ||
            !_canCarryWeapons(pawn) || !_canAutoWield(pawn, item) ||
            _arsenal(pawn) is not { } comp ||
            (bool)_declined.Invoke(null, [comp, item])!) { return false; }
        if (role is EquipmentRole.PrimaryMelee or EquipmentRole.PrimaryRanged)
        {
            var offHand = OffHand(pawn);
            if (PlayerHoldsSlot(comp) || (bool)_mainPending.Invoke(null, [pawn, comp])! ||
                (offHand != null && (weapon == offHand || !_canHoldPair(pawn, weapon, offHand))))
            {
                return false;
            }
            if (_policy.GetValue(comp) is { } policy &&
                _mainDef.GetValue(policy) is ThingDef main && (weapon.def != main ||
                    !ReferenceEquals(weapon.Stuff, _mainStuff.GetValue(policy)) ||
                    (weapon.TryGetQuality(out var quality) &&
                        quality < (QualityCategory)_mainMinQuality.GetValue(policy)!)))
            {
                ReportOwner(
                    "A Rules of Engagement main-hand policy conflicts with an Equipment Manager assignment. Its policy is left in control.");
                return false;
            }
        }
        return true;
    }

    internal bool AllowsWork(Pawn pawn)
    {
        if (ToolSwitching)
        {
            ReportOwner(
                "Rules of Engagement Tool switching is enabled. It controls work tool switches.");
            return false;
        }
        return !CeOwnsKit(pawn) && _arsenal(pawn) is { } comp && !PlayerHoldsSlot(comp);
    }

    internal bool AllowsWorkTool(Pawn pawn, ThingWithComps tool)
    {
        return _canAutoWield(pawn, tool) && (OffHand(pawn) is not { } offHand ||
            _canHoldPair(pawn, tool, offHand));
    }

    [UsedImplicitly]
    private static bool BeforeApply(Pawn? __0, bool __2)
    {
        return __2 || __0 == _manualEquipPawn || BeforeGearJob(__0);
    }

    [UsedImplicitly]
    private static bool BeforeGearJob(Pawn? __0)
    {
        return __0 == null || Scribe.mode != LoadSaveMode.Inactive || Current.Game
                ?.GetComponent<EquipmentManagerGameComponent>()?.NativeGear?.DeferRoePolicy(__0) !=
            true;
    }

    [UsedImplicitly]
    private static void BeforeManualEquip(Pawn ___pawn, out Pawn? __state)
    {
        // The paired-slot gizmo uses the same applyStance=false call as background policy.
        __state = _manualEquipPawn;
        _manualEquipPawn = ___pawn;
    }

    internal static RulesOfEngagement? Bind(ModContentPack package)
    {
        try
        {
            var assembly = package.assemblies.loadedAssemblies.FirstOrDefault(candidate =>
                candidate.GetName().Name == "AsuRimArmoury");
            if (assembly?.ManifestModule.ModuleVersionId != VerifiedModule)
            {
                Logger.LogWarning(
                    "Rules of Engagement is enabled with an unverified assembly. Equipment Manager gear changes are suspended.");
                return null;
            }
            var integration = new RulesOfEngagement(assembly);
            Logger.LogMessage(
                $"Rules of Engagement integration active. Tool switching: {integration.ToolSwitching}. CE sidearm stand-down: {integration._stoodDownForCe()}.");
            return integration;
        }
        catch (Exception exception) when (IsBindingFailure(exception))
        {
            Logger.LogWarning(
                "Rules of Engagement could not be bound. Equipment Manager gear changes are suspended.",
                exception);
            return null;
        }
    }

    private static Func<Pawn, bool> BindCeLoadout()
    {
        var package = LoadedModManager.RunningModsListForReading.FirstOrDefault(mod =>
            "CETeam.CombatExtended".Equals(mod.PackageId, StringComparison.OrdinalIgnoreCase));
        if (package == null) { return static _ => false; }
        try
        {
            var assembly = package.assemblies.loadedAssemblies.FirstOrDefault(candidate =>
                candidate.GetName().Name == "CombatExtended");
            if (assembly?.ManifestModule.ModuleVersionId != VerifiedCeModule)
            {
                throw new InvalidOperationException(
                    "The active Combat Extended assembly is unverified.");
            }
            var assignments =
                RequireMethod(assembly.GetType("CombatExtended.LoadoutManager", true)!,
                    "get_AssignedLoadouts").CreateDelegate<Func<IDictionary>>();
            var isDefault = RequireField(assembly.GetType("CombatExtended.Loadout", true)!,
                "defaultLoadout");
            return pawn =>
            {
                if (assignments()[pawn] is not { } loadout || (bool)isDefault.GetValue(loadout)!)
                {
                    return false;
                }
                ReportOwner(
                    "A Combat Extended loadout can change this pawn's gear. Equipment Manager defers overlapping weapon, tool and ammunition changes.");
                return true;
            };
        }
        catch (Exception exception) when (IsBindingFailure(exception))
        {
            Logger.LogWarning(
                "Combat Extended loadout ownership could not be read. Equipment Manager defers overlapping changes with Rules of Engagement.",
                exception);
            return static _ => true;
        }
    }

    internal bool BlocksGearChanges(Pawn pawn)
    {
        return HasCombatDemand(pawn) || CeOwnsKit(pawn);
    }

    internal bool CeOwnsKit(Pawn pawn)
    {
        return _ceOwnsLoadout(pawn);
    }

    internal bool HasCombatDemand(Pawn pawn)
    {
        return pawn.mindState?.enemyTarget != null;
    }

    private static bool IsBindingFailure(Exception exception)
    {
        return exception is ArgumentException or FileNotFoundException or FileLoadException
            or InvalidOperationException or MissingMemberException or TargetInvocationException
            or TypeLoadException or HarmonyException;
    }

    internal ThingWithComps? OffHand(Pawn pawn)
    {
        return _offHand(pawn);
    }

    internal bool PlayerHoldsSlot(Pawn pawn)
    {
        return _arsenal(pawn) is { } comp && PlayerHoldsSlot(comp);
    }

    private bool PlayerHoldsSlot(object comp)
    {
        return (bool)_forcedUnarmed.GetValue(comp)! || (bool)_manualHold.Invoke(null, [comp])!;
    }

    internal void RecordStockRequest(Pawn pawn, Thing item, EquipmentRole? role)
    {
        if (role is { } claim && _reportedRequests.Add(claim))
        {
            Logger.LogMessage(
                $"Rules of Engagement stock request: {pawn.ThingID} {claim} {item.ThingID}.");
        }
    }

    internal void RecordStockTransfer(Pawn pawn, Thing item, EquipmentRole? role)
    {
        if (role is not { } claim) { return; }
        if (claim != EquipmentRole.Tool && RoEStocksPolicyGear) { _remember(pawn, item); }
        if (_reportedTransfers.Add(claim))
        {
            Logger.LogMessage(
                $"Rules of Engagement stock transfer: {pawn.ThingID} {claim} {item.ThingID}.");
        }
    }

    private static void ReportOwner(string message)
    {
        if (ReportedOwners.Add(message)) { Logger.LogWarning(message); }
    }

    private static FieldInfo RequireField(Type type, string name)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic;
        return type.GetField(name, flags) ?? throw new MissingFieldException(type.FullName, name);
    }

    private static MethodInfo RequireMethod(Type type, string name, params Type[] parameters)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static |
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.ExactBinding;
        return type.GetMethod(name, flags, parameters) ??
            throw new MissingMethodException(type.FullName, name);
    }
}