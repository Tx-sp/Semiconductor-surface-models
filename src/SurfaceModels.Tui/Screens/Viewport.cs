using Spectre.Console;
using Spectre.Console.Rendering;

namespace SurfaceModels.Tui.Screens;

// Redraws a screen. A body taller than the window is cut and can be scrolled; the footer stays visible.
public sealed class Viewport
{
    private int _offset;
    private int _lastOffset;
    private int _page = 1;

    // The visible width: the buffer of an old console window can be wider than the window.
    public static int Width => Console.IsOutputRedirected
        ? AnsiConsole.Profile.Width
        : Math.Min(AnsiConsole.Profile.Width, Console.WindowWidth);

    // body: Everything above the footer.
    // footer: Lines that are always shown, such as the key hints.
    // keepVisible: Body line to scroll to, e.g. the selected list entry.
    // showEnd: Scroll down to the last line first, as far as keepVisible allows.
    public void Draw(IRenderable body, IRenderable footer, int? keepVisible = null, bool showEnd = false)
    {
        var bodyLines = ToLines(body, Width);
        var footerLines = ToLines(footer, Width);
        // One line stays free for the cursor, one for the scroll hint
        _page = Math.Max(1, AnsiConsole.Profile.Height - footerLines.Count - 2);
        _lastOffset = Math.Max(0, bodyLines.Count - _page);
        if (showEnd)
            _offset = _lastOffset;
        if (keepVisible is { } line)
            _offset = Math.Clamp(_offset, line - _page + 1, line);
        _offset = Math.Clamp(_offset, 0, _lastOffset);

        AnsiConsole.Clear();
        AnsiConsole.Write(new LineBlock(bodyLines.Skip(_offset).Take(_page)));
        if (_lastOffset > 0)
        {
            var last = Math.Min(_offset + _page, bodyLines.Count);
            AnsiConsole.MarkupLine($"[{Theme.Dim}]PgUp/PgDn scroll   lines {_offset + 1}-{last} of {bodyLines.Count}[/]");
        }
        AnsiConsole.Write(new LineBlock(footerLines));
    }

    // Handles the scroll keys; false = some other key.
    public bool Scroll(ConsoleKey key)
    {
        var step = Math.Max(1, _page / 2);
        switch (key)
        {
            case ConsoleKey.PageUp: _offset = Math.Max(0, _offset - step); return true;
            case ConsoleKey.PageDown: _offset = Math.Min(_lastOffset, _offset + step); return true;
            case ConsoleKey.Home: _offset = 0; return true;
            case ConsoleKey.End: _offset = _lastOffset; return true;
            default: return false;
        }
    }

    // Number of the first line with this background colour, e.g. the selected row; null if there is none.
    public static int? LineWith(IRenderable content, int width, Color background)
    {
        var line = ToLines(content, width).FindIndex(line => line.Any(segment => segment.Style.Background == background));
        return line < 0 ? null : line;
    }

    private static List<SegmentLine> ToLines(IRenderable content, int width)
    {
        var options = RenderOptions.Create(AnsiConsole.Console, AnsiConsole.Profile.Capabilities);
        return Segment.SplitLines(content.Render(options, width));
    }

    private sealed class LineBlock(IEnumerable<SegmentLine> lines) : Renderable
    {
        protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth) =>
            lines.SelectMany(line => line.Append(Segment.LineBreak));
    }
}
