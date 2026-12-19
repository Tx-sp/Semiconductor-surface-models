using SurfaceModels.Core;
using SurfaceModels.Core.Recipes;

namespace SurfaceModels.Tests;

public class RecipeTests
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

    private static string RecipeFolder => Path.Combine(RepoPaths.FindRoot(), "recipes");

    private static Recipe LoadGaAs() =>
        RecipeLoader.Load(Path.Combine(RecipeFolder, "gaas", "gaas-001-beta2-2x4-garreau1996.yaml"));

    [Fact]
    public void Load_GaAsRecipe()
    {
        var recipe = LoadGaAs();

        Assert.Equal("gaas-001-beta2-2x4-garreau1996", recipe.Id);
        Assert.Null(recipe.Variant);
        Assert.Equal("10.1103/PhysRevB.54.17638", recipe.Source.Doi);
        Assert.Equal(5.6526, recipe.Crystal.A0);
        Assert.Equal([0, 4], recipe.Cell.A2);
        Assert.Equal(7, recipe.Defaults.TotalLayers);
        Assert.Equal(4, recipe.Bulk.CompleteLayer);
        Assert.Equal(8, recipe.Validation.Bonds.Count);

        Assert.Equal(9, recipe.Coordinates.Rows.Count);
        var ga11 = recipe.Coordinates.Rows.Single(row => row.Label == "Ga(11)");
        Assert.Equal(0.762, ga11.Y);
        Assert.Equal(0.25, ga11.Extra["mirror_x"]);

        var fix = Assert.Single(recipe.Fixes);
        Assert.Equal(0.738, fix.Printed);
        Assert.Equal(ga11.Y, fix.Used);
    }

    [Fact]
    public void Mirror_AtIsANumberOrARowColumn()
    {
        var recipe = LoadGaAs();
        var mirrors = recipe.Symmetry.Ops.Select(op => op.Mirror!).ToList();
        var rows = recipe.Coordinates.Rows;

        Assert.Equal(["y", "x"], mirrors.Select(mirror => mirror.Axis));
        Assert.Equal(0.375, mirrors[0].AtFor(rows[0]));
        Assert.Equal(0.50, mirrors[1].AtFor(rows[0]));
        Assert.Equal(0.25, mirrors[1].AtFor(rows[8]));
    }

    [Fact]
    public void Rows_WithoutLabelColumn_AreNamedElementAndRowNumber()
    {
        var recipe = RecipeLoader.Parse(SmallYaml);
        recipe.Validate();

        Assert.Equal(["As1", "Ga2"], recipe.Coordinates.Rows.Select(row => row.Label));
    }

    [Theory]
    [InlineData("[Ga, 2, 0.0, 0.25, 0.50]", "[Ga, 2, 0.0, 0.25]", "coordinates.rows[2]: has 4 values, expected 5")]
    [InlineData("[Ga, 2, 0.0, 0.25, 0.50]", "[Ga, 2, abc, 0.25, 0.50]", "coordinates.rows[2].x: 'abc' is not a number")]
    [InlineData("id: test", "id: \"\"", "id: must not be empty")]
    [InlineData("a0: 5.65", "a0: 0", "crystal.a0: must be a positive number")]
    [InlineData("a2: [0, 1]", "a2: [0, 1, 0]", "cell: a1 and a2 must have two values each")]
    [InlineData("reader: fractional", "reader: polar", "coordinates.reader: must be one of")]
    [InlineData("fixes:", "fixes: [{label: As9, field: y, printed: 1, used: 2}]", "fixes[1].label: no row is labelled 'As9'")]
    public void Validate_NamesTheProblem(string old, string replacement, string expected)
    {
        var recipe = RecipeLoader.Parse(SmallYaml.Replace(old, replacement));

        Assert.StartsWith(expected, Assert.Throws<RecipeException>(recipe.Validate).Message);
    }

    [Theory]
    [InlineData("a0: 5.65", "a0: big", "crystal.a0: 'big' is not a number")]
    [InlineData("a0: 5.65", "a0: \"5,65\"", "crystal.a0: '5,65' is not a number")]
    [InlineData(", a0: 5.65", "", "crystal.a0 is missing")]
    [InlineData("a1: [1, 0]", "a1: [1, b]", "cell.a1[2]: 'b' is not a number")]
    [InlineData("fixes:", "fixs:", "fixs: ")]
    [InlineData("fixes:", "bulk: {complete_layer: four}", "bulk.complete_layer: ")]
    [InlineData("id: test", "id: [", "not valid yaml")]
    public void Load_NamesFileAndField(string old, string replacement, string expected)
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllText(path, SmallYaml.Replace(old, replacement));

            Assert.StartsWith($"{Path.GetFileName(path)}: {expected}", Assert.Throws<RecipeException>(() => RecipeLoader.Load(path)).Message);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void LoadAll_ReadsEveryRecipeInTheRepo()
    {
        Assert.Contains(RecipeLoader.LoadAll(RecipeFolder), recipe => recipe.Material == "GaAs");
    }

    [Fact]
    public void LoadAll_ReportsBadFilesAndKeepsTheRest()
    {
        var folder = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllText(Path.Combine(folder.FullName, "bad.yaml"), "id: only");
            File.WriteAllText(Path.Combine(folder.CreateSubdirectory("sub").FullName, "good.yaml"), SmallYaml);
            var errors = new List<RecipeException>();

            Assert.Single(RecipeLoader.LoadAll(folder.FullName, errors.Add));
            Assert.Equal("bad.yaml: material is missing", Assert.Single(errors).Message);
            Assert.Throws<RecipeException>(() => RecipeLoader.LoadAll(folder.FullName));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
