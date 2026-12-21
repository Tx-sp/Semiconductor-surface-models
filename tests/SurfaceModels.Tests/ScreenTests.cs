using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core;
using SurfaceModels.Core.Models;
using SurfaceModels.Tui;
using SurfaceModels.Tui.Screens;

namespace SurfaceModels.Tests;

// Renders the screens to text, without a terminal.
public class ScreenTests
{
    private static readonly string Root = RepoPaths.FindRoot();

    private static List<ModelDefinition> Models => ModelLoader.LoadAll(Path.Combine(Root, "models"));

    private static ModelDefinition GaAs => Models.Single(model => model.Id == "gaas-001-beta2-2x4-garreau1996");

    private static string Render(IRenderable content, int width)
    {
        var writer = new StringWriter();
        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.No,
            ColorSystem = ColorSystemSupport.NoColors,
            Out = new AnsiConsoleOutput(writer),
        });
        console.Profile.Width = width;
        console.Profile.Capabilities.Unicode = true;
        console.Write(content);

        var text = writer.ToString();
        Assert.All(text.Split('\n'), line => Assert.True(line.TrimEnd().Length <= width, line));
        return text;
    }

    [Theory]
    [InlineData(150)]
    [InlineData(60)]
    public void Home_ListsTheModels(int width)
    {
        var text = Render(new HomeScreen(Root, Models, []).Body(width), width);

        Assert.Contains("❯ Build a model", text);
        Assert.Contains("β2(2x4)", text);
    }

    [Theory]
    [InlineData(150)]
    [InlineData(134)]
    [InlineData(133)]
    [InlineData(100)]
    [InlineData(50)]
    public void Build_ShowsThePreviewAndTheTables(int width)
    {
        var text = Render(new BuildScreen(Root, GaAs).Body(width), width);

        Assert.Contains("Ga(11) y 0.738 → 0.762", text);
        Assert.Contains("slice y 1.5-5.5 Å", text);
        Assert.Contains("Ga22 As28", text);
        Assert.Contains("CHECK vs PAPER · Table II", text);
    }

    [Theory]
    [InlineData(134)]
    [InlineData(133)]
    [InlineData(70)]
    public void Build_AtomsAreNotCutInNarrowerWindows(int width)
    {
        Assert.Equal(Pixels(150), Pixels(width));

        static int Pixels(int width) => Render(new BuildScreen(Root, GaAs).Body(width), width).Count(c => c == '▀');
    }

    [Fact]
    public void Build_ViewsAreSideBySideOnlyWhenBothFit()
    {
        Assert.Contains(Lines(134), line => line.Contains("top view ·") && line.Contains("side view ·"));
        Assert.DoesNotContain(Lines(133), line => line.Contains("top view ·") && line.Contains("side view ·"));

        static string[] Lines(int width) => Render(new BuildScreen(Root, GaAs).Body(width), width).Split('\n');
    }

    [Fact]
    public void Settings_DoNotWrapWithAllFormats()
    {
        var settings = new BuildSettings(GaAs) { Formats = [.. BuildSettings.AllFormats] };

        var text = Render(BuildPanels.Settings(GaAs, settings, 3), BuildScreen.SettingsWidth);

        Assert.Contains("source 5.6526", text);
        Assert.Contains("extxyz, cif, poscar", text);
    }

    [Fact]
    public void Build_WhenTheModelCannotBeBuilt()
    {
        var model = GaAs;
        model.Coordinates.Reader = "cartesian";
        var screen = new BuildScreen(Root, model);

        Assert.Contains("no preview yet", Render(screen.Body(150), 150));
        Assert.Contains("not built: coordinates.reader 'cartesian'", Render(screen.Footer(), 150));
    }

    [Fact]
    public void Check_ModelColumnComesFromTheBuiltStructure()
    {
        var text = Render(new BuildScreen(Root, GaAs).Body(150), 150);

        Assert.Matches(@"As\(1\)-As\(1\)\s+2\.510\s+2\.51\s+0\.000", text);
        Assert.Matches(@"Ga\(11\)-As\(10\)\s+2\.373\s+2\.37\s+\+0\.003", text);
        Assert.Matches(@"height As\(1\)-Ga\(2\)\s+1\.775\s+1\.77", text);
        Assert.Contains("table + ideal", text); // layer 4: Ga(11) and ideal Ga
    }

    [Fact]
    public void BuildOutput_WritesExtxyzAndNamesMissingWriters()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var settings = new BuildSettings(GaAs);
            var result = BuildOutput.BuildAndSave(root.FullName, GaAs, settings.ForBuilder(), ["extxyz", "cif"]);

            Assert.Equal(["output/gaas-001-beta2-2x4-garreau1996.extxyz"], result.Saved);
            Assert.Equal(["cif"], result.NotYet);
            Assert.True(File.Exists(Path.Combine(root.FullName, "output", "gaas-001-beta2-2x4-garreau1996.extxyz")));
            Assert.Matches(@"^saved output/gaas-001-beta2-2x4-garreau1996\.extxyz · 50 atoms · \d+\.\d\d s · cif not yet$", result.Summary);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData(new[] { "--build" }, "usage: --build")]
    [InlineData(new[] { "--build", "nope" }, "no model with id 'nope'")]
    [InlineData(new[] { "--build", "gaas-001-beta2-2x4-garreau1996", "--layers", "3" }, "at least 4 layers")]
    [InlineData(new[] { "--build", "gaas-001-beta2-2x4-garreau1996", "--a0", "5,6" }, "--a0: '5,6' is not a number")]
    [InlineData(new[] { "--build", "gaas-001-beta2-2x4-garreau1996", "--size", "2" }, "unknown option '--size'")]
    public void BuildCommand_ReportsBadArguments(string[] args, string expected)
    {
        var error = new StringWriter();
        var original = Console.Error;
        int code;
        try
        {
            Console.SetError(error);
            code = BuildCommand.Run(args);
        }
        finally
        {
            Console.SetError(original);
        }

        Assert.Equal(1, code);
        Assert.Contains(expected, error.ToString());
    }

    [Theory]
    [InlineData("Y. Garreau et al., Phys. Rev. B 54, 17638 (1996)", "Garreau 1996")]
    [InlineData("J.-P. van der Veen and A. Other, Surf. Sci. 1 (2001)", "van der Veen 2001")]
    [InlineData("Nobody", "Nobody")]
    public void Reference_IsFirstAuthorAndYear(string citation, string expected)
    {
        var model = new ModelDefinition { Source = new SourceInfo { Citation = citation } };

        Assert.Equal(expected, ModelNames.Reference(model));
    }
}
