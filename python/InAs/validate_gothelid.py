import argparse
from pathlib import Path

from ase.io import read

# Table II of Göthelid et al. (1999): atom numbers of Table I and the value in Å
BONDS = [
    ("Top dimer As(1)-As(1)", 1, 1, 2.47),
    ("Trench dimer As(10)-As(10)", 10, 10, 2.44),
    ("In(2)-As(4)", 2, 4, 2.60),
    ("In(2)-As(5)", 2, 5, 2.72),
    ("As(1)-In(2)", 1, 2, 2.70),
    ("As(1)-In(3)", 1, 3, 2.77),
    ("In(11)-As(10)", 11, 10, 2.61),
    ("In(11)-In(11')", 11, 11, 3.97),
]
HEIGHTS = [
    ("As(1)-In(2)", 1, 2, 2.09),
    ("As(4)-As(5)", 5, 4, 0.42),
    ("As(6)-As(7)", 7, 6, 0.25),
]


def main():
    parser = argparse.ArgumentParser(description="Compare the InAs beta2(2x4) model with Table II of Göthelid et al. (1999).")
    parser.add_argument("files", nargs="*", type=Path)
    args = parser.parse_args()
    output = Path(__file__).resolve().parent / "output"
    for path in args.files or [output / "gothelid_beta2_2x4.extxyz"]:
        slab = read(path)
        labels = slab.arrays["gothelid_atom"]
        print(f"\n{path.name}  ({len(slab)} atoms)")
        print("Bond (Å)                       Model  Table II  Difference")
        for name, p, q, reference in BONDS:
            i = list(labels).index(p)
            distance = min(slab.get_distance(i, j, mic=True) for j in range(len(slab)) if labels[j] == q and j != i)
            print(f"{name:<28} {distance:7.3f} {reference:9.2f} {distance - reference:+11.3f}")
        print("Height difference (Å)          Model  Table II  Difference")
        for name, p, q, reference in HEIGHTS:
            height = slab.positions[labels == p, 2].mean() - slab.positions[labels == q, 2].mean()
            print(f"{name:<28} {height:7.3f} {reference:9.2f} {height - reference:+11.3f}")


if __name__ == "__main__":
    main()
