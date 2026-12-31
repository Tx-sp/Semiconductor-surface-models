# Ge(100)

| Script | Reconstruction | Source | Atoms (default layers) |
| --- | --- | --- | ---: |
| `c4x2.py` | c(4x2), alternating buckled dimers | Ferrer et al. (1995), Table I | 56 (7) |
| `p2x1s.py` | p(2x1), symmetric dimers | Rossmann et al. (1992), Table 2 | 24 (12) |
| `p2x1a.py` | p(2x1), buckled dimers | Rossmann et al. (1992), Table 3 | 24 (12) |

All three models are built from surface x-ray diffraction coordinates; the c(4x2) cell is made from the 8 tabulated atoms with the p2mm mirrors and centering, and the (2x1) cells from the 10 tabulated layers with the x mirror. The p(2x1)a model is one dimer orientation of the statistical model (1a with the mirrored 1b, and 2a with the mirrored 2b). Rossmann et al. give error bars of about 0.6 Å on the bond lengths, so the deeper layers of the (2x1) models are not exact.

Layers below the tabulated ones are ideal bulk, and the cell and positions scale with `A0` (5.658 Å).

Run all commands from the `python/` folder (`cd python`).

```
python Ge100/c4x2.py
python Ge100/validate_ge100.py
```

## References

- S. Ferrer et al., Phys. Rev. Lett. 75, 1771 (1995). https://doi.org/10.1103/PhysRevLett.75.1771
- R. Rossmann et al., Surf. Sci. 279, 199 (1992). https://doi.org/10.1016/0039-6028(92)90756-V
