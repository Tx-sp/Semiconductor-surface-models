using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tui.Screens;

// Start screen: logo, menu cards and the list of loaded models.
public sealed class HomeScreen(string root, IReadOnlyList<ModelDefinition> models, IReadOnlyList<string> loadErrors)
{
    private const int CardRowWidth = 88; // narrower windows get the cards below each other

    private static readonly (string Title, string Description)[] Cards =
    [
        ("Build a model", "pick a model, set A0, layers, vacuum"),
        ("Paste a table", "turn published coordinates into a model"),
        ("Browse models", "open finished models, no build needed"),
        ("Settings", "output folder, formats"),
    ];

    private readonly Viewport _viewport = new();
    private int _selected;

    // Runs until the user quits.
    public void Run()
    {
        while (true)
        {
            _viewport.Draw(Body(Viewport.Width), Footer());
            var key = Console.ReadKey(true);
            if (_viewport.Scroll(key.Key))
                continue;
            switch (key.Key)
            {
                case ConsoleKey.LeftArrow:
                case ConsoleKey.Tab when key.Modifiers.HasFlag(ConsoleModifiers.Shift):
                    _selected = (_selected + Cards.Length - 1) % Cards.Length;
                    break;
                case ConsoleKey.RightArrow:
                case ConsoleKey.Tab:
                    _selected = (_selected + 1) % Cards.Length;
                    break;
                case ConsoleKey.Enter:
                    if (Open() == ScreenResult.Quit)
                        return;
                    break;
                case ConsoleKey.Q:
                case ConsoleKey.Escape:
                    return;
            }
        }
    }

    public static IRenderable Footer() => Theme.KeyHints(("←→", "move"), ("⏎", "select"), ("q", "quit"));

    public IRenderable Body(int width)
    {
        var parts = new List<IRenderable>
        {
            Logo.Render(width),
            new Markup($"[{Theme.Dim}]  reconstructed surfaces[/]"),
            Text.Empty,
            CardRow(width),
            Theme.Panel(Library(models), $"MODELS · {models.Count}", 2, 1),
        };
        parts.AddRange(loadErrors.Select(error => new Markup($"[{Theme.Error}]{Markup.Escape(error)}[/]")));
        return new Rows(parts);
    }

    private ScreenResult Open()
    {
        switch (_selected)
        {
            case 0:
                return new PickerScreen(root, models).Run();
            case 2:
                return new PickerScreen(root, models, browse: true).Run();
        }

        var panel = Theme.Panel(new Markup($"[{Theme.White}]coming soon[/]"), Cards[_selected].Title, 1, 1, active: true);
        new Viewport().Draw(panel, Theme.KeyHints(("any key", "back")));
        Console.ReadKey(true);
        return ScreenResult.Back;
    }

    private IRenderable CardRow(int width)
    {
        var cards = Cards.Select((card, i) => Card(card.Title, card.Description, i == _selected)).ToArray<IRenderable>();
        if (width < CardRowWidth)
            return new Rows(cards);
        var grid = new Grid();
        foreach (var _ in cards)
            grid.AddColumn(new GridColumn().Padding(0, 0, 1, 0));
        return grid.AddRow(cards);
    }

    private static Panel Card(string title, string description, bool selected)
    {
        var panel = Theme.Panel(new Markup($"[{(selected ? Theme.White : Theme.Dim)}]{description}[/]"), title, 1, 1, selected);
        panel.Header = new PanelHeader(selected ? $"[bold {Theme.Highlight}] ❯ {title} [/]" : $"[{Theme.White}] {title} [/]");
        return panel;
    }

    // Material with its model count, then one line per surface with its reconstructions.
    private static IRenderable Library(IReadOnlyList<ModelDefinition> models)
    {
        if (models.Count == 0)
            return new Markup($"[{Theme.Dim}]no models found[/]");

        var table = new Table().Border(TableBorder.None).HideHeaders().Expand()
            .AddColumn(new TableColumn("material").Width(16))
            .AddColumn("reconstructions")
            .AddColumn(new TableColumn("count").RightAligned());
        foreach (var material in ModelNames.Sorted(models).GroupBy(model => model.Material))
        {
            table.AddRow($"[bold {Theme.Ice}]{Markup.Escape(material.Key)}[/]", "", $"[bold {Theme.Neon}]{material.Count()}[/]");
            var surfaces = material.GroupBy(model => model.SurfaceName).ToList();
            foreach (var surface in surfaces)
            {
                var branch = surface == surfaces[^1] ? "└─" : "├─";
                var names = string.Join("  ", surface.Select(ModelNames.Reconstruction).Distinct());
                table.AddRow($"[{Theme.Deep}]{branch}[/] [{Theme.White}]{Markup.Escape(surface.Key)}[/]",
                    $"[{Theme.Dim}]{Markup.Escape(names)}[/]", "");
            }
        }
        return table;
    }
}
