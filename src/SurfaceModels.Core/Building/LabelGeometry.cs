using SurfaceModels.Core.Structures;

namespace SurfaceModels.Core.Building;

// Distances between labelled atoms of a built structure, for comparing with the tables of a paper.
public static class LabelGeometry
{
    // Å; a pair along x may differ by less than this in y, and the other way round
    private const double AlongTolerance = 0.1;

    // Label without the primes of symmetry copies: "As(1)''" -> "As(1)".
    public static string BaseLabel(string label) => label.TrimEnd('\'');

    // True for the table atom with this label and all its symmetry copies.
    public static Func<Atom, bool> Family(string label) =>
        atom => atom.SourceLabel != "" && BaseLabel(atom.SourceLabel) == BaseLabel(label);

    // Distance with the nearest periodic image in the periodic cell directions.
    public static double Distance(Structure structure, Atom first, Atom second) => Length(NearestImage(structure, first, second));

    // Vector from the first atom to the nearest periodic image of the second.
    private static Vec3 NearestImage(Structure structure, Atom first, Atom second)
    {
        var d = second.Position - first.Position;
        var best = d;
        foreach (var i in Images(structure, 0))
        {
            foreach (var j in Images(structure, 1))
            {
                foreach (var k in Images(structure, 2))
                {
                    var v = d + i * structure.Cell[0] + j * structure.Cell[1] + k * structure.Cell[2];
                    if (Length(v) < Length(best))
                        best = v;
                }
            }
        }
        return best;
    }

    // Shortest distance between two different atoms, the first matching one test and the second the other; null if there is no such pair.
    // along: "x" or "y" counts only the pairs that lie along that direction.
    public static double? Shortest(Structure structure, Func<Atom, bool> first, Func<Atom, bool> second, string? along = null)
    {
        double? best = null;
        foreach (var a in structure.Atoms.Where(first))
        {
            foreach (var b in structure.Atoms.Where(second))
            {
                if (ReferenceEquals(a, b))
                    continue;
                var v = NearestImage(structure, a, b);
                if (IsAlong(v, along))
                    best = Math.Min(best ?? double.PositiveInfinity, Length(v));
            }
        }
        return best;
    }

    // Shortest distance between the families of two labels, e.g. ("Ga(2)", "As(4)").
    public static double? Bond(Structure structure, string first, string second, string? along = null) =>
        Shortest(structure, Family(first), Family(second), along);

    // Mean height of the first family above the second; null if one has no atoms.
    public static double? Height(Structure structure, string first, string second)
    {
        var upper = structure.Atoms.Where(Family(first)).ToList();
        var lower = structure.Atoms.Where(Family(second)).ToList();
        return upper.Count == 0 || lower.Count == 0
            ? null
            : upper.Average(atom => atom.Position.Z) - lower.Average(atom => atom.Position.Z);
    }

    private static bool IsAlong(Vec3 v, string? along) => along switch
    {
        null => true,
        "x" => Math.Abs(v.Y) < AlongTolerance,
        "y" => Math.Abs(v.X) < AlongTolerance,
        _ => throw new ArgumentException($"along: must be x or y, got '{along}'"),
    };

    private static double Length(Vec3 v) => Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);

    private static int[] Images(Structure structure, int axis) => structure.Pbc[axis] ? [-1, 0, 1] : [0];
}
