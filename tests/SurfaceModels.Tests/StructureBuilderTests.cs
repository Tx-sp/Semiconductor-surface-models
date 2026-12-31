using System.Globalization;
using SurfaceModels.Core;
using SurfaceModels.Core.Building;
using SurfaceModels.Core.IO;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;
using Xunit.Abstractions;

namespace SurfaceModels.Tests;

public class StructureBuilderTests(ITestOutputHelper output)
{
    private const double A0 = 5.6526;
    private static readonly string Root = RepoPaths.FindRoot();

    // One Si atom per layer, everything below the first layer is ideal
    private const string SiYaml = """
        id: si
        material: Si
        surface_name: "(001)"
        reconstruction: (1x1)
        name: Test
        source: {citation: Nobody}
        crystal: {structure: diamond, elements: [Si], surface: "001", a0: 5.43}
        cell: {a1: [1, 0], a2: [0, 1]}
        coordinates:
          reader: fractional
          xy_units: cell
          z_units: a0
          z_direction: up
          columns: [element, layer, x, y, z]
          rows:
            - [Si, 1, 0.0, 0.0, 0.0]
        bulk: {reference_layer: 1, complete_reference_layer: true, ideal_below: true}
        """;

    private static ModelDefinition LoadGaAs() =>
        ModelLoader.Load(Path.Combine(Root, "models", "gaas", "gaas-001-beta2-2x4-garreau1996.yaml"));

    private static Structure Build(double a0 = A0, int layers = 7, double vacuum = 10) =>
        StructureBuilder.Build(LoadGaAs(), new BuildSettings(a0, layers, vacuum));

    [Fact]
    public void GaAs_MatchesThePythonOutput()
    {
        var python = ExtxyzReader.Read(Path.Combine(Root, "python", "GaAs", "output", "garreau_beta2_2x4.extxyz"));
        var built = Build();

        Assert.Equal(50, built.Atoms.Count);
        Assert.Equal(python.Atoms.Count, built.Atoms.Count);
        Assert.Equal(28, built.Atoms.Count(atom => atom.Element == "As"));
        Assert.Equal(22, built.Atoms.Count(atom => atom.Element == "Ga"));
        for (var i = 0; i < 3; i++)
        {
            Assert.Equal(python.Cell[i].X, built.Cell[i].X, 1e-6);
            Assert.Equal(python.Cell[i].Y, built.Cell[i].Y, 1e-6);
            Assert.Equal(python.Cell[i].Z, built.Cell[i].Z, 1e-6);
        }
        Assert.Equal(python.Pbc, built.Pbc);

        // Each built atom takes the nearest unused Python atom of the same element and layer
        var unused = python.Atoms.Select((atom, index) => (Atom: atom, Index: index)).ToList();
        var maxDeviation = 0.0;
        var sameOrder = true;
        for (var i = 0; i < built.Atoms.Count; i++)
        {
            var atom = built.Atoms[i];
            var candidates = unused.Where(entry => entry.Atom.Element == atom.Element && entry.Atom.Layer == atom.Layer).ToList();
            Assert.True(candidates.Count > 0, $"no Python atom left for atom {i} ({atom.Element}, layer {atom.Layer})");
            var nearest = candidates.MinBy(entry => Length(entry.Atom.Position - atom.Position));
            var deviation = Length(nearest.Atom.Position - atom.Position);
            Assert.True(deviation < 1e-4, $"atom {i} ({atom.SourceLabel}) is {deviation:E2} Å from the nearest Python atom");
            maxDeviation = Math.Max(maxDeviation, deviation);
            sameOrder &= nearest.Index == i;
            unused.Remove(nearest);
        }

        output.WriteLine(string.Create(CultureInfo.InvariantCulture,
            $"max position deviation from the Python file: {maxDeviation:E3} Å; atom order {(sameOrder ? "matches" : "differs")}"));
    }

    [Theory]
    [InlineData(4, 26)]
    [InlineData(5, 34)]
    [InlineData(7, 50)]
    [InlineData(12, 90)]
    public void Layers_AddEightAtomsEach(int layers, int atoms)
    {
        var structure = Build(layers: layers);

        Assert.Equal(atoms, structure.Atoms.Count);
        Assert.Equal(layers, structure.Atoms.Max(atom => atom.Layer));
    }

    [Fact]
    public void Layers_BelowTheMinimumThrow()
    {
        Assert.Contains("at least 4 layers", Assert.Throws<ArgumentException>(() => Build(layers: 3)).Message);
    }

    [Theory]
    [InlineData(0, 7, 10, "A0: ")]
    [InlineData(double.NaN, 7, 10, "A0: ")]
    [InlineData(A0, 7, -1, "vacuum: ")]
    public void Settings_AreChecked(double a0, int layers, double vacuum, string expected)
    {
        Assert.StartsWith(expected, Assert.Throws<ArgumentException>(() => Build(a0, layers, vacuum)).Message);
    }

    [Fact]
    public void A0_ScalesAllDistances()
    {
        var small = Build();
        var large = Build(a0: 6.0);
        var ratio = 6.0 / A0;

        for (var i = 0; i < small.Atoms.Count; i++)
        {
            for (var j = i + 1; j < small.Atoms.Count; j++)
            {
                var expected = Length(small.Atoms[j].Position - small.Atoms[i].Position) * ratio;
                var actual = Length(large.Atoms[j].Position - large.Atoms[i].Position);
                Assert.True(Math.Abs(actual - expected) <= 1e-9 * expected, $"atoms {i}, {j}: {actual} vs {expected}");
            }
        }
        Assert.Equal(small.Cell[0].X * ratio, large.Cell[0].X, 1e-9);
        Assert.Equal(small.Cell[1].Y * ratio, large.Cell[1].Y, 1e-9);
    }

    [Fact]
    public void Vacuum_IsAddedOnBothSides()
    {
        var structure = Build(vacuum: 7.5);
        var zMin = structure.Atoms.Min(atom => atom.Position.Z);
        var zMax = structure.Atoms.Max(atom => atom.Position.Z);

        Assert.Equal(7.5, zMin, 1e-9);
        Assert.Equal(7.5, structure.Cell[2].Z - zMax, 1e-9);
    }

    [Fact]
    public void Labels_AndOrigins()
    {
        var structure = Build();
        var a2 = structure.Cell[1].Y;

        Assert.Equal(9, structure.Atoms.Count(atom => atom.Origin == Origin.Table));
        Assert.Equal(22, structure.Atoms.Count(atom => atom.Origin is Origin.Table or Origin.Symmetry));

        var ga11 = structure.Atoms.Single(atom => atom.SourceLabel == "Ga(11)");
        Assert.Equal(Origin.Table, ga11.Origin);
        Assert.Equal(0.762 * a2, ga11.Position.Y, 1e-9);

        var ideal = structure.Atoms.Where(atom => atom.Origin == Origin.IdealBulk).ToList();
        Assert.Equal(28, ideal.Count);
        Assert.All(ideal, atom => Assert.Equal("", atom.SourceLabel));
        Assert.All(ideal, atom => Assert.Equal(0, atom.TableRow));
        Assert.All(structure.Atoms.Where(atom => atom.Origin == Origin.Symmetry), atom => Assert.EndsWith("'", atom.SourceLabel));
    }

    [Fact]
    public void Info_NamesTheSourceAndSettings()
    {
        var info = Build().Info;

        Assert.Equal("10.1103/PhysRevB.54.17638", info["source_doi"]);
        Assert.Equal("Table I", info["source_table"]);
        Assert.Equal("beta2(2x4)", info["reconstruction"]);
        Assert.Equal("gaas-001-beta2-2x4-garreau1996", info["model"]);
        Assert.Equal("5.6526", info["lattice_constant_angstrom"]);
        Assert.Equal("7", info["total_layers"]);
        Assert.Equal("10", info["vacuum"]);
        Assert.Equal("Ga(11) y 0.738 -> 0.762", info["fixes"]);
    }

    [Fact]
    public void Bonds_MatchTableII()
    {
        var structure = Build();

        var dimer = LabelGeometry.Shortest(structure, atom => atom.SourceLabel == "As(1)", atom => atom.SourceLabel == "As(1)'");
        var backBond = LabelGeometry.Shortest(structure, atom => atom.SourceLabel == "Ga(11)", atom => atom.SourceLabel == "As(10)");

        Assert.Equal(2.510, Math.Round(dimer!.Value, 3));
        Assert.Equal(2.373, Math.Round(backBond!.Value, 3));
    }

    [Fact]
    public void Bonds_AlongADirectionSkipTheOtherPairs()
    {
        var structure = Build();

        Assert.Equal(3.709, Math.Round(LabelGeometry.Bond(structure, "Ga(11)", "Ga(11)", "x")!.Value, 3));
        Assert.Equal(3.613, Math.Round(LabelGeometry.Bond(structure, "Ga(11)", "Ga(11)", "y")!.Value, 3));
        Assert.Equal(3.613, Math.Round(LabelGeometry.Bond(structure, "Ga(11)", "Ga(11)")!.Value, 3));
    }

    [Fact]
    public void PaperChecks_AllGaAsValuesAreWithinTolerance()
    {
        var checks = PaperCheck.All(LoadGaAs().Validation, Build());

        Assert.Equal(9, checks.Count);
        Assert.All(checks, check => Assert.True(check.IsWithin, $"{check.Name}: {check.Difference}"));
    }

    [Theory]
    [InlineData(2.510, true)]
    [InlineData(2.5104, true)] // 0.010 after rounding to 3 decimals
    [InlineData(2.4896, true)]
    [InlineData(2.511, false)]
    [InlineData(null, false)]
    public void PaperCheck_ComparesRoundedToThreeDecimals(double? model, bool expected)
    {
        Assert.Equal(expected, new PaperCheck("bond", model, "2.50").IsWithin);
    }

    [Fact]
    public void Diamond_WithOneElementBuilds()
    {
        var structure = StructureBuilder.Build(ModelLoader.Parse(SiYaml), new BuildSettings(5.43, 6, 10));

        Assert.Equal(6, structure.Atoms.Count);
        Assert.All(structure.Atoms, atom => Assert.Equal("Si", atom.Element));
        Assert.Equal(5.43 * Math.Sqrt(3) / 4, LabelGeometry.Shortest(structure, _ => true, _ => true)!.Value, 1e-9);
    }

    [Theory]
    [InlineData("complete_reference_layer: true, ideal_below: true")]
    [InlineData("complete_reference_layer: true")]
    [InlineData("ideal_below: true")]
    public void IdealLayers_AreOnlySupportedFor001(string bulk)
    {
        var model = ModelLoader.Parse(SiYaml
            .Replace("surface: \"001\"", "surface: \"111\"")
            .Replace("complete_reference_layer: true, ideal_below: true", bulk));

        var error = Assert.Throws<NotImplementedException>(() => StructureBuilder.Build(model, new BuildSettings(5.43, 6, 10)));

        Assert.Equal("crystal.surface '111': ideal layers are only supported for 001 yet", error.Message);
    }

    [Fact]
    public void Surface111_WithoutIdealLayersBuilds()
    {
        var model = ModelLoader.Parse(SiYaml.Replace("surface: \"001\"", "surface: \"111\"")
            .Replace("bulk: {reference_layer: 1, complete_reference_layer: true, ideal_below: true}", "bulk:"));

        Assert.Single(StructureBuilder.Build(model, new BuildSettings(5.43, 1, 10)).Atoms);
    }

    [Fact]
    public void Fixes_ReplaceTheTableValue()
    {
        var model = LoadGaAs();
        model.Fixes[0].Used = 0.738; // back to the printed value

        var ga11 = StructureBuilder.Build(model, BuildSettings.FromModel(model)).Atoms.Single(atom => atom.SourceLabel == "Ga(11)");

        Assert.Equal(0.738 * 4 * A0 / Math.Sqrt(2), ga11.Position.Y, 1e-9);
    }

    [Theory]
    [InlineData("cartesian")]
    [InlineData("ideal_displacement")]
    public void OtherReaders_AreNotWrittenYet(string reader)
    {
        var model = LoadGaAs();
        model.Coordinates.Reader = reader;

        Assert.Contains(reader, Assert.Throws<NotImplementedException>(() => StructureBuilder.Build(model, BuildSettings.FromModel(model))).Message);
    }

    [Fact]
    public void ExtxyzRoundTrip_KeepsLabelsAndOrigins()
    {
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.extxyz");
        try
        {
            var built = Build();
            ExtxyzWriter.Write(path, built);
            var copy = ExtxyzReader.Read(path);

            Assert.Equal(built.Atoms.Select(atom => atom.SourceLabel), copy.Atoms.Select(atom => atom.SourceLabel));
            Assert.Equal(built.Info.ToList(), copy.Info.ToList());
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static double Length(Vec3 v) => Math.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
}
