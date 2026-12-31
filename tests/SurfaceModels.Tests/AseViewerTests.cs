using SurfaceModels.Core.IO;
using SurfaceModels.Core.Structures;
using SurfaceModels.Tui;

namespace SurfaceModels.Tests;

// Records what would be started; only the named programs count as having ASE.
internal sealed class FakeStarter(params string[] withAse) : IProcessStarter
{
    public List<string> Tried { get; } = [];
    public List<(string Program, IReadOnlyList<string> Arguments)> Started { get; } = [];

    public bool Succeeds(string program, IReadOnlyList<string> arguments, TimeSpan limit)
    {
        Assert.Equal(["-c", "import tkinter, ase"], arguments);
        Tried.Add(program);
        return withAse.Contains(program);
    }

    public bool Start(string program, IReadOnlyList<string> arguments)
    {
        Started.Add((program, arguments));
        return true;
    }
}

public sealed class AseViewerTests : IDisposable
{
    private readonly DirectoryInfo _temp = Directory.CreateTempSubdirectory("with space ");

    private static Structure OneAtom => new()
    {
        Atoms = [new Atom { Element = "As", Position = new Vec3(1, 2, 3), Origin = Origin.Table }],
        Cell = [new Vec3(4, 0, 0), new Vec3(0, 4, 0), new Vec3(0, 0, 20)],
    };

    private string Folder => Path.Combine(_temp.FullName, "surface-models");

    public void Dispose() => _temp.Delete(recursive: true);

    [Fact]
    public void Open_WritesTheStructureAndStartsTheViewer()
    {
        var starter = new FakeStarter("python", "python3");

        Assert.True(new AseViewer(starter, Folder).Open("test", OneAtom));

        var file = Path.Combine(Folder, "test.extxyz");
        Assert.Equal(OneAtom.Atoms[0].Position, ExtxyzReader.Read(file).Atoms.Single().Position);
        Assert.Equal(["python"], starter.Tried);
        var (program, arguments) = Assert.Single(starter.Started);
        Assert.Equal("python", program);
        Assert.Equal(3, arguments.Count);
        Assert.Equal("-c", arguments[0]);
        Assert.Contains("'ase', 'gui'", arguments[1]);
        Assert.Equal(file, arguments[2]);
    }

    [Fact]
    public void Open_TakesTheSecondCandidateAndSearchesOnlyOnce()
    {
        var starter = new FakeStarter("python3");
        var viewer = new AseViewer(starter, Folder);

        Assert.True(viewer.Open("test", OneAtom));
        Assert.True(viewer.Open("test", OneAtom));

        Assert.Equal(["python", "python3"], starter.Tried);
        Assert.Equal(["python3", "python3"], starter.Started.Select(start => start.Program));
    }

    [Fact]
    public void Open_WithoutPythonStartsNothing()
    {
        var starter = new FakeStarter();

        Assert.False(new AseViewer(starter, Folder).Open("test", OneAtom));

        Assert.Equal(OperatingSystem.IsWindows() ? ["python", "python3", "py"] : ["python", "python3"], starter.Tried);
        Assert.Empty(starter.Started);
    }
}
