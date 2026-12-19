using System.Globalization;

namespace SurfaceModels.Core.Recipes;

/// <summary>One atom of the published table, in the units of the recipe.</summary>
public record TableRow(string Label, string Element, int Layer, double X, double Y, double Z)
{
    private static readonly string[] Required = ["element", "layer", "x", "y", "z"];

    /// <summary>Values of the columns that are not standard, e.g. mirror_x.</summary>
    public Dictionary<string, double> Extra { get; init; } = [];

    /// <summary>Matches the raw values to the columns. Row numbers in messages start at 1.</summary>
    public static IReadOnlyList<TableRow> ParseAll(IReadOnlyList<string> columns, IReadOnlyList<List<string>> rawRows)
    {
        foreach (var name in Required)
        {
            if (!columns.Contains(name))
                throw new RecipeException($"coordinates.columns: missing column '{name}'");
        }
        if (columns.Distinct().Count() != columns.Count)
            throw new RecipeException("coordinates.columns: a column is listed twice");

        return rawRows.Select((values, i) => Parse(columns, values, i + 1)).ToList();
    }

    private static TableRow Parse(IReadOnlyList<string> columns, List<string>? values, int number)
    {
        var field = $"coordinates.rows[{number}]";
        if (values is null || values.Count != columns.Count)
        {
            throw new RecipeException($"{field}: has {values?.Count ?? 0} values, "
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
            ? throw new RecipeException($"{field}.{name}: is empty")
            : cells[name];

        int Integer(string name) =>
            int.TryParse(cells[name], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new RecipeException($"{field}.{name}: '{cells[name]}' is not a whole number");

        double Number(string name) =>
            double.TryParse(cells[name], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
                ? value
                : throw new RecipeException($"{field}.{name}: '{cells[name]}' is not a number");
    }
}
