using System.Globalization;
using SurfaceModels.Core;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Tests;

public sealed class ExtxyzReaderTests : IDisposable
{
    private readonly string _path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.extxyz");

    public void Dispose() => File.Delete(_path);

    private static Structure ReadGaAs() =>
        ExtxyzReader.Read(Path.Combine(RepoPaths.FindRoot(), "python", "GaAs", "output", "garreau_beta2_2x4.extxyz"));

    [Fact]
    public void Read_GaAsFileWrittenByAse()
    {
        var culture = CultureInfo.CurrentCulture;
        Structure structure;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("fi-FI");
            structure = ReadGaAs();
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }

        Assert.Equal(50, structure.Atoms.Count);
        Assert.Equal(28, structure.Atoms.Count(atom => atom.Element == "As"));
        Assert.Equal(22, structure.Atoms.Count(atom => atom.Element == "Ga"));
        Assert.Equal(7, structure.Atoms.Select(atom => atom.Layer).Distinct().Count());
        Assert.Equal(7.994, structure.Cell[0].X, 3);
        Assert.Equal([true, true, false], structure.Pbc);
        Assert.Equal("beta2(2x4)", structure.Info["reconstruction"]);
    }

    [Fact]
    public void Read_RoundTripWithWriter()
    {
        var original = ReadGaAs();
        original.Atoms[0] = original.Atoms[0] with { SourceLabel = "As(1)", TableRow = 1 };
        original.Info["note"] = "a \"quoted\" C:\\new";
        ExtxyzWriter.Write(_path, original);

        var copy = ExtxyzReader.Read(_path);

        Assert.Equal(original.Atoms.Count, copy.Atoms.Count);
        foreach (var (expected, actual) in original.Atoms.Zip(copy.Atoms))
        {
            Assert.Equal(expected.Position.X, actual.Position.X, 1e-6);
            Assert.Equal(expected.Position.Y, actual.Position.Y, 1e-6);
            Assert.Equal(expected.Position.Z, actual.Position.Z, 1e-6);
            Assert.Equal(expected with { Position = default }, actual with { Position = default });
        }
        Assert.Equal(original.Info.ToList(), copy.Info.ToList());
    }

    [Fact]
    public void Read_Origin()
    {
        const string header = "4\nProperties=species:S:1:pos:R:3:origin:S:1\n";
        File.WriteAllText(_path, header + "As 0 0 0 table\nAs 0 0 1 symmetry\nAs 0 0 2 ideal_bulk\nAs 0 0 3 inferred\n");

        Assert.Equal([Origin.Table, Origin.Symmetry, Origin.IdealBulk, Origin.Inferred],
            ExtxyzReader.Read(_path).Atoms.Select(atom => atom.Origin));
    }

    [Fact]
    public void Read_WithoutOriginEveryAtomIsFromTheTable() =>
        Assert.All(ReadGaAs().Atoms, atom => Assert.Equal(Origin.Table, atom.Origin));

    [Theory]
    [InlineData("1\nProperties=species:S:1:pos:R:3:origin:S:1\nAs 0 0 0 Table\n", "line 3: origin 'Table' must be table")]
    [InlineData("x\n\n", "line 1: ")]
    [InlineData("2\npbc=\"T T F\"\nAs 0 0 0\n", "expected 2 atoms, found 1")]
    [InlineData("1\nLattice=\"1 2 3\"\nAs 0 0 0\n", "line 2: Lattice")]
    [InlineData("1\nProperties=species:S:1\nAs\n", "line 2: Properties")]
    [InlineData("1\n\nAs 0 0,5 0\n", "line 3: '0,5' is not a number")]
    [InlineData("1\n\nAs 0 0\n", "line 3: has 3 values, expected 4")]
    [InlineData("1\n\nAs 0 0 0\n1\n\nAs 0 0 0\n", "line 4: more than one frame")]
    public void Read_NamesFileAndLine(string text, string expected)
    {
        File.WriteAllText(_path, text);

        Assert.StartsWith($"{Path.GetFileName(_path)}: {expected}", Assert.Throws<FormatException>(() => ExtxyzReader.Read(_path)).Message);
    }
}
