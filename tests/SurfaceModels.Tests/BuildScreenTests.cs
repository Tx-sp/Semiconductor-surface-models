using Spectre.Console;
using SurfaceModels.Core;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;
using SurfaceModels.Tui;
using SurfaceModels.Tui.Screens;

namespace SurfaceModels.Tests;

// Drives the build screen with keys, without a console.
public sealed class BuildScreenTests : IDisposable
{
    private const string Id = "gaas-001-beta2-2x4-garreau1996";
    private const string BuiltStatus = "✓ built · 50 atoms · Ga22 As28 · 9/9 checks within 0.01 Å";
    private const int Width = 150;

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
    private readonly FakeStarter _starter = new("python");
    private readonly ModelDefinition _model =
        ModelLoader.Load(Path.Combine(RepoPaths.FindRoot(), "models", "gaas", $"{Id}.yaml"));

    private string SavedFile => Path.Combine(_root.FullName, "output", $"{Id}.extxyz");

    public void Dispose() => _root.Delete(recursive: true);

    private BuildScreen Open(FakeStarter? starter = null) =>
        new(_root.FullName, _model, new AseViewer(starter ?? _starter, Path.Combine(_root.FullName, "temp")));

    private static ScreenResult? Press(BuildScreen screen, ConsoleKey key) =>
        screen.HandleKey(new ConsoleKeyInfo('\0', key, false, false, false));

    // Moves down to an action and presses Enter.
    private static ScreenResult? Choose(BuildScreen screen, string action)
    {
        for (var i = 0; i < 12 && !Body(screen).Contains($"❯ {action} "); i++)
            Press(screen, ConsoleKey.DownArrow);
        Assert.Contains($"❯ {action} ", Body(screen));
        return Press(screen, ConsoleKey.Enter);
    }

    private static string Body(BuildScreen screen) => ScreenTests.Render(screen.Body(Width), Width);

    private static string Status(BuildScreen screen) => ScreenTests.Render(screen.Footer(), Width).Split('\n')[0].Trim();

    [Fact]
    public void Opens_WithoutBuilding()
    {
        var screen = Open();

        Assert.Equal("not built yet", Status(screen));
        Assert.Null(screen.Preview());
        Assert.Contains("❯ Build ", Body(screen));
        Assert.Contains("bond lengths against Table II", Body(screen));
        Assert.Contains("write extxyz, cif to output/", Body(screen));
    }

    [Fact]
    public void Build_MakesTheActionsAvailable()
    {
        var screen = Open();

        Assert.Null(Choose(screen, "Build"));

        Assert.Equal(BuiltStatus, Status(screen));
        Assert.NotNull(screen.Preview());
        Assert.NotNull(screen.Check());
    }

    [Fact]
    public void Actions_AreDimmedUntilTheBuild()
    {
        Assert.Equal(["Build", "Back"], Bright(false));
        Assert.Equal(["Build", "See preview", "Check vs paper", "Save", "Open in ASE", "Back"], Bright(true));

        // The names that are written in the normal text colour
        List<string> Bright(bool isBuilt)
        {
            var panel = BuildPanels.Actions(_model, new SettingsForm(_model), null, isBuilt);
            var options = Spectre.Console.Rendering.RenderOptions.Create(AnsiConsole.Console, AnsiConsole.Profile.Capabilities);
            var lines = Spectre.Console.Rendering.Segment.SplitLines(((Spectre.Console.Rendering.IRenderable)panel).Render(options, Width));
            return lines
                .Select(line => string.Concat(line.Where(segment => segment.Style.Foreground == Color.FromHex(Theme.White)).Select(segment => segment.Text)).Trim())
                .Where(name => name != "").ToList();
        }
    }

    [Fact]
    public void Check_WithoutReferenceValues()
    {
        _model.Validation = new ValidationBlock();
        var screen = Open();
        screen.Build();

        Assert.Equal("✓ built · 50 atoms · Ga22 As28", Status(screen));
        Assert.Contains("no reference values", Body(screen));
    }

    [Theory]
    [InlineData(5.7, 7, 10)]
    [InlineData(5.6526, 8, 10)]
    [InlineData(5.6526, 7, 12)]
    public void Change_OfA0LayersOrVacuumMakesTheBuildOutdated(double a0, int layers, double vacuum)
    {
        var screen = Open();
        screen.Build();

        screen.Change(settings => (settings.A0, settings.Layers, settings.Vacuum) = (a0, layers, vacuum));

        Assert.Equal("settings changed · build again", Status(screen));
        Assert.Null(screen.Preview());
        Choose(screen, "Build");
        Assert.StartsWith("✓ built", Status(screen));
    }

    [Fact]
    public void Change_OfFormatsOrToTheSameValueKeepsTheBuild()
    {
        var screen = Open();
        screen.Build();

        screen.Change(settings => settings.A0 = 5.6526);
        screen.Change(settings => settings.Formats = ["extxyz", "poscar"]);

        Assert.Equal(BuiltStatus, Status(screen));
        Assert.NotNull(screen.Preview());
        Assert.Contains("write extxyz, poscar to output/", Body(screen));
    }

    [Fact]
    public void Change_OfARepeatKeepsTheBuildAndThePreviewOfOneCell()
    {
        var screen = Open();
        screen.Build();
        var preview = ScreenTests.Render(screen.Preview()!.Body(Width), Width);

        screen.Change(settings => (settings.AseRepeat, settings.SaveRepeat) = (new CellRepeat(2, 2), new CellRepeat(2, 3)));

        Assert.Equal(BuiltStatus, Status(screen));
        Assert.Matches(@"ASE repeat\s+2 × 2\s+cells in the ASE viewer", Body(screen));
        Assert.Matches(@"Save repeat\s+2 × 3\s+cells in the saved file", Body(screen));
        Assert.Equal(preview, ScreenTests.Render(screen.Preview()!.Body(Width), Width));
    }

    [Fact]
    public void Change_OnlyTheSaveRepeatRemovesTheSavedPanel()
    {
        var screen = Open();
        screen.Build();
        Choose(screen, "Save");

        screen.Change(settings => settings.AseRepeat = new CellRepeat(2, 2));
        Assert.Contains("SAVED", Body(screen));

        screen.Change(settings => settings.SaveRepeat = new CellRepeat(2, 2));
        Assert.DoesNotContain("SAVED", Body(screen));
    }

    [Fact]
    public void Save_RepeatedFileHasItsOwnName()
    {
        var screen = Open();
        screen.Build();
        screen.Change(settings => (settings.AseRepeat, settings.SaveRepeat) = (new CellRepeat(4, 4), new CellRepeat(2, 3)));

        Choose(screen, "Save");

        Assert.Equal("✓ saved 1 file · 2 × 3 · 300 atoms", Status(screen));
        Assert.Contains($"{Id}_2x3.extxyz", Body(screen));
        Assert.Equal(300, ExtxyzReader.Read(SavedFile.Replace(Id, $"{Id}_2x3")).Atoms.Count);
        Assert.False(File.Exists(SavedFile));
    }

    [Fact]
    public void OpenInAse_GetsTheRepeatedFile()
    {
        var screen = Open();
        screen.Build();
        screen.Change(settings => (settings.AseRepeat, settings.SaveRepeat) = (new CellRepeat(2, 3), new CellRepeat(4, 4)));

        Choose(screen, "Open in ASE");

        Assert.Equal("✓ opened in ASE · 2 × 3 · 300 atoms", Status(screen));
        var file = Assert.Single(_starter.Started).Arguments[^1];
        Assert.Equal(300, ExtxyzReader.Read(file).Atoms.Count);
    }

    [Fact]
    public void Change_BeforeTheFirstBuildIsNotOutdated()
    {
        var screen = Open();

        screen.Change(settings => settings.Layers = 9);

        Assert.Equal("not built yet", Status(screen));
    }

    [Theory]
    [InlineData("See preview")]
    [InlineData("Check vs paper")]
    [InlineData("Save")]
    [InlineData("Open in ASE")]
    public void Action_BeforeBuildingOnlySaysBuildFirst(string action)
    {
        var screen = Open();

        Assert.Null(Choose(screen, action));

        Assert.Equal("build first", Status(screen));
        Assert.Null(screen.Preview());
        Assert.Empty(_root.GetFileSystemInfos());
        Assert.Empty(_starter.Tried);
    }

    [Theory]
    [InlineData(ConsoleKey.DownArrow)]
    [InlineData(ConsoleKey.UpArrow)]
    public void Arrows_WrapThroughAllTwelveRows(ConsoleKey key)
    {
        var screen = Open();
        var highlight = Style.Parse(Theme.Highlight).Background;
        // Narrow, so that settings and actions are never on the same line
        int Line() => Viewport.LineWith(screen.Body(100), 100, highlight)!.Value;
        var start = Line();

        var lines = new HashSet<int>();
        for (var i = 0; i < 12; i++)
        {
            Assert.True(lines.Add(Line()), "a row was selected twice");
            Press(screen, key);
        }

        Assert.Equal(start, Line());
    }

    [Fact]
    public void Back_AndQuit()
    {
        Assert.Equal(ScreenResult.Back, Choose(Open(), "Back"));
        Assert.Equal(ScreenResult.Back, Press(Open(), ConsoleKey.B));
        Assert.Equal(ScreenResult.Back, Press(Open(), ConsoleKey.Escape));
        Assert.Equal(ScreenResult.Quit, Press(Open(), ConsoleKey.Q));
    }

    [Fact]
    public void Save_WritesTheBuiltStructureAndListsMissingWriters()
    {
        var screen = Open();
        screen.Change(settings => settings.Layers = 8);
        screen.Build();
        _model.Coordinates.Reader = "cartesian"; // building again would fail now

        Choose(screen, "Save");

        Assert.Equal("✓ saved 1 file", Status(screen));
        Assert.Equal(58, ExtxyzReader.Read(SavedFile).Atoms.Count);
        var body = Body(screen);
        Assert.Contains("SAVED", body);
        Assert.Contains($"{Id}.extxyz", body);
        Assert.Matches(@"\d+\.\d kB", body);
        Assert.Contains("cif · not written yet", body);

        screen.Change(settings => settings.Formats = ["extxyz"]);
        Assert.DoesNotContain("SAVED", Body(screen));
    }

    [Fact]
    public void Save_WithoutAnyWriter()
    {
        var screen = Open();
        screen.Change(settings => settings.Formats = ["cif", "poscar"]);
        screen.Build();

        Choose(screen, "Save");

        Assert.Equal("! nothing saved · cif, poscar not written yet", Status(screen));
        Assert.DoesNotContain("SAVED", Body(screen));
    }

    [Fact]
    public void Save_WhenTheFileCannotBeWritten()
    {
        Directory.CreateDirectory(SavedFile); // a folder is in the way
        var screen = Open();
        screen.Build();

        Choose(screen, "Save");

        Assert.StartsWith("! not saved: ", Status(screen));
        Assert.DoesNotContain("SAVED", Body(screen));
    }

    [Fact]
    public void Build_RemovesTheSavedPanel()
    {
        var screen = Open();
        screen.Build();
        Choose(screen, "Save");

        Choose(screen, "Build");

        Assert.DoesNotContain("SAVED", Body(screen));
        Assert.Equal(BuiltStatus, Status(screen));
    }

    [Fact]
    public void OpenInAse_NeverWritesToOutput()
    {
        var screen = Open();
        screen.Build();

        Choose(screen, "Open in ASE");

        Assert.Equal("✓ opened in ASE", Status(screen));
        Assert.Single(_starter.Started);
        Assert.False(Directory.Exists(Path.Combine(_root.FullName, "output")));
    }

    [Fact]
    public void OpenInAse_NotFound()
    {
        var screen = Open(new FakeStarter());
        screen.Build();

        Choose(screen, "Open in ASE");

        Assert.Equal("! ASE viewer not found · install with: python -m pip install ase", Status(screen));
        Assert.NotNull(screen.Preview());
    }
}
