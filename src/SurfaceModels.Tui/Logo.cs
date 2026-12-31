using Spectre.Console;
using Spectre.Console.Rendering;

namespace SurfaceModels.Tui;

public static class Logo
{
    // Own letter shapes, not from a font: strokes two cells wide, with a shadow edge to the right and below
    private static readonly string[] Lines =
    [
        " ██████╗██╗  ██╗██████╗ ███████╗  ███╗   ██████╗███████╗    ██╗  ██╗ █████╗ █████╗  ███████╗██╗      ██████╗",
        "██╔════╝██║  ██║██╔══██╗██╔════╝ ██╔██╗ ██╔════╝██╔════╝    ███╗███║██╔══██╗██╔═██╗ ██╔════╝██║     ██╔════╝",
        "╚█████╗ ██║  ██║██████╔╝█████╗  ██╔╝╚██╗██║     █████╗      ███████║██║  ██║██║ ╚██╗█████╗  ██║     ╚█████╗ ",
        " ╚═══██╗██║  ██║██╔═██║ ██╔══╝  ███████║██║     ██╔══╝      ██╔█╔██║██║  ██║██║ ██╔╝██╔══╝  ██║      ╚═══██╗",
        "██████╔╝███████║██║ ╚██╗██║     ██╔══██║╚██████╗███████╗    ██║╚╝██║╚█████╔╝█████╔╝ ███████╗███████╗██████╔╝",
        "╚═════╝ ╚══════╝╚═╝  ╚═╝╚═╝     ╚═╝  ╚═╝ ╚═════╝╚══════╝    ╚═╝  ╚═╝ ╚════╝ ╚════╝  ╚══════╝╚══════╝╚═════╝ ",
    ];

    public static int Width => Lines.Max(line => line.Length);

    // The big logo, or one plain line when the window is too narrow.
    public static IRenderable Render(int windowWidth)
    {
        if (windowWidth < Width)
            return new Markup($"[bold {Theme.Neon}]SURFACE MODELS[/]");
        return new Rows(Lines.Select((line, i) => new Text(line, new Style(Theme.LogoColor(i, Lines.Length), decoration: Decoration.Bold))));
    }
}
