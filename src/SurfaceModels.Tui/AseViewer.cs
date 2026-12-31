using System.ComponentModel;
using System.Diagnostics;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tui;

// Starts other programs; replaced in the tests.
public interface IProcessStarter
{
    // Runs a program to its end; true when it exits with 0 within the time limit. A missing program gives false.
    bool Succeeds(string program, IReadOnlyList<string> arguments, TimeSpan limit);

    // Starts a program and does not wait for it; false when it cannot be started.
    bool Start(string program, IReadOnlyList<string> arguments);
}

// Opens a structure in the viewer of ASE, which needs Python with ase and tkinter.
public sealed class AseViewer(IProcessStarter processes, string folder)
{
    // Same as "python -m ase gui <file>", but without the movie toolbar that ASE 3.30 shows above the atoms
    // even for one structure. ASE has no setting for it. Older versions have no toolbar; if ASE changes, it is just shown.
    private const string ViewerScript = """
        import sys
        from ase.cli.main import main
        try:
            from ase.gui.ui import ASEGUIWindow
            create = ASEGUIWindow.__init__
            def create_without_toolbar(self, *args, **kwargs):
                create(self, *args, **kwargs)
                if hasattr(self, 'moviebar'):
                    self.moviebar.tkframe.pack_forget()
            ASEGUIWindow.__init__ = create_without_toolbar
        except (ImportError, AttributeError):
            pass
        sys.argv = ['ase', 'gui', sys.argv[1]]
        main()
        """;

    private static readonly TimeSpan SearchLimit = TimeSpan.FromSeconds(15);

    // Searched once, on first use; null = not found.
    private readonly Lazy<string?> _python = new(() => Candidates.FirstOrDefault(
        program => processes.Succeeds(program, ["-c", "import tkinter, ase"], SearchLimit)));

    // One viewer for the whole run, so that Python is searched only once.
    public static AseViewer Shared { get; } =
        new(new ProcessStarter(), Path.Combine(Path.GetTempPath(), "surface-models"));

    private static string[] Candidates => OperatingSystem.IsWindows() ? ["python", "python3", "py"] : ["python", "python3"];

    // Writes the structure to <folder>/<id>.extxyz and opens that file; false when no Python with ASE was found.
    // Throws IOException or UnauthorizedAccessException when the file cannot be written.
    public bool Open(string id, Structure structure)
    {
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, $"{id}.extxyz");
        ExtxyzWriter.Write(path, structure);
        return _python.Value is { } python && processes.Start(python, ["-c", ViewerScript, path]);
    }

    private sealed class ProcessStarter : IProcessStarter
    {
        public bool Succeeds(string program, IReadOnlyList<string> arguments, TimeSpan limit)
        {
            // Redirected, so that nothing is drawn over the TUI and no keys are taken from it
            var info = new ProcessStartInfo(program, arguments)
            {
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            };
            try
            {
                using var process = Process.Start(info)!;
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                if (process.WaitForExit(limit))
                    return process.ExitCode == 0;
                process.Kill(entireProcessTree: true);
                return false;
            }
            catch (Exception e) when (e is Win32Exception or InvalidOperationException)
            {
                return false;
            }
        }

        public bool Start(string program, IReadOnlyList<string> arguments)
        {
            // The viewer outlives the TUI, so its output cannot go to a pipe of the TUI.
            // Windows: CreateNoWindow gives it a hidden console of its own. Elsewhere the shell sends the output away.
            var info = OperatingSystem.IsWindows()
                ? new ProcessStartInfo(program, arguments) { CreateNoWindow = true }
                : new ProcessStartInfo("/bin/sh",
                    ["-c", "exec nohup \"$0\" \"$@\" </dev/null >/dev/null 2>&1", program, .. arguments]);
            try
            {
                using var process = Process.Start(info);
                return process is not null;
            }
            catch (Win32Exception)
            {
                return false;
            }
        }
    }
}
