using YamlDotNet.Serialization;

namespace SurfaceModels.Core.Models;

public class SourceInfo
{
    public string Citation { get; set; } = "";
    public string? Doi { get; set; }
    public string? Table { get; set; }
    public string? Method { get; set; }
}

public class CrystalInfo
{
    public string Structure { get; set; } = "";
    public List<string> Elements { get; set; } = [];
    public string Surface { get; set; } = "";

    // Lattice constant behind the table, in Å.
    public double A0 { get; set; }
}

// Cell vectors in surface units a = a0/sqrt(2).
public class CellInfo
{
    public double[] A1 { get; set; } = [];
    public double[] A2 { get; set; } = [];
}

public class CoordinateBlock
{
    private IReadOnlyList<TableRow>? _rows;

    public string Reader { get; set; } = "";
    public string XyUnits { get; set; } = "";
    public string ZUnits { get; set; } = "";
    public string ZDirection { get; set; } = "";
    public List<string> Columns { get; set; } = [];

    // The rows as written in the yaml, one string per value.
    [YamlMember(Alias = "rows")]
    public List<List<string>> RawRows { get; set; } = [];

    // The rows matched to Columns; parsed on first use.
    [YamlIgnore]
    public IReadOnlyList<TableRow> Rows => _rows ??= TableRow.ParseAll(Columns, RawRows);
}

// A value that was changed from the printed table.
public class Fix
{
    public string Label { get; set; } = "";
    public string Field { get; set; } = "";
    public double Printed { get; set; }
    public double Used { get; set; }
    public string? Note { get; set; }
}

// How the ideal crystal continues below the table.
public class BulkInfo
{
    // Layer whose ideal sites define the stacking; null = no ideal bulk at all.
    public int? ReferenceLayer { get; set; }

    // Lateral offset of the reference layer's ideal sites, in units of a = a0/sqrt(2).
    public double[] ReferenceOffset { get; set => field = value ?? []; } = [0, 0];

    // Height of the reference layer, in the z units of the coordinates.
    public double ReferenceZ { get; set; }

    // Fill the ideal sites of the reference layer that have no tabulated atom.
    public bool CompleteReferenceLayer { get; set; }

    // Add ideal layers below the reference layer down to the total number of layers.
    public bool IdealBelow { get; set; }
}

// Start values for the TUI.
public class Defaults
{
    public int TotalLayers { get; set; }
    public int MinLayers { get; set; }
    public double Vacuum { get; set; }
    public List<string> Formats { get; set => field = value ?? []; } = [];
}

// Published distances as [label, label, value in Å], kept as text. A bond may have a 4th item, x or y:
// only pairs along that direction count.
public class ValidationBlock
{
    // Table of the paper with the distances, e.g. "Table II"
    public string? Table { get; set; }

    // Largest difference in Å that still counts as agreement
    public double Tolerance { get; set; } = 0.01;

    public List<List<string>> Bonds { get; set => field = value ?? []; } = [];
    public List<List<string>> Heights { get; set => field = value ?? []; } = [];
}
