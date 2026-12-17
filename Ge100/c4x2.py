from pathlib import Path

import numpy as np
from ase import Atoms
from ase.io import write
from ase.visualize import view

# ============================== Settings ==============================
A0 = 5.658                  # Ge lattice constant in Å (value used by Ferrer et al.)
TOTAL_LAYERS = 7            # at least 4; layers below the fourth are ideal bulk
VACUUM = 10.0               # vacuum on each side in Å
SHOW_GUI = True             # set False to only save the files
DISPLAY_REPEAT = (2, 3, 1)  # viewer only; the saved file is one cell

# ================================ Model ===============================
RECONSTRUCTION = "c(4x2)"
SOURCE_DOI = "10.1103/PhysRevLett.75.1771"
# Rectangular c(4x2) cell: a1 = 4a along the dimer bond, a2 = 2a along the
# dimer row, with a = A0/sqrt(2) (Ferrer et al. use a1 = 16.00 Å, a2 = 8.00 Å)
A1 = 4 * A0 / np.sqrt(2)
A2 = 2 * A0 / np.sqrt(2)
# Table I of Ferrer et al. (1995): atom number, layer, fractional x, y and z in units of A0
TABLE = np.array([
    [1, 1, 0.1855, 0.5,    -0.025],
    [2, 1, 0.3358, 0.5,     0.123],
    [3, 2, 0.3668, 0.2645, -0.169],
    [4, 3, 0.25,   0.25,   -0.42],
    [5, 3, 0.5,    0.2518, -0.345],
    [6, 4, 0.0,    0.5,    -0.623],
    [7, 4, 0.2513, 0.5,    -0.69],
    [8, 4, 0.5,    0.5,    -0.634],
])
# Ideal lateral site grid of layers 5 to 8 in units of a (diamond stacking, continuing below layer 4); the pattern repeats every four layers
BULK_OFFSETS = [(0.5, 0.0), (0.5, 0.5), (0.0, 0.5), (0.0, 0.0)]
# ======================================================================

if TOTAL_LAYERS < 4:
    raise ValueError(f"TOTAL_LAYERS must be at least 4, got {TOTAL_LAYERS}")

# p2mm mirrors (x -> 1 - x, y -> 1 - y) and the c(4x2) centering (+1/2, +1/2)
positions, tags, numbers = [], [], []
for number, layer, x, y, z in TABLE:
    seen = set()
    for sx, sy in [(x, y), (1 - x, y), (x, 1 - y), (1 - x, 1 - y)]:
        for cx, cy in [(0, 0), (0.5, 0.5)]:
            fx, fy = (sx + cx) % 1, (sy + cy) % 1
            key = (round(fx, 6) % 1, round(fy, 6) % 1)
            if key not in seen:
                seen.add(key)
                positions.append([fx * A1, fy * A2, z * A0])
                tags.append(int(layer))
                numbers.append(int(number))

# Ideal bulk below layer 4, one A0/4 step per layer from the mean height of layer 4
z4 = np.mean([p[2] for p, t in zip(positions, tags) if t == 4])
a = A0 / np.sqrt(2)
for layer in range(5, TOTAL_LAYERS + 1):
    ox, oy = BULK_OFFSETS[(layer - 5) % 4]
    for i in range(4):
        for j in range(2):
            positions.append([(i + ox) * a, (j + oy) * a, z4 - (layer - 4) * A0 / 4])
            tags.append(layer)
            numbers.append(0)

slab = Atoms(
    symbols=["Ge"] * len(positions),
    positions=positions,
    cell=[A1, A2, 0],
    pbc=[True, True, False],
    tags=tags,  # layer number from the top
)
slab.set_array("ferrer_atom", np.array(numbers))  # Table I atom number; 0 = ideal bulk
slab.center(vacuum=VACUUM, axis=2)
slab.info["source_doi"] = SOURCE_DOI
slab.info["source_table"] = "Table I (surface x-ray diffraction, 150 K)"
slab.info["reconstruction"] = RECONSTRUCTION
slab.info["model"] = "Four fitted layers; any deeper layers ideal; bare bottom"
slab.info["lattice_constant_angstrom"] = A0

output = Path(__file__).resolve().parent / "output"
output.mkdir(exist_ok=True)
name = Path(__file__).stem
write(output / f"{name}.extxyz", slab)
write(output / f"{name}.traj", slab)

if SHOW_GUI:
    view(slab.repeat(DISPLAY_REPEAT), rotations="-90x", show_bonds=True)
