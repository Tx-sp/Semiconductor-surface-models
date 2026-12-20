using System.ComponentModel;
using System.Diagnostics;

namespace SurfaceModels.Tests;

// A test that is skipped when python with ase is not on PATH.
public sealed class AseFactAttribute : FactAttribute
{
    private static readonly Lazy<bool> HasAse = new(() =>
    {
        try
        {
            return RunPython("-c", "import ase.io").ExitCode == 0;
        }
        catch (Win32Exception) // python not found
        {
            return false;
        }
    });

    public AseFactAttribute()
    {
        if (!HasAse.Value)
            Skip = "python with ase is not on PATH";
    }

    // Runs python and returns its exit code and output (stdout, then stderr).
    public static (int ExitCode, string Output) RunPython(params string[] arguments)
    {
        var start = new ProcessStartInfo("python", arguments) { RedirectStandardOutput = true, RedirectStandardError = true };
        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        var output = process.StandardOutput.ReadToEnd();
        process.WaitForExit();
        return (process.ExitCode, output + errors.Result);
    }
}
