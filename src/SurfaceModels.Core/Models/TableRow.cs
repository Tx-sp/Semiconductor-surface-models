using System.Globalization;

namespace SurfaceModels.Core.Models;

// One atom of the published table, in the units of the model.
public record TableRow(string Label, string Element, int Layer, double X, double Y, double Z)
{
    private static readonly string[] Required = ["element", "layer", "x", "y", "z"];

    // Values of the columns that are not standard, e.g. mirror_x.
    public Dictionary<string, double> Extra { get; init; } = [];

    // Matches the raw values to the columns. Row numbers in messages start at 1.
    public static IReadOnlyList<TableRow> ParseAll(IReadOnlyList<string> columns, IReadOnlyList<List<string>> rawRows)
    {
        foreach (var name in Required)
        {
            if (!columns.Contains(name))
                throw new ModelException($"coordinates.columns: missing column '{name}'");
        }
        if (columns.Distinct().Count() != columns.Count)
            throw new ModelException("coordinates.columns: a column is listed twice");

        return rawRows.Select((values, i) => Parse(columns, values, i + 1)).ToList();
    }

    private static TableRow Parse(IReadOnlyList<string> columns, List<string>? values, int number)
    {
        var field = $"coordinates.rows[{number}]";
        if (values is null || values.Count != columns.Count)
        {
            throw new ModelException($"{field}: has {values?.Count ?? 0} values, "
                + $"expected {columns.Count} ({string.Join(", ", columns)})");
        }

        var cells = columns.Zip(values).ToDictionary(pair => pair.First, pair => pair.Second);
        var element = Text("element");
        return new TableRow(
            cells.ContainsKey("label") ? Text("label") : $"{element}{number}",
            element, Integer("layer"), Number("x"), Number("y"), Number("z"))
        {
            Extra = columns.Where(name => name != "label" && !Required.Contains(name))
                .ToDictionary(name => name, Number),
        };

        string Text(string name) => string.IsNullOrWhiteSpace(cells[name])
            ? throw new ModelException($"{field}.{name}: is empty")
            : cells[name];

        int Integer(string name) =>
            int.TryParse(cells[name], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new ModelException($"{field}.{name}: '{cells[name]}' is not a whole number");

        double Number(string name) =>
            double.TryParse(cells[name], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
                ? value
                : throw new ModelException($"{field}.{name}: '{cells[name]}' is not a number");
    }
}
