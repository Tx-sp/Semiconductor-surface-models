using Spectre.Console;
using SurfaceModels.Core;
using SurfaceModels.Core.Recipes;

const string Build = "Build a model (coming soon)";
const string Exit = "Exit";

AnsiConsole.Write(new FigletText("Surface Models"));
AnsiConsole.WriteLine($"{CoreInfo.Name} {CoreInfo.Version}");

try
{
    var recipes = RecipeLoader.LoadAll(Path.Combine(RepoPaths.FindRoot(), "recipes"), ShowError);
    AnsiConsole.WriteLine($"{recipes.Count} recipes loaded");
}
catch (Exception e) when (e is RecipeException or IOException or UnauthorizedAccessException)
{
    ShowError(e);
}

var choice = AnsiConsole.Prompt(
    new SelectionPrompt<string>()
        .Title("What do you want to do?")
        .AddChoices(Build, Exit));

if (choice == Build)
{
    AnsiConsole.WriteLine("Not implemented yet");
}

static void ShowError(Exception e) => AnsiConsole.MarkupLineInterpolated($"[red]{e.Message}[/]");
