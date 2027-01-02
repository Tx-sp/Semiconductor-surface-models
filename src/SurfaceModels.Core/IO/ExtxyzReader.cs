using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Core.IO;

// Reads a single-frame extended XYZ file, as written by ASE or ExtxyzWriter.
public static partial class ExtxyzReader
{
    private const string DefaultProperties = "species:S:1:pos:R:3";

    // Throws a FormatException that names the file and the line when the file is not valid.
    public static Structure Read(string path)
    {
        try
        {
            return Parse(File.ReadAllLines(path));
        }
        catch (FormatException e)
        {
            throw new FormatException($"{Path.GetFileName(path)}: {e.Message}", e);
        }
    }

    private static Structure Parse(string[] lines)
    {
        if (lines.Length < 2 || !int.TryParse(lines[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var count) || count < 0)
            throw new FormatException("line 1: expected the number of atoms");
        if (lines.Length < count + 2)
            throw new FormatException($"expected {count} atoms, found {lines.Length - 2}");
        if (lines.Skip(count + 2).Any(line => !string.IsNullOrWhiteSpace(line)))
            throw new FormatException($"line {count + 3}: more than one frame is not supported");

        var header = ParseHeader(lines[1]);
        var cell = new Vec3[3];
        header.Remove("Lattice", out var lattice);
        if (lattice is not null)
        {
            var values = Split(lattice);
            if (values.Length != 9)
                throw new FormatException("line 2: Lattice needs 9 numbers");
            for (var i = 0; i < 3; i++)
                cell[i] = Vector(values, 3 * i, 2);
        }

        header.Remove("Properties", out var properties);
        var (columns, width) = ParseColumns(properties ?? DefaultProperties);
        return new Structure
        {
            Cell = cell,
            // ASE: a file with a lattice but no pbc is periodic in all directions
            Pbc = header.Remove("pbc", out var pbc) ? ParsePbc(pbc) : Enumerable.Repeat(lattice is not null, 3).ToArray(),
            Info = header,
            Atoms = Enumerable.Range(0, count).Select(i => ParseAtom(lines[i + 2], i + 3, columns, width)).ToList(),
        };
    }

    // The key=value pairs of line 2; values may be quoted.
    private static OrderedDictionary<string, string> ParseHeader(string line)
    {
        var header = new OrderedDictionary<string, string>();
        foreach (Match pair in HeaderPair().Matches(line))
        {
            header[pair.Groups["key"].Value] =
                pair.Groups["quoted"].Success ? Unescape(pair.Groups["quoted"].Value)
                : pair.Groups["plain"].Success ? pair.Groups["plain"].Value
                : "T"; // a key without a value is a flag
        }
        return header;
    }

    // Turns "species:S:1:pos:R:3" into the start of each column group and the total number of columns.
    private static (Dictionary<string, int> Start, int Width) ParseColumns(string properties)
    {
        var parts = properties.Split(':');
        var start = new Dictionary<string, int>();
        var width = 0;
        for (var i = 0; i < parts.Length; i += 3)
        {
            if (i + 2 >= parts.Length || !int.TryParse(parts[i + 2], NumberStyles.None, CultureInfo.InvariantCulture, out var size) || size < 1)
                throw new FormatException("line 2: Properties must be name:type:count triples");
            if (parts[i] == "pos" && size != 3)
                throw new FormatException("line 2: pos needs 3 columns");
            start[parts[i]] = width;
            width += size;
        }
        if (!start.ContainsKey("species") || !start.ContainsKey("pos"))
            throw new FormatException("line 2: Properties needs species and pos");
        return (start, width);
    }

    private static Atom ParseAtom(string line, int lineNumber, Dictionary<string, int> columns, int width)
    {
        var values = Split(line);
        if (values.Length != width)
            throw new FormatException($"line {lineNumber}: has {values.Length} values, expected {width}");

        return new Atom
        {
            Element = values[columns["species"]],
            Position = Vector(values, columns["pos"], lineNumber),
            Layer = Integer("tags"),
            SourceLabel = columns.TryGetValue("source_label", out var label) && values[label] != "_" ? values[label] : "",
            TableRow = Integer("table_row"),
            Origin = ParseOrigin(),
        };

        Origin ParseOrigin()
        {
            if (!columns.TryGetValue("origin", out var column))
                return Origin.Table; // e.g. the Python files, which do not say which atoms are ideal
            return values[column] switch
            {
                "table" => Origin.Table,
                "symmetry" => Origin.Symmetry,
                "ideal_bulk" => Origin.IdealBulk,
                "inferred" => Origin.Inferred,
                _ => throw new FormatException(
                    $"line {lineNumber}: origin '{values[column]}' must be table, symmetry, ideal_bulk or inferred"),
            };
        }

        int Integer(string name)
        {
            if (!columns.TryGetValue(name, out var column))
                return 0;
            return int.TryParse(values[column], NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new FormatException($"line {lineNumber}: '{values[column]}' is not a whole number");
        }
    }

    private static bool[] ParsePbc(string text)
    {
        var flags = Split(text).Select(flag => flag is "T" or "True" or "true" or "1").ToArray();
        return flags.Length == 3 ? flags : throw new FormatException("line 2: pbc needs 3 values");
    }

    private static Vec3 Vector(string[] values, int start, int lineNumber)
    {
        return new Vec3(Number(values[start]), Number(values[start + 1]), Number(values[start + 2]));

        double Number(string text) =>
            double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
                ? value
                : throw new FormatException($"line {lineNumber}: '{text}' is not a number");
    }

    private static string[] Split(string text) => text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static string Unescape(string text)
    {
        var result = new StringBuilder();
        for (var i = 0; i < text.Length; i++)
        {
            if (text[i] == '\\' && i + 1 < text.Length)
                result.Append(text[++i] == 'n' ? '\n' : text[i]);
            else
                result.Append(text[i]);
        }
        return result.ToString();
    }

    [GeneratedRegex("""(?<key>[^\s=]+)(?:\s*=\s*(?:"(?<quoted>(?:\\.|[^"\\])*)"|(?<plain>\S+)))?""")]
    private static partial Regex HeaderPair();
}
