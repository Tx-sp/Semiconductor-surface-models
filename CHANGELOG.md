# Changelog

## Unreleased · Cell repeat and prebuilt models
- TUI: ASE repeat and Save repeat on the build screen, `--repeat 2x3` for `--build`; a repeated file is saved as `<model id>_2x3.extxyz`
- TUI: Browse models opens the finished slabs in `prebuilt/` on a screen of its own, only to save them or open them in ASE (first version); `--prebuild` writes them for all models
- Core: `Structure.Repeat`, same atom order as ASE; the extxyz reader reads the `origin` column
- Tests: the prebuilt files must be the same as a fresh build

## Unreleased · InAs(001) beta2(2x4)
- New model InAs(001) beta2(2x4) Göthelid 1999, matches the Python output; In(11)-As(10) is 2.98 Å (paper 2.61), because In(11) is used as printed
- Core: optional `tolerance` (Å) in the validation block for the check vs paper, 0.01 without it
- Core: an empty table and wrong `bonds` or `heights` entries stop with a message that names the field
- Tests: GaAs and InAs share one comparison with the Python output (same atom order, positions within 1e-6 Å)
- README and `src/TROUBLESHOOTING.md` updated for the new model, the new messages and `tolerance`

## 2026-12-31 · `6a3a368` · Fix formatting of ASE installation command
- README: ASE install command in its own code block

## 2026-12-31 · `4f3f718` · Merge pull request #6 from Tx-sp/csharp-core
- C# tool and the `python/` folder merged into main

## 2026-12-31 · `536be0c` · Moved Python models to python/, new main README
- Moved the Python models, MACE relaxations, figures and requirements files to `python/`; run the Python commands from that folder
- New main README for the whole repository; the old one is now `python/README.md`

## 2026-12-31 · `0194218` · Fixes #2 + Final Troubleshooting
- Added `src/TROUBLESHOOTING.md` with the error messages of the C# tool
- Core: the crystal block is checked (structure, surface, number of elements); ideal layers on a surface other than (001) stop with an error
- Core: namespace `Model` renamed to `Structures`; removed the unused `labels` block of the model format and `CoreInfo`
- TUI: settings class renamed to `SettingsForm`
- TUI: Open in ASE hides the movie toolbar of ASE 3.30

## 2026-12-31 · `bde7274` · Work and Fixes #1
- TUI: the build screen has a list of actions (build, preview, check vs paper, save, open in ASE); nothing is built before Build is chosen
- TUI: preview and check vs paper are own screens, the check marks every value within 0.01 Å
- Core: optional direction (`x` or `y`) for a bond in the validation block; Ga(11)-Ga(11) of GaAs(001) beta2(2x4) is now 3.709 Å (paper 3.70)

## 2026-12-21 · `225a270` · added structure builder (fractional reader), build and save in the TUI, --build option
- Core: StructureBuilder with the fractional reader (symmetry copies, fixes, reference-layer completion, ideal zincblende (001) layers, A0 scaling, vacuum)
- GaAs(001) beta2(2x4) built in C# matches the Python output (max deviation 6.1e-9 Å, same atom order)
- TUI: build and save from the build screen; `--build` option

## 2026-12-20 · `99c64b6` · renamed recipes to models, added TUI look, atom preview and extxyz reader
- Renamed recipes to models (`models/`, ModelDefinition, ModelLoader)
- TUI built
- TUI: hidden `--snapshot <folder>` option that writes the home and build screen as HTML
- Core: extxyz reader, `table` field in the validation block of a model (table of the paper with the bond lengths)


## 2026-12-19 · `84e68b1` · added recipe format, recipe loader, structure model and extxyz writer
- Model format (`models/`), first model GaAs(001) beta2(2x4) Garreau 1996
- Core: model loader with checks, structure model with per-atom labels, extxyz writer
- TUI shows how many models were loaded

## 2026-12-19 · `41dbc0c` · added C# skeleton and gitignore
- Added `SurfaceModels.sln` with `src/SurfaceModels.Core`, `src/SurfaceModels.Tui` (Spectre.Console) and `tests/SurfaceModels.Tests` (xUnit), placeholder code only
- Added `.gitignore` again (Python + .NET entries)

## 2026-12-19 · `110a6af` · comment fixes
- Same section comments (Settings, Model) in `Si111/si111_2x1.py` and the InAs Kumpf and Miwa scripts

## 2026-12-19 · `f73d49c` · Merge pull request #5 from Tx-sp/a0-scaling
- A0 setting for Si111 (2x1) and Miwa merged into main

## 2026-12-19 · `423fc81` · added A0 setting to si111 2x1 and miwa zeta(4x2), rescales the whole model
- `Si111/si111_2x1.py` has an `A0` setting that rescales the whole model
- `InAs/miwa_zeta4x2.py`: `A0` now also rescales the 30 reconstruction atoms and the cell, not only the added bulk layers

## 2026-12-18 · `8d86e09` · Merge pull request #4 from Tx-sp/si111-7x7
- Si(111)-(7x7) models merged into main

## 2026-12-18 · `e599207` · removed .gitignore from the repo

## 2026-12-18 · `9f1a442` · added si111 7x7 das models (leed and ideal) and validate file
- Added `Si111/tong_7x7.py` from Table I(a) of Tong et al. (1988)
- Added `Si111/ideal_das_7x7.py`, the unrelaxed DAS model after Takayanagi et al. (1985) from Table I(b) of Tong et al. (dimer 2.60 Å)
- Added `Si111/validate_tong.py` (bond lengths of Table III and Fig. 6; dimer and bulk bond for the ideal model)
- Si111 README now has a section per model

## 2026-12-18 · `fc00f4c` · Merge pull request #3 from Tx-sp/gaas-beta2-2x4
- GaAs(001) beta2(2x4) model merged into main

## 2026-12-18 · `024d876` · added gaas beta2(2x4) model and validate files
- Added `GaAs/garreau_beta2_2x4.py` from Table I of Garreau et al. (1996), Ga(11) y shift sign flipped
- Added `GaAs/validate_garreau.py` (bonds and height of Table II)
- Dated the InAs(001) beta2(2x4) entries in this changelog

## 2026-12-18 · `2999935` · Merge pull request #2 from Tx-sp/inas-beta2-2x4
- InAs(001) beta2(2x4) model merged into main

## 2026-12-18 · `681c674` · clearer table comments in gothelid beta2(2x4) script
- Clearer comments on the Table I columns and mirror x in `InAs/gothelid_beta2_2x4.py`

## 2026-12-18 · `93c3fa4` · added inas beta2(2x4) model and validate files, updated changelog
- Added `InAs/gothelid_beta2_2x4.py` from Table I of Göthelid et al. (1999), with the In(11) y shift as printed
- Added `InAs/validate_gothelid.py` (bonds and heights of Table II)
- Dated the Ge(100) and Si100 entries in this changelog

## 2026-12-18 · `0f91873` · Merge pull request #1 from Tx-sp/ge100-c4x2
- Ge(100) models merged into main

## 2026-12-17 · `457e1a6` · added ge100 p2x1s and p2x1a models, validate all ge100 models
- Added `Ge100/p2x1s.py` and `Ge100/p2x1a.py` from Tables 2 and 3 of Rossmann et al. (1992)
- `validate_ge100.py` now checks all three Ge(100) models
- Shorter `Ge100/README.md`

## 2026-12-17 · `ce4b53b` · added ge100 c4x2 model and validate files
- Added `Ge100/c4x2.py` from Table I of Ferrer et al. (1995), with `A0` and `TOTAL_LAYERS` settings
- Added `Ge100/validate_ge100.py` (dimer bond, tilt, zigzag, bond distortion)

## 2026-12-07 · `2eb0891` · Si100 bug fix layers and restyled code, added CHANGELOG.md
- Same layout for all Si100 scripts: settings, model table, shared build code
- Error if `TOTAL_LAYERS` < 5; outputs unchanged
- Added this changelog

## 2026-11-26 · `f2486f6` · Figure changes

## 2026-11-26 · `8e9cc0d` · Final changes
- README updates for all folders

## 2026-11-26 · `77d3691` · Final changes
- Added LICENSE and `requirements-mace.txt`

## 2026-11-26 · `c872997` · Final changes
- MACE scripts: comments on settings, removed unused BFGS import

## 2026-11-26 · `18ba612` · Final changes
- Comments on settings and tables in all generators

## 2026-11-26 · `5fcf673` · Final changes
- Removed `miwa_from_table.py`

## 2026-11-26 · `57b98d5` · Final changes
- Renamed all scripts to plain names (`p2x1a.py`, `kumpf_c8x2.py`, `si111_2x1.py`, ...)
- Updated MACE and validator paths

## 2026-11-24 · `1b39d93` · Updated images from rendering
- Removed `render_figures.py`

## 2026-11-23 · `1788960` · Added figures script

## 2026-11-23 · `64bb9dc` · MACE updates
- InAs saved as one cell instead of 2x2

## 2026-11-21 · `b057dd4` · Simplified and added Si111 layers
- `TOTAL_LAYERS` setting for Si111

## 2026-11-16 · `7b6a7ab` · Cleaned up Si100, added 10 Å vacuum

## 2026-11-16 · `f00ffe9` · Standardized Kumpf output names, removed obsolete exports

## 2026-11-14 · `ba7c353` · Cleaned up and updated InAs structure
- Si100: one script per reconstruction instead of separate five-layer and bulk versions
- Renamed Miwa scripts and MACE folder

## 2026-11-11 · `d71f1f2` · MACE updates for InAs and settings
- Added Miwa validator and MACE runs for both InAs models

## 2026-11-10 · `53d5ee9` · README updates

## 2026-11-10 · `f658a83` · Updated Miwa InAs reconstruction and MACE models
- Full Miwa model built from Fig. 3, saved as `miwa_array.npz`

## 2026-11-08 · `fb021bf` · Added Miwa reconstruction, snapshot of current surface models

## 2026-11-04 · `06202bc` · Added preliminary InAs structure
- Kumpf c(8x2) from Table I

## 2026-11-01 · `7dc5dde` · MACE updates
- Added MACE relaxations for Si100 and Si111

## 2026-10-23 · `e10a638` · Added Si111 models, updated READMEs

## 2026-10-06 · `3137b8d` · Simplified Si100 comparison wording

## 2026-10-06 · `7c70d6a` · Separated Si100 generation from validation
- Added `validate_si100.py`

## 2026-09-27 · `83a6d2e` · Added initial Si100 models
- p(2x1)s, p(2x1)a, p(2x2), c(4x2), five-layer and bulk versions
