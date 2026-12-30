using System.Globalization;
using SurfaceModels.Core.Models;
using SurfaceModels.Core.Structures;

namespace SurfaceModels.Core.Building;

// Turns a model file into a slab. The steps run in the same order as the Python scripts,
// so the atoms come out in the same order:
//   a) fixes replace values in the table rows
//   b) the coordinate reader makes the table atoms and their symmetry copies
//   c) empty ideal sites of the reference layer are filled (bulk.complete_reference_layer)
//   d) ideal zincblende (001) layers are added below it down to TotalLayers (bulk.ideal_below)
//   e) units: x, y times the cell lengths, z times A0
//   f) cell and vacuum
public static class StructureBuilder
{
    private const double SameIdealSite = 0.05; // fractional, for "this ideal site already has a tabulated atom"

    // Lateral step of each layer below the reference layer, in units of a; repeats every four layers.
    private static readonly (double X, double Y)[] ZincblendeSteps = [(0, 0), (0.5, 0), (0.5, 0.5), (0, 0.5)];

    public static Structure Build(ModelDefinition model, BuildSettings settings)
    {
        model.Validate();
        Check(model, settings);
        var (n1, n2) = CellSize(model.Cell);

        var rows = ApplyFixes(model.Coordinates.Rows, model.Fixes);
        var atoms = CoordinateReaders.For(model.Coordinates.Reader).Read(model, rows);

        var bulk = model.Bulk;
        if (bulk.ReferenceLayer is { } reference)
        {
            var element = rows.First(row => row.Layer == reference).Element; // Validate checked there is exactly one
            var offset = (bulk.ReferenceOffset[0], bulk.ReferenceOffset[1]);
            if (bulk.CompleteReferenceLayer)
                CompleteLayer(atoms, reference, element, offset, bulk.ReferenceZ, n1, n2);
            if (bulk.IdealBelow)
                AddIdealLayers(atoms, model.Crystal.Elements, reference, element, offset, bulk.ReferenceZ, settings.TotalLayers, n1, n2);
        }

        return ToStructure(model, settings, atoms, n1, n2);
    }

    private static void Check(ModelDefinition model, BuildSettings settings)
    {
        if (model.Crystal.Surface != "001" && (model.Bulk.CompleteReferenceLayer || model.Bulk.IdealBelow))
            throw new NotImplementedException($"crystal.surface '{model.Crystal.Surface}': ideal layers are only supported for 001 yet");
        if (!double.IsFinite(settings.A0) || settings.A0 <= 0)
            throw new ArgumentException($"A0: must be larger than 0, got {settings.A0.ToString(CultureInfo.InvariantCulture)}");
        if (!double.IsFinite(settings.Vacuum) || settings.Vacuum < 0)
            throw new ArgumentException($"vacuum: must be 0 or more, got {settings.Vacuum.ToString(CultureInfo.InvariantCulture)}");
        if (settings.TotalLayers < model.Defaults.MinLayers)
            throw new ArgumentException($"layers: {model.Id} needs at least {model.Defaults.MinLayers} layers, got {settings.TotalLayers}");
        var deepest = model.Coordinates.Rows.Max(row => row.Layer);
        if (settings.TotalLayers < deepest)
            throw new ArgumentException($"layers: the table goes down to layer {deepest}, got {settings.TotalLayers}");
    }

    // Cell lengths in units of a; the builder handles rectangular cells of whole surface units only.
    private static (int N1, int N2) CellSize(CellInfo cell)
    {
        if (cell.A1[1] != 0 || cell.A2[0] != 0)
            throw new NotImplementedException("cell: only rectangular cells (a1 along x, a2 along y) are supported by the builder yet");
        return (Whole(cell.A1[0], "a1"), Whole(cell.A2[1], "a2"));

        static int Whole(double value, string name) =>
            value >= 1 && value == Math.Floor(value)
                ? (int)value
                : throw new ModelException($"cell.{name}: must be a whole number of surface units, got {value.ToString(CultureInfo.InvariantCulture)}");
    }

    // Rows keep their label; only the fixed field changes.
    private static List<TableRow> ApplyFixes(IReadOnlyList<TableRow> rows, List<Fix> fixes)
    {
        var result = rows.ToList();
        foreach (var fix in fixes)
        {
            var i = result.FindIndex(row => row.Label == fix.Label);
            result[i] = fix.Field switch
            {
                "x" => result[i] with { X = fix.Used },
                "y" => result[i] with { Y = fix.Used },
                "z" => result[i] with { Z = fix.Used },
                _ => result[i] with { Extra = new Dictionary<string, double>(result[i].Extra) { [fix.Field] = fix.Used } },
            };
        }
        return result;
    }

    // Ideal sites of one layer, as cell fractions: (i + ox, j + oy) * a for the whole surface units i, j of the cell.
    // i is the outer loop, like the Python scripts.
    private static IEnumerable<(double X, double Y)> IdealSites((double X, double Y) offset, int n1, int n2)
    {
        for (var i = 0; i < n1; i++)
        {
            for (var j = 0; j < n2; j++)
                yield return (FractionalReader.Wrap((i + offset.X) / n1), FractionalReader.Wrap((j + offset.Y) / n2));
        }
    }

    private static void CompleteLayer(List<FractionalAtom> atoms, int layer, string element, (double, double) offset, double z, int n1, int n2)
    {
        var tabulated = atoms.Where(atom => atom.Layer == layer).ToList();
        foreach (var (x, y) in IdealSites(offset, n1, n2))
        {
            var taken = tabulated.Any(atom =>
                Math.Abs(FractionalReader.PeriodicDelta(atom.X - x)) < SameIdealSite
                && Math.Abs(FractionalReader.PeriodicDelta(atom.Y - y)) < SameIdealSite);
            if (!taken)
                atoms.Add(new FractionalAtom(element, layer, x, y, z));
        }
    }

    // Zincblende (001): each layer is a0/4 lower, shifted by a/2 in x, then y, then back, and the element alternates.
    private static void AddIdealLayers(List<FractionalAtom> atoms, List<string> elements, int reference, string referenceElement,
        (double X, double Y) offset, double referenceZ, int totalLayers, int n1, int n2)
    {
        var other = elements.FirstOrDefault(element => element != referenceElement) ?? referenceElement; // diamond: one element
        for (var layer = reference + 1; layer <= totalLayers; layer++)
        {
            var n = layer - reference;
            var step = ZincblendeSteps[n % 4];
            var element = n % 2 == 0 ? referenceElement : other;
            foreach (var (x, y) in IdealSites((offset.X + step.X, offset.Y + step.Y), n1, n2))
                atoms.Add(new FractionalAtom(element, layer, x, y, referenceZ - n / 4.0));
        }
    }

    private static Structure ToStructure(ModelDefinition model, BuildSettings settings, List<FractionalAtom> atoms, int n1, int n2)
    {
        var a = settings.A0 / Math.Sqrt(2);
        var (a1, a2) = (n1 * a, n2 * a);
        var zMin = atoms.Min(atom => atom.Z) * settings.A0;
        var zMax = atoms.Max(atom => atom.Z) * settings.A0;
        // Like ASE center(vacuum, axis=2): lowest atom at z = vacuum, the same vacuum above the highest
        var shift = settings.Vacuum - zMin;

        var structure = new Structure
        {
            Atoms = atoms.Select(atom => new Atom
            {
                Element = atom.Element,
                Position = new Vec3(atom.X * a1, atom.Y * a2, atom.Z * settings.A0 + shift),
                Layer = atom.Layer,
                SourceLabel = atom.Label,
                TableRow = atom.TableRow,
                Origin = atom.Origin,
            }).ToList(),
            Cell = [new Vec3(a1, 0, 0), new Vec3(0, a2, 0), new Vec3(0, 0, zMax - zMin + 2 * settings.Vacuum)],
            Pbc = [true, true, false],
        };

        var info = structure.Info;
        if (model.Source.Doi is { } doi)
            info["source_doi"] = doi;
        if (model.Source.Table is { } table)
            info["source_table"] = table;
        info["reconstruction"] = model.Reconstruction;
        info["model"] = model.Id;
        info["lattice_constant_angstrom"] = Number(settings.A0);
        info["total_layers"] = settings.TotalLayers.ToString(CultureInfo.InvariantCulture);
        info["vacuum"] = Number(settings.Vacuum);
        info["fixes"] = model.Fixes.Count == 0
            ? "none"
            : string.Join("; ", model.Fixes.Select(fix => $"{fix.Label} {fix.Field} {Number(fix.Printed)} -> {Number(fix.Used)}"));
        return structure;
    }

    private static string Number(double value) => value.ToString("R", CultureInfo.InvariantCulture);
}
