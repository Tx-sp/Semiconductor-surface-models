using SurfaceModels.Core.Building;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui.Screens;

// What the user can change on the build screen; starts with the defaults of the model.
public sealed class SettingsForm(ModelDefinition model)
{
    public static readonly string[] AllFormats = ["extxyz", "cif", "poscar"];

    // Lattice constant in Å.
    public double A0 { get; set; } = model.Crystal.A0;

    public int MinLayers { get; } = Math.Max(1, model.Defaults.MinLayers);

    public int Layers { get; set; } = Math.Max(Math.Max(1, model.Defaults.MinLayers), model.Defaults.TotalLayers);

    // Vacuum on each side of the slab in Å.
    public double Vacuum { get; set; } = model.Defaults.Vacuum;

    public List<string> Formats { get; set; } = model.Defaults.Formats.Count > 0 ? [.. model.Defaults.Formats] : [AllFormats[0]];

    // Cells in the ASE viewer and in the saved file; the build itself is always one cell.
    public CellRepeat AseRepeat { get; set; } = CellRepeat.Single;

    public CellRepeat SaveRepeat { get; set; } = CellRepeat.Single;

    // The values the builder needs.
    public BuildSettings ForBuilder() => new(A0, Layers, Vacuum);
}
