using YamlDotNet.Serialization;

namespace SurfaceModels.Core.Recipes;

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

    /// <summary>Lattice constant behind the table, in Å.</summary>
    public double A0 { get; set; }
}

/// <summary>Cell vectors in surface units a = a0/sqrt(2).</summary>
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

    /// <summary>The rows as written in the yaml, one string per value.</summary>
    [YamlMember(Alias = "rows")]
    public List<List<string>> RawRows { get; set; } = [];

    /// <summary>The rows matched to <see cref="Columns"/>; parsed on first use.</summary>
    [YamlIgnore]
    public IReadOnlyList<TableRow> Rows => _rows ??= TableRow.ParseAll(Columns, RawRows);
}

/// <summary>A value that was changed from the printed table.</summary>
public class Fix
{
    public string Label { get; set; } = "";
    public string Field { get; set; } = "";
    public double Printed { get; set; }
    public double Used { get; set; }
    public string? Note { get; set; }
}

public class BulkInfo
{
    /// <summary>Layer whose empty sites are filled with ideal positions; null = none.</summary>
    public int? CompleteLayer { get; set; }
    public bool IdealBelow { get; set; }
}

/// <summary>Start values for the TUI.</summary>
public class Defaults
{
    public int TotalLayers { get; set; }
    public int MinLayers { get; set; }
    public double Vacuum { get; set; }
    public List<string> Formats { get; set => field = value ?? []; } = [];
}

/// <summary>Published distances as [label, label, value in Å]; kept as text until the validation add-on uses them.</summary>
public class ValidationBlock
{
    public List<List<string>> Bonds { get; set => field = value ?? []; } = [];
    public List<List<string>> Heights { get; set => field = value ?? []; } = [];
}
