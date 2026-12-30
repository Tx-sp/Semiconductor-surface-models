using Spectre.Console;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui.Views;

// Draws atoms into a grid of square pixels [row, column]; null = empty. No console output here.
public static class AtomRaster
{
    // Atom radius in pixels
    public const int Radius = 4;

    // Å per pixel
    public const double DefaultResolution = 0.16;

    // Thickness of one side view slice in Å
    public const double SliceWidth = 4.0;

    // Empty pixels around the cell, so that atoms on the edge are not cut
    private const int Margin = Radius + 1;

    private const int DeepestLayer = 3;
    private const double FirstSliceStart = 1.5;

    // Brightness of the pixels of every atom; negative = outside the disc
    private static readonly double[,] Sprite = MakeSprite();

    private readonly record struct Span(double Min, double Max);

    // Layers 1-3 from above: x right, y up, higher atoms on top, deeper layers darker.
    public static Color?[,] TopView(Structure structure, double resolution = DefaultResolution)
    {
        var atoms = VisibleAtoms(structure).ToList();
        var (x, y) = (XSpan(structure), YSpan(structure));
        var canvas = new Canvas(x, y, resolution);
        foreach (var atom in atoms)
        {
            var brightness = atom.Layer switch { 1 => 1.0, 2 => 0.75, _ => 0.5 };
            canvas.Stamp(atom.Position.X, atom.Position.Y, Scale(Theme.ElementColor(atom.Element), brightness), atom.Position.Z);
        }
        return canvas.Pixels;
    }

    // One slice of layers 1-3 seen along +y: x right, z up, atoms nearer the viewer in front.
    public static Color?[,] SideView(Structure structure, int slice, double resolution = DefaultResolution)
    {
        // Height of all slices together, so that the view does not jump while stepping
        var z = Extent(VisibleAtoms(structure).Select(atom => atom.Position.Z));
        var canvas = new Canvas(XSpan(structure), z, resolution);
        var from = SliceRange(slice).From;
        foreach (var atom in VisibleAtoms(structure))
        {
            var depth = DepthInSlice(structure, atom, from);
            if (depth < SliceWidth)
                canvas.Stamp(atom.Position.X, atom.Position.Z, Theme.ElementColor(atom.Element), -depth);
        }
        return canvas.Pixels;
    }

    // Width in pixels of both views.
    public static int PixelWidth(Structure structure, double resolution = DefaultResolution) => Size(XSpan(structure), resolution);

    // The default resolution, or a coarser one when the views would be wider than the limit.
    public static double FitResolution(Structure structure, int maxPixels)
    {
        var x = XSpan(structure);
        var pixels = Math.Max(1, maxPixels - 2 * Margin - 1);
        return Math.Max(DefaultResolution, (x.Max - x.Min) / pixels);
    }

    // Number of slices that cover the cell.
    public static int SliceCount(Structure structure) =>
        Math.Max(1, (int)Math.Ceiling(Math.Abs(structure.Cell[1].Y) / SliceWidth - 1e-6));

    // y range of a slice in Å. The last one can reach over the cell edge, where the next cell starts.
    public static (double From, double To) SliceRange(int slice)
    {
        var from = FirstSliceStart + slice * SliceWidth;
        return (from, from + SliceWidth);
    }

    // Distance from the front of the slice, with the periodic copy of the atom when it lies before the slice.
    private static double DepthInSlice(Structure structure, Atom atom, double from)
    {
        var depth = atom.Position.Y - from;
        var cell = Math.Abs(structure.Cell[1].Y);
        return cell > 0 ? depth - Math.Floor(depth / cell) * cell : Math.Abs(depth);
    }

    private static IEnumerable<Atom> VisibleAtoms(Structure structure) =>
        structure.Atoms.Where(atom => atom.Layer is >= 1 and <= DeepestLayer);

    private static Vec3[] Corners(Structure structure) =>
        [default, structure.Cell[0], structure.Cell[1], structure.Cell[0] + structure.Cell[1]];

    // The cell, and atoms that lie a little outside it
    private static Span XSpan(Structure structure) =>
        Extent([.. Corners(structure).Select(corner => corner.X), .. VisibleAtoms(structure).Select(atom => atom.Position.X)]);

    private static Span YSpan(Structure structure) =>
        Extent([.. Corners(structure).Select(corner => corner.Y), .. VisibleAtoms(structure).Select(atom => atom.Position.Y)]);

    private static Span Extent(IEnumerable<double> values)
    {
        var list = values.DefaultIfEmpty(0).ToList();
        return new Span(list.Min(), list.Max());
    }

    private static int Size(Span span, double resolution) =>
        (int)Math.Ceiling((span.Max - span.Min + 2 * Margin * resolution) / resolution);

    private static double[,] MakeSprite()
    {
        const int size = 2 * Radius + 1;
        var sprite = new double[size, size];
        for (var i = 0; i < size; i++)
        {
            for (var j = 0; j < size; j++)
            {
                double dx = i - Radius, dy = j - Radius, distance = Math.Sqrt(dx * dx + dy * dy);
                // Darker towards the edge, with a little light from the top left
                sprite[i, j] = distance <= Radius + 0.3
                    ? 1 - 0.45 * distance / (Radius + 0.3) + (dx + dy < -Radius ? 0.1 : 0)
                    : -1;
            }
        }
        return sprite;
    }

    private static Color Scale(Color color, double factor)
    {
        return new Color(Channel(color.R), Channel(color.G), Channel(color.B));

        byte Channel(byte value) => (byte)Math.Min(255, value * factor);
    }

    // Pixel grid that remembers for every pixel how near its atom is.
    private sealed class Canvas
    {
        private readonly Span _horizontal;
        private readonly Span _vertical;
        private readonly double _resolution;
        private readonly double[,] _nearness;

        public Canvas(Span horizontal, Span vertical, double resolution)
        {
            (_horizontal, _vertical, _resolution) = (horizontal, vertical, resolution);
            var rows = Size(vertical, resolution);
            rows += rows % 2; // two pixels per character
            Pixels = new Color?[rows, Size(horizontal, resolution)];
            _nearness = new double[rows, Pixels.GetLength(1)];
            for (var row = 0; row < rows; row++)
            {
                for (var column = 0; column < Pixels.GetLength(1); column++)
                    _nearness[row, column] = double.MinValue;
            }
        }

        public Color?[,] Pixels { get; }

        // Copies the sprite to the nearest pixel; a pixel is kept when a nearer atom is already there.
        public void Stamp(double right, double up, Color color, double nearness)
        {
            var margin = Margin * _resolution;
            var centreColumn = (int)Math.Round((right - _horizontal.Min + margin) / _resolution);
            var centreRow = (int)Math.Round((_vertical.Max + margin - up) / _resolution);
            for (var i = 0; i <= 2 * Radius; i++)
            {
                for (var j = 0; j <= 2 * Radius; j++)
                {
                    var (row, column) = (centreRow + j - Radius, centreColumn + i - Radius);
                    if (Sprite[i, j] < 0 || row < 0 || column < 0
                        || row >= Pixels.GetLength(0) || column >= Pixels.GetLength(1)
                        || nearness <= _nearness[row, column])
                    {
                        continue;
                    }
                    _nearness[row, column] = nearness;
                    Pixels[row, column] = Scale(color, Sprite[i, j]);
                }
            }
        }
    }
}
