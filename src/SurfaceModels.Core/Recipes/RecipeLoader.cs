using System.Globalization;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace SurfaceModels.Core.Recipes;

public static class RecipeLoader
{
    private static readonly string[] RequiredFields =
    [
        "id", "material", "surface_name", "reconstruction", "name",
        "source.citation",
        "crystal.structure", "crystal.elements", "crystal.surface", "crystal.a0",
        "cell.a1", "cell.a2",
        "coordinates.reader", "coordinates.xy_units", "coordinates.z_units", "coordinates.z_direction",
        "coordinates.columns", "coordinates.rows",
    ];

    private static readonly IDeserializer Deserializer = new DeserializerBuilder()
        .WithNamingConvention(UnderscoredNamingConvention.Instance)
        .WithTypeConverter(new StrictDoubleConverter())
        .Build();

    /// <summary>Reads and validates one recipe file.</summary>
    public static Recipe Load(string path)
    {
        try
        {
            var recipe = Parse(File.ReadAllText(path));
            recipe.Validate();
            return recipe;
        }
        catch (Exception e) when (e is RecipeException or IOException or UnauthorizedAccessException)
        {
            throw new RecipeException($"{Path.GetFileName(path)}: {e.Message}", e);
        }
    }

    /// <summary>
    /// Reads every *.yaml under a folder, sorted by path. A bad file stops the load,
    /// unless <paramref name="onError"/> is given: then it is reported there and skipped.
    /// </summary>
    public static List<Recipe> LoadAll(string folder, Action<RecipeException>? onError = null)
    {
        if (!Directory.Exists(folder))
            throw new RecipeException($"{folder}: recipe folder not found");

        var recipes = new List<Recipe>();
        foreach (var path in Directory.GetFiles(folder, "*.yaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            try
            {
                recipes.Add(Load(path));
            }
            catch (RecipeException e) when (onError is not null)
            {
                onError(e);
            }
        }
        return recipes;
    }

    /// <summary>Reads a recipe from yaml text. Does not call <see cref="Recipe.Validate"/>.</summary>
    public static Recipe Parse(string yaml)
    {
        YamlNode? root = null;
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(yaml));
            root = stream.Documents.Count > 0 ? stream.Documents[0].RootNode : null;
            if (root is not YamlMappingNode)
                throw new RecipeException("expected 'field: value' lines at the top level");

            foreach (var field in RequiredFields)
            {
                if (IsMissing(root, field))
                    throw new RecipeException($"{field} is missing");
            }
            return Deserializer.Deserialize<Recipe>(yaml);
        }
        catch (YamlException e)
        {
            var field = root is null ? null : FieldAt(root, e.Start, "");
            var reason = e.InnerException?.Message ?? e.Message;
            throw new RecipeException($"{(field is null ? "" : field + ": ")}{reason} (line {e.Start.Line})", e);
        }
        catch (InvalidOperationException e) when (root is null) // YamlDotNet throws this for an unclosed [ or {
        {
            throw new RecipeException("not valid yaml, check for an unclosed bracket or quote", e);
        }
    }

    private static bool IsMissing(YamlNode root, string field)
    {
        var node = root;
        foreach (var key in field.Split('.'))
        {
            if (node is not YamlMappingNode map || !map.Children.TryGetValue(new YamlScalarNode(key), out node))
                return true;
        }
        return node is YamlScalarNode { Style: ScalarStyle.Plain, Value: null or "" or "~" or "null" };
    }

    /// <summary>Path of the innermost field that starts at a position, e.g. "crystal.a0".</summary>
    private static string? FieldAt(YamlNode node, Mark mark, string path)
    {
        IEnumerable<(YamlNode Node, string Path)> children = node switch
        {
            YamlMappingNode map => map.Children.SelectMany(pair =>
            {
                var childPath = path == "" ? $"{pair.Key}" : $"{path}.{pair.Key}";
                return new[] { (pair.Key, childPath), (pair.Value, childPath) };
            }),
            YamlSequenceNode list => list.Children.Select((child, i) => (child, $"{path}[{i + 1}]")),
            _ => [],
        };
        foreach (var (child, childPath) in children)
        {
            if (FieldAt(child, mark, childPath) is { } found)
                return found;
        }
        return path != "" && node.Start.Line == mark.Line && node.Start.Column == mark.Column ? path : null;
    }

    /// <summary>Accepts only plain numbers with a decimal point, so a decimal comma is an error.</summary>
    private sealed class StrictDoubleConverter : IYamlTypeConverter
    {
        public bool Accepts(Type type) => type == typeof(double);

        public object ReadYaml(IParser parser, Type type, ObjectDeserializer rootDeserializer)
        {
            var scalar = parser.Consume<Scalar>();
            return double.TryParse(scalar.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
                ? value
                : throw new YamlException(scalar.Start, scalar.End, $"'{scalar.Value}' is not a number");
        }

        public void WriteYaml(IEmitter emitter, object? value, Type type, ObjectSerializer serializer) =>
            throw new NotSupportedException("Recipes are only read");
    }
}
