using System.Globalization;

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
    public ValidationBlock Validation { get; set => field = value ?? new(); } = new();

    // Throws a ModelException that names the field at the first failed check.
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Id))
            throw new ModelException("id: must not be empty");
        if (!double.IsFinite(Crystal.A0) || Crystal.A0 <= 0)
            throw new ModelException($"crystal.a0: must be a positive number, got {Crystal.A0}");
        ValidateCrystal();
        if (Cell.A1.Length != 2 || Cell.A2.Length != 2)
            throw new ModelException("cell: a1 and a2 must have two values each");
        if (!Readers.Contains(Coordinates.Reader))
            throw new ModelException($"coordinates.reader: must be one of {string.Join(" | ", Readers)}, got '{Coordinates.Reader}'");

        if (Coordinates.RawRows.Count == 0)
            throw new ModelException("coordinates.rows: needs at least one row");
        var rows = Coordinates.Rows; // parsing checks the number and type of the values
        for (var i = 0; i < Fixes.Count; i++)
        {
            var fix = Fixes[i];
            var row = rows.FirstOrDefault(row => row.Label == fix.Label)
                ?? throw new ModelException($"fixes[{i + 1}].label: no row is labelled '{fix.Label}'");
            if (fix.Field is not ("x" or "y" or "z") && !row.Extra.ContainsKey(fix.Field))
                throw new ModelException($"fixes[{i + 1}].field: must be x, y, z or a number column, got '{fix.Field}'");
            if (!double.IsFinite(fix.Used))
                throw new ModelException($"fixes[{i + 1}].used: must be a number");
        }
        ValidateBulk(rows);
        ValidateValidation();
    }

    private void ValidateCrystal()
    {
        if (Crystal.Structure is not ("zincblende" or "diamond"))
            throw new ModelException($"crystal.structure: must be zincblende or diamond, got '{Crystal.Structure}'");
        if (Crystal.Surface is not ("001" or "111"))
            throw new ModelException($"crystal.surface: must be 001 or 111, got '{Crystal.Surface}'");
        var elements = string.Join(", ", Crystal.Elements);
        if (Crystal.Structure == "zincblende" && (Crystal.Elements.Count != 2 || Crystal.Elements.Distinct().Count() != 2))
            throw new ModelException($"crystal.elements: zincblende needs exactly 2 different elements, got [{elements}]");
        if (Crystal.Structure == "diamond" && Crystal.Elements.Count != 1)
            throw new ModelException($"crystal.elements: diamond needs exactly 1 element, got [{elements}]");
    }

    private void ValidateValidation()
    {
        if (!double.IsFinite(Validation.Tolerance) || Validation.Tolerance <= 0)
            throw new ModelException($"validation.tolerance: must be a positive number, got {Validation.Tolerance}");
        for (var i = 0; i < Validation.Bonds.Count; i++)
        {
            var (field, bond) = ($"validation.bonds[{i + 1}]", Validation.Bonds[i]);
            if (bond is not { Count: 3 or 4 })
                throw new ModelException($"{field}: has {bond?.Count ?? 0} items, expected 3 or 4");
            ValidateDistance(field, bond[2]);
            if (bond.Count == 4 && bond[3] is not ("x" or "y"))
                throw new ModelException($"{field}: the 4th item must be x or y, got '{bond[3]}'");
        }
        for (var i = 0; i < Validation.Heights.Count; i++)
        {
            var (field, height) = ($"validation.heights[{i + 1}]", Validation.Heights[i]);
            if (height is not { Count: 3 })
                throw new ModelException($"{field}: has {height?.Count ?? 0} items, expected 3");
            ValidateDistance(field, height[2]);
        }
    }

    private static void ValidateDistance(string field, string text)
    {
        if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) || !double.IsFinite(value))
            throw new ModelException($"{field}: the 3rd item must be a number with a decimal point, got '{text}'");
    }

    private void ValidateBulk(IReadOnlyList<TableRow> rows)
    {
        if (Bulk.ReferenceOffset.Length != 2 || !Bulk.ReferenceOffset.All(double.IsFinite))
            throw new ModelException("bulk.reference_offset: must have two numbers");
        if (!double.IsFinite(Bulk.ReferenceZ))
            throw new ModelException("bulk.reference_z: must be a number");
        if (Bulk.ReferenceLayer is null)
        {
            if (Bulk.CompleteReferenceLayer || Bulk.IdealBelow)
                throw new ModelException("bulk.reference_layer: is needed for complete_reference_layer and ideal_below");
            return;
        }

        var layer = Bulk.ReferenceLayer.Value;
        if (layer < 1)
            throw new ModelException($"bulk.reference_layer: must be 1 or more, got {layer}");
        // The ideal sites take the element of the tabulated atoms of that layer
        var elements = rows.Where(row => row.Layer == layer).Select(row => row.Element).Distinct().ToList();
        if (elements.Count != 1)
        {
            throw new ModelException(elements.Count == 0
                ? $"bulk.reference_layer: no row is in layer {layer}"
                : $"bulk.reference_layer: layer {layer} has more than one element ({string.Join(", ", elements)})");
        }
        if (Bulk.IdealBelow && !Crystal.Elements.Contains(elements[0]))
            throw new ModelException($"crystal.elements: must contain {elements[0]}, the element of layer {layer}");
    }
}
