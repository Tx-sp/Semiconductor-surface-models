using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tui.Screens;

// List of all models, grouped like the library; Enter opens the build screen.
public sealed class PickerScreen(string root, IEnumerable<ModelDefinition> models)
{
    private readonly List<ModelDefinition> _models = ModelNames.Sorted(models).ToList();
    private readonly Viewport _viewport = new();
    private int _selected;

    public ScreenResult Run()
    {
        while (true)
        {
            var (body, selectedLine) = Body();
            _viewport.Draw(body, Theme.KeyHints(("↑↓", "move"), ("⏎", "open"), ("b", "back"), ("q", "quit")), selectedLine);
            switch (Console.ReadKey(true).Key)
            {
                case ConsoleKey.UpArrow when _models.Count > 0:
                    _selected = (_selected + _models.Count - 1) % _models.Count;
                    break;
                case ConsoleKey.DownArrow when _models.Count > 0:
                    _selected = (_selected + 1) % _models.Count;
                    break;
                case ConsoleKey.Enter when _models.Count > 0:
                    if (new BuildScreen(root, _models[_selected]).Run() == ScreenResult.Quit)
                        return ScreenResult.Quit;
                    break;
                case ConsoleKey.B:
                case ConsoleKey.Escape:
                    return ScreenResult.Back;
                case ConsoleKey.Q:
                    return ScreenResult.Quit;
            }
        }
    }

    // The list and the line number of the selected model in it.
    public (IRenderable Body, int SelectedLine) Body()
    {
        var lines = new List<IRenderable> { Theme.Breadcrumb("SURFACE MODELS", "Build a model"), Text.Empty };
        var selectedLine = 0;
        if (_models.Count == 0)
            lines.Add(Line($"[{Theme.Dim}]no models found[/]"));

        for (var i = 0; i < _models.Count; i++)
        {
            var model = _models[i];
            var newMaterial = i == 0 || _models[i - 1].Material != model.Material;
            if (newMaterial)
                lines.Add(Line($"[bold {Theme.Ice}]{Markup.Escape(model.Material)}[/]"));
            if (newMaterial || _models[i - 1].SurfaceName != model.SurfaceName)
                lines.Add(Line($"  [{Theme.Dim}]{Markup.Escape(model.SurfaceName)}[/]"));

            var name = Markup.Escape(ModelNames.Full(model));
            if (i == _selected)
                selectedLine = lines.Count;
            lines.Add(Line(i == _selected ? $"    [{Theme.Highlight}] ❯ {name} [/]" : $"      [{Theme.White}] {name}[/]"));
        }
        return (new Rows(lines), selectedLine);
    }

    private static Markup Line(string markup) => new(markup);
}
