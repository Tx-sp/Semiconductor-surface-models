namespace SurfaceModels.Core.Structures;

public class Structure
{
    public List<Atom> Atoms { get; init; } = [];

    // The three cell vectors in Å; a zero third vector means no periodicity in z.
    public Vec3[] Cell { get; init; } = new Vec3[3];

    public bool[] Pbc { get; init; } = [true, true, false];

    // Metadata, written in insertion order.
    public OrderedDictionary<string, string> Info { get; init; } = [];

    // A new structure of several cells along the first two cell vectors, never along z.
    // Same atom order as ase.Atoms.repeat((X, Y, 1)): whole cells one after the other, X is the outer loop.
    public Structure Repeat(CellRepeat repeat)
    {
        if (repeat.X < 1 || repeat.Y < 1)
            throw new ArgumentOutOfRangeException(nameof(repeat), repeat, "must be 1 or more in both directions");

        var atoms = new List<Atom>(Atoms.Count * repeat.X * repeat.Y);
        for (var i = 0; i < repeat.X; i++)
        {
            for (var j = 0; j < repeat.Y; j++)
            {
                var shift = i * Cell[0] + j * Cell[1];
                atoms.AddRange(Atoms.Select(atom => atom with { Position = atom.Position + shift }));
            }
        }

        var info = new OrderedDictionary<string, string>(Info);
        if (!repeat.IsSingle)
            info["repeat"] = repeat.ToString();
        return new Structure
        {
            Atoms = atoms,
            Cell = [repeat.X * Cell[0], repeat.Y * Cell[1], Cell[2]],
            Pbc = [.. Pbc],
            Info = info,
        };
    }
}
