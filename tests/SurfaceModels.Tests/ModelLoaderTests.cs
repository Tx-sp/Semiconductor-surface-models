using SurfaceModels.Core;
using SurfaceModels.Core.Models;

namespace SurfaceModels.Tests;

public class ModelLoaderTests
{
    private const string SmallYaml = """
        id: test
        material: GaAs
        surface_name: "(001)"
        reconstruction: (1x1)
        name: Test
        source: {citation: Nobody}
        crystal: {structure: zincblende, elements: [Ga, As], surface: "001", a0: 5.65}
        cell: {a1: [1, 0], a2: [0, 1]}
        coordinates:
          reader: fractional
          xy_units: cell
          z_units: a0
          z_direction: up
          columns: [element, layer, x, y, z]
          rows:
            - [As, 1, 0.5, 0.25, 0.75]
            - [Ga, 2, 0.0, 0.25, 0.50]
        fixes:
        """;

    private static string ModelFolder => Path.Combine(RepoPaths.FindRoot(), "models");

    private static ModelDefinition LoadGaAs() =>
        ModelLoader.Load(Path.Combine(ModelFolder, "gaas", "gaas-001-beta2-2x4-garreau1996.yaml"));

    [Fact]
    public void Load_GaAsModel()
    {
        var model = LoadGaAs();

        Assert.Equal("gaas-001-beta2-2x4-garreau1996", model.Id);
        Assert.Null(model.Variant);
        Assert.Equal("10.1103/PhysRevB.54.17638", model.Source.Doi);
        Assert.Equal(5.6526, model.Crystal.A0);
        Assert.Equal([0, 4], model.Cell.A2);
        Assert.Equal(7, model.Defaults.TotalLayers);
        Assert.Equal(4, model.Bulk.ReferenceLayer);
        Assert.Equal([0, 0], model.Bulk.ReferenceOffset);
        Assert.True(model.Bulk.CompleteReferenceLayer);
        Assert.True(model.Bulk.IdealBelow);
        Assert.Equal(8, model.Validation.Bonds.Count);

        Assert.Equal(9, model.Coordinates.Rows.Count);
        var ga11 = model.Coordinates.Rows.Single(row => row.Label == "Ga(11)");
        Assert.Equal(0.762, ga11.Y);
        Assert.Equal(0.25, ga11.Extra["mirror_x"]);

        var fix = Assert.Single(model.Fixes);
        Assert.Equal(0.738, fix.Printed);
        Assert.Equal(ga11.Y, fix.Used);
    }

    [Fact]
    public void Mirror_AtIsANumberOrARowColumn()
    {
        var model = LoadGaAs();
        var mirrors = model.Symmetry.Ops.Select(op => op.Mirror!).ToList();
        var rows = model.Coordinates.Rows;

        Assert.Equal(["x", "y"], mirrors.Select(mirror => mirror.Axis));
        Assert.Equal(0.50, mirrors[0].AtFor(rows[0]));
        Assert.Equal(0.25, mirrors[0].AtFor(rows[8]));
        Assert.Equal(0.375, mirrors[1].AtFor(rows[0]));
    }

    [Fact]
    public void Rows_WithoutLabelColumn_AreNamedElementAndRowNumber()
    {
        var model = ModelLoader.Parse(SmallYaml);
        model.Validate();

        Assert.Equal(["As1", "Ga2"], model.Coordinates.Rows.Select(row => row.Label));
    }

    [Theory]
    [InlineData("[Ga, 2, 0.0, 0.25, 0.50]", "[Ga, 2, 0.0, 0.25]", "coordinates.rows[2]: has 4 values, expected 5")]
    [InlineData("[Ga, 2, 0.0, 0.25, 0.50]", "[Ga, 2, abc, 0.25, 0.50]", "coordinates.rows[2].x: 'abc' is not a number")]
    [InlineData("id: test", "id: \"\"", "id: must not be empty")]
    [InlineData("a0: 5.65", "a0: 0", "crystal.a0: must be a positive number")]
    [InlineData("structure: zincblende", "structure: wurtzite", "crystal.structure: must be zincblende or diamond, got 'wurtzite'")]
    [InlineData("surface: \"001\"", "surface: \"110\"", "crystal.surface: must be 001 or 111, got '110'")]
    [InlineData("elements: [Ga, As]", "elements: [Ga]", "crystal.elements: zincblende needs exactly 2 different elements, got [Ga]")]
    [InlineData("elements: [Ga, As]", "elements: [Ga, Ga]", "crystal.elements: zincblende needs exactly 2 different elements, got [Ga, Ga]")]
    [InlineData("structure: zincblende", "structure: diamond", "crystal.elements: diamond needs exactly 1 element, got [Ga, As]")]
    [InlineData("a2: [0, 1]", "a2: [0, 1, 0]", "cell: a1 and a2 must have two values each")]
    [InlineData("reader: fractional", "reader: polar", "coordinates.reader: must be one of")]
    [InlineData("fixes:", "fixes: [{label: As9, field: y, printed: 1, used: 2}]", "fixes[1].label: no row is labelled 'As9'")]
    [InlineData("fixes:", "fixes: [{label: As1, field: w, printed: 1, used: 2}]", "fixes[1].field: must be x, y, z")]
    [InlineData("fixes:", "bulk: {ideal_below: true}", "bulk.reference_layer: is needed")]
    [InlineData("fixes:", "bulk: {reference_layer: 3}", "bulk.reference_layer: no row is in layer 3")]
    [InlineData("fixes:", "bulk: {reference_layer: 2, reference_offset: [0]}", "bulk.reference_offset: must have two numbers")]
    [InlineData("fixes:", "validation: {bonds: [[As1, Ga2, 2.4, x], [As1, Ga2, 2.4, z]]}", "validation.bonds[2]: the 4th item must be x or y, got 'z'")]
    [InlineData("fixes:", "validation: {bonds: [[As1, Ga2, 2.4, x, y]]}", "validation.bonds[1]: has 5 items, expected 3 or 4")]
    [InlineData("fixes:", "validation: {bonds: [[As1, Ga2]]}", "validation.bonds[1]: has 2 items, expected 3 or 4")]
    [InlineData("fixes:", "validation: {bonds: [[As1, Ga2, \"2,4\"]]}", "validation.bonds[1]: the 3rd item must be a number with a decimal point, got '2,4'")]
    [InlineData("fixes:", "validation: {heights: [[As1, Ga2, 1.4], [As1, Ga2, 1.4, x]]}", "validation.heights[2]: has 4 items, expected 3")]
    [InlineData("fixes:", "validation: {heights: [[As1, Ga2]]}", "validation.heights[1]: has 2 items, expected 3")]
    [InlineData("fixes:", "validation: {heights: [[As1, Ga2, high]]}", "validation.heights[1]: the 3rd item must be a number with a decimal point, got 'high'")]
    [InlineData("fixes:", "validation: {tolerance: 0}", "validation.tolerance: must be a positive number, got 0")]
    [InlineData("fixes:", "validation: {tolerance: -1}", "validation.tolerance: must be a positive number")]
    [InlineData("fixes:", "validation: {tolerance: NaN}", "validation.tolerance: must be a positive number")]
    public void Validate_NamesTheProblem(string old, string replacement, string expected)
    {
        var model = ModelLoader.Parse(SmallYaml.Replace(old, replacement));

        Assert.StartsWith(expected, Assert.Throws<ModelException>(model.Validate).Message);
    }

    [Fact]
    public void Validate_NeedsAtLeastOneRow()
    {
        var model = ModelLoader.Parse(SmallYaml[..SmallYaml.IndexOf("  rows:", StringComparison.Ordinal)] + "  rows: []");

        Assert.Equal("coordinates.rows: needs at least one row", Assert.Throws<ModelException>(model.Validate).Message);
    }

    [Theory]
    [InlineData("validation: {table: Table II}", 0.01)]
    [InlineData("validation: {tolerance: 0.05}", 0.05)]
    public void Tolerance_IsOptional(string validation, double expected)
    {
        var model = ModelLoader.Parse(SmallYaml.Replace("fixes:", validation));
        model.Validate();

        Assert.Equal(expected, model.Validation.Tolerance);
    }

    [Theory]
    [InlineData("a0: 5.65", "a0: big", "crystal.a0: 'big' is not a number")]
    [InlineData("a0: 5.65", "a0: \"5,65\"", "crystal.a0: '5,65' is not a number")]
    [InlineData(", a0: 5.65", "", "crystal.a0 is missing")]
    [InlineData("a1: [1, 0]", "a1: [1, b]", "cell.a1[2]: 'b' is not a number")]
    [InlineData("fixes:", "fixs:", "fixs: ")]
    [InlineData("fixes:", "bulk: {reference_layer: four}", "bulk.reference_layer: ")]
    [InlineData("fixes:", "validation: {bonds: [[As1, Ga2, 2.4, up]]}", "validation.bonds[1]: the 4th item must be x or y")]
    [InlineData("id: test", "id: [", "not valid yaml")]
    public void Load_NamesFileAndField(string old, string replacement, string expected)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, SmallYaml.Replace(old, replacement));

            Assert.StartsWith($"{Path.GetFileName(path)}: {expected}", Assert.Throws<ModelException>(() => ModelLoader.Load(path)).Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void LoadAll_ReadsEveryModelInTheRepo()
    {
        Assert.Contains(ModelLoader.LoadAll(ModelFolder), model => model.Material == "GaAs");
    }

    [Fact]
    public void LoadAll_ReportsBadFilesAndKeepsTheRest()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "bad.yaml"), "id: only");
            File.WriteAllText(Path.Combine(folder.CreateSubdirectory("sub").FullName, "good.yaml"), SmallYaml);
            var errors = new List<ModelException>();

            Assert.Single(ModelLoader.LoadAll(folder.FullName, errors.Add));
            Assert.Equal("bad.yaml: material is missing", Assert.Single(errors).Message);
            Assert.Throws<ModelException>(() => ModelLoader.LoadAll(folder.FullName));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
