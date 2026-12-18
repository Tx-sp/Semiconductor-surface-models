from pathlib import Path

import numpy as np
from ase import Atoms
from ase.io import write
from ase.visualize import view

# ============================== Settings ==============================
A0 = 5.6526                 # GaAs lattice constant in Å (value used by Garreau et al.)
TOTAL_LAYERS = 7            # at least 4; layers below the fourth are ideal bulk
VACUUM = 10.0               # vacuum on each side in Å
SHOW_GUI = True             # set False to only save the files
DISPLAY_REPEAT = (1, 1, 1)  # viewer only; the saved file is one cell

# ================================ Model ===============================
RECONSTRUCTION = "beta2(2x4)"
SOURCE_DOI = "10.1103/PhysRevB.54.17638"
# Rectangular (2x4) cell: a1 = 2a along the As dimers, a2 = 4a across them,
# with a = A0/sqrt(2) (Garreau et al. use 7.9940 Å x 15.9880 Å)
A1 = 2 * A0 / np.sqrt(2)
A2 = 4 * A0 / np.sqrt(2)
# Table I of Garreau et al. (1996): element, layer, fractional x, y, height z in units of A0 (z up),
# and the mirror x that gives each atom's partner (top part x = 1/2, trench dimer x = 1/4).
# Ga(11) uses y = 0.75 + 0.012 instead of the printed 0.75 - 0.012; see README
TABLE = [
    ("As", 1, 0.343, 0.254, 0.763, 0.50),  # As(1), top dimers
    ("Ga", 2, 0.268, 0.164, 0.449, 0.50),  # Ga(2)
    ("Ga", 2, 0.279, 0.375, 0.494, 0.50),  # Ga(3)
    ("As", 3, 0.500, 0.116, 0.227, 0.50),  # As(4)
    ("As", 3, 0.000, 0.131, 0.256, 0.50),  # As(5)
    ("As", 3, 0.000, 0.375, 0.250, 0.50),  # As(6), bulk position
    ("As", 3, 0.500, 0.375, 0.250, 0.50),  # As(7), bulk position
    ("As", 3, 0.094, 0.875, 0.254, 0.25),  # As(10), trench dimer
    ("Ga", 4, 0.018, 0.762, 0.004, 0.25),  # Ga(11), y sign flipped
]
# Ideal lateral sites (x, y offset) of layers 4 to 8; layer n uses
# x in {x0, x0 + 1/2} and y in y0 + {0, 1/4, 1/2, 3/4}, repeating every four layers
LAYER_OFFSETS = {0: (0.0, 0.0), 1: (0.25, 0.0), 2: (0.25, 0.125), 3: (0.0, 0.125)}
# ======================================================================

if TOTAL_LAYERS < 4:
    raise ValueError(f"TOTAL_LAYERS must be at least 4, got {TOTAL_LAYERS}")


def is_new(position, positions):
    """True if no atom in positions sits at the same place (periodic in x, y)."""
    for other in positions:
        d = np.array(position) - np.array(other)
        d[:2] -= np.round(d[:2])
        if np.all(np.abs(d) < 1e-3):
            return False
    return True


# Mirror y -> 3/4 - y (planes at y = 3/8 and 7/8) and x -> 2m - x for each pair
ATOM_NUMBERS = [1, 2, 3, 4, 5, 6, 7, 10, 11]  # Table I atom numbers, in TABLE order
fractional, symbols, tags, numbers = [], [], [], []
for (symbol, layer, x, y, z, m), number in zip(TABLE, ATOM_NUMBERS):
    for fx in (x, 2 * m - x):
        for fy in (y, 0.75 - y):
            position = [fx % 1, fy % 1, z]
            if is_new(position, fractional):
                fractional.append(position)
                symbols.append(symbol)
                tags.append(layer)
                numbers.append(number)

# Layer 4 is only partly tabulated: the other Ga sites (Ga(8), Ga(9)) stay at bulk positions
x0, y0 = LAYER_OFFSETS[0]
for fx in (x0, x0 + 0.5):
    for fy in y0 + np.arange(4) / 4:
        near = [p for p, t in zip(fractional, tags) if t == 4
                and abs((p[0] - fx + 0.5) % 1 - 0.5) < 0.05 and abs((p[1] - fy + 0.5) % 1 - 0.5) < 0.05]
        if not near:
            fractional.append([fx, fy, 0.0])
            symbols.append("Ga")
            tags.append(4)
            numbers.append(0)

# Ideal bulk below layer 4, one A0/4 step per layer, As and Ga alternating
for layer in range(5, TOTAL_LAYERS + 1):
    x0, y0 = LAYER_OFFSETS[(layer - 4) % 4]
    for fx in (x0, x0 + 0.5):
        for fy in y0 + np.arange(4) / 4:
            fractional.append([fx, fy, -(layer - 4) / 4])
            symbols.append("As" if layer % 2 else "Ga")
            tags.append(layer)
            numbers.append(0)

slab = Atoms(
    symbols=symbols,
    positions=np.array(fractional) * [A1, A2, A0],
    cell=[A1, A2, 0],
    pbc=[True, True, False],
    tags=tags,  # layer number from the top
)
slab.set_array("garreau_atom", np.array(numbers))  # Table I atom number; 0 = ideal
slab.center(vacuum=VACUUM, axis=2)
slab.info["source_doi"] = SOURCE_DOI
slab.info["source_table"] = "Table I (surface x-ray diffraction), Ga(11) y shift sign flipped"
slab.info["reconstruction"] = RECONSTRUCTION
slab.info["model"] = "Four fitted layers; any deeper layers ideal; bare bottom"
slab.info["lattice_constant_angstrom"] = A0

output = Path(__file__).resolve().parent / "output"
output.mkdir(exist_ok=True)
name = Path(__file__).stem
for extension in ("extxyz", "traj", "cif"):
    write(output / f"{name}.{extension}", slab)

if SHOW_GUI:
    view(slab.repeat(DISPLAY_REPEAT), rotations="-90x", show_bonds=True)
