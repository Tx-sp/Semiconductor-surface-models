import argparse
from pathlib import Path

from ase.io import read

# Bond lengths in Å stated by Tong et al. (1988), with Table I atom numbers.
# tong_7x7: LEED-optimized structure, Table III and Fig. 6
BONDS = [
    ("Adatom 1 - 13", 1, 13, 2.383),
    ("Adatom 1 - 28", 1, 28, 2.345),
    ("Dimer 26-27", 26, 27, 2.45),
    ("Below adatom 20-108", 20, 108, 2.18),
    ("Below adatom 24-109", 24, 109, 2.18),
    ("Second bilayer 110-116", 110, 116, 2.383),
]
# ideal_das_7x7: bulk DAS model, dimer set to 2.60 Å, bulk bond 2.351 Å (Sec. III)
BONDS_IDEAL = [
    ("Dimer 26-27", 26, 27, 2.60),
    ("Second bilayer 110-116", 110, 116, 2.351),
]


def main():
    parser = argparse.ArgumentParser(description="Compare the Si(111)-(7x7) models with the bond lengths of Tong et al. (1988).")
    parser.add_argument("files", nargs="*", type=Path)
    args = parser.parse_args()
    output = Path(__file__).resolve().parent / "output"
    for path in args.files or [output / "tong_7x7.extxyz", output / "ideal_das_7x7.extxyz"]:
        slab = read(path)
        labels = list(slab.arrays["tong_atom"])
        print(f"\n{path.name}  ({len(slab)} atoms, A0 = {slab.info.get('lattice_constant_angstrom')} Å)")
        print("Bond (Å)                    Model   Paper  Difference")
        for name, p, q, reference in (BONDS_IDEAL if "ideal" in path.stem else BONDS):
            distance = slab.get_distance(labels.index(p), labels.index(q), mic=True)
            print(f"{name:<26} {distance:7.3f} {reference:7.3f} {distance - reference:+11.3f}")


if __name__ == "__main__":
    main()
