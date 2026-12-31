import argparse
from pathlib import Path

from ase.io import read

# Table II of Garreau et al. (1996): atom numbers of Table I and the value in Å
BONDS = [
    ("Top dimer As(1)-As(1)", 1, 1, 2.51),
    ("Trench dimer As(10)-As(10)", 10, 10, 2.49),
    ("Ga(2)-As(4)", 2, 4, 2.37),
    ("Ga(2)-As(5)", 2, 5, 2.46),
    ("As(1)-Ga(2)", 1, 2, 2.36),
    ("As(1)-Ga(3)", 1, 3, 2.51),
    ("Ga(11)-As(10)", 11, 10, 2.37),
    ("Ga(11)-Ga(11')", 11, 11, 3.70),
]
HEIGHTS = [
    ("As(1)-Ga(2)", 1, 2, 1.77),
]


def main():
    parser = argparse.ArgumentParser(description="Compare the GaAs beta2(2x4) model with Table II of Garreau et al. (1996).")
    parser.add_argument("files", nargs="*", type=Path)
    args = parser.parse_args()
    output = Path(__file__).resolve().parent / "output"
    for path in args.files or [output / "garreau_beta2_2x4.extxyz"]:
        slab = read(path)
        labels = slab.arrays["garreau_atom"]
        print(f"\n{path.name}  ({len(slab)} atoms)")
        print("Bond (Å)                       Model  Table II  Difference")
        for name, p, q, reference in BONDS:
            i = list(labels).index(p)
            # Same-label pairs (dimers, Ga(11)-Ga(11')) lie along x, at the same y
            partners = [j for j in range(len(slab)) if labels[j] == q and j != i
                        and (p != q or abs(slab.get_distance(i, j, mic=True, vector=True)[1]) < 0.1)]
            distance = min(slab.get_distance(i, j, mic=True) for j in partners)
            print(f"{name:<28} {distance:7.3f} {reference:9.2f} {distance - reference:+11.3f}")
        print("Height difference (Å)          Model  Table II  Difference")
        for name, p, q, reference in HEIGHTS:
            height = slab.positions[labels == p, 2].mean() - slab.positions[labels == q, 2].mean()
            print(f"{name:<28} {height:7.3f} {reference:9.2f} {height - reference:+11.3f}")


if __name__ == "__main__":
    main()
