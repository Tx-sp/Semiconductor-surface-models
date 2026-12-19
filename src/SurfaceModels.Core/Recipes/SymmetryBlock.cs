using System.Globalization;

namespace SurfaceModels.Core.Recipes;

public class SymmetryBlock
{
    /// <summary>Plane group named in the paper; only a tag, the ops do the work.</summary>
    public string? PlaneGroup { get; set; }
    public List<SymmetryOp> Ops { get; set => field = value ?? []; } = [];
}

/// <summary>One operation; only the property for its kind is set.</summary>
public class SymmetryOp
{
    public MirrorOp? Mirror { get; set; }
    public double[]? Centering { get; set; }
    public int? Rotation { get; set; }
}

public class MirrorOp
{
    private const string ColumnPrefix = "column ";

    public string Axis { get; set; } = "";

    /// <summary>A number, or "column NAME" to read the value from each row.</summary>
    public string At { get; set; } = "";

    /// <summary>Mirror position for one row.</summary>
    public double AtFor(TableRow row)
    {
        if (At.StartsWith(ColumnPrefix, StringComparison.Ordinal))
        {
            var column = At[ColumnPrefix.Length..].Trim();
            return row.Extra.TryGetValue(column, out var value)
                ? value
                : throw new RecipeException($"symmetry.ops mirror.at: row '{row.Label}' has no extra column '{column}'");
        }
        return double.TryParse(At, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
            ? number
            : throw new RecipeException($"symmetry.ops mirror.at: expected a number or 'column NAME', got '{At}'");
    }
}
