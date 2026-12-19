namespace SurfaceModels.Core;

public static class CoreInfo
{
    public const string Name = "SurfaceModels.Core";

    public static string Version => typeof(CoreInfo).Assembly.GetName().Version?.ToString() ?? "0.0.0";
}
