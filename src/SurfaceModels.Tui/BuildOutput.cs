using System.Diagnostics;
using System.Globalization;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Model;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tui;

// Builds a model and writes it to output/<model id>.<format> at the repo root.
public static class BuildOutput
{
    public const string Folder = "output";

    // Formats that have a writer; the others are reported as not written yet.
    private static readonly Dictionary<string, Action<string, Structure>> Writers = new()
    {
        ["extxyz"] = ExtxyzWriter.Write,
    };

    // Saved: paths relative to the repo root, with forward slashes. NotYet: chosen formats without a writer.
    public sealed record Result(Structure Structure, IReadOnlyList<string> Saved, IReadOnlyList<string> NotYet, double Seconds)
    {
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
    public static Result BuildAndSave(string root, ModelDefinition model, BuildSettings settings, IEnumerable<string> formats)
    {
        var clock = Stopwatch.StartNew();
        var structure = StructureBuilder.Build(model, settings);
        var folder = Path.Combine(root, Folder);
        Directory.CreateDirectory(folder);

        var saved = new List<string>();
        var notYet = new List<string>();
        foreach (var format in formats.Distinct())
        {
            if (Writers.TryGetValue(format, out var write))
            {
                write(Path.Combine(folder, $"{model.Id}.{format}"), structure);
                saved.Add($"{Folder}/{model.Id}.{format}");
            }
            else
            {
                notYet.Add(format);
            }
        }
        return new Result(structure, saved, notYet, clock.Elapsed.TotalSeconds);
    }
}
