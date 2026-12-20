using System.Globalization;
using Spectre.Console;
using SurfaceModels.Core.Model;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tui.Screens;

// The text parts of the build screen.
public static class BuildPanels
{
    public static Panel Model(ModelDefinition model)
    {
        var (a1, a2) = (Length(model.Cell.A1), Length(model.Cell.A2));
        var unit = model.Crystal.A0 / Math.Sqrt(2);
        var table = string.Join(" · ", new[] { model.Source.Table, model.Source.Method }.Where(text => !string.IsNullOrWhiteSpace(text)));

        var grid = LabelGrid();
        Add(grid, "Source", White(model.Source.Citation));
        Add(grid, "DOI", model.Source.Doi is { } doi ? $"[underline {Theme.Ice}]{Markup.Escape(doi)}[/]" : White("-"));
        Add(grid, "Table", White(table == "" ? "-" : table));
        Add(grid, "Cell", White(Format($"{a1:0.###} × {a2:0.###} of a0/√2  ({a1 * unit:F3} × {a2 * unit:F3} Å)")));
        Add(grid, "Fixes", Fixes(model.Fixes));
        return Theme.Panel(grid, "MODEL", 2, 1);
    }

    public static Panel Settings(ModelDefinition model, BuildSettings settings, int selected)
    {
        (string Label, string Value, string Hint)[] rows =
        [
            ("A0", Format($"{settings.A0:0.0###}"), Format($"Å   source {model.Crystal.A0:0.0###}")),
            ("Layers", Format($"{settings.Layers}"), Format($"min {settings.MinLayers}")),
            ("Vacuum", Format($"{settings.Vacuum:0.0##}"), "Å each side"),
            ("Format", string.Join(", ", settings.Formats), ""),
        ];

        var table = Theme.SimpleTable().HideHeaders()
            .AddColumn("").AddColumn(new TableColumn("").RightAligned()).AddColumn("");
        for (var i = 0; i < rows.Length; i++)
        {
            var value = Markup.Escape(rows[i].Value);
            table.AddRow(White(rows[i].Label),
                i == selected ? $"[bold {Theme.Highlight}] {value} [/]" : $"[bold {Theme.Ice}]{value}[/]",
                Dim(rows[i].Hint));
        }
        return Theme.Panel(table, "SETTINGS", 1, 0, active: true);
    }

    public static Grid Summary(ModelDefinition model, Structure structure, double vacuum)
    {
        var (a, b) = (structure.Cell[0], structure.Cell[1]);
        var area = Math.Abs(a.X * b.Y - a.Y * b.X);
        var thickness = structure.Atoms.Max(atom => atom.Position.Z) - structure.Atoms.Min(atom => atom.Position.Z);

        var grid = LabelGrid();
        Add(grid, "formula", White($"{Formula(model, structure)}  ·  {structure.Atoms.Count} atoms"));
        Add(grid, "cell", White(Format($"{Length([a.X, a.Y]):F3} × {Length([b.X, b.Y]):F3} Å   ({area:F1} Å²)")));
        Add(grid, "slab", White(Format($"{thickness:F2} Å thick  ·  {thickness + 2 * vacuum:F2} Å with 2 × {vacuum:0.##} Å vacuum")));
        Add(grid, "bottom", White(Bottom(model, structure)));
        return grid;
    }

    public static Table Layers(ModelDefinition model, Structure structure)
    {
        var top = structure.Atoms.Max(atom => atom.Position.Z);
        var table = Theme.SimpleTable()
            .AddColumn(Dim("layer")).AddColumn(new TableColumn(Dim("z (Å)")).RightAligned())
            .AddColumn(Dim("atoms")).AddColumn(Dim("from"));
        foreach (var layer in structure.Atoms.GroupBy(atom => atom.Layer).OrderBy(layer => layer.Key))
        {
            var atoms = layer.GroupBy(atom => atom.Element).Select(group => $"{group.Count()} {group.Key}");
            table.AddRow(White($"L{layer.Key}"), Ice(Format($"{layer.Average(atom => atom.Position.Z) - top:0.00}")),
                White(string.Join(", ", atoms)),
                IsInTable(model, layer.Key) ? $"[{Theme.Neon}]table[/]" : Dim("ideal bulk"));
        }
        return table;
    }

    // Published distances; model and Δ are filled once the core can build the model.
    public static Panel Check(ValidationBlock validation)
    {
        var table = Theme.SimpleTable()
            .AddColumn(Dim("bond (Å)")).AddColumn(new TableColumn(Dim("model")).RightAligned())
            .AddColumn(new TableColumn(Dim("paper")).RightAligned()).AddColumn(new TableColumn(Dim("Δ")).RightAligned()).AddColumn("");
        foreach (var bond in validation.Bonds.Where(entry => entry is { Count: 3 }))
            table.AddRow(White($"{bond[0]}-{bond[1]}"), Ice("–"), Dim(bond[2]), "", "");
        foreach (var height in validation.Heights.Where(entry => entry is { Count: 3 }))
            table.AddRow(White($"height {height[0]}-{height[1]}"), Ice("–"), Dim(height[2]), "", "");

        var title = string.IsNullOrWhiteSpace(validation.Table) ? "CHECK vs PAPER" : $"CHECK vs PAPER · {validation.Table}";
        return Theme.Panel(table.Rows.Count > 0 ? table : new Markup(Dim("no reference values")), title, 2, 0);
    }

    private static bool IsInTable(ModelDefinition model, int layer) => model.Coordinates.Rows.Any(row => row.Layer == layer);

    private static string Bottom(ModelDefinition model, Structure structure)
    {
        if (structure.Atoms.MinBy(atom => atom.Position.Z)!.Element == "H")
            return "H passivated";
        var last = structure.Atoms.Max(atom => atom.Layer);
        return last < 2 || IsInTable(model, last) || IsInTable(model, last - 1)
            ? "bare"
            : $"bare, layers {last - 1}-{last} ideal bulk (fix for relaxation)";
    }

    private static string Formula(ModelDefinition model, Structure structure) => string.Join(" ",
        structure.Atoms.CountBy(atom => atom.Element)
            .OrderBy(pair => model.Crystal.Elements.IndexOf(pair.Key) is >= 0 and var index ? index : int.MaxValue)
            .Select(pair => $"{pair.Key}{pair.Value}"));

    private static string Fixes(List<Fix> fixes)
    {
        if (fixes.Count == 0)
            return White("none");
        var first = fixes[0];
        return $"[{Theme.Neon}]{fixes.Count}[/] "
            + White(Format($"{first.Label} {first.Field} {first.Printed:0.0##} → {first.Used:0.0##}"));
    }

    // Two columns: label and value
    private static Grid LabelGrid() => new Grid().AddColumn(new GridColumn().NoWrap()).AddColumn();

    private static void Add(Grid grid, string label, string value) => grid.AddRow(new Markup(Dim(label)), new Markup(value));

    private static double Length(double[] v) => Math.Sqrt(v[0] * v[0] + v[1] * v[1]);

    private static string Format(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static string White(string text) => $"[{Theme.White}]{Markup.Escape(text)}[/]";
    private static string Ice(string text) => $"[{Theme.Ice}]{Markup.Escape(text)}[/]";
    private static string Dim(string text) => $"[{Theme.Dim}]{Markup.Escape(text)}[/]";
}
