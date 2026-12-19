using SurfaceModels.Core;

namespace SurfaceModels.Tests;

public class CoreInfoTests
{
    [Fact]
    public void Name_IsCoreLibraryName()
    {
        Assert.Equal("SurfaceModels.Core", CoreInfo.Name);
    }
}
