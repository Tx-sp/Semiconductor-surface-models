from pathlib import Path

import numpy as np
from ase import Atoms
from ase.io import write
from ase.visualize import view

# ============================== Settings ==============================
A0 = 5.658                  # Ge lattice constant in Å (value used by Rossmann et al.)
TOTAL_LAYERS = 12           # at least 10; layers below the tenth are ideal bulk
VACUUM = 10.0               # vacuum on each side in Å
SHOW_GUI = True             # set False to only save the files
DISPLAY_REPEAT = (3, 3, 1)  # viewer only; the saved file is one cell

# ================================ Model ===============================
RECONSTRUCTION = "p(2x1), asymmetric (buckled) dimers"
SOURCE_DOI = "10.1016/0039-6028(92)90756-V"
# Rectangular (2x1) cell: a1 = 2a along the dimer bond, a2 = a along the dimer row,
# with a = A0/sqrt(2) (Rossmann et al. use a1 = 8.000 Å, a2 = 4.000 Å)
A1 = 2 * A0 / np.sqrt(2)
A2 = A0 / np.sqrt(2)
# Table 3 of Rossmann et al. (1992), statistical model: layer, fractional x, y and
# depth z in units of A0 (z grows into the bulk). Layers 1 and 2 are split into
# a and b: one buckled dimer uses a at x and b mirrored to 1 - x
SPLIT = np.array([
    [1, 0.327, 0.5, -0.06],  # 1a
    [1, 0.379, 0.5,  0.07],  # 1b, mirrored
    [2, 0.292, 0.0,  0.22],  # 2a
    [2, 0.243, 0.0,  0.29],  # 2b, mirrored
])
# Deeper layers: mirror x -> 1 - x gives the rest
TABLE = np.array([
    [3,  0.000, 0.0, 0.44],
    [3,  0.500, 0.0, 0.49],
    [4,  0.000, 0.5, 0.71],
    [4,  0.500, 0.5, 0.74],
    [5,  0.241, 0.5, 0.98],
    [6,  0.246, 0.0, 1.21],
    [7,  0.000, 0.0, 1.43],
    [7,  0.500, 0.0, 1.44],
    [8,  0.000, 0.5, 1.69],
    [8,  0.500, 0.5, 1.70],
    [9,  0.257, 0.5, 1.93],
    [10, 0.253, 0.0, 2.25],
])
# Ideal lateral sites of layers 11 to 14 in units of a (diamond stacking,
# continuing below layer 10); the pattern repeats every four layers
BULK_SITES = [[(0.0, 0.0), (1.0, 0.0)], [(0.0, 0.5), (1.0, 0.5)],
              [(0.5, 0.5), (1.5, 0.5)], [(0.5, 0.0), (1.5, 0.0)]]
# ======================================================================

if TOTAL_LAYERS < 10:
    raise ValueError(f"TOTAL_LAYERS must be at least 10, got {TOTAL_LAYERS}")

positions, tags = [], []
for (layer, x, y, z), mirrored in zip(SPLIT, [False, True, False, True]):
    fx = 1 - x if mirrored else x
    positions.append([fx * A1, y * A2, -z * A0])
    tags.append(int(layer))
for layer, x, y, z in TABLE:
    for fx in sorted({round(x, 6), round(1 - x, 6) % 1}):
        positions.append([fx * A1, y * A2, -z * A0])
        tags.append(int(layer))

# Ideal bulk below layer 10, one A0/4 step per layer
z10 = TABLE[-1, 3]
a = A0 / np.sqrt(2)
for layer in range(11, TOTAL_LAYERS + 1):
    for sx, sy in BULK_SITES[(layer - 11) % 4]:
        positions.append([sx * a, sy * a, -(z10 + (layer - 10) / 4) * A0])
        tags.append(layer)

slab = Atoms(
    symbols=["Ge"] * len(positions),
    positions=positions,
    cell=[A1, A2, 0],
    pbc=[True, True, False],
    tags=tags,  # layer number from the top
)
slab.center(vacuum=VACUUM, axis=2)
slab.info["source_doi"] = SOURCE_DOI
slab.info["source_table"] = "Table 3 (statistical model, surface x-ray diffraction, room temperature)"
slab.info["reconstruction"] = RECONSTRUCTION
slab.info["model"] = "One dimer orientation of the statistical model; ten fitted layers; any deeper layers ideal; bare bottom"
slab.info["lattice_constant_angstrom"] = A0

output = Path(__file__).resolve().parent / "output"
output.mkdir(exist_ok=True)
name = Path(__file__).stem
write(output / f"{name}.extxyz", slab)
write(output / f"{name}.traj", slab)

if SHOW_GUI:
    view(slab.repeat(DISPLAY_REPEAT), rotations="-90x", show_bonds=True)
