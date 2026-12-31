using System.Globalization;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tests;

public sealed class ExtxyzWriterTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.extxyz");

    public void Dispose() => File.Delete(_path);

    private static Structure TwoAtoms() => new()
    {
        Atoms =
        [
            new Atom { Element = "As", Position = new Vec3(1.5, 2.25, -0.125), Layer = 1, SourceLabel = "As (10)'", TableRow = 8, Origin = Origin.Symmetry },
            new Atom { Element = "Ga", Position = new Vec3(0, 1, 2), Layer = 5, Origin = Origin.IdealBulk },
        ],
        Cell = [new Vec3(7.5, 0, 0), new Vec3(0, 15.25, 0), default],
        Info = new() { ["name"] = "a \"quoted\" name", ["folder"] = @"C:\x" },
    };

    [Fact]
    public void Write_UsesPointsInFinnishLocale()
    {
        var culture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fi-FI");
            ExtxyzWriter.Write(_path, TwoAtoms());
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        Assert.Equal(
            [
                "2",
                "Lattice=\"7.50000000 0.00000000 0.00000000 0.00000000 15.25000000 0.00000000 0.00000000 0.00000000 0.00000000\" "
                + "Properties=species:S:1:pos:R:3:tags:I:1:source_label:S:1:table_row:I:1:origin:S:1 pbc=\"T T F\" "
                + "name=\"a \\\"quoted\\\" name\" folder=\"C:\\\\x\"",
                "As 1.50000000 2.25000000 -0.12500000 1 As_(10)' 8 symmetry",
                "Ga 0.00000000 1.00000000 2.00000000 5 _ 0 ideal_bulk",
            ],
            File.ReadAllLines(_path));
    }

    [AseFact]
    public void Write_IsReadByAse()
    {
        ExtxyzWriter.Write(_path, TwoAtoms());

        const string script = """
            import sys
            from ase.io import read
            a = read(sys.argv[1])
            print(len(a), *a.arrays['source_label'], *a.arrays['table_row'], *a.arrays['origin'], *a.get_tags())
            print(*a.pbc, a.cell[1, 1], a.cell[2, 2], a.positions[0, 2])
            print(a.info['name'], a.info['folder'])
            """;
        var (exitCode, output) = AseFactAttribute.RunPython("-c", script, _path);

        Assert.True(exitCode == 0, output);
        Assert.Equal(
            [
                "2 As_(10)' _ 8 0 symmetry ideal_bulk 1 5",
                "True True False 15.25 0.0 -0.125",
                @"a ""quoted"" name C:\x",
            ],
            output.Trim().ReplaceLineEndings("\n").Split('\n'));
    }
}
