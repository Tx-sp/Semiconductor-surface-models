using System.Globalization;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui;

// The finished slabs in the repo: prebuilt/<material>/<model id>.extxyz, built with the default settings of the model.
public static class PrebuiltFiles
{
    public const string Folder = "prebuilt";

    // Relative to the repo root, with forward slashes.
    public static string RelativePath(ModelDefinition model) => $"{Folder}/{model.Material.ToLowerInvariant()}/{model.Id}.extxyz";

    public static string FullPath(string root, ModelDefinition model) => Path.GetFullPath(Path.Combine(root, RelativePath(model)));

    public static bool Exists(string root, ModelDefinition model) => File.Exists(FullPath(root, model));

    // Builds the model and writes its file. Throws what StructureBuilder throws,
    // and IOException or UnauthorizedAccessException when the file cannot be written.
    public static Structure Write(string root, ModelDefinition model)
    {
        var structure = StructureBuilder.Build(model, BuildSettings.FromModel(model));
        var path = FullPath(root, model);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        ExtxyzWriter.Write(path, structure);
        return structure;
    }

    // Throws FormatException, IOException or UnauthorizedAccessException when the file cannot be read.
    public static Structure Read(string root, ModelDefinition model)
    {
        var structure = ExtxyzReader.Read(FullPath(root, model));
        return structure.Atoms.Count > 0 ? structure : throw new FormatException($"{model.Id}.extxyz: has no atoms");
    }

    // True when the file was built with the lattice constant, layers, vacuum and fixes that the model has now.
    // Only the metadata is compared; the tests compare the atoms with a fresh build.
    public static bool IsUpToDate(ModelDefinition model, Structure structure)
    {
        // Same texts as StructureBuilder writes
        var settings = BuildSettings.FromModel(model);
        var fixes = model.Fixes.Select(fix => $"{fix.Label} {fix.Field} {Number(fix.Printed)} -> {Number(fix.Used)}");
        return Has("lattice_constant_angstrom", Number(settings.A0))
            && Has("total_layers", settings.TotalLayers.ToString(CultureInfo.InvariantCulture))
            && Has("vacuum", Number(settings.Vacuum))
            && Has("fixes", model.Fixes.Count == 0 ? "none" : string.Join("; ", fixes));

        bool Has(string key, string expected) => structure.Info.TryGetValue(key, out var value) && value == expected;
    }

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
