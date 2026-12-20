using System.Globalization;
using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Model;
using SurfaceModels.Core.Models;
using SurfaceModels.Tui.Screens;

namespace SurfaceModels.Tui.Views;

// The PREVIEW panel: top view, side view of one slice, legend, summary and layers.
public static class PreviewPanel
{
    private const int PanelFrame = 6; // border and padding, left + right
    private const int ViewGap = 6;    // between the two views
    private const int ColumnEnd = 2;  // right padding of the last grid column
    private const int InfoRowWidth = 110; // narrower windows get the layers below the summary

    // Stand-in data until the core builder exists: output files of the Python scripts, per model id.
    private static readonly Dictionary<string, string> PythonOutputs = new()
    {
        ["gaas-001-beta2-2x4-garreau1996"] = "GaAs/output/garreau_beta2_2x4.extxyz",
    };

    // The structure to preview, or null when there is none for this model.
    public static Structure? Load(string root, ModelDefinition model) =>
        PythonOutputs.TryGetValue(model.Id, out var path) ? ExtxyzReader.Read(Path.Combine(root, path)) : null;

    public static Panel Render(ModelDefinition model, Structure? structure, int slice, double vacuum, int width)
    {
        if (structure is null || structure.Atoms.Count == 0)
            return Theme.Panel(new Markup($"[{Theme.Dim}]no preview yet[/]"), "PREVIEW", 2, 1);

        var summary = BuildPanels.Summary(model, structure, vacuum);
        var layers = BuildPanels.Layers(model, structure);
        IRenderable info = width < InfoRowWidth
            ? new Rows(summary, layers)
            : new Grid().AddColumn().AddColumn(new GridColumn().PadLeft(6)).AddRow(summary, layers);
        return Theme.Panel(new Rows(AtomViews(structure, slice, width - PanelFrame), Legend(structure), Text.Empty, info),
            $"PREVIEW · {structure.Atoms.Count} atoms", 2, 1);
    }

    // Side by side when both fit, otherwise below each other. The pixel lines are never wider than the space.
    private static IRenderable AtomViews(Structure structure, int slice, int space)
    {
        var sideBySide = 2 * AtomRaster.PixelWidth(structure) + ViewGap + ColumnEnd <= space;
        var resolution = AtomRaster.FitResolution(structure, space);
        var (from, to) = AtomRaster.SliceRange(slice);
        var range = string.Create(CultureInfo.InvariantCulture, $"{from:F1}-{to:F1}");

        var top = new Rows(
            new Markup($"[{Theme.Dim}]top view · layers 1-3[/]"),
            new AtomView(AtomRaster.TopView(structure, resolution)));
        var side = new Rows(
            new Markup($"[{Theme.Dim}]side view · slice y {range} Å   [[ ]] step[/]"),
            new AtomView(AtomRaster.SideView(structure, slice, resolution)));
        return sideBySide
            ? new Grid().AddColumn().AddColumn(new GridColumn().PadLeft(4)).AddRow(top, side)
            : new Rows(top, side);
    }

    private static Markup Legend(Structure structure)
    {
        var elements = structure.Atoms.Select(atom => atom.Element).Distinct()
            .Select(element => $"[{Theme.ElementColor(element).ToMarkup()}]●[/] [{Theme.White}]{Markup.Escape(element)}[/]");
        return new Markup($"{string.Join("   ", elements)}   [{Theme.Dim}]top view: darker = deeper[/]");
    }
}
