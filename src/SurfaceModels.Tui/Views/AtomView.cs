using Spectre.Console;
using Spectre.Console.Rendering;

namespace SurfaceModels.Tui.Views;

// Prints a pixel grid from AtomRaster; every character holds two pixels, one above the other.
public sealed class AtomView(Color?[,] pixels) : Renderable
{
    protected override Measurement Measure(RenderOptions options, int maxWidth)
    {
        var width = Math.Min(pixels.GetLength(1), maxWidth);
        return new Measurement(width, width);
    }

    protected override IEnumerable<Segment> Render(RenderOptions options, int maxWidth)
    {
        var width = Math.Min(pixels.GetLength(1), maxWidth);
        for (var row = 0; row < pixels.GetLength(0); row += 2)
        {
            for (var column = 0; column < width; column++)
            {
                var upper = pixels[row, column];
                var lower = row + 1 < pixels.GetLength(0) ? pixels[row + 1, column] : null;
                yield return upper is null && lower is null
                    ? new Segment(" ")
                    : new Segment("▀", new Style(upper ?? Theme.PixelBackground, lower ?? Theme.PixelBackground));
            }
            yield return Segment.LineBreak;
        }
    }
}
