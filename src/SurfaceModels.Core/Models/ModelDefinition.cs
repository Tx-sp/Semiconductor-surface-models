namespace SurfaceModels.Core.Models;

// One surface model, as written in a file under models/.
public class ModelDefinition
{
    private static readonly string[] Readers = ["fractional", "cartesian", "ideal_displacement"];

    public string Id { get; set; } = "";
    public string Material { get; set; } = "";
    public string SurfaceName { get; set; } = "";
    public string Reconstruction { get; set; } = "";
    public string? Variant { get; set; }
    public string Name { get; set; } = "";
    public SourceInfo Source { get; set; } = new();
    public CrystalInfo Crystal { get; set; } = new();
    public CellInfo Cell { get; set; } = new();
    public CoordinateBlock Coordinates { get; set; } = new();

    // Optional blocks: an empty block in the yaml arrives as null and becomes the default
    public List<Fix> Fixes { get; set => field = value ?? []; } = [];
    public SymmetryBlock Symmetry { get; set => field = value ?? new(); } = new();
    public BulkInfo Bulk { get; set => field = value ?? new(); } = new();
    public Defaults Defaults { get; set => field = value ?? new(); } = new();
    public Dictionary<string, string> Labels { get; set => field = value ?? []; } = [];
    public ValidationBlock Validation { get; set => field = value ?? new(); } = new();

    // Throws a ModelException that names the field at the first failed check.
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id))
            throw new ModelException("id: must not be empty");
        if (!double.IsFinite(Crystal.A0) || Crystal.A0 <= 0)
            throw new ModelException($"crystal.a0: must be a positive number, got {Crystal.A0}");
        if (Cell.A1.Length != 2 || Cell.A2.Length != 2)
            throw new ModelException("cell: a1 and a2 must have two values each");
        if (!Readers.Contains(Coordinates.Reader))
            throw new ModelException($"coordinates.reader: must be one of {string.Join(" | ", Readers)}, got '{Coordinates.Reader}'");

        var rows = Coordinates.Rows; // parsing checks the number and type of the values
        for (var i = 0; i < Fixes.Count; i++)
        {
            if (rows.All(row => row.Label != Fixes[i].Label))
                throw new ModelException($"fixes[{i + 1}].label: no row is labelled '{Fixes[i].Label}'");
        }
    }
}
