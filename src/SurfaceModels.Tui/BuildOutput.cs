using System.Diagnostics;
using System.Globalization;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui;

// Writes a built model, or builds and writes it, to output/<model id>.<format> at the repo root;
// a repeated cell goes to output/<model id>_2x3.<format>.
public static class BuildOutput
{
    public const string Folder = "output";

    // Formats that have a writer; the others are reported as not written yet.
    private static readonly Dictionary<string, Action<string, Structure>> Writers = new()
    {
        ["extxyz"] = ExtxyzWriter.Write,
    };

    // One written file; RelativePath is relative to the repo root, with forward slashes.
    public sealed record SavedFile(string RelativePath, string FullPath, long Bytes);

    // NotYet: chosen formats without a writer.
    public sealed record Result(Structure Structure, IReadOnlyList<SavedFile> Files, IReadOnlyList<string> NotYet, double Seconds)
    {
        public IReadOnlyList<string> Saved => Files.Select(file => file.RelativePath).ToList();

        // e.g. "saved output/x.extxyz · 50 atoms · 0.02 s · cif not yet"
        public string Summary
        {
            get
            {
                var parts = new List<string>();
                if (Saved.Count > 0)
                    parts.Add($"saved {string.Join(", ", Saved)}");
                parts.Add($"{Structure.Atoms.Count} atoms");
                parts.Add(string.Create(CultureInfo.InvariantCulture, $"{Seconds:0.00} s"));
                if (NotYet.Count > 0)
                    parts.Add($"{string.Join(", ", NotYet)} not yet");
                return string.Join(" · ", parts);
            }
        }
    }

    // Throws what StructureBuilder throws, and IOException or UnauthorizedAccessException when a file cannot be written.
    public static Result BuildAndSave(string root, ModelDefinition model, BuildSettings settings, IEnumerable<string> formats,
        CellRepeat? repeat = null)
    {
        var clock = Stopwatch.StartNew();
        var structure = StructureBuilder.Build(model, settings);
        return Save(root, model, structure, formats, repeat) with { Seconds = clock.Elapsed.TotalSeconds };
    }

    // Writes an already built single cell, repeated if asked (null = 1 × 1). Throws IOException or UnauthorizedAccessException when a file cannot be written.
    public static Result Save(string root, ModelDefinition model, Structure structure, IEnumerable<string> formats,
        CellRepeat? repeat = null)
    {
        var clock = Stopwatch.StartNew();
        repeat ??= CellRepeat.Single;
        structure = structure.Repeat(repeat);
        var folder = Path.Combine(root, Folder);
        Directory.CreateDirectory(folder);

        var files = new List<SavedFile>();
        var notYet = new List<string>();
        foreach (var format in formats.Distinct())
        {
            if (Writers.TryGetValue(format, out var write))
            {
                var name = $"{model.Id}{repeat.FileSuffix}.{format}";
                var path = Path.Combine(folder, name);
                write(path, structure);
                files.Add(new SavedFile($"{Folder}/{name}", path, new FileInfo(path).Length));
            }
            else
            {
                notYet.Add(format);
            }
        }
        return new Result(structure, files, notYet, clock.Elapsed.TotalSeconds);
    }
}
