using System.Globalization;
using SurfaceModels.Core;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;
using SurfaceModels.Tui;

namespace SurfaceModels.Tests;

public sealed class CellRepeatTests : IDisposable
{
    private const string Id = "gaas-001-beta2-2x4-garreau1996";

    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();
    private readonly ModelDefinition _model =
        ModelLoader.Load(Path.Combine(RepoPaths.FindRoot(), "models", "gaas", $"{Id}.yaml"));

    public void Dispose() => _root.Delete(recursive: true);

    private Structure Build() => StructureBuilder.Build(_model, BuildSettings.FromModel(_model));

    [Theory]
    [InlineData("2x3")]
    [InlineData("2 3")]
    [InlineData("2×3")]
    [InlineData("2X3")]
    [InlineData(" 2 x  3 ")]
    [InlineData("2 × 3")]
    public void TryParse_AcceptedForms(string text)
    {
        Assert.True(CellRepeat.TryParse(text, out var repeat));
        Assert.Equal(new CellRepeat(2, 3), repeat);
    }

    [Theory]
    [InlineData("")]
    [InlineData("0x2")]
    [InlineData("2")]
    [InlineData("23")]
    [InlineData("2x2x2")]
    [InlineData("21x1")]
    [InlineData("1x21")]
    [InlineData("a x b")]
    [InlineData("-1x2")]
    [InlineData("1.5x2")]
    [InlineData("99999999999x1")]
    public void TryParse_Refused(string text) => Assert.False(CellRepeat.TryParse(text, out _));

    [Fact]
    public void TryParse_TakesTheLimits()
    {
        Assert.True(CellRepeat.TryParse("1x20", out var repeat));
        Assert.Equal(new CellRepeat(1, 20), repeat);
    }

    [Fact]
    public void Repeat_CopiesTheLabelsAndMultipliesTheCell()
    {
        var single = Build();

        var repeated = single.Repeat(new CellRepeat(2, 3));

        Assert.Equal(300, repeated.Atoms.Count);
        Assert.Equal(2 * single.Cell[0].X, repeated.Cell[0].X, 1e-9);
        Assert.Equal(3 * single.Cell[1].Y, repeated.Cell[1].Y, 1e-9);
        Assert.Equal(single.Cell[2], repeated.Cell[2]);
        Assert.Equal([true, true, false], repeated.Pbc);
        Assert.Equal("2x3", repeated.Info["repeat"]);
        Assert.False(single.Info.ContainsKey("repeat"));
        Assert.Equal(50, single.Atoms.Count);
        for (var i = 0; i < 300; i++)
            Assert.Equal(single.Atoms[i % 50] with { Position = default }, repeated.Atoms[i] with { Position = default });
        // The second cell is one step along the second vector: x is the outer loop
        Assert.Equal(single.Atoms[0].Position + single.Cell[1], repeated.Atoms[50].Position);
    }

    [Fact]
    public void Repeat_OfOneCellChangesNothing()
    {
        var single = Build();

        var repeated = single.Repeat(CellRepeat.Single);

        Assert.Equal(single.Atoms, repeated.Atoms);
        Assert.Equal(single.Cell, repeated.Cell);
        Assert.Equal(single.Info.ToList(), repeated.Info.ToList());
    }

    [Fact]
    public void BuildAndSave_RepeatedFileHasItsOwnName()
    {
        var settings = BuildSettings.FromModel(_model);

        BuildOutput.BuildAndSave(_root.FullName, _model, settings, ["extxyz"]);
        var result = BuildOutput.BuildAndSave(_root.FullName, _model, settings, ["extxyz"], new CellRepeat(2, 3));

        Assert.StartsWith($"saved output/{Id}_2x3.extxyz · 300 atoms · ", result.Summary);
        Assert.Equal(300, ExtxyzReader.Read(Path.Combine(_root.FullName, "output", $"{Id}_2x3.extxyz")).Atoms.Count);
        Assert.Equal(50, ExtxyzReader.Read(Path.Combine(_root.FullName, "output", $"{Id}.extxyz")).Atoms.Count);
    }

    [AseFact]
    public void Repeat_IsTheSameAsInAse()
    {
        var single = Path.Combine(_root.FullName, "single.extxyz");
        ExtxyzWriter.Write(single, Build());
        var repeated = Build().Repeat(new CellRepeat(2, 3));

        const string script = """
            import sys
            from ase.io import read
            a = read(sys.argv[1]).repeat((2, 3, 1))
            for v in a.cell:
                print(*v)
            for s, p, t, l in zip(a.symbols, a.positions, a.get_tags(), a.arrays['source_label']):
                print(s, *p, t, l)
            """;
        var (exitCode, output) = AseFactAttribute.RunPython("-c", script, single);

        Assert.True(exitCode == 0, output);
        var lines = output.Trim().ReplaceLineEndings("\n").Split('\n').Select(line => line.Split(' ')).ToList();
        Assert.Equal(303, lines.Count);
        for (var i = 0; i < 3; i++)
            AssertSame(repeated.Cell[i], lines[i]);
        foreach (var (atom, line) in repeated.Atoms.Zip(lines.Skip(3)))
        {
            Assert.Equal(atom.Element, line[0]);
            AssertSame(atom.Position, line[1..4]);
            Assert.Equal($"{atom.Layer}", line[4]);
            Assert.Equal(atom.SourceLabel == "" ? "_" : atom.SourceLabel, line[5]);
        }

        // The saved single cell has 8 decimals
        static void AssertSame(Vec3 expected, string[] actual)
        {
            var numbers = actual.Select(text => double.Parse(text, CultureInfo.InvariantCulture)).ToArray();
            Assert.Equal(expected.X, numbers[0], 1e-6);
            Assert.Equal(expected.Y, numbers[1], 1e-6);
            Assert.Equal(expected.Z, numbers[2], 1e-6);
        }
    }
}
