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
    public void Build_WithoutPreviewData()
    {
        var model = GaAs;
        model.Id = "something-else";

        Assert.Contains("no preview yet", Render(new BuildScreen(Root, model).Body(150), 150));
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
