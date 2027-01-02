using System.Globalization;
using SurfaceModels.Core;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui;

// Non-interactive build for quick tests:
//   --build <model id> [--a0 x] [--layers n] [--vacuum v] [--repeat 2x3]
// Builds, writes output/<id>.extxyz (repeated: <id>_2x3.extxyz) at the repo root, prints one summary line and exits.
public static class BuildCommand
{
    public const string Usage = "--build <model id> [--a0 x] [--layers n] [--vacuum v] [--repeat 2x3]";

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
            var repeat = CellRepeat.Single;
            for (var i = 2; i < args.Count; i += 2)
            {
                var value = i + 1 < args.Count ? args[i + 1] : throw new ArgumentException($"{args[i]}: needs a value");
                switch (args[i])
                {
                    case "--a0":
                        settings = settings with { A0 = Number(args[i], value) };
                        break;
                    case "--layers":
                        settings = settings with { TotalLayers = Whole(args[i], value) };
                        break;
                    case "--vacuum":
                        settings = settings with { Vacuum = Number(args[i], value) };
                        break;
                    case "--repeat":
                        repeat = CellRepeat.TryParse(value, out var parsed)
                            ? parsed
                            : throw new ArgumentException($"{args[i]}: '{value}' is not {CellRepeat.Rule}");
                        break;
                    default:
                        throw new ArgumentException($"unknown option '{args[i]}'; usage: {Usage}");
                }
            }

            var result = BuildOutput.BuildAndSave(root, model, settings, ["extxyz"], repeat);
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
