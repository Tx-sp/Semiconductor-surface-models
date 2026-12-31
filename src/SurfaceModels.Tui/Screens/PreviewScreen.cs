using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;
using SurfaceModels.Tui.Views;

namespace SurfaceModels.Tui.Screens;

// Atom views, summary and layers of a built structure.
public sealed class PreviewScreen(ModelDefinition model, Structure structure, double vacuum)
{
    private readonly Viewport _viewport = new();
    private int _slice;

    public ScreenResult Run()
    {
        while (true)
        {
            _viewport.Draw(Body(Viewport.Width), Footer());
            var key = Console.ReadKey(true);
            if (!_viewport.Scroll(key.Key) && HandleKey(key) is { } result)
                return result;
        }
    }

    // Null = stay on this screen.
    public ScreenResult? HandleKey(ConsoleKeyInfo key)
    {
        switch (key)
        {
            case { KeyChar: '[' }:
                StepSlice(-1);
                return null;
            case { KeyChar: ']' }:
                StepSlice(1);
                return null;
            case { Key: ConsoleKey.B or ConsoleKey.Escape }:
                return ScreenResult.Back;
            case { Key: ConsoleKey.Q }:
                return ScreenResult.Quit;
            default:
                return null;
        }
    }

    public IRenderable Body(int width) => new Rows(
        BuildPanels.Breadcrumb(model, "Preview"),
        Text.Empty,
        PreviewPanel.Render(model, structure, _slice, vacuum, width));

    public static IRenderable Footer() =>
        Theme.KeyHints(("[ ]", "slice"), ("PgUp/PgDn", "scroll"), ("b", "back"), ("q", "quit"));

    private void StepSlice(int step)
    {
        var count = AtomRaster.SliceCount(structure);
        _slice = (_slice + step + count) % count;
    }
}
