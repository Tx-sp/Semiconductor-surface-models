using System.Globalization;
using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.Model;
using SurfaceModels.Core.Models;
using SurfaceModels.Tui.Views;

namespace SurfaceModels.Tui.Screens;

// Shows one model with its settings and the structure built from them; s saves it.
public sealed class BuildScreen
{
    private const int SettingCount = 4; // A0, Layers, Vacuum, Formats
    public const int SettingsWidth = 58; // fits all three formats and the source A0 without wrapping
    private const int TopRowWidth = 122; // narrower windows get the two panels below each other

    private readonly string _root;
    private readonly ModelDefinition _model;
    private readonly BuildSettings _settings;
    private Structure? _structure;
    private readonly Viewport _viewport = new();
    private int _selected;
    private int _slice;
    private string _mark = "✓";
    private string _status = "ready";

    public BuildScreen(string root, ModelDefinition model)
    {
        _root = root;
        _model = model;
        _settings = new BuildSettings(model);
        Rebuild();
    }

    public ScreenResult Run()
    {
        while (true)
        {
            _viewport.Draw(Body(Viewport.Width), Footer());
            var key = Console.ReadKey(true);
            if (_viewport.Scroll(key.Key))
                continue;
            switch (key)
            {
                case { KeyChar: '[' }:
                    StepSlice(-1);
                    break;
                case { KeyChar: ']' }:
                    StepSlice(1);
                    break;
                case { Key: ConsoleKey.UpArrow }:
                    _selected = (_selected + SettingCount - 1) % SettingCount;
                    break;
                case { Key: ConsoleKey.DownArrow }:
                    _selected = (_selected + 1) % SettingCount;
                    break;
                case { Key: ConsoleKey.Enter }:
                    Edit();
                    break;
                case { Key: ConsoleKey.S }:
                    Save();
                    break;
                case { Key: ConsoleKey.B or ConsoleKey.Escape }:
                    return ScreenResult.Back;
                case { Key: ConsoleKey.Q }:
                    return ScreenResult.Quit;
            }
        }
    }

    public IRenderable Body(int width)
    {
        var modelPanel = BuildPanels.Model(_model);
        var settingsPanel = BuildPanels.Settings(_model, _settings, _selected);
        IRenderable top = width < TopRowWidth
            ? new Rows(modelPanel, settingsPanel)
            : new Grid().AddColumn().AddColumn(new GridColumn().Width(SettingsWidth)).AddRow(modelPanel, settingsPanel);
        return new Rows(
            Theme.Breadcrumb("SURFACE MODELS", _model.Material, _model.SurfaceName,
                ModelNames.Reconstruction(_model), ModelNames.Reference(_model)),
            Text.Empty,
            top,
            PreviewPanel.Render(_model, _structure, _slice, _settings.Vacuum, width),
            BuildPanels.Check(_model.Validation, _structure));
    }

    public IRenderable Footer() => new Rows(
        new Markup($" [bold {Theme.Neon}]{_mark}[/] [{Theme.White}]{Markup.Escape(_status)}[/]"),
        Theme.KeyHints(("↑↓", "setting"), ("⏎", "edit"), ("s", "save"), ("[ ]", "slice"), ("b", "back"), ("q", "quit")));

    private void SetStatus(string mark, string text) => (_mark, _status) = (mark, text);

    // Builds with the current settings; on failure the preview is empty and the status says why.
    private bool Rebuild()
    {
        try
        {
            _structure = StructureBuilder.Build(_model, _settings.ForBuilder());
            _slice = Math.Min(_slice, AtomRaster.SliceCount(_structure) - 1);
            return true;
        }
        catch (Exception e) when (e is ModelException or ArgumentException or NotImplementedException)
        {
            _structure = null;
            SetStatus("!", $"not built: {e.Message}");
            return false;
        }
    }

    // Builds again and writes the chosen formats to output/ at the repo root.
    private void Save()
    {
        try
        {
            var result = BuildOutput.BuildAndSave(_root, _model, _settings.ForBuilder(), _settings.Formats);
            _structure = result.Structure;
            SetStatus(result.Saved.Count > 0 ? "✓" : "!", result.Summary);
        }
        catch (Exception e) when (e is ModelException or ArgumentException or NotImplementedException
            or IOException or UnauthorizedAccessException)
        {
            SetStatus("!", $"not saved: {e.Message}");
        }
    }

    private void StepSlice(int step)
    {
        if (_structure is null)
            return;
        var count = AtomRaster.SliceCount(_structure);
        _slice = (_slice + step + count) % count;
    }

    // Asks for a new value of the selected setting, below the screen.
    private void Edit()
    {
        AnsiConsole.Cursor.Show();
        switch (_selected)
        {
            case 0:
                _settings.A0 = Ask("A0 in Å", _settings.A0, value => double.IsFinite(value) && value > 0, "must be larger than 0");
                break;
            case 1:
                _settings.Layers = Ask("Layers", _settings.Layers, value => value >= _settings.MinLayers,
                    $"must be at least {_settings.MinLayers}");
                break;
            case 2:
                _settings.Vacuum = Ask("Vacuum on each side in Å", _settings.Vacuum, value => double.IsFinite(value) && value >= 0,
                    "must be 0 or more");
                break;
            case 3:
                _settings.Formats = AskFormats();
                break;
        }
        AnsiConsole.Cursor.Hide();
        if (Rebuild())
            SetStatus("✓", $"rebuilt · {_structure!.Atoms.Count} atoms");
    }

    private static T Ask<T>(string label, T current, Func<T, bool> isValid, string error) => AnsiConsole.Prompt(
        new TextPrompt<T>($"[{Theme.Neon}]{label}[/]")
        {
            Culture = CultureInfo.InvariantCulture, // decimal point, also on a Finnish Windows
            ValidationErrorMessage = $"[{Theme.Error}]not a valid number[/]",
            DefaultValueStyle = new Style(Color.FromHex(Theme.Dim)),
        }
        .DefaultValue(current)
        .Validate(value => isValid(value) ? ValidationResult.Success() : ValidationResult.Error($"[{Theme.Error}]{error}[/]")));

    private List<string> AskFormats()
    {
        var prompt = new MultiSelectionPrompt<string>()
            .Title($"[{Theme.Neon}]Formats[/]")
            .InstructionsText($"[{Theme.Dim}]space toggle   ⏎ accept[/]")
            .HighlightStyle(new Style(Color.FromHex(Theme.Neon)))
            .Required()
            .AddChoices(BuildSettings.AllFormats);
        foreach (var format in _settings.Formats.Intersect(BuildSettings.AllFormats))
            prompt.Select(format);
        return AnsiConsole.Prompt(prompt);
    }
}
