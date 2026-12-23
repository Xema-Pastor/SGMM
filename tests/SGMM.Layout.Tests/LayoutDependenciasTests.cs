namespace SGMM.Layout.Tests;

public class LayoutDependenciasTests
{
    [Fact]
    public void Layout_SoloDependeDeCore()
    {
        var referencias = typeof(NewNodePlacement).Assembly.GetReferencedAssemblies()
            .Select(r => r.Name)
            .Where(n => n is not null && n.StartsWith("SGMM.", StringComparison.Ordinal))
            .ToList();

        Assert.All(referencias, n => Assert.Equal("SGMM.Core", n));
    }

    [Fact]
    public void Layout_NoDependeDeWpf()
    {
        var referencias = typeof(NewNodePlacement).Assembly.GetReferencedAssemblies().Select(r => r.Name).ToList();

        Assert.DoesNotContain("PresentationFramework", referencias);
        Assert.DoesNotContain("WindowsBase", referencias);
    }
}
