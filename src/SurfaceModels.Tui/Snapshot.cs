using Spectre.Console;
using Spectre.Console.Rendering;
using SurfaceModels.Core.Models;
using SurfaceModels.Tui.Screens;

namespace SurfaceModels.Tui;

// Writes the home, build, preview and check screens as HTML files, to compare the look without a terminal.
public static class Snapshot
{
    private const int HomeWidth = 124;
    private const int BuildWidth = 150;

    public static void Write(string folder, string root, IReadOnlyList<ModelDefinition> models, IReadOnlyList<string> loadErrors)
    {
        Directory.CreateDirectory(folder);
        Save(Path.Combine(folder, "home.html"), HomeWidth, new HomeScreen(root, models, loadErrors).Body(HomeWidth), HomeScreen.Footer());
        if (models.Count > 0)
        {
            var screen = new BuildScreen(root, models[0]);
            screen.Build();
            Save(Path.Combine(folder, "build.html"), BuildWidth, screen.Body(BuildWidth), screen.Footer());
            if (screen.Preview() is { } preview)
                Save(Path.Combine(folder, "preview.html"), BuildWidth, preview.Body(BuildWidth), PreviewScreen.Footer());
            if (screen.Check() is { } check)
                Save(Path.Combine(folder, "check.html"), BuildWidth, check.Body(), CheckScreen.Footer());
        }
    }

    private static void Save(string path, int width, IRenderable body, IRenderable footer)
    {
        // Draw into memory, so that the width does not depend on the real window
        var console = AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(new StringWriter()) });
        console.Profile.Width = width;
        console.Profile.Capabilities.Unicode = true;
        using var recorder = console.CreateRecorder(); // AnsiConsole.Record() would keep the previous screen too
        recorder.Write(body);
        recorder.Write(footer);
        recorder.WriteLine();
        File.WriteAllText(path, $"""
            <!DOCTYPE html>
            <html><head><meta charset="utf-8"></head>
            <body style="background:#000;margin:0;padding:18px">
            <div style="font-family:Consolas,'DejaVu Sans Mono',monospace;font-size:14px;line-height:1.0;color:#e8eef5">{recorder.ExportHtml()}</div>
            </body></html>
            """);
        Console.WriteLine(Path.GetFullPath(path));
    }
}
