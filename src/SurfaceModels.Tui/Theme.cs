using Spectre.Console;
using Spectre.Console.Rendering;

namespace SurfaceModels.Tui;

// All colours and shared styles of the TUI.
public static class Theme
{
    // Markup names, used as $"[{Theme.Ice}]text[/]"
    public const string Neon = "#00AEFF";   // active things, panel titles, values
    public const string Ice = "#78DCFF";    // names, links, numbers
    public const string Deep = "#003C8C";   // borders, quiet lines, ideal bulk
    public const string White = "#FFFFFF";  // normal text
    public const string Dim = "#6E7887";    // labels, key hints
    public const string Error = "#FF6464";
    public const string Highlight = "black on " + Neon;

    // Background of the empty half of a character at the edge of an atom
    public static readonly Color PixelBackground = new(5, 7, 12);

    private static readonly Dictionary<string, Color> ElementColors = new()
    {
        ["As"] = Color.FromHex(Neon),
        ["Ga"] = Color.FromHex(White),
        ["In"] = Color.FromHex("#A675C8"),
        ["Si"] = Color.FromHex("#E8803A"),
        ["Ge"] = Color.FromHex("#5DAA68"),
    };

    public static Color ElementColor(string element) =>
        ElementColors.TryGetValue(element, out var color) ? color : Color.FromHex(Ice);

    // Colour of one logo line: light blue at the top, stronger blue at the bottom.
    public static Color LogoColor(int line, int lineCount)
    {
        var t = lineCount < 2 ? 0 : (double)line / (lineCount - 1);
        return new Color((byte)(170 * (1 - t)), (byte)(235 * (1 - t) + 110 * t), 255);
    }

    // Rounded panel over the full width; the title is plain text.
    public static Panel Panel(IRenderable content, string title, int sidePadding, int topPadding, bool active = false) => new(content)
    {
        Header = new PanelHeader($"[bold {Neon}] {Markup.Escape(title)} [/]"),
        Border = BoxBorder.Rounded,
        BorderStyle = new Style(Color.FromHex(active ? Neon : Deep)),
        Padding = new Padding(sidePadding, topPadding),
        Expand = true,
    };

    public static Markup KeyHints(params (string Key, string What)[] hints) =>
        new($"[{Dim}]  {string.Join("   ", hints.Select(hint => Markup.Escape($"{hint.Key} {hint.What}")))}[/]");

    // Line with the path to the current screen: first part bold Neon, last part bold Ice.
    public static Rule Breadcrumb(params string[] parts)
    {
        var styled = parts.Select((part, i) =>
        {
            var style = i == 0 ? $"bold {Neon}" : i == parts.Length - 1 ? $"bold {Ice}" : White;
            return $"[{style}]{Markup.Escape(part)}[/]";
        });
        return new Rule(string.Join($" [{Dim}]›[/] ", styled)) { Style = new Style(Color.FromHex(Deep)), Justification = Justify.Left };
    }

    // Table with a line under the header, for the numbers.
    public static Table SimpleTable() => new() { Border = TableBorder.Simple, BorderStyle = new Style(Color.FromHex(Deep)) };
}
