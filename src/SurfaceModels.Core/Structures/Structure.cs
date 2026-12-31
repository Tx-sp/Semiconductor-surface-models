namespace SurfaceModels.Core.Structures;

public class Structure
{
    public List<Atom> Atoms { get; init; } = [];

    // The three cell vectors in Å; a zero third vector means no periodicity in z.
    public Vec3[] Cell { get; init; } = new Vec3[3];

    public bool[] Pbc { get; init; } = [true, true, false];

    // Metadata, written in insertion order.
    public OrderedDictionary<string, string> Info { get; init; } = [];
}
