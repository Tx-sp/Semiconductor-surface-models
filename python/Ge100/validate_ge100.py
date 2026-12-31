import argparse
from pathlib import Path

import numpy as np
from ase.io import read
from ase.neighborlist import neighbor_list

BULK_BOND = 2.450  # Ge bulk bond length in Å (sqrt(3)/4 * 5.658)

# Values stated in the text of each paper
REFERENCES = {
    # Ferrer et al. (1995)
    "c4x2": {"dimer": BULK_BOND * 1.04, "tilt": 19.0, "height": None, "zigzag": 0.34, "distortion": 6.0},
    # Rossmann et al. (1992)
    "p2x1s": {"dimer": 2.44, "tilt": 0.0, "height": 0.0, "zigzag": None, "distortion": None},
    "p2x1a": {"dimer": 2.46, "tilt": 17.0, "height": 0.74, "zigzag": None, "distortion": None},
}


def row(label, model, reference, digits=3):
    paper = f"{reference:8.{digits}f}" if reference is not None else "       -"
    difference = f"{model - reference:+10.{digits}f}" if reference is not None else ""
    print(f"{label:<22}{model:8.{digits}f} {paper} {difference}")


def main():
    parser = argparse.ArgumentParser(description="Compare Ge100 geometries with Ferrer et al. (1995) and Rossmann et al. (1992).")
    parser.add_argument("files", nargs="*", type=Path)
    args = parser.parse_args()
    output = Path(__file__).resolve().parent / "output"
    files = args.files or [output / f"{name}.extxyz" for name in REFERENCES]
    for path in files:
        slab = read(path)
        references = REFERENCES[path.stem]
        tags = slab.get_tags()
        print(f"\n{path.name}  ({len(slab)} atoms, {tags.max()} layers)")

        # Dimers: each top-layer atom paired with its nearest top-layer neighbor
        top = np.where(tags == 1)[0]
        dimers = set()
        for i in top:
            distances = [(slab.get_distance(i, j, mic=True), j) for j in top if j != i]
            dimers.add(tuple(sorted((i, min(distances)[1]))))
        vectors = np.array([slab.get_distance(i, j, mic=True, vector=True) for i, j in sorted(dimers)])
        lengths = np.linalg.norm(vectors, axis=1)
        heights = np.abs(vectors[:, 2])
        tilts = np.degrees(np.arctan2(heights, np.linalg.norm(vectors[:, :2], axis=1)))

        i, j, d = neighbor_list("ijd", slab, 2.9)
        print("Quantity                 Model    Paper    Difference")
        row("Dimer bond (Å)", lengths.mean(), references["dimer"])
        row("Dimer tilt (deg)", tilts.mean(), references["tilt"], 2)
        row("Dimer height (Å)", heights.mean(), references["height"])
        if references["zigzag"] is not None:
            # Spread of the dimer centers across each of the two rows (x)
            centers = slab.positions[[p for p, _ in sorted(dimers)]] + vectors / 2
            rows = np.round(centers[:, 0] / (slab.cell[0, 0] / 2) - 0.5) % 2
            zigzag = np.mean([np.ptp(centers[rows == r, 0]) for r in (0, 1)])
            row("Zigzag amplitude (Å)", zigzag, references["zigzag"])
        if references["distortion"] is not None:
            fitted = (tags[i] <= 4) & (tags[j] <= 4)
            row("Max distortion (%)", np.max(np.abs(d[fitted] / BULK_BOND - 1)) * 100, references["distortion"], 2)
        print(f"Bonds in all layers: {d.min():.3f} to {d.max():.3f} Å")


if __name__ == "__main__":
    main()
