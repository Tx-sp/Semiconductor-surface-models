using SurfaceModels.Core;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tui;

// --prebuild: builds all models with their default settings and writes them to prebuilt/, one line per file.
public static class PrebuildCommand
{
    public const string Usage = "--prebuild";

    // root: null = the repo of the program.
    public static int Run(string? root = null)
    {
        try
        {
            root ??= RepoPaths.FindRoot();
            foreach (var model in ModelLoader.LoadAll(Path.Combine(root, "models")))
            {
                try
                {
                    var structure = PrebuiltFiles.Write(root, model);
                    Console.WriteLine($"✓ {PrebuiltFiles.RelativePath(model)} · {structure.Atoms.Count} atoms");
                }
                catch (Exception e) when (e is ArgumentException or ModelException or NotImplementedException)
                {
                    throw new ModelException($"{model.Id}: {e.Message}", e);
                }
            }
            return 0;
        }
        catch (Exception e) when (e is ModelException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"! {e.Message}");
            return 1;
        }
    }
}
