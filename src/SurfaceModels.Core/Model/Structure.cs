namespace SurfaceModels.Core.Model;

public class Structure
{
    public List<Atom> Atoms { get; init; } = [];

    /// <summary>The three cell vectors in Å; a zero third vector means no periodicity in z.</summary>
    public Vec3[] Cell { get; init; } = new Vec3[3];

    public bool[] Pbc { get; init; } = [true, true, false];

    /// <summary>Metadata, written in insertion order.</summary>
    public OrderedDictionary<string, string> Info { get; init; } = [];
}
