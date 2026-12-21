using SurfaceModels.Core.Models;

namespace SurfaceModels.Core.Building;

// Turns the table rows of a model (fixes already applied) into the table atoms and their symmetry copies.
public interface ICoordinateReader
{
    List<FractionalAtom> Read(ModelDefinition model, IReadOnlyList<TableRow> rows);
}

public static class CoordinateReaders
{
    // The reader named by coordinates.reader in the model file.
    public static ICoordinateReader For(string name) => name switch
    {
        "fractional" => new FractionalReader(),
        "cartesian" => new CartesianReader(),
        "ideal_displacement" => new IdealDisplacementReader(),
        _ => throw new ModelException($"coordinates.reader: unknown reader '{name}'"),
    };
}

// Cartesian positions in Å; still to be written.
public sealed class CartesianReader : ICoordinateReader
{
    public List<FractionalAtom> Read(ModelDefinition model, IReadOnlyList<TableRow> rows) =>
        throw new NotImplementedException("coordinates.reader 'cartesian' is not supported by the builder yet");
}

// Displacements from ideal bulk sites; still to be written.
public sealed class IdealDisplacementReader : ICoordinateReader
{
    public List<FractionalAtom> Read(ModelDefinition model, IReadOnlyList<TableRow> rows) =>
        throw new NotImplementedException("coordinates.reader 'ideal_displacement' is not supported by the builder yet");
}
