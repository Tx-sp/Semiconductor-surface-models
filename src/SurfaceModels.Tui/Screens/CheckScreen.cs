using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui.Screens;

// Distances of a built structure next to the published ones.
public sealed class CheckScreen(ModelDefinition model, Structure structure)
{
    private readonly Viewport _viewport = new();

    public ScreenResult Run()
    {
        while (true)
        {
            _viewport.Draw(Body(), Footer());
            var key = Console.ReadKey(true).Key;
            if (_viewport.Scroll(key))
                continue;
            switch (key)
            {
                case ConsoleKey.B or ConsoleKey.Escape:
                    return ScreenResult.Back;
                case ConsoleKey.Q:
                    return ScreenResult.Quit;
            }
        }
    }

    public IRenderable Body() => new Rows(
        BuildPanels.Breadcrumb(model, "Check vs paper"),
        Text.Empty,
        BuildPanels.Check(model.Validation, structure));

    public static IRenderable Footer() => Theme.KeyHints(("b", "back"), ("q", "quit"));
}
