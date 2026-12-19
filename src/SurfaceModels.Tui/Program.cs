using Spectre.Console;
using SurfaceModels.Core;

const string Build = "Build a model (coming soon)";
const string Exit = "Exit";

AnsiConsole.Write(new FigletText("Surface Models"));
AnsiConsole.WriteLine($"{CoreInfo.Name} {CoreInfo.Version}");

var choice = AnsiConsole.Prompt(
    new SelectionPrompt<string>()
        .Title("What do you want to do?")
        .AddChoices(Build, Exit));

if (choice == Build)
{
    AnsiConsole.WriteLine("Not implemented yet");
}
