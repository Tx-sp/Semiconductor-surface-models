using SurfaceModels.Core;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Models;
using SurfaceModels.Tui;

namespace SurfaceModels.Tests;

// The files in prebuilt/ of the repo.
public sealed class PrebuiltFilesTests : IDisposable
{
    private static readonly string Root = RepoPaths.FindRoot();

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.extxyz");

    public static TheoryData<string> Ids => [.. Models().Select(model => model.Id)];

    public void Dispose() => File.Delete(_path);

    private static List<ModelDefinition> Models() => ModelLoader.LoadAll(Path.Combine(Root, "models"));

    private static ModelDefinition Model(string id) => Models().Single(model => model.Id == id);

    // Git can check the files out with Windows line endings.
    private static string Text(string path) => File.ReadAllText(path).ReplaceLineEndings("\n");

    [Theory]
    [MemberData(nameof(Ids))]
    public void File_IsTheSameAsAFreshBuild(string id)
    {
        const string fix = "run: dotnet run --project src/SurfaceModels.Tui -- --prebuild";
        var model = Model(id);
        Assert.True(PrebuiltFiles.Exists(Root, model), $"{PrebuiltFiles.RelativePath(model)} is missing; {fix}");

        ExtxyzWriter.Write(_path, StructureBuilder.Build(model, BuildSettings.FromModel(model)));

        Assert.True(Text(_path) == Text(PrebuiltFiles.FullPath(Root, model)),
            $"{PrebuiltFiles.RelativePath(model)} differs from a fresh build; {fix}");
    }

    [Theory]
    [MemberData(nameof(Ids))]
    public void File_ReadAndSavedAgainIsTheSame(string id)
    {
        var model = Model(id);
        var structure = PrebuiltFiles.Read(Root, model);

        ExtxyzWriter.Write(_path, structure);

        Assert.True(PrebuiltFiles.IsUpToDate(model, structure));
        Assert.Equal(Text(PrebuiltFiles.FullPath(Root, model)), Text(_path));
    }
}
