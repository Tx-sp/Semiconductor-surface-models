namespace SurfaceModels.Core.Model;

/// <summary>How an atom got into the structure.</summary>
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

    /// <summary>Cartesian position in Å.</summary>
    public required Vec3 Position { get; init; }

    /// <summary>Layer number from the top; written as the ASE tag.</summary>
    public int Layer { get; init; }

    /// <summary>Label in the published table, "" for ideal atoms.</summary>
    public string SourceLabel { get; init; } = "";

    /// <summary>Row of the recipe table counted from 1; 0 = not from the table.</summary>
    public int TableRow { get; init; }

    public required Origin Origin { get; init; }
}
