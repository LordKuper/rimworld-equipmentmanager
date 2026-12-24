using LordKuper.EquipmentManager;

namespace EquipmentManager.Tests;

[TestFixture]
public class OptionalProviderDependencyTests
{
    [Test]
    public void EquipmentAssemblyHasNoSimpleSidearmsReference()
    {
        var references = typeof(EquipmentManagerGameComponent).Assembly.GetReferencedAssemblies();

        references.Should().NotContain(reference => reference.Name == "SimpleSidearms");
    }
}
