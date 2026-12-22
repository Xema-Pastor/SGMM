using SGMM.Core.Model;

namespace SGMM.Core.Tests;

public class CoreDependenciasTests
{
    [Fact]
    public void Core_NoReferenciaWpf()
    {
        var referencias = typeof(MindMap).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(referencias, r =>
            r.Name is "PresentationFramework" or "PresentationCore" or "WindowsBase");
    }

    [Fact]
    public void Core_NoReferenciaOtrasCapas()
    {
        var referencias = typeof(MindMap).Assembly.GetReferencedAssemblies();

        Assert.DoesNotContain(referencias, r => r.Name is not null && r.Name.StartsWith("SGMM.", StringComparison.Ordinal));
    }
}
