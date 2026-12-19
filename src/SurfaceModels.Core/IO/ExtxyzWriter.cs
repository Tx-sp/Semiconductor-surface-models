using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using SurfaceModels.Core.Model;

namespace SurfaceModels.Core.IO;

/// <summary>Writes extended XYZ that ase.io.read opens, with the atom labels as per-atom arrays.</summary>
public static partial class ExtxyzWriter
{
    private const string Properties =
        "species:S:1:pos:R:3:tags:I:1:source_label:S:1:table_row:I:1:origin:S:1";

    public static void Write(string path, Structure structure)
    {
        if (structure.Cell.Length != 3 || structure.Pbc.Length != 3)
            throw new ArgumentException("Cell and Pbc must have three entries", nameof(structure));

        var text = new StringBuilder();
        text.Append(CultureInfo.InvariantCulture, $"{structure.Atoms.Count}\n");
        text.Append(Header(structure)).Append('\n');
        foreach (var atom in structure.Atoms)
        {
            text.Append(CultureInfo.InvariantCulture,
                $"{atom.Element} {Numbers(atom.Position)} {atom.Layer} {Label(atom.SourceLabel)} {atom.TableRow} {OriginName(atom.Origin)}\n");
        }
        File.WriteAllText(path, text.ToString()); // UTF-8 without BOM
    }

    private static string Header(Structure structure)
    {
        var lattice = string.Join(' ', structure.Cell.Select(Numbers));
        var pbc = string.Join(' ', structure.Pbc.Select(periodic => periodic ? "T" : "F"));
        var header = $"Lattice=\"{lattice}\" Properties={Properties} pbc=\"{pbc}\"";
        foreach (var (key, value) in structure.Info)
            header += $" {Whitespace().Replace(key, "_")}=\"{Escape(value)}\"";
        return header;
    }

    private static string Numbers(Vec3 v) =>
        string.Create(CultureInfo.InvariantCulture, $"{v.X:F8} {v.Y:F8} {v.Z:F8}");

    private static string Label(string label) => label == "" ? "_" : Whitespace().Replace(label, "_");

    /// <summary>The header is a single line, so line breaks become spaces.</summary>
    private static string Escape(string value) =>
        value.ReplaceLineEndings(" ").Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static string OriginName(Origin origin) => origin switch
    {
        Origin.Table => "table",
        Origin.Symmetry => "symmetry",
        Origin.IdealBulk => "ideal_bulk",
        Origin.Inferred => "inferred",
        _ => throw new ArgumentOutOfRangeException(nameof(origin), origin, null),
    };

    [GeneratedRegex(@"\s")]
    private static partial Regex Whitespace();
}
