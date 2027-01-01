using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;
using SurfaceModels.Tui;
using SurfaceModels.Tui.Screens;

namespace SurfaceModels.Tests;

// Renders the screens to text, without a terminal.
public class ScreenTests
{
    private static readonly string Root = RepoPaths.FindRoot();

    private static List<ModelDefinition> Models => ModelLoader.LoadAll(Path.Combine(Root, "models"));

    private static ModelDefinition GaAs => Models.Single(model => model.Id == "gaas-001-beta2-2x4-garreau1996");

    private static BuildScreen Built(ModelDefinition model)
    {
        var screen = new BuildScreen(Root, model);
        screen.Build();
        return screen;
    }

    private static PreviewScreen Preview => Built(GaAs).Preview()!;

    internal static string Render(IRenderable content, int width)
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
    public void Screens_ShowThePreviewAndTheTables(int width)
    {
        var screen = Built(GaAs);
        var build = Render(screen.Body(width), width);
        var preview = Render(screen.Preview()!.Body(width), width);
        var check = Render(screen.Check()!.Body(), width);

        Assert.Contains("Ga(11) y 0.738 → 0.762", build);
        Assert.Contains("❯ Build", build);
        Assert.DoesNotContain("PREVIEW", build);
        Assert.DoesNotContain("CHECK vs PAPER", build);
        Assert.Contains("slice y 1.5-5.5 Å", preview);
        Assert.Contains("Ga22 As28", preview);
        Assert.Contains("CHECK vs PAPER · Table II", check);
    }

    [Theory]
    [InlineData(134)]
    [InlineData(133)]
    [InlineData(70)]
    public void Preview_AtomsAreNotCutInNarrowerWindows(int width)
    {
        Assert.NotEqual(0, Pixels(150));
        Assert.Equal(Pixels(150), Pixels(width));

        static int Pixels(int width) => Render(Preview.Body(width), width).Count(c => c == '▀');
    }

    [Fact]
    public void Preview_ViewsAreSideBySideOnlyWhenBothFit()
    {
        Assert.Contains(Lines(134), line => line.Contains("top view ·") && line.Contains("side view ·"));
        Assert.DoesNotContain(Lines(133), line => line.Contains("top view ·") && line.Contains("side view ·"));

        static string[] Lines(int width) => Render(Preview.Body(width), width).Split('\n');
    }

    [Fact]
    public void Settings_DoNotWrapWithAllFormats()
    {
        var settings = new SettingsForm(GaAs)
        {
            Formats = [.. SettingsForm.AllFormats],
            AseRepeat = new CellRepeat(20, 20),
            SaveRepeat = new CellRepeat(20, 20),
        };

        var text = Render(BuildPanels.Settings(GaAs, settings, 3), BuildScreen.SettingsWidth);

        var wide = Render(BuildPanels.Settings(GaAs, settings, 3), 150);
        Assert.Equal(wide.Split('\n').Length, text.Split('\n').Length);
        Assert.Matches(@"Save repeat\s+20 × 20\s+cells in the saved file", text);
        Assert.Contains("source 5.6526", text);
        Assert.Contains("extxyz, cif, poscar", text);

        // Also next to the model panel, in the narrowest window where both fit
        var screen = new BuildScreen(Root, GaAs);
        screen.Change(form => (form.Formats, form.AseRepeat, form.SaveRepeat) = (settings.Formats, settings.AseRepeat, settings.SaveRepeat));
        for (var i = 0; i < 9; i++) // from Build over Back to Formats, the widest row when selected
            screen.HandleKey(new ConsoleKeyInfo('\0', ConsoleKey.DownArrow, false, false, false));
        var body = Render(screen.Body(133), 133);
        Assert.Contains(body.Split('\n'), line => line.Contains("MODEL") && line.Contains("SETTINGS"));
        Assert.Matches(@"Format\s+extxyz, cif, poscar ", body);
        Assert.Matches(@"ASE repeat\s+20 × 20\s+cells in the ASE viewer", body);
        Assert.Matches(@"Save repeat\s+20 × 20\s+cells in the saved file", body);
    }

    [Fact]
    public void Build_WhenTheModelCannotBeBuilt()
    {
        var model = GaAs;
        model.Coordinates.Reader = "cartesian";
        var screen = Built(model);

        Assert.Null(screen.Preview());
        Assert.Null(screen.Check());
        Assert.Contains("! not built: coordinates.reader 'cartesian'", Render(screen.Footer(), 150));
    }

    [Fact]
    public void Check_ModelColumnComesFromTheBuiltStructure()
    {
        var text = Render(Built(GaAs).Check()!.Body(), 150);

        Assert.Matches(@"As\(1\)-As\(1\)\s+2\.510\s+2\.51\s+0\.000\s+✓", text);
        Assert.Matches(@"Ga\(11\)-As\(10\)\s+2\.373\s+2\.37\s+\+0\.003", text);
        Assert.Matches(@"height As\(1\)-Ga\(2\)\s+1\.775\s+1\.77", text);
        Assert.Matches(@"Ga\(11\)-Ga\(11\)\s+3\.709\s+3\.70\s+\+0\.009\s+✓", text);
    }

    [Fact]
    public void Check_MarksValuesThatAreTooFarOff()
    {
        var model = GaAs;
        model.Validation.Bonds[0][2] = "2.53"; // the model has 2.510
        var screen = Built(model);

        Assert.Matches(@"As\(1\)-As\(1\)\s+2\.510\s+2\.53\s+-0\.020\s+!", Render(screen.Check()!.Body(), 150));
        Assert.Contains("8/9 checks within 0.01 Å", Render(screen.Footer(), 150));
    }

    [Fact]
    public void Check_UsesTheToleranceOfTheModel()
    {
        var screen = Built(Models.Single(model => model.Id == "inas-001-beta2-2x4-gothelid1999"));
        var text = Render(screen.Check()!.Body(), 150);

        Assert.Matches(@"In\(11\)-As\(10\)\s+2\.978\s+2\.61\s+\+0\.368\s+!", text);
        Assert.Equal(10, text.Count(c => c == '✓'));
        Assert.Contains("10/11 checks within 0.05 Å", Render(screen.Footer(), 150));
    }

    [Fact]
    public void Preview_LayersNameTheirSource()
    {
        Assert.Contains("table + ideal", Render(Preview.Body(150), 150)); // layer 4: Ga(11) and ideal Ga
    }

    [Fact]
    public void Preview_BracketsStepTheSliceAndWrap()
    {
        var preview = Preview;

        Assert.Null(preview.HandleKey(new ConsoleKeyInfo(']', ConsoleKey.Oem6, false, false, false)));
        Assert.Contains("slice y 5.5-9.5 Å", Render(preview.Body(150), 150));
        preview.HandleKey(new ConsoleKeyInfo('[', ConsoleKey.Oem4, false, false, false));
        preview.HandleKey(new ConsoleKeyInfo('[', ConsoleKey.Oem4, false, false, false));
        Assert.Contains("slice y 13.5-17.5 Å", Render(preview.Body(150), 150));
    }

    [Fact]
    public void BuildOutput_WritesExtxyzAndNamesMissingWriters()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var settings = new SettingsForm(GaAs);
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
    [InlineData(new[] { "--build", "gaas-001-beta2-2x4-garreau1996", "--repeat", "21x1" }, "--repeat: '21x1' is not two whole numbers from 1 to 20")]
    [InlineData(new[] { "--build", "gaas-001-beta2-2x4-garreau1996", "--size", "2" }, "unknown option '--size'")]
    public void BuildCommand_ReportsBadArguments(string[] args, string expected)
    {
        var (code, _, error) = Capture(() => BuildCommand.Run(args));

        Assert.Equal(1, code);
        Assert.Contains(expected, error);
    }

    [Fact]
    public void PrebuildCommand_WritesOneFilePerModelAndStopsAtAWrongOne()
    {
        var root = Directory.CreateTempSubdirectory();
        try
        {
            var models = root.CreateSubdirectory("models").FullName;
            var yaml = File.ReadAllText(Path.Combine(Root, "models", "gaas", "gaas-001-beta2-2x4-garreau1996.yaml"));
            File.WriteAllText(Path.Combine(models, "a.yaml"), yaml);

            var (code, output, _) = Capture(() => PrebuildCommand.Run(root.FullName));
            Assert.Equal(0, code);
            Assert.Equal("✓ prebuilt/gaas/gaas-001-beta2-2x4-garreau1996.extxyz · 50 atoms", output.Trim());
            Assert.True(PrebuiltFiles.Exists(root.FullName, GaAs));

            // Loads, but cannot be built
            File.WriteAllText(Path.Combine(models, "b.yaml"), yaml.Replace("reader: fractional", "reader: cartesian"));
            (code, _, var error) = Capture(() => PrebuildCommand.Run(root.FullName));
            Assert.Equal(1, code);
            Assert.StartsWith("! gaas-001-beta2-2x4-garreau1996: coordinates.reader 'cartesian'", error);

            File.WriteAllText(Path.Combine(models, "b.yaml"), "id: x");
            (code, _, error) = Capture(() => PrebuildCommand.Run(root.FullName));
            Assert.Equal(1, code);
            Assert.StartsWith("! b.yaml: ", error);
        }
        finally
        {
            root.Delete(recursive: true);
        }
    }

    // Runs a command and returns its exit code and what it printed.
    private static (int Code, string Output, string Error) Capture(Func<int> run)
    {
        var (output, error) = (new StringWriter(), new StringWriter());
        var (originalOut, originalError) = (Console.Out, Console.Error);
        try
        {
            Console.SetOut(output);
            Console.SetError(error);
            return (run(), output.ToString(), error.ToString());
        }
        finally
        {
            Console.SetOut(originalOut);
            Console.SetError(originalError);
        }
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
