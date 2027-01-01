using System.Text;
using Spectre.Console;
using SurfaceModels.Core;
using SurfaceModels.Core.Models;
using SurfaceModels.Tui;
using SurfaceModels.Tui.Screens;

// Non-interactive build: writes output/<id>.extxyz and prints one line
if (args is ["--build", ..])
{
    Console.OutputEncoding = Encoding.UTF8;
    return BuildCommand.Run(args);
}

// Writes the finished slabs of all models to prebuilt/
if (args is [PrebuildCommand.Usage])
{
    Console.OutputEncoding = Encoding.UTF8;
    return PrebuildCommand.Run();
}

// Hidden option for comparing the look: writes the screens as HTML files and exits
var snapshotFolder = args is ["--snapshot", var folder] ? folder : null;
if (args.Length > 0 && snapshotFolder is null)
{
    Console.Error.WriteLine($"Usage: SurfaceModels.Tui [{BuildCommand.Usage} | {PrebuildCommand.Usage}]");
    return 1;
}
if (snapshotFolder is null && (Console.IsInputRedirected || Console.IsOutputRedirected))
{
    Console.Error.WriteLine("The TUI needs a real terminal.");
    return 1;
}

Console.OutputEncoding = Encoding.UTF8;
var root = "";
var models = new List<ModelDefinition>();
var errors = new List<string>();
try
{
    root = RepoPaths.FindRoot();
    models = ModelLoader.LoadAll(Path.Combine(root, "models"), e => errors.Add(e.Message));
}
catch (Exception e) when (e is ModelException or IOException or UnauthorizedAccessException)
{
    errors.Add(e.Message);
}

if (snapshotFolder is not null)
{
    errors.ForEach(Console.Error.WriteLine);
    Snapshot.Write(snapshotFolder, root, models, errors);
    return errors.Count == 0 ? 0 : 1;
}

Console.CancelKeyPress += (_, _) => AnsiConsole.Cursor.Show();
AnsiConsole.Cursor.Hide();
try
{
    new HomeScreen(root, models, errors).Run();
    AnsiConsole.Clear();
}
finally
{
    AnsiConsole.Cursor.Show();
}
return 0;
