# Si(111)

## (2x1), Xu et al.

Source: G. Xu et al., Phys. Rev. B 70, 045307 (2004). https://doi.org/10.1103/PhysRevB.70.045307

The coordinates are the modified Pandey chain from Table II, column group "MP structure with enhanced vibrations", which is an experimental LEED refinement. The reference bond lengths are from Table III.

The 16 tabulated atoms (8 layers of 2) are Cartesian coordinates in Å and are used directly, in a 6.65 x 3.84 Å cell. Layers below these are ideal bulk: each new layer is the ideal layer two layers above, shifted by one bilayer. Paper atoms 1-16 are Python indices 0-15, and atom tags give the layer number from the top.

Settings: `TOTAL_LAYERS = 10` (at least 8). `A0 = 5.431` Å rescales the whole model (the table is in Å for this value).

Run all commands from the `python/` folder (`cd python`).

```
python Si111/si111_2x1.py
python Si111/validate_si111.py
```

The generator saves `Si111/output/si111_2x1.extxyz` and `.traj`. The validator prints the three Table III bond lengths next to the model values.

## (7x7) DAS, Tong et al.

Source: S. Y. Tong et al., J. Vac. Sci. Technol. A 6, 615 (1988). https://doi.org/10.1116/1.575179

The dimer-adatom-stacking fault model is built from Table I(a), the LEED-optimized coordinates of all 200 atoms in the adatom layer and the two bilayers below; deeper planes are ideal bulk (`TOTAL_LAYERS = 9`, at least 5, 396 atoms).

`ideal_das_7x7.py` builds the unrelaxed DAS model after Takayanagi et al. (J. Vac. Sci. Technol. A 3, 1502 (1985), https://doi.org/10.1116/1.573160) from Table I(b) of the same paper, which Tong et al. made with bulk bond lengths and angles and a dimer bond of 2.60 Å.

```
python Si111/tong_7x7.py
python Si111/ideal_das_7x7.py
python Si111/validate_tong.py
```
