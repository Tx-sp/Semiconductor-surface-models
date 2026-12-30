namespace SurfaceModels.Core.Structures;

// How an atom got into the structure.
public enum Origin
{
    Table,
    Symmetry,
    IdealBulk,
    Inferred,
}

public record Atom
{
    public required string Element { get; init; }

    // Cartesian position in Å.
    public required Vec3 Position { get; init; }

    // Layer number from the top; written as the ASE tag.
    public int Layer { get; init; }

    // Label in the published table, "" for ideal atoms.
    public string SourceLabel { get; init; } = "";

    // Row of the model table counted from 1; 0 = not from the table.
    public int TableRow { get; init; }

    public required Origin Origin { get; init; }
}
