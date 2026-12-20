using System.Globalization;
using YamlDotNet.Core;
using YamlDotNet.Core.Events;
using YamlDotNet.RepresentationModel;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace SurfaceModels.Core.Models;

public static class ModelLoader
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

    // Reads and validates one model file.
    public static ModelDefinition Load(string path)
    {
        try
        {
            var model = Parse(File.ReadAllText(path));
            model.Validate();
            return model;
        }
        catch (Exception e) when (e is ModelException or IOException or UnauthorizedAccessException)
        {
            throw new ModelException($"{Path.GetFileName(path)}: {e.Message}", e);
        }
    }

    // Reads every *.yaml under a folder, sorted by path. A bad file stops the load,
    // unless onError is given: then it is reported there and skipped.
    public static List<ModelDefinition> LoadAll(string folder, Action<ModelException>? onError = null)
    {
        if (!Directory.Exists(folder))
            throw new ModelException($"{folder}: model folder not found");

        var models = new List<ModelDefinition>();
        foreach (var path in Directory.GetFiles(folder, "*.yaml", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            try
            {
                models.Add(Load(path));
            }
            catch (ModelException e) when (onError is not null)
            {
                onError(e);
            }
        }
        return models;
    }

    // Reads a model from yaml text. Does not call ModelDefinition.Validate.
    public static ModelDefinition Parse(string yaml)
    {
        YamlNode? root = null;
        try
        {
            var stream = new YamlStream();
            stream.Load(new StringReader(yaml));
            root = stream.Documents.Count > 0 ? stream.Documents[0].RootNode : null;
            if (root is not YamlMappingNode)
                throw new ModelException("expected 'field: value' lines at the top level");

            foreach (var field in RequiredFields)
            {
                if (IsMissing(root, field))
                    throw new ModelException($"{field} is missing");
            }
            return Deserializer.Deserialize<ModelDefinition>(yaml);
        }
        catch (YamlException e)
        {
            var field = root is null ? null : FieldAt(root, e.Start, "");
            var reason = e.InnerException?.Message ?? e.Message;
            throw new ModelException($"{(field is null ? "" : field + ": ")}{reason} (line {e.Start.Line})", e);
        }
        catch (InvalidOperationException e) when (root is null) // YamlDotNet throws this for an unclosed [ or {
        {
            throw new ModelException("not valid yaml, check for an unclosed bracket or quote", e);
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

    // Path of the innermost field that starts at a position, e.g. "crystal.a0".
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

    // Accepts only plain numbers with a decimal point, so a decimal comma is an error.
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
            throw new NotSupportedException("Models are only read");
    }
}
