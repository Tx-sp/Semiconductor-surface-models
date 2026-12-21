using SurfaceModels.Core.Model;

namespace SurfaceModels.Core.Building;

// Distances between labelled atoms of a built structure, for comparing with the tables of a paper.
public static class LabelGeometry
{
    // Label without the primes of symmetry copies: "As(1)''" -> "As(1)".
    public static string BaseLabel(string label) => label.TrimEnd('\'');

    // True for the table atom with this label and all its symmetry copies.
    public static Func<Atom, bool> Family(string label) =>
        atom => atom.SourceLabel != "" && BaseLabel(atom.SourceLabel) == BaseLabel(label);

    // Distance with the nearest periodic image in the periodic cell directions.
    public static double Distance(Structure structure, Atom first, Atom second)
    {
        var d = second.Position - first.Position;
        var best = double.PositiveInfinity;
        foreach (var i in Images(structure, 0))
        {
            foreach (var j in Images(structure, 1))
            {
                foreach (var k in Images(structure, 2))
                {
                    var v = d + i * structure.Cell[0] + j * structure.Cell[1] + k * structure.Cell[2];
                    best = Math.Min(best, Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z));
                }
            }
        }
        return best;
    }

    // Shortest distance between two different atoms, the first matching one test and the second the other; null if there is no such pair.
    public static double? Shortest(Structure structure, Func<Atom, bool> first, Func<Atom, bool> second)
    {
        double? best = null;
        foreach (var a in structure.Atoms.Where(first))
        {
            foreach (var b in structure.Atoms.Where(second))
            {
                if (!ReferenceEquals(a, b))
                    best = Math.Min(best ?? double.PositiveInfinity, Distance(structure, a, b));
            }
        }
        return best;
    }

    // Shortest distance between the families of two labels, e.g. ("Ga(2)", "As(4)").
    public static double? Bond(Structure structure, string first, string second) =>
        Shortest(structure, Family(first), Family(second));

    // Mean height of the first family above the second; null if one has no atoms.
    public static double? Height(Structure structure, string first, string second)
    {
        var upper = structure.Atoms.Where(Family(first)).ToList();
        var lower = structure.Atoms.Where(Family(second)).ToList();
        return upper.Count == 0 || lower.Count == 0
            ? null
            : upper.Average(atom => atom.Position.Z) - lower.Average(atom => atom.Position.Z);
    }

    private static int[] Images(Structure structure, int axis) => structure.Pbc[axis] ? [-1, 0, 1] : [0];
}
