using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SurfaceModels.Core.Structures;

// How many cells of a slab stand next to each other along the first (X) and second (Y) cell vector.
public sealed partial record CellRepeat(int X, int Y)
{
    public const int Max = 20;

    // What TryParse accepts, for the messages.
    public static readonly string Rule = $"two whole numbers from 1 to {Max}, for example 2x3";

    public static readonly CellRepeat Single = new(1, 1);

    public bool IsSingle => this == Single;

    // Added to the file name, so that a repeated file does not overwrite the single cell: "_2x3", or "" for 1 × 1.
    public string FileSuffix => IsSingle ? "" : $"_{this}";

    // For the screen: "2 × 3"
    public string Display => $"{X} × {Y}";

    // For files and input: "2x3"
    public override string ToString() => $"{X}x{Y}";

    // Accepts "2x3", "2X3", "2×3" and "2 3", also with spaces around the x.
    public static bool TryParse(string text, [NotNullWhen(true)] out CellRepeat? repeat)
    {
        repeat = null;
        var match = Pattern().Match(text);
        if (!match.Success || Number(match.Groups[1].Value) is not { } x || Number(match.Groups[2].Value) is not { } y)
            return false;
        repeat = new CellRepeat(x, y);
        return true;

        static int? Number(string digits) =>
            int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var value) && value is >= 1 and <= Max ? value : null;
    }

    [GeneratedRegex(@"\A\s*([0-9]+)(?:\s*[xX×]\s*|\s+)([0-9]+)\s*\z")]
    private static partial Regex Pattern();
}
