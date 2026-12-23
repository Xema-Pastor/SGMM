namespace SGMM.Persistence.Tests;

public class PersistenceDependenciasTests
{
    [Fact]
    public void Persistence_SoloDependeDeCore()
    {
        var referencias = typeof(TmmFile).Assembly.GetReferencedAssemblies()
            .Select(r => r.Name)
            .Where(n => n is not null && n.StartsWith("SGMM.", StringComparison.Ordinal))
            .ToList();

        Assert.All(referencias, n => Assert.Equal("SGMM.Core", n));
    }

    [Fact]
    public void Persistence_NoDependeDeWpf()
    {
        var referencias = typeof(TmmFile).Assembly.GetReferencedAssemblies().Select(r => r.Name).ToList();

        Assert.DoesNotContain("PresentationFramework", referencias);
        Assert.DoesNotContain("WindowsBase", referencias);
    }
}
