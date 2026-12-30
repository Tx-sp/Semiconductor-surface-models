using SurfaceModels.Core.Structures;

namespace SurfaceModels.Core.Building;

// An atom before the units are applied: X and Y in fractions of the cell, Z in units of a0 (up).
public sealed record FractionalAtom(string Element, int Layer, double X, double Y, double Z)
{
    // Label of the table row, with one prime per symmetry op that made the copy; "" for ideal atoms.
    public string Label { get; init; } = "";

    // Row of the model table counted from 1; 0 = not from the table.
    public int TableRow { get; init; }

    public Origin Origin { get; init; } = Origin.IdealBulk;
}
