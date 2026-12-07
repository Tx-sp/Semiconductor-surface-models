from pathlib import Path

import numpy as np
from ase import Atoms
from ase.io import write
from ase.visualize import view

# ============================== Settings ==============================
A0 = 5.431                  # Si lattice constant in Å (experimental)
TOTAL_LAYERS = 7            # at least 5; layers below the fifth are ideal bulk
SHOW_GUI = True             # set False to only save the files
DISPLAY_REPEAT = (3, 3, 1)  # viewer only; the saved file is one cell

# ================================ Model ===============================
RECONSTRUCTION = "p(2x2)"
SOURCE_DOI = "10.1103/PhysRevB.51.14504"
CELL = [A0 * np.sqrt(2), A0 * np.sqrt(2), 0]
# Table IV of Ramstad et al. (1995): ideal site k, l, m and displacement dx, dy, dz in Å
TABLE = np.array([
    [0, 0,  0,  0.992,  0.000, -0.832],
    [2, 0,  0, -0.688,  0.000, -0.094],
    [0, 2,  0,  0.675,  0.000, -0.076],
    [2, 2,  0, -1.010,  0.000, -0.829],
    [0, 1, -1,  0.105,  0.119, -0.101],
    [2, 1, -1, -0.118, -0.112, -0.109],
    [0, 3, -1,  0.105, -0.118, -0.101],
    [2, 3, -1, -0.118,  0.113, -0.109],
    [1, 1, -2, -0.011,  0.001, -0.237],
    [3, 1, -2, -0.003,  0.002,  0.050],
    [1, 3, -2, -0.011,  0.000, -0.237],
    [3, 3, -2, -0.003, -0.002,  0.050],
    [1, 0, -3,  0.024,  0.000, -0.160],
    [3, 0, -3,  0.037,  0.000,  0.037],
    [1, 2, -3, -0.031,  0.000, -0.164],
    [3, 2, -3, -0.048,  0.000,  0.034],
    [0, 0, -4, -0.012,  0.000, -0.039],
    [2, 0, -4,  0.066,  0.000, -0.030],
    [0, 2, -4, -0.074,  0.000, -0.031],
    [2, 2, -4,  0.007,  0.000, -0.041],
])
# ======================================================================

if TOTAL_LAYERS < 5:
    raise ValueError(f"TOTAL_LAYERS must be at least 5, got {TOTAL_LAYERS}")

# Layer n has the same lateral sites as layer n - 4 (diamond stacking)
sites = TABLE[:, :3]
for n in range(5, TOTAL_LAYERS):
    same_stacking = TABLE[TABLE[:, 2] == -(n % 4), :3]
    sites = np.vstack([sites, same_stacking * [1, 1, 0] + [0, 0, -n]])
displacements = np.zeros_like(sites)
displacements[:len(TABLE)] = TABLE[:, 3:]

scale = A0 / 4 * np.array([np.sqrt(2), np.sqrt(2), 1])
slab = Atoms(
    symbols=["Si"] * len(sites),
    positions=sites * scale + displacements,
    cell=CELL,
    pbc=[True, True, False],
    tags=1 - sites[:, 2].astype(int),  # layer number from the top
)
slab.center(vacuum=10.0, axis=2)
slab.info["source_doi"] = SOURCE_DOI
slab.info["reconstruction"] = RECONSTRUCTION
slab.info["model"] = "Five reconstructed layers; any deeper layers ideal; bare bottom"

output = Path(__file__).resolve().parent / "output"
output.mkdir(exist_ok=True)
name = Path(__file__).stem
write(output / f"{name}.extxyz", slab)
write(output / f"{name}.traj", slab)

if SHOW_GUI:
    view(slab.repeat(DISPLAY_REPEAT), rotations="-90x", show_bonds=True)
