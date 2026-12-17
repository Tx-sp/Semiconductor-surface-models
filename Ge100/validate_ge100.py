import argparse
from pathlib import Path

import numpy as np
from ase.io import read
from ase.neighborlist import neighbor_list

# Values stated in the text of Ferrer et al. (1995)
BULK_BOND = 2.450       # Ge bulk bond length in Å (sqrt(3)/4 * 5.658)
TILT = 19.0             # dimer tilt angle in degrees (19 ± 1)
DIMER_EXPANSION = 4.0   # dimer bond expansion with respect to bulk in %
ZIGZAG = 0.34           # zigzag amplitude of the dimer rows in Å (0.340 ± 0.005)
MAX_DISTORTION = 6.0    # largest bond length distortion in %


def main():
    parser = argparse.ArgumentParser(description="Compare Ge100 c(4x2) geometry with Ferrer et al. (1995).")
    parser.add_argument("files", nargs="*", type=Path)
    args = parser.parse_args()
    output = Path(__file__).resolve().parent / "output"
    files = args.files or [output / "c4x2.extxyz"]
    for path in files:
        slab = read(path)
        tags = slab.get_tags()
        print(f"\n{path.name}  ({len(slab)} atoms, {tags.max()} layers)")

        # Dimers: each top-layer atom paired with its nearest top-layer neighbor
        top = np.where(tags == 1)[0]
        dimers = set()
        for i in top:
            distances = [(slab.get_distance(i, j, mic=True), j) for j in top if j != i]
            dimers.add(tuple(sorted((i, min(distances)[1]))))
        lengths, tilts, centers = [], [], []
        for i, j in sorted(dimers):
            vector = slab.get_distance(i, j, mic=True, vector=True)
            lengths.append(np.linalg.norm(vector))
            tilts.append(np.degrees(np.arctan2(abs(vector[2]), np.linalg.norm(vector[:2]))))
            centers.append(slab.positions[i] + vector / 2)
        centers = np.array(centers)
        # Zigzag: spread of the dimer centers across the row (x), per row
        rows = np.round(centers[:, 0] / (slab.cell[0, 0] / 2) - 0.5) % 2
        zigzag = np.mean([np.ptp(centers[rows == r, 0]) for r in (0, 1)])

        # Largest bond distortion inside the four fitted layers
        i, j, d = neighbor_list("ijd", slab, 2.8)
        fitted = (tags[i] <= 4) & (tags[j] <= 4)
        distortion = np.max(np.abs(d[fitted] / BULK_BOND - 1)) * 100

        print("Quantity                 Model    Paper    Difference")
        print(f"Dimer bond (Å)        {np.mean(lengths):8.3f} {BULK_BOND * (1 + DIMER_EXPANSION / 100):8.3f} "
              f"{np.mean(lengths) - BULK_BOND * (1 + DIMER_EXPANSION / 100):+10.3f}")
        print(f"Dimer tilt (deg)      {np.mean(tilts):8.2f} {TILT:8.2f} {np.mean(tilts) - TILT:+10.2f}")
        print(f"Zigzag amplitude (Å)  {zigzag:8.3f} {ZIGZAG:8.3f} {zigzag - ZIGZAG:+10.3f}")
        print(f"Max distortion (%)    {distortion:8.2f} {MAX_DISTORTION:8.2f} {distortion - MAX_DISTORTION:+10.2f}")
        print(f"Bonds in all layers: {d.min():.3f} to {d.max():.3f} Å")


if __name__ == "__main__":
    main()
