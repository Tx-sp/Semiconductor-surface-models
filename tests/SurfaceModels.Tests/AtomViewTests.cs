using Spectre.Console;
using SurfaceModels.Core.Structures;
using SurfaceModels.Tui;
using SurfaceModels.Tui.Views;

namespace SurfaceModels.Tests;

public class AtomViewTests
{
    private const int SpriteSize = 2 * AtomRaster.Radius + 1;

    private static Structure Cell(params Atom[] atoms) => new()
    {
        Atoms = [.. atoms],
        Cell = [new Vec3(8, 0, 0), new Vec3(0, 16, 0), new Vec3(0, 0, 20)],
    };

    private static Atom MakeAtom(double x, double y, double z = 0, int layer = 1, string element = "As") =>
        new() { Element = element, Position = new Vec3(x, y, z), Layer = layer, Origin = Origin.Table };

    // Coloured pixels with their position relative to the top left of the drawing.
    private static List<(int Row, int Column, Color Color)> Pattern(Color?[,] grid)
    {
        var pixels = new List<(int Row, int Column, Color Color)>();
        for (var row = 0; row < grid.GetLength(0); row++)
        {
            for (var column = 0; column < grid.GetLength(1); column++)
            {
                if (grid[row, column] is { } color)
                    pixels.Add((row, column, color));
            }
        }
        var (top, left) = (pixels.Min(p => p.Row), pixels.Min(p => p.Column));
        return pixels.Select(p => (p.Row - top, p.Column - left, p.Color)).ToList();
    }

    [Theory]
    [InlineData(2.05, 3.11)]
    [InlineData(3.333, 7.777)]
    [InlineData(5.079, 12.001)]
    public void AtomsAtDifferentSubPixelPositions_LookTheSame(double x, double y)
    {
        var expected = Pattern(AtomRaster.TopView(Cell(MakeAtom(2, 3))));

        Assert.Equal(expected, Pattern(AtomRaster.TopView(Cell(MakeAtom(x, y)))));
        Assert.Equal(expected, Pattern(AtomRaster.SideView(Cell(MakeAtom(x, 2, y)), 0)));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(8, 16)]
    [InlineData(0, 16)]
    [InlineData(8.4, -0.5)] // a little outside the cell
    public void AtomOnTheCellEdge_IsNotCut(double x, double y)
    {
        var inside = Pattern(AtomRaster.TopView(Cell(MakeAtom(4, 8))));
        var edge = Pattern(AtomRaster.TopView(Cell(MakeAtom(x, y))));

        Assert.Equal(inside, edge);
        Assert.Equal(SpriteSize, edge.Max(p => p.Row) + 1);
        Assert.Equal(SpriteSize, edge.Max(p => p.Column) + 1);
    }

    [Fact]
    public void TopView_HigherAtomWinsAndDeeperLayersAreDarker()
    {
        var single = Pattern(AtomRaster.TopView(Cell(MakeAtom(4, 8))));
        var both = Pattern(AtomRaster.TopView(Cell(MakeAtom(4, 8, 2), MakeAtom(4, 8, 1, 2, "Ga"))));
        var deep = Pattern(AtomRaster.TopView(Cell(MakeAtom(4, 8, 0, 3))));

        Assert.Equal(single, both);
        Assert.Equal(single.Max(p => p.Color.B) / 2.0, deep.Max(p => p.Color.B), 1.0);
    }

    [Fact]
    public void TopView_HasYUp()
    {
        var grid = AtomRaster.TopView(Cell(MakeAtom(4, 16)));

        Assert.NotNull(grid[AtomRaster.Radius + 1, grid.GetLength(1) / 2]);
    }

    [Fact]
    public void SideView_ShowsOneSliceWithTheNearerAtomInFront()
    {
        var structure = Cell(MakeAtom(4, 2), MakeAtom(4, 3, element: "Ga"), MakeAtom(1, 5.6), MakeAtom(2, 2, 0, 4));

        Assert.Equal((1.5, 5.5), AtomRaster.SliceRange(0));
        Assert.Equal(Pattern(AtomRaster.SideView(Cell(MakeAtom(4, 2)), 0)), Pattern(AtomRaster.SideView(structure, 0)));
    }

    [Theory]
    [InlineData(0, 3)] // before the first slice: shown as its copy in the next cell
    [InlineData(1.49, 3)]
    [InlineData(1.5, 0)]
    [InlineData(5.5, 1)]
    [InlineData(15.9, 3)]
    public void SideView_EveryAtomIsInExactlyOneSlice(double y, int expected)
    {
        var structure = Cell(MakeAtom(4, y));

        var slices = Enumerable.Range(0, AtomRaster.SliceCount(structure))
            .Where(slice => AtomRaster.SideView(structure, slice).Cast<Color?>().Any(pixel => pixel is not null));

        Assert.Equal([expected], slices);
    }

    [Fact]
    public void FitResolution_KeepsTheViewInsideTheLimit()
    {
        var structure = Cell(MakeAtom(4, 8));

        Assert.Equal(AtomRaster.DefaultResolution, AtomRaster.FitResolution(structure, 200));
        Assert.True(AtomRaster.PixelWidth(structure, AtomRaster.FitResolution(structure, 40)) <= 40);
    }
}
