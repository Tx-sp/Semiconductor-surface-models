using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Core.Building;

// Rows with x, y in fractions of the cell and z in units of a0, z up.
//
// The symmetry ops are nested loops in the order they are listed in the model file, the first op being
// the outer loop. Each op gives every position twice: unchanged, then mirrored (v -> 2 * at - v).
// With ops [mirror x, mirror y] one row gives (x, y), (x, y'), (x', y), (x', y'), the same order
// as the Python scripts' "for fx in (x, 2m - x): for fy in (y, 0.75 - y)".
// x and y are wrapped into [0, 1); a position is kept only if no atom added so far sits within
// 1e-3 of it (periodic in x and y). Copies get one prime per mirror applied: "As(1)", "As(1)'", "As(1)''".
public sealed class FractionalReader : ICoordinateReader
{
    private const double SameSite = 1e-3;

    public List<FractionalAtom> Read(ModelDefinition model, IReadOnlyList<TableRow> rows)
    {
        CheckUnits(model.Coordinates);
        var ops = model.Symmetry.Ops.Select((op, i) => op.Mirror
            ?? throw new NotImplementedException($"symmetry.ops[{i + 1}]: only mirror ops are supported by the builder yet")).ToList();

        var atoms = new List<FractionalAtom>();
        for (var r = 0; r < rows.Count; r++)
        {
            var row = rows[r];
            foreach (var (x, y, z, primes) in Images(row, ops))
            {
                var atom = new FractionalAtom(row.Element, row.Layer, Wrap(x), Wrap(y), z)
                {
                    Label = row.Label + new string('\'', primes),
                    TableRow = r + 1,
                    Origin = primes == 0 ? Origin.Table : Origin.Symmetry,
                };
                if (!atoms.Any(other => IsSameSite(atom, other)))
                    atoms.Add(atom);
            }
        }
        return atoms;
    }

    // All positions the ops make from one row, in loop order, with the number of mirrors applied.
    private static List<(double X, double Y, double Z, int Primes)> Images(TableRow row, List<MirrorOp> ops)
    {
        var images = new List<(double X, double Y, double Z, int Primes)> { (row.X, row.Y, row.Z, 0) };
        foreach (var op in ops)
        {
            var at = op.AtFor(row);
            // Each image is followed by its mirror image, so the first op ends up as the outer loop
            images = images.SelectMany(image => new[]
            {
                image,
                op.Axis switch
                {
                    "x" => image with { X = 2 * at - image.X, Primes = image.Primes + 1 },
                    "y" => image with { Y = 2 * at - image.Y, Primes = image.Primes + 1 },
                    "z" => image with { Z = 2 * at - image.Z, Primes = image.Primes + 1 },
                    _ => throw new ModelException($"symmetry.ops mirror.axis: must be x, y or z, got '{op.Axis}'"),
                },
            }).ToList();
        }
        return images;
    }

    private static void CheckUnits(CoordinateBlock coordinates)
    {
        if (coordinates.XyUnits != "cell")
            throw new NotImplementedException($"coordinates.xy_units '{coordinates.XyUnits}': the fractional reader only supports 'cell' yet");
        if (coordinates.ZUnits != "a0")
            throw new NotImplementedException($"coordinates.z_units '{coordinates.ZUnits}': the fractional reader only supports 'a0' yet");
        if (coordinates.ZDirection != "up")
            throw new NotImplementedException($"coordinates.z_direction '{coordinates.ZDirection}': the fractional reader only supports 'up' yet");
    }

    private static bool IsSameSite(FractionalAtom a, FractionalAtom b) =>
        Math.Abs(PeriodicDelta(a.X - b.X)) < SameSite
        && Math.Abs(PeriodicDelta(a.Y - b.Y)) < SameSite
        && Math.Abs(a.Z - b.Z) < SameSite;

    // Same as Python's v % 1: always in [0, 1).
    internal static double Wrap(double v)
    {
        var wrapped = v - Math.Floor(v);
        return wrapped >= 1 ? 0 : wrapped;
    }

    // Difference of two fractions, moved into [-0.5, 0.5].
    internal static double PeriodicDelta(double d) => d - Math.Round(d);
}
