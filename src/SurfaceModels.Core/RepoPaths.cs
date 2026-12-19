namespace SurfaceModels.Core;

public static class RepoPaths
{
    /// <summary>Walks up from the program folder to the folder that holds SurfaceModels.sln.</summary>
    public static string FindRoot()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "SurfaceModels.sln")))
                return folder.FullName;
        }
        throw new DirectoryNotFoundException($"SurfaceModels.sln not found in any folder above {AppContext.BaseDirectory}");
    }
}
