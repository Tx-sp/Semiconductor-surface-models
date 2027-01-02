using System.Globalization;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;
using SurfaceModels.Tui.Screens;

namespace SurfaceModels.Tui;

// What the build screen and the browse screen do with a slab, and the status line for it.
public static class SlabActions
{
    // e.g. "built · 50 atoms · Ga22 As28 · 9/9 checks within 0.01 Å"
    public static string Describe(string how, ModelDefinition model, Structure structure)
    {
        var text = $"{how} · {structure.Atoms.Count} atoms · {BuildPanels.Formula(model, structure)}";
        var checks = PaperCheck.All(model.Validation, structure);
        return checks.Count == 0
            ? text
            : string.Create(CultureInfo.InvariantCulture,
                $"{text} · {checks.Count(check => check.IsWithin)}/{checks.Count} checks within {model.Validation.Tolerance} Å");
    }

    // Writes the slab in the chosen formats to output/ at the repo root; Saved is null when nothing was written.
    public static (BuildOutput.Result? Saved, (string Mark, string Text) Status) Save(
        string root, ModelDefinition model, Structure structure, IEnumerable<string> formats, CellRepeat repeat)
    {
        try
        {
            var result = BuildOutput.Save(root, model, structure, formats, repeat);
            return result.Files.Count == 0
                ? (null, ("!", $"nothing saved · {string.Join(", ", result.NotYet)} not written yet"))
                : (result, ("✓", $"saved {result.Files.Count} {(result.Files.Count == 1 ? "file" : "files")}"
                    + RepeatText(repeat, result.Structure.Atoms.Count)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return (null, ("!", $"not saved: {e.Message}"));
        }
    }

    public static (string Mark, string Text) OpenInAse(AseViewer viewer, ModelDefinition model, Structure structure, CellRepeat repeat)
    {
        try
        {
            var repeated = structure.Repeat(repeat);
            return viewer.Open(model.Id + repeat.FileSuffix, repeated)
                ? ("✓", $"opened in ASE{RepeatText(repeat, repeated.Atoms.Count)}")
                : ("!", "ASE viewer not found · install with: python -m pip install ase");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return ("!", $"not opened: {e.Message}");
        }
    }

    // e.g. " · 2 × 3 · 300 atoms"; nothing for the single cell.
    private static string RepeatText(CellRepeat repeat, int atoms) => repeat.IsSingle ? "" : $" · {repeat.Display} · {atoms} atoms";
}
