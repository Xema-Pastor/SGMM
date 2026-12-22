namespace SGMM.Layout.Tests;

public class LayoutAssemblyTests
{
    [Fact]
    public void LayerName_EsLayout()
    {
        Assert.Equal("Layout", LayoutAssembly.LayerName);
    }

    [Fact]
    public void Layout_SoloDependeDeCore()
    {
        var referencias = typeof(LayoutAssembly).Assembly.GetReferencedAssemblies()
            .Select(r => r.Name)
            .Where(n => n is not null && n.StartsWith("SGMM.", StringComparison.Ordinal))
            .ToList();

        Assert.All(referencias, n => Assert.Equal("SGMM.Core", n));
    }
}
