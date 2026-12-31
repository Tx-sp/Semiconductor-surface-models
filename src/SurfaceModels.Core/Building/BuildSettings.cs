using SurfaceModels.Core.Models;

namespace SurfaceModels.Core.Building;

// What can change between two builds of the same model.
// A0: lattice constant in Å; TotalLayers: layers counted from the top; Vacuum: Å on each side of the slab.
public sealed record BuildSettings(double A0, int TotalLayers, double Vacuum)
{
    // The values written in the model file.
    public static BuildSettings FromModel(ModelDefinition model) =>
        new(model.Crystal.A0, model.Defaults.TotalLayers, model.Defaults.Vacuum);
}
