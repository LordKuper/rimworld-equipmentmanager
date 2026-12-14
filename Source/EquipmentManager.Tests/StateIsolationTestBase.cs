using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using LordKuper.EquipmentManager;
using Verse;

namespace EquipmentManager.Tests;

/// <summary>
///     Abstract base class for tests that mutate global or static state, providing snapshot/restore isolation
///     via [SetUp] and [TearDown] to ensure test independence.
///     Isolates EquipmentManager's cached <see cref="EquipmentManagerGameComponent" /> references and
///     the Scribe context used by tests that load save data.
/// </summary>
[NonParallelizable]
public abstract class StateIsolationTestBase
{
    private const string EquipmentManagerFieldName = "_equipmentManager";

    /// <summary>
    ///     The types that hold a private static cached <see cref="EquipmentManagerGameComponent" /> reference.
    /// </summary>
    private static readonly Type[] CachingTypes =
    [
        typeof(PawnCache),
        typeof(ToolCache),
        typeof(ItemRule)
        // Note: Include only types with static _equipmentManager fields. EquipmentManagerMapComponent
        // has an instance field, not static, so it's not included here.
    ];

    private readonly Dictionary<Type, object?> _snapshot = new();
    /// <summary>Keeps Verse type resolution out of the field layout during NUnit discovery.</summary>
    private int _scribeMode;
    private XmlNode? _scribeXmlParent;
    private string? _scribePath;

    /// <summary>
    ///     Restores the snapshotted mutable static state after each test.
    ///     Fails loudly if any caching type's _equipmentManager field is missing (renamed/removed),
    ///     so isolation drift is caught rather than silently skipped.
    /// </summary>
    [TearDown]
    public void RestoreState()
    {
        Scribe.loader.curXmlParent = _scribeXmlParent;
        Scribe.loader.curPathRelToParent = _scribePath;
        Scribe.mode = (LoadSaveMode)_scribeMode;
        foreach (var type in CachingTypes)
        {
            var field = type.GetField(EquipmentManagerFieldName, BindingFlags.Static | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException(
                    $"Expected caching type {type.Name} to have a static field '{EquipmentManagerFieldName}', " +
                    $"but it was not found. This indicates a refactoring mismatch; check that the field name " +
                    $"has not been renamed or removed from {type.FullName}.");
            }
            field.SetValue(null, _snapshot.TryGetValue(type, out var value) ? value : null);
        }
    }

    /// <summary>
    ///     Snapshots the relevant mutable static state before each test.
    ///     Fails loudly if any caching type's _equipmentManager field is missing (renamed/removed),
    ///     so isolation drift is caught rather than silently skipped.
    /// </summary>
    [SetUp]
    public void SnapshotState()
    {
        _scribeMode = (int)Scribe.mode;
        _scribeXmlParent = Scribe.loader.curXmlParent;
        _scribePath = Scribe.loader.curPathRelToParent;
        _snapshot.Clear();
        foreach (var type in CachingTypes)
        {
            var field = type.GetField(EquipmentManagerFieldName, BindingFlags.Static | BindingFlags.NonPublic);
            if (field == null)
            {
                throw new InvalidOperationException(
                    $"Expected caching type {type.Name} to have a static field '{EquipmentManagerFieldName}', " +
                    $"but it was not found. This indicates a refactoring mismatch; check that the field name " +
                    $"has not been renamed or removed from {type.FullName}.");
            }
            _snapshot[type] = field.GetValue(null);
        }
    }
}
