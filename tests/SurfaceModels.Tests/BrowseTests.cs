using SurfaceModels.Core;
using SurfaceModels.Core.Models;
using SurfaceModels.Tui;
using SurfaceModels.Tui.Screens;

namespace SurfaceModels.Tests;

// Browse models, with prebuilt files in a temporary folder.
public sealed class BrowseTests : IDisposable
{
    private const string Id = "gaas-001-beta2-2x4-garreau1996";
    private const int Width = 150;

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
    private readonly List<ModelDefinition> _models = ModelLoader.LoadAll(Path.Combine(RepoPaths.FindRoot(), "models"));
    private readonly ModelDefinition _model;
    private readonly string _file;
    private readonly FakeStarter _starter = new("python");

    public BrowseTests()
    {
        _model = _models.Single(model => model.Id == Id);
        _file = Path.Combine(_root.FullName, "prebuilt", "gaas", $"{Id}.extxyz");
        PrebuiltFiles.Write(_root.FullName, _model);
    }

    public void Dispose() => _root.Delete(recursive: true);

    private PickerScreen Picker(bool browse = true) => new(_root.FullName, _models, browse);

    private BrowseScreen Open() => new(_root.FullName, _model, new AseViewer(_starter, Path.Combine(_root.FullName, "temp")));

    private static string Text(PickerScreen picker) => ScreenTests.Render(picker.Body().Body, Width);

    private static string Body(BrowseScreen screen) => ScreenTests.Render(screen.Body(), Width);

    private static string Status(BrowseScreen screen) => ScreenTests.Render(screen.Footer(), Width).Split('\n')[0].Trim();

    private static ScreenResult? Press(BrowseScreen screen, ConsoleKey key) => screen.HandleKey(new ConsoleKeyInfo('\0', key, false, false, false));

    [Fact]
    public void List_HasOnlyTheModelsWithAFile()
    {
        var text = Text(Picker());

        Assert.Contains("Browse models", text);
        Assert.Contains("Garreau 1996", text);
        Assert.DoesNotContain("InAs", text);

        var build = Text(Picker(browse: false));
        Assert.Contains("Build a model", build);
        Assert.Contains("InAs", build);
    }

    [Fact]
    public void List_WithoutFiles()
    {
        File.Delete(_file);

        Assert.Contains("no prebuilt models", Text(Picker()));
    }

    [Fact]
    public void Open_ShowsTheSlabWithOnlySaveAndOpenInAse()
    {
        _model.Coordinates.Reader = "cartesian"; // a build would fail

        var screen = Open();
        var body = Body(screen);

        Assert.Equal("✓ prebuilt · 50 atoms · Ga22 As28 · 9/9 checks within 0.01 Å", Status(screen));
        Assert.Contains("❯ Save ", body);
        Assert.Contains("Open in ASE", body);
        Assert.Contains("SLAB", body);
        Assert.DoesNotContain("SETTINGS", body);
        Assert.DoesNotContain("Build", body);
        Assert.DoesNotContain("repeat", body);
    }

    [Fact]
    public void Save_WritesTheSameTextAndLeavesThePrebuiltFile()
    {
        var before = File.ReadAllText(_file);
        var screen = Open();

        Press(screen, ConsoleKey.Enter);

        Assert.Equal("✓ saved 1 file", Status(screen));
        Assert.Contains("SAVED", Body(screen));
        Assert.Equal(before, File.ReadAllText(Path.Combine(_root.FullName, "output", $"{Id}.extxyz")));
        Assert.Equal(before, File.ReadAllText(_file));
    }

    [Fact]
    public void OpenInAse_GetsTheSlab()
    {
        var screen = Open();
        Press(screen, ConsoleKey.DownArrow);

        Press(screen, ConsoleKey.Enter);

        Assert.Equal("✓ opened in ASE", Status(screen));
        Assert.Equal(File.ReadAllText(_file), File.ReadAllText(Assert.Single(_starter.Started).Arguments[^1]));
        Assert.False(Directory.Exists(Path.Combine(_root.FullName, "output")));
    }

    [Fact]
    public void Keys_WrapGoBackAndQuit()
    {
        var screen = Open();
        Press(screen, ConsoleKey.UpArrow);
        Assert.Contains("❯ Back ", Body(screen));
        Assert.Equal(ScreenResult.Back, Press(screen, ConsoleKey.Enter));
        Press(screen, ConsoleKey.DownArrow);
        Assert.Contains("❯ Save ", Body(screen));
        Assert.Equal(ScreenResult.Back, Press(screen, ConsoleKey.B));
        Assert.Equal(ScreenResult.Quit, Press(screen, ConsoleKey.Q));
    }

    [Theory]
    [InlineData("nonsense")]
    [InlineData("0\n\n")]
    public void Open_BrokenFile(string text)
    {
        File.WriteAllText(_file, text);

        AssertNotUsable(Open(), $"! prebuilt file not opened: {Id}.extxyz: ");
    }

    [Fact]
    public void Open_MissingFile()
    {
        File.Delete(_file);

        AssertNotUsable(Open(), "! prebuilt file not opened: ");
    }

    [Theory]
    [InlineData("a0")]
    [InlineData("layers")]
    [InlineData("vacuum")]
    [InlineData("fixes")]
    public void Open_OutdatedFile(string changed)
    {
        switch (changed)
        {
            case "a0": _model.Crystal.A0 = 5.7; break;
            case "layers": _model.Defaults.TotalLayers = 8; break;
            case "vacuum": _model.Defaults.Vacuum = 12; break;
            case "fixes": _model.Fixes[0].Used = 0.763; break;
        }

        AssertNotUsable(Open(), "! prebuilt file is out of date · use Build a model");
    }

    // Only Back works; Save and Open in ASE do nothing and the status stays.
    private void AssertNotUsable(BrowseScreen screen, string status)
    {
        Assert.StartsWith(status, Status(screen));
        Assert.Contains("❯ Back ", Body(screen));
        Assert.DoesNotContain("SLAB", Body(screen));
        for (var i = 0; i < 2; i++)
        {
            Press(screen, ConsoleKey.UpArrow);
            Assert.Null(Press(screen, ConsoleKey.Enter));
        }
        Assert.StartsWith(status, Status(screen));
        Assert.Empty(_starter.Tried);
        Assert.False(Directory.Exists(Path.Combine(_root.FullName, "output")));
    }
}
