namespace SGMM.Core.Tests;

public class CoreAssemblyTests
{
    [Fact]
    public void LayerName_EsCore()
    {
        Assert.Equal("Core", CoreAssembly.LayerName);
    }

    [Fact]
    public void Core_NoReferenciaWpf()
    {
        var referencias = typeof(CoreAssembly).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(referencias, r =>
            r.Name is "PresentationFramework" or "PresentationCore" or "WindowsBase");
    }
}
