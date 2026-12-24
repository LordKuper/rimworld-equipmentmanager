using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Linq.Expressions;
using System.Reflection;
using HarmonyLib;
using JetBrains.Annotations;
using Verse;
using Verse.AI;

namespace LordKuper.EquipmentManager.Equipment;

internal sealed partial class SimpleSidearmsManagement
{
    internal const string PackageId = "PeteTimesSix.SimpleSidearms";
    private const string ProviderNamespace = "PeteTimesSix.SimpleSidearms.";
    private const string ProviderTypes = "SimpleSidearms.rimworld.";
    private const string ProviderUtilities = ProviderNamespace + "Utilities.";
    private const BindingFlags PublicInstance = BindingFlags.Public | BindingFlags.Instance;
    private const BindingFlags PublicStatic = BindingFlags.Public | BindingFlags.Static;
    private static readonly Guid VerifiedModule = new("a9a9f80c-cdb1-4d7d-9d2a-8e7e3a8da3ae");
    [ThreadStatic] private static Pawn? _idlePawn;

    private readonly Action<object, Thing> _addPrimary;
    private readonly Action<object, Thing> _addSidearm;
    private readonly CanPickup _canPickup;
    private readonly Action<Pawn, ThingWithComps, bool, bool> _dropSidearm;
    private readonly FieldInfo _equipSecondary;
    private readonly Action<object, object> _forgetSidearm;
    private readonly Func<Pawn, bool, bool, List<ThingWithComps>> _getCarriedWeapons;
    private readonly Func<Pawn, bool, object?> _getMemory;
    private readonly Func<Thing, object> _getPair;
    private readonly Func<object, IList> _getRememberedWeapons;
    private readonly Func<object, Thing, bool> _isRemembered;
    private readonly object _meleeMode;
    private readonly Func<object, ThingDef> _pairDefinition;
    private readonly Action<object, object> _preferMelee;
    private readonly Action<object, object> _preferRanged;
    private readonly FieldInfo _primaryMode;
    private readonly object _rangedMode;

    private SimpleSidearmsManagement(Assembly assembly)
    {
        var extensions = RequireType(assembly, ProviderNamespace + "Extensions");
        var memory = RequireType(assembly, ProviderTypes + "CompSidearmMemory");
        var pair = RequireType(assembly, ProviderTypes + "ThingDefStuffDefPair");
        var mode = RequireType(assembly, ProviderUtilities + "Enums+PrimaryWeaponMode");
        var rememberedList = typeof(List<>).MakeGenericType(pair);
        var getPair = RequireMethod(extensions, "toThingDefStuffDefPair", PublicStatic, pair,
            typeof(Thing));
        var getRemembered =
            RequireMethod(memory, "get_RememberedWeapons", PublicInstance, rememberedList);
        var contains =
            RequireMethod(rememberedList, "Contains", PublicInstance, typeof(bool), pair);
        _getCarriedWeapons =
            RequireMethod(extensions, "GetCarriedWeapons", PublicStatic,
                    typeof(List<ThingWithComps>), typeof(Pawn), typeof(bool), typeof(bool))
                .CreateDelegate<Func<Pawn, bool, bool, List<ThingWithComps>>>();
        _getMemory =
            RequireMethod(memory, "GetMemoryCompForPawn", PublicStatic, memory, typeof(Pawn),
                typeof(bool)).CreateDelegate<Func<Pawn, bool, object?>>();
        _canPickup = RequireMethod(RequireType(assembly, ProviderUtilities + "StatCalculator"),
            "CanPickupSidearmInstance", PublicStatic, typeof(bool), typeof(ThingWithComps),
            typeof(Pawn), typeof(string).MakeByRefType()).CreateDelegate<CanPickup>();
        _dropSidearm = RequireMethod(RequireType(assembly, ProviderUtilities + "WeaponAssingment"),
            "DropSidearm", PublicStatic, typeof(void), typeof(Pawn), typeof(ThingWithComps),
            typeof(bool), typeof(bool)).CreateDelegate<Action<Pawn, ThingWithComps, bool, bool>>();
        _equipSecondary = RequireField(RequireType(assembly, ProviderTypes + "SidearmsDefOf"),
            "EquipSecondary", PublicStatic, typeof(JobDef));
        _primaryMode = RequireField(memory, "primaryWeaponMode", PublicInstance, mode);
        _rangedMode = Enum.Parse(mode, "Ranged");
        _meleeMode = Enum.Parse(mode, "Melee");
        _addPrimary = BindMemoryWrite<Thing>(memory, "InformOfAddedPrimary", typeof(Thing));
        _addSidearm = BindMemoryWrite<Thing>(memory, "InformOfAddedSidearm", typeof(Thing));
        _preferMelee = BindMemoryWrite<object>(memory, "SetMeleeWeaponTypeAsPreferred", pair);
        _preferRanged = BindMemoryWrite<object>(memory, "SetRangedWeaponTypeAsDefault", pair);
        _forgetSidearm = BindMemoryWrite<object>(memory, "ForgetSidearmMemory", pair);
        var component = Expression.Parameter(typeof(object));
        var item = Expression.Parameter(typeof(Thing));
        var boxedPair = Expression.Parameter(typeof(object));
        var pairDefinition = RequireField(pair, "thing", PublicInstance, typeof(ThingDef));
        var known = Expression.Call(Expression.Convert(component, memory), getRemembered);
        var identity = Expression.Call(getPair, item);
        _getPair = Expression
            .Lambda<Func<Thing, object>>(Expression.Convert(identity, typeof(object)), item)
            .Compile();
        _getRememberedWeapons = Expression.Lambda<Func<object, IList>>(known, component).Compile();
        _isRemembered = Expression
            .Lambda<Func<object, Thing, bool>>(Expression.Call(known, contains, identity),
                component, item).Compile();
        _pairDefinition = Expression.Lambda<Func<object, ThingDef>>(
                Expression.Field(Expression.Convert(boxedPair, pair), pairDefinition), boxedPair)
            .Compile();
    }

    [UsedImplicitly]
    private static bool BeforeIdleEquip(Pawn __0, ThingWithComps? __1)
    {
        return _idlePawn != __0 || Scribe.mode != LoadSaveMode.Inactive || Current.Game
            ?.GetComponent<EquipmentManagerGameComponent>()?.NativeGear
            ?.DeferSidearmsIdle(__0, __1) != true;
    }

    internal static SimpleSidearmsManagement? Bind(ModContentPack package, bool gytPresent,
        GrabYourTool? gyt)
    {
        var assembly =
            package.assemblies.loadedAssemblies.FirstOrDefault(loaded =>
                loaded.GetName().Name == "SimpleSidearms");
        if (assembly == null)
        {
            Logger.LogWarning(
                "Simple Sidearms is enabled but its assembly is unavailable. Equipment management is suspended.");
            return null;
        }
        try
        {
            var readToolSwitch = BindUsage(assembly);
            var management = new SimpleSidearmsManagement(assembly)
            {
                _gytPresent = gytPresent,
                _gyt = gyt,
                _toolSwitchEnabled = readToolSwitch
            };
            if (gytPresent)
            {
                management._gytIdleGuardBound = gyt != null && readToolSwitch != null &&
                    !readToolSwitch() && TryBindGytIdleGuard(assembly);
                _ = management.GytHandoffAvailable;
            }
            Logger.LogMessage("Simple Sidearms supplies equipment management.");
            return management;
        }
        catch (Exception exception) when (IsBindingFailure(exception))
        {
            Logger.LogWarning(
                "Simple Sidearms equipment management is suspended because its runtime API could not be bound.",
                exception);
            return null;
        }
    }

    private static Action<object, T> BindMemoryWrite<T>(Type memory, string name, Type argumentType)
    {
        var method = RequireMethod(memory, name, PublicInstance, typeof(void), argumentType);
        var component = Expression.Parameter(typeof(object));
        var argument = Expression.Parameter(typeof(T));
        return Expression.Lambda<Action<object, T>>(
            Expression.Call(Expression.Convert(component, memory), method,
                Expression.Convert(argument, argumentType)), component, argument).Compile();
    }

    private static Func<bool>? BindUsage(Assembly assembly)
    {
        try
        {
            var mod = RequireType(assembly, ProviderNamespace + "SimpleSidearms");
            var settingsType = RequireType(assembly, ProviderNamespace + "SimpleSidearms_Settings");
            var settings =
                RequireMethod(mod, "get_Settings", PublicStatic, settingsType).Invoke(null, null) ??
                throw new InvalidOperationException("Simple Sidearms settings are unavailable.");
            var flag = RequireField(settingsType, "ToolAutoSwitch", PublicInstance, typeof(bool));

            Logger.LogMessage(
                $"Simple Sidearms controls its own combat switches and restoration. Tool use autoswitch is {(ToolSwitch() ? "enabled" : "disabled")}.");
            return ToolSwitch;

            bool ToolSwitch()
            {
                return (bool)flag.GetValue(settings)!;
            }
        }
        catch (Exception exception) when (IsBindingFailure(exception) ||
                                          exception is InvalidOperationException)
        {
            Logger.LogWarning(
                "Simple Sidearms usage settings could not be read. Its switching hooks remain in control.",
                exception);
            return null;
        }
    }

    [UsedImplicitly]
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "Harmony shares the switch scope with the finalizer through its reserved name.")]
    private static void EnterIdleSwitch(Pawn __0, bool __1, out Pawn? __state)
    {
        __state = _idlePawn;
        _idlePawn = !__1 && !__0.Drafted &&
            !NativeEquipmentManagement.IsCombatJob(__0.CurJob?.def) &&
            __0.mindState?.enemyTarget == null && __0.CurJob?.playerForced != true
                ? __0
                : null;
    }

    private static bool IsBindingFailure(Exception exception)
    {
        return exception is TypeLoadException or MissingMemberException or ArgumentException
            or FileNotFoundException or FileLoadException or TargetInvocationException;
    }

    [UsedImplicitly]
    [SuppressMessage("ReSharper", "InconsistentNaming",
        Justification = "Harmony retrieves the switch scope from the prefix through its reserved name.")]
    private static void LeaveIdleSwitch(Pawn? __state)
    {
        _idlePawn = __state;
    }

    private static FieldInfo RequireField(Type type, string name, BindingFlags flags,
        Type fieldType)
    {
        var field = type.GetField(name, flags);
        return field?.FieldType == fieldType
            ? field
            : throw new MissingFieldException(type.FullName, name);
    }

    private static MethodInfo RequireMethod(Type type, string name, BindingFlags flags,
        Type returnType, params Type[] parameters)
    {
        var method = type.GetMethod(name, flags | BindingFlags.ExactBinding, parameters);
        return method?.ReturnType == returnType
            ? method
            : throw new MissingMethodException(type.FullName, name);
    }

    private static Type RequireType(Assembly assembly, string name)
    {
        return assembly.GetType(name, true)!;
    }

    private static bool TryBindGytIdleGuard(Assembly assembly)
    {
        if (assembly.ManifestModule.ModuleVersionId != VerifiedModule) { return false; }
        try
        {
            var idle = RequireMethod(
                RequireType(assembly, ProviderTypes + "JobGiver_QuicklySwitchWeapons"),
                "TryGiveJobStatic", PublicStatic, typeof(Job), typeof(Pawn), typeof(bool));
            var equip = RequireMethod(RequireType(assembly, ProviderUtilities + "WeaponAssingment"),
                "equipSpecificWeapon", PublicStatic, typeof(bool), typeof(Pawn),
                typeof(ThingWithComps), typeof(bool), typeof(bool));
            var harmony = new Harmony(EquipmentManagerMod.ModId);
            try
            {
                harmony.Patch(idle, Patch(nameof(EnterIdleSwitch)),
                    finalizer: Patch(nameof(LeaveIdleSwitch)));
                harmony.Patch(equip, Patch(nameof(BeforeIdleEquip)));
            }
            catch
            {
                harmony.Unpatch(idle, HarmonyPatchType.All, EquipmentManagerMod.ModId);
                harmony.Unpatch(equip, HarmonyPatchType.All, EquipmentManagerMod.ModId);
                throw;
            }
            return true;
        }
        catch (Exception exception) when (IsBindingFailure(exception) ||
                                          exception is InvalidOperationException
                                              or HarmonyException)
        {
            Logger.LogWarning("Simple Sidearms idle weapon switching could not be coordinated.",
                exception);
            return false;
        }

        static HarmonyMethod Patch(string name)
        {
            return new HarmonyMethod(typeof(SimpleSidearmsManagement), name);
        }
    }

    private delegate bool CanPickup(ThingWithComps item, Pawn pawn, out string reason);
}
