using LordKuper.EquipmentManager;

namespace EquipmentManager.Tests;

[TestFixture]
public class OptionalProviderDependencyTests
{
    [Test]
    public void EquipmentAssemblyHasNoSimpleSidearmsReference()
    {
        // AC-3.7, AC-10.6: SS is optional on RimWorld 1.7 (ADR-4 packaging).
        var references = typeof(EquipmentManagerGameComponent).Assembly.GetReferencedAssemblies();

        references.Should().NotContain(reference => reference.Name == "SimpleSidearms");
    }
}
