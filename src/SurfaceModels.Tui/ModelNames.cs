using System.Text.RegularExpressions;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tui;

// Short display names of a model.
public static partial class ModelNames
{
    // "beta2(2x4)" becomes "β2(2x4)"; a variant is added after it.
    public static string Reconstruction(ModelDefinition model)
    {
        var name = model.Reconstruction.Replace("alpha", "α").Replace("beta", "β").Replace("gamma", "γ").Replace("zeta", "ζ");
        return string.IsNullOrWhiteSpace(model.Variant) ? name : $"{name} {model.Variant}";
    }

    // "Y. Garreau et al., Phys. Rev. B 54, 17638 (1996)" becomes "Garreau 1996".
    public static string Reference(ModelDefinition model)
    {
        var citation = model.Source.Citation;
        var author = AfterFirstAuthor().Split(citation, 2)[0];
        author = Initials().Replace(author, "").Trim();
        var year = Year().Matches(citation).LastOrDefault()?.Groups[1].Value;
        return $"{author} {year}".Trim();
    }

    public static string Full(ModelDefinition model) =>
        $"{model.Material} {model.SurfaceName} {Reconstruction(model)} · {Reference(model)}";

    // Order of the library and the picker.
    public static IEnumerable<ModelDefinition> Sorted(IEnumerable<ModelDefinition> models) => models
        .OrderBy(model => model.Material, StringComparer.Ordinal)
        .ThenBy(model => model.SurfaceName, StringComparer.Ordinal)
        .ThenBy(model => model.Reconstruction, StringComparer.Ordinal)
        .ThenBy(model => model.Id, StringComparer.Ordinal);

    [GeneratedRegex(@"\s+et al|,|\s+and\s+|\s*&")]
    private static partial Regex AfterFirstAuthor();

    [GeneratedRegex(@"^(?:\p{Lu}\.[-\s]*)+")]
    private static partial Regex Initials();

    [GeneratedRegex(@"\((\d{4})\)")]
    private static partial Regex Year();
}
