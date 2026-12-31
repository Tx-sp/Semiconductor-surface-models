using System.Globalization;
using SurfaceModels.Core;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tui;

// Non-interactive build for quick tests:
//   --build <model id> [--a0 x] [--layers n] [--vacuum v]
// Builds, writes output/<id>.extxyz at the repo root, prints one summary line and exits.
public static class BuildCommand
{
    public const string Usage = "--build <model id> [--a0 x] [--layers n] [--vacuum v]";

    public static int Run(IReadOnlyList<string> args)
    {
        try
        {
            if (args.Count < 2 || args[1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"usage: {Usage}");
            var id = args[1];
            var root = RepoPaths.FindRoot();
            var models = ModelLoader.LoadAll(Path.Combine(root, "models"));
            var model = models.FirstOrDefault(model => model.Id == id)
                ?? throw new ArgumentException($"no model with id '{id}'; known: {string.Join(", ", models.Select(model => model.Id))}");

            var settings = BuildSettings.FromModel(model);
            for (var i = 2; i < args.Count; i += 2)
            {
                var value = i + 1 < args.Count ? args[i + 1] : throw new ArgumentException($"{args[i]}: needs a value");
                settings = args[i] switch
                {
                    "--a0" => settings with { A0 = Number(args[i], value) },
                    "--layers" => settings with { TotalLayers = Whole(args[i], value) },
                    "--vacuum" => settings with { Vacuum = Number(args[i], value) },
                    _ => throw new ArgumentException($"unknown option '{args[i]}'; usage: {Usage}"),
                };
            }

            var result = BuildOutput.BuildAndSave(root, model, settings, ["extxyz"]);
            Console.WriteLine($"✓ {result.Summary}");
            return 0;
        }
        catch (Exception e) when (e is ArgumentException or ModelException or NotImplementedException
            or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"! {e.Message}");
            return 1;
        }
    }

    private static double Number(string option, string text) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ArgumentException($"{option}: '{text}' is not a number");

    private static int Whole(string option, string text) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : throw new ArgumentException($"{option}: '{text}' is not a whole number");
}
