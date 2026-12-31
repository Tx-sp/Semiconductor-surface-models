using System.Globalization;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Core.Building;

// One published distance next to the same distance in a built structure, found by the atom labels
// (a label also stands for its symmetry copies). Model is null when the structure has no such pair.
public sealed record PaperCheck(string Name, double? Model, string Paper)
{
    // Largest difference in Å that still counts as agreement
    public const double Tolerance = 0.010;

    // Model minus paper in Å; null when one of them is missing.
    public double? Difference =>
        double.TryParse(Paper, NumberStyles.Float, CultureInfo.InvariantCulture, out var paper) ? Model - paper : null;

    // Compared after rounding to the three decimals that are shown.
    public bool IsWithin =>
        Difference is { } difference && Math.Round(Math.Abs(difference), 3, MidpointRounding.AwayFromZero) <= Tolerance;

    public static bool HasValues(ValidationBlock validation) => Bonds(validation).Any() || Heights(validation).Any();

    // All bonds, then all heights, in the order of the model file.
    public static List<PaperCheck> All(ValidationBlock validation, Structure structure) =>
    [
        .. Bonds(validation).Select(bond => new PaperCheck($"{bond[0]}-{bond[1]}",
            LabelGeometry.Bond(structure, bond[0], bond[1], bond.Count > 3 ? bond[3] : null), bond[2])),
        .. Heights(validation).Select(height => new PaperCheck($"height {height[0]}-{height[1]}",
            LabelGeometry.Height(structure, height[0], height[1]), height[2])),
    ];

    private static IEnumerable<List<string>> Bonds(ValidationBlock validation) =>
        validation.Bonds.Where(entry => entry is { Count: 3 or 4 });

    private static IEnumerable<List<string>> Heights(ValidationBlock validation) =>
        validation.Heights.Where(entry => entry is { Count: 3 });
}
