using System.Globalization;
using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui.Screens;

// Shows one model with its settings and a list of actions. Only the Build action builds;
// the actions that need a structure are dimmed until then.
public sealed class BuildScreen
{
    private const int SettingCount = 4; // A0, Layers, Vacuum, Formats; the actions follow in the same list
    public const int SettingsWidth = 58; // fits all three formats and the source A0 without wrapping
    private const int TopRowWidth = 122; // narrower windows get the two panels below each other
    private static readonly int RowCount = SettingCount + Enum.GetValues<BuildAction>().Length;

    private readonly string _root;
    private readonly ModelDefinition _model;
    private readonly SettingsForm _settings;
    private readonly AseViewer _aseViewer;
    private readonly Viewport _viewport = new();
    private Action _redraw = () => { }; // set by Run; without a console there is nothing to draw
    private int _selected = SettingCount + (int)BuildAction.Build;

    private Structure? _structure; // null = not built with the current settings
    private bool _buildTried;
    private BuildOutput.Result? _saved;
    private bool _showSaved; // scroll to the SAVED panel at the next draw
    private (string Mark, string Text) _buildStatus = ("", "not built yet");
    private (string Mark, string Text) _status;

    public BuildScreen(string root, ModelDefinition model, AseViewer? aseViewer = null)
    {
        _root = root;
        _model = model;
        _settings = new SettingsForm(model);
        _aseViewer = aseViewer ?? AseViewer.Shared;
        _status = _buildStatus;
    }

    public ScreenResult Run()
    {
        _redraw = Draw;
        while (true)
        {
            Draw();
            var key = Console.ReadKey(true);
            if (!_viewport.Scroll(key.Key) && HandleKey(key) is { } result)
                return result;
        }
    }

    // Null = stay on this screen.
    public ScreenResult? HandleKey(ConsoleKeyInfo key)
    {
        switch (key.Key)
        {
            case ConsoleKey.UpArrow:
                _selected = (_selected + RowCount - 1) % RowCount;
                return null;
            case ConsoleKey.DownArrow:
                _selected = (_selected + 1) % RowCount;
                return null;
            case ConsoleKey.Enter when _selected < SettingCount:
                Edit();
                return null;
            case ConsoleKey.Enter:
                return RunAction((BuildAction)(_selected - SettingCount));
            case ConsoleKey.B or ConsoleKey.Escape:
                return ScreenResult.Back;
            case ConsoleKey.Q:
                return ScreenResult.Quit;
            default:
                return null;
        }
    }

    public IRenderable Body(int width)
    {
        var modelPanel = BuildPanels.Model(_model);
        var settingsPanel = BuildPanels.Settings(_model, _settings, _selected < SettingCount ? _selected : null);
        IRenderable top = width < TopRowWidth
            ? new Rows(modelPanel, settingsPanel)
            : new Grid().AddColumn().AddColumn(new GridColumn().Width(SettingsWidth)).AddRow(modelPanel, settingsPanel);
        var parts = new List<IRenderable>
        {
            BuildPanels.Breadcrumb(_model),
            Text.Empty,
            top,
            BuildPanels.Actions(_model, _settings,
                _selected < SettingCount ? null : (BuildAction)(_selected - SettingCount), _structure is not null),
        };
        if (_saved is not null)
            parts.Add(BuildPanels.Saved(_saved));
        return new Rows(parts);
    }

    public IRenderable Footer()
    {
        var mark = _status.Mark == "" ? "" : $"[bold {Theme.Neon}]{_status.Mark}[/] ";
        return new Rows(
            new Markup($" {mark}[{Theme.White}]{Markup.Escape(_status.Text)}[/]"),
            Theme.KeyHints(("↑↓", "move"), ("⏎", "select"), ("b", "back"), ("q", "quit")));
    }

    // Builds with the current settings; on failure the status says why.
    public void Build()
    {
        _buildTried = true;
        _saved = null;
        try
        {
            _structure = StructureBuilder.Build(_model, _settings.ForBuilder());
            _buildStatus = ("✓", BuiltText(_structure));
        }
        catch (Exception e) when (e is ModelException or ArgumentException or NotImplementedException)
        {
            _structure = null;
            _buildStatus = ("!", $"not built: {e.Message}");
        }
        _status = _buildStatus;
    }

    // Changes the settings. A new A0, layers or vacuum makes the build outdated; new formats do not.
    public void Change(Action<SettingsForm> change)
    {
        var (before, formats) = (_settings.ForBuilder(), _settings.Formats.ToList());
        change(_settings);
        var outdated = _settings.ForBuilder() != before;
        if (!outdated && _settings.Formats.SequenceEqual(formats))
            return;

        _saved = null;
        if (outdated && _buildTried)
        {
            _structure = null;
            _buildStatus = ("", "settings changed · build again");
        }
        _status = _buildStatus;
    }

    // The screens for the built structure; null when there is none.
    public PreviewScreen? Preview() => _structure is null ? null : new PreviewScreen(_model, _structure, _settings.Vacuum);

    public CheckScreen? Check() => _structure is null ? null : new CheckScreen(_model, _structure);

    private void Draw()
    {
        var body = Body(Viewport.Width);
        var selectedLine = Viewport.LineWith(body, Viewport.Width, Style.Parse(Theme.Highlight).Background);
        _viewport.Draw(body, Footer(), selectedLine, _showSaved);
        _showSaved = false;
    }

    private ScreenResult? RunAction(BuildAction action)
    {
        switch (action)
        {
            case BuildAction.Build:
                Build();
                return null;
            case BuildAction.Back:
                return ScreenResult.Back;
        }

        if (_structure is null)
        {
            _status = ("", "build first");
            return null;
        }
        switch (action)
        {
            case BuildAction.Preview:
                return Preview()!.Run() == ScreenResult.Quit ? ScreenResult.Quit : null;
            case BuildAction.Check:
                return Check()!.Run() == ScreenResult.Quit ? ScreenResult.Quit : null;
            case BuildAction.Save:
                Save(_structure);
                return null;
            case BuildAction.OpenInAse:
                OpenInAse(_structure);
                return null;
            default:
                throw new ArgumentOutOfRangeException(nameof(action), action, null);
        }
    }

    private string BuiltText(Structure structure)
    {
        var text = $"built · {structure.Atoms.Count} atoms · {BuildPanels.Formula(_model, structure)}";
        var checks = PaperCheck.All(_model.Validation, structure);
        return checks.Count == 0
            ? text
            : string.Create(CultureInfo.InvariantCulture,
                $"{text} · {checks.Count(check => check.IsWithin)}/{checks.Count} checks within {_model.Validation.Tolerance} Å");
    }

    // Writes the built structure in the chosen formats to output/ at the repo root.
    private void Save(Structure structure)
    {
        _saved = null;
        try
        {
            var result = BuildOutput.Save(_root, _model, structure, _settings.Formats);
            if (result.Files.Count == 0)
            {
                _status = ("!", $"nothing saved · {string.Join(", ", result.NotYet)} not written yet");
                return;
            }
            (_saved, _showSaved) = (result, true);
            _status = ("✓", $"saved {result.Files.Count} {(result.Files.Count == 1 ? "file" : "files")}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _status = ("!", $"not saved: {e.Message}");
        }
    }

    private void OpenInAse(Structure structure)
    {
        _status = ("", "starting ASE…"); // the first start looks for Python, which can take a few seconds
        _redraw();
        try
        {
            _status = _aseViewer.Open(_model.Id, structure)
                ? ("✓", "opened in ASE")
                : ("!", "ASE viewer not found · install with: python -m pip install ase");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            _status = ("!", $"not opened: {e.Message}");
        }
    }

    // Asks for a new value of the selected setting, below the screen.
    private void Edit()
    {
        AnsiConsole.Cursor.Show();
        Change(settings =>
        {
            switch (_selected)
            {
                case 0:
                    settings.A0 = Ask("A0 in Å", settings.A0, value => double.IsFinite(value) && value > 0, "must be larger than 0");
                    break;
                case 1:
                    settings.Layers = Ask("Layers", settings.Layers, value => value >= settings.MinLayers,
                        $"must be at least {settings.MinLayers}");
                    break;
                case 2:
                    settings.Vacuum = Ask("Vacuum on each side in Å", settings.Vacuum, value => double.IsFinite(value) && value >= 0,
                        "must be 0 or more");
                    break;
                case 3:
                    settings.Formats = AskFormats(settings.Formats);
                    break;
            }
        });
        AnsiConsole.Cursor.Hide();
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

    private static List<string> AskFormats(List<string> current)
    {
        var prompt = new MultiSelectionPrompt<string>()
            .Title($"[{Theme.Neon}]Formats[/]")
            .InstructionsText($"[{Theme.Dim}]space toggle   ⏎ accept[/]")
            .HighlightStyle(new Style(Color.FromHex(Theme.Neon)))
            .Required()
            .AddChoices(SettingsForm.AllFormats);
        foreach (var format in current.Intersect(SettingsForm.AllFormats))
            prompt.Select(format);
        return AnsiConsole.Prompt(prompt);
    }
}
