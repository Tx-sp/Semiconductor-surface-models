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
RECONSTRUCTION = "p(2x1)a"
SOURCE_DOI = "10.1103/PhysRevB.51.14504"
CELL = [A0 * np.sqrt(2), A0 / np.sqrt(2), 0]
# Table III of Ramstad et al. (1995): ideal site k, l, m and displacement dx, dy, dz in Å
TABLE = np.array([
    [0, 0,  0,  1.162, 0.0, -0.921],
    [2, 0,  0, -0.534, 0.0, -0.213],
    [0, 1, -1,  0.066, 0.0, -0.141],
    [2, 1, -1, -0.099, 0.0, -0.112],
    [1, 1, -2,  0.031, 0.0, -0.240],
    [3, 1, -2, -0.025, 0.0, -0.003],
    [1, 0, -3, -0.013, 0.0, -0.155],
    [3, 0, -3, -0.005, 0.0,  0.002],
    [0, 0, -4, -0.042, 0.0, -0.044],
    [2, 0, -4,  0.022, 0.0, -0.040],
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
