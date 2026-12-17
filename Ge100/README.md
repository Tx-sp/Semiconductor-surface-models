# Ge(100)

Source: S. Ferrer, X. Torrelles, V. H. Etgens, H. A. van der Vegt, and P. Fajardo, Phys. Rev. Lett. 75, 1771 (1995). https://doi.org/10.1103/PhysRevLett.75.1771

| Script | Reconstruction | Data | Atoms (7 layers) |
| --- | --- | --- | ---: |
| `c4x2.py` | c(4x2), alternating buckled dimers | Table I | 56 |

Table I gives eight nonequivalent atoms from a surface x-ray diffraction fit at 150 K: the dimer layer and three layers below it. The coordinates are fractions of the rectangular c(4x2) cell (a1 = 4a along the dimer bond, a2 = 2a along the dimer row, a = A0/sqrt(2)), and z is in units of A0. The full four layers (32 atoms) follow from the p2mm mirrors x -> 1 - x and y -> 1 - y and the centering (+1/2, +1/2). Any layers below the fourth are ideal bulk, stepped down by A0/4 from the mean height of layer 4. Atom tags give the layer number, counted from the top, and the `ferrer_atom` array gives the Table I atom number (0 for ideal bulk).

Settings: `TOTAL_LAYERS = 7` (at least 4) and `A0 = 5.658` Å, the bulk value used in the paper. The cell and all positions scale with `A0`, so the model can be matched to the lattice constant of a DFT functional or MLIP.

```
python Ge100/c4x2.py
python Ge100/validate_ge100.py
```

The generator saves `Ge100/output/c4x2.extxyz` and `.traj`. The validator prints the dimer bond length, dimer tilt angle, zigzag amplitude of the dimer rows and largest bond distortion next to the values stated in the paper.
