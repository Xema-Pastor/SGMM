namespace SGMM.Persistence.Tests;

public class PersistenceAssemblyTests
{
    [Fact]
    public void LayerName_EsPersistence()
    {
        Assert.Equal("Persistence", PersistenceAssembly.LayerName);
    }

    [Fact]
    public void Persistence_SoloDependeDeCore()
    {
        var referencias = typeof(PersistenceAssembly).Assembly.GetReferencedAssemblies()
            .Select(r => r.Name)
            .Where(n => n is not null && n.StartsWith("SGMM.", StringComparison.Ordinal))
            .ToList();

        Assert.All(referencias, n => Assert.Equal("SGMM.Core", n));
    }
}
