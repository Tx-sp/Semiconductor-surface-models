using System.Globalization;
using Spectre.Console;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui.Screens;

// The text parts of the build screen and the screens opened from it.
public static class BuildPanels
{
    // Path to the build screen of a model, or to a screen opened from it.
    public static Rule Breadcrumb(ModelDefinition model, params string[] last) => Theme.Breadcrumb(
        ["SURFACE MODELS", model.Material, model.SurfaceName, ModelNames.Reconstruction(model), ModelNames.Reference(model), .. last]);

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

    // selected: row number; null = the selection is in another panel.
    public static Panel Settings(ModelDefinition model, SettingsForm settings, int? selected)
    {
        (string Label, string Value, string Hint)[] rows =
        [
            ("A0", Format($"{settings.A0:0.0###}"), Format($"Å   source {model.Crystal.A0:0.0###}")),
            ("Layers", Format($"{settings.Layers}"), Format($"min {settings.MinLayers}")),
            ("Vacuum", Format($"{settings.Vacuum:0.0##}"), "Å each side"),
            ("Format", string.Join(", ", settings.Formats), ""),
            ("ASE repeat", settings.AseRepeat.Display, "cells in the ASE viewer"),
            ("Save repeat", settings.SaveRepeat.Display, "cells in the saved file"),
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
        return Theme.Panel(table, "SETTINGS", 1, 0, active: selected is not null);
    }

    // selected: null = the selection is in another panel. Without a build only Build and Back are available.
    public static Panel Actions(ModelDefinition model, SettingsForm settings, BuildAction? selected, bool isBuilt)
    {
        var table = string.IsNullOrWhiteSpace(model.Validation.Table) ? "the paper" : model.Validation.Table;
        (BuildAction Action, string Name, string Description)[] rows =
        [
            (BuildAction.Build, "Build", "build the slab with these settings"),
            (BuildAction.Preview, "See preview", "top and side view, layers"),
            (BuildAction.Check, "Check vs paper",
                PaperCheck.HasValues(model.Validation) ? $"bond lengths against {table}" : "no reference values"),
            (BuildAction.Save, "Save", $"write {string.Join(", ", settings.Formats)} to {BuildOutput.Folder}/"),
            (BuildAction.OpenInAse, "Open in ASE", "open the built slab in the ASE viewer"),
            (BuildAction.Back, "Back", "pick another model"),
        ];

        return ActionList(rows.Select(row =>
            (row.Name, row.Description, row.Action == selected, isBuilt || row.Action is BuildAction.Build or BuildAction.Back)));
    }

    // Without a usable prebuilt slab only Back is available.
    public static Panel BrowseActions(BrowseAction selected, bool hasSlab) => ActionList(
    [
        ("Save", $"write extxyz to {BuildOutput.Folder}/", selected == BrowseAction.Save, hasSlab),
        ("Open in ASE", "open the slab in the ASE viewer", selected == BrowseAction.OpenInAse, hasSlab),
        ("Back", "pick another model", selected == BrowseAction.Back, true),
    ]);

    // Status line and key hints of the build and browse screens.
    public static Rows Footer((string Mark, string Text) status)
    {
        var mark = status.Mark == "" ? "" : $"[bold {Theme.Neon}]{status.Mark}[/] ";
        return new Rows(
            new Markup($" {mark}{White(status.Text)}"),
            Theme.KeyHints(("↑↓", "move"), ("⏎", "select"), ("b", "back"), ("q", "quit")));
    }

    private static Panel ActionList(IEnumerable<(string Name, string Description, bool IsSelected, bool IsAvailable)> rows)
    {
        var grid = LabelGrid();
        var active = false;
        foreach (var (name, description, isSelected, isAvailable) in rows)
        {
            active |= isSelected;
            grid.AddRow(
                new Markup(isSelected ? $"[{Theme.Highlight}] ❯ {name} [/]" : isAvailable ? White($"   {name} ") : Dim($"   {name} ")),
                new Markup(Dim(description)));
        }
        return Theme.Panel(grid, "ACTIONS", 1, 0, active);
    }

    // One line per written file and per format without a writer.
    public static Panel Saved(BuildOutput.Result result) => Theme.Panel(new Rows(
        [
            .. result.Files.Select(file => new Markup($"{White(file.FullPath)} {Dim("·")} {Ice(Format($"{file.Bytes / 1000.0:0.0} kB"))}")),
            .. result.NotYet.Select(format => new Markup($"{White(format)} {Dim("· not written yet")}")),
        ]), "SAVED", 2, 0);

    public static Grid Summary(ModelDefinition model, Structure structure, double vacuum)
    {
        var (a, b) = (structure.Cell[0], structure.Cell[1]);
        var area = Math.Abs(a.X * b.Y - a.Y * b.X);
        var thickness = structure.Atoms.Max(atom => atom.Position.Z) - structure.Atoms.Min(atom => atom.Position.Z);

        var grid = LabelGrid();
        Add(grid, "formula", White($"{Formula(model, structure)}  ·  {structure.Atoms.Count} atoms"));
        Add(grid, "cell", White(Format($"{Length([a.X, a.Y]):F3} × {Length([b.X, b.Y]):F3} Å   ({area:F1} Å²)")));
        Add(grid, "slab", White(Format($"{thickness:F2} Å thick  ·  {thickness + 2 * vacuum:F2} Å with 2 × {vacuum:0.##} Å vacuum")));
        Add(grid, "bottom", White(Bottom(structure)));
        return grid;
    }

    public static Table Layers(Structure structure)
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
                From(layer));
        }
        return table;
    }

    // Published distances next to the same distances in the built structure.
    public static Panel Check(ValidationBlock validation, Structure structure)
    {
        var table = Theme.SimpleTable()
            .AddColumn(Dim("bond (Å)")).AddColumn(new TableColumn(Dim("model")).RightAligned())
            .AddColumn(new TableColumn(Dim("paper")).RightAligned()).AddColumn(new TableColumn(Dim("Δ")).RightAligned()).AddColumn("");
        foreach (var check in PaperCheck.All(validation, structure))
        {
            table.AddRow(White(check.Name),
                Ice(check.Model is { } model ? Format($"{model:F3}") : "–"),
                Dim(check.Paper),
                White(check.Difference is { } difference ? Format($"{difference:+0.000;-0.000;0.000}") : ""),
                check.IsWithin ? $"[{Theme.Neon}]✓[/]" : $"[{Theme.Error}]![/]");
        }

        var title = string.IsNullOrWhiteSpace(validation.Table) ? "CHECK vs PAPER" : $"CHECK vs PAPER · {validation.Table}";
        return Theme.Panel(table.Rows.Count > 0 ? table : new Markup(Dim("no reference values")), title, 2, 0);
    }

    // True when a layer has atoms from the table or its symmetry copies.
    private static bool IsInTable(Structure structure, int layer) =>
        structure.Atoms.Any(atom => atom.Layer == layer && atom.Origin is Origin.Table or Origin.Symmetry);

    private static string From(IEnumerable<Atom> layer)
    {
        var origins = layer.Select(atom => atom.Origin == Origin.IdealBulk).Distinct().ToList();
        return origins switch
        {
            [false] => $"[{Theme.Neon}]table[/]",
            [true] => Dim("ideal bulk"),
            _ => $"[{Theme.Neon}]table[/] {Dim("+ ideal")}",
        };
    }

    private static string Bottom(Structure structure)
    {
        if (structure.Atoms.MinBy(atom => atom.Position.Z)!.Element == "H")
            return "H passivated";
        var last = structure.Atoms.Max(atom => atom.Layer);
        return last < 2 || IsInTable(structure, last) || IsInTable(structure, last - 1)
            ? "bare"
            : $"bare, layers {last - 1}-{last} ideal bulk (fix for relaxation)";
    }

    // e.g. "Ga22 As28", in the element order of the model.
    public static string Formula(ModelDefinition model, Structure structure) => string.Join(" ",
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
