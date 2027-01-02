using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui.Screens;

// TEMPORARY: first version of the browse screen. It only saves the prebuilt slab or opens it in ASE, as one cell.
// Shows a finished slab from prebuilt/. Nothing can be changed or built here; that is what the build screen is for.
public sealed class BrowseScreen
{
    private static readonly string[] Formats = ["extxyz"]; // the format of the prebuilt files
    private static readonly int RowCount = Enum.GetValues<BrowseAction>().Length;

    private readonly string _root;
    private readonly ModelDefinition _model;
    private readonly AseViewer _aseViewer;
    private readonly Viewport _viewport = new();
    private Action _redraw = () => { }; // set by Run; without a console there is nothing to draw
    private BrowseAction _selected;

    private readonly Structure? _structure; // null = the prebuilt file cannot be used, _status says why
    private BuildOutput.Result? _saved;
    private bool _showSaved; // scroll to the SAVED panel at the next draw
    private (string Mark, string Text) _status;

    public BrowseScreen(string root, ModelDefinition model, AseViewer? aseViewer = null)
    {
        _root = root;
        _model = model;
        _aseViewer = aseViewer ?? AseViewer.Shared;
        (_structure, _status) = Load(root, model);
        _selected = _structure is null ? BrowseAction.Back : BrowseAction.Save;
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
                _selected = (BrowseAction)(((int)_selected + RowCount - 1) % RowCount);
                return null;
            case ConsoleKey.DownArrow:
                _selected = (BrowseAction)(((int)_selected + 1) % RowCount);
                return null;
            case ConsoleKey.Enter:
                return RunAction();
            case ConsoleKey.B or ConsoleKey.Escape:
                return ScreenResult.Back;
            case ConsoleKey.Q:
                return ScreenResult.Quit;
            default:
                return null;
        }
    }

    public IRenderable Body()
    {
        var parts = new List<IRenderable> { BuildPanels.Breadcrumb(_model), Text.Empty, BuildPanels.Model(_model) };
        if (_structure is not null)
            parts.Add(Theme.Panel(BuildPanels.Summary(_model, _structure, _model.Defaults.Vacuum), "SLAB", 2, 1));
        parts.Add(BuildPanels.BrowseActions(_selected, _structure is not null));
        if (_saved is not null)
            parts.Add(BuildPanels.Saved(_saved));
        return new Rows(parts);
    }

    public IRenderable Footer() => BuildPanels.Footer(_status);

    private static (Structure?, (string, string)) Load(string root, ModelDefinition model)
    {
        try
        {
            var structure = PrebuiltFiles.Read(root, model);
            return PrebuiltFiles.IsUpToDate(model, structure)
                ? (structure, ("✓", SlabActions.Describe("prebuilt", model, structure)))
                : (null, ("!", "prebuilt file is out of date · use Build a model"));
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException)
        {
            return (null, ("!", $"prebuilt file not opened: {e.Message}"));
        }
    }

    private void Draw()
    {
        var body = Body();
        var selectedLine = Viewport.LineWith(body, Viewport.Width, Style.Parse(Theme.Highlight).Background);
        _viewport.Draw(body, Footer(), selectedLine, _showSaved);
        _showSaved = false;
    }

    private ScreenResult? RunAction()
    {
        if (_selected == BrowseAction.Back)
            return ScreenResult.Back;
        if (_structure is null)
            return null; // the status already says why

        if (_selected == BrowseAction.Save)
        {
            (_saved, _status) = SlabActions.Save(_root, _model, _structure, Formats, CellRepeat.Single);
            _showSaved = _saved is not null;
        }
        else
        {
            _status = ("", "starting ASE…"); // the first start looks for Python, which can take a few seconds
            _redraw();
            _status = SlabActions.OpenInAse(_aseViewer, _model, _structure, CellRepeat.Single);
        }
        return null;
    }
}
