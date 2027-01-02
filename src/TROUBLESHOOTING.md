# Troubleshooting

Error messages of the C# surface model builder (`SurfaceModels.Core` and `SurfaceModels.Tui`): what causes them and how to fix them. `…` stands for the value or name in the actual message. 

- [Where errors show up](#where-errors-show-up)
- [The program does not start](#the-program-does-not-start)
- [A model file is wrong](#a-model-file-is-wrong)
- [A model loads but is not built](#a-model-loads-but-is-not-built)
- [Messages in the TUI](#messages-in-the-tui)
- [Messages of `--build`](#messages-of---build)
- [Messages of `--prebuild`](#messages-of---prebuild)
- [Reading an extxyz file](#reading-an-extxyz-file)

## Where errors show up

| Problem | In the TUI | With `--build` |
| --- | --- | --- |
| Wrong model file | Red line on the home screen; that model is skipped, the others work | `! …`, exit code 1. Any wrong file in `models/` stops the command, even if another model was asked for |
| Model cannot be built | `! not built: …`; the other actions stay dimmed | `! …`, exit code 1, no file written |
| File cannot be saved | `! not saved: …`; the build is kept | `! …`, exit code 1 |

Model files are read when the TUI starts. Restart it after changing one.

## The program does not start

| Message | Cause | Fix |
| --- | --- | --- |
| `The TUI needs a real terminal.` | Input or output is redirected | Run it directly in a terminal, or use `--build` |
| `Usage: SurfaceModels.Tui …` | Unknown start option | Start without options, or with `--build` or `--prebuild` |
| `SurfaceModels.sln not found in any folder above …` | The program was moved out of the repo | Run it from the repo with `dotnet run`. The TUI still opens, without models |
| `…: model folder not found` | There is no `models/` folder at the repo root | Restore the folder. The TUI still opens, without models |

## A model file is wrong

Each message starts with the file name. Rows, fixes, bonds and heights are counted from 1, so `coordinates.rows[3]` is the third row.

### Yaml and fields

| Message | Cause | Fix |
| --- | --- | --- |
| `not valid yaml, check for an unclosed bracket or quote` | Broken yaml | Close the `[`, `{` or quote |
| `expected 'field: value' lines at the top level` | The file is empty or is not a list of fields | Start from a working model file |
| `… is missing` | A required field is absent or empty | Add it, see the list below |
| `…: Property '…' not found on type …` | Unknown or misspelled field, or the old `labels` block | Correct the name or remove the field |
| `…: '…' is not a number (line …)` | Text or a decimal comma | Use a decimal point: `5.65`, not `5,65` |
| Other text ending in `(line …)` | Any other yaml error, worded by the yaml library | Check that line, often the indentation |

Required fields:

- `id`, `material`, `surface_name`, `reconstruction`, `name`
- `source.citation`
- `crystal.structure`, `crystal.elements`, `crystal.surface`, `crystal.a0`
- `cell.a1`, `cell.a2`
- `coordinates.reader`, `coordinates.xy_units`, `coordinates.z_units`, `coordinates.z_direction`, `coordinates.columns`, `coordinates.rows`

### Id, crystal and cell

| Message | Fix |
| --- | --- |
| `id: must not be empty` | Give the model an id |
| `crystal.a0: must be a positive number, got …` | Give the lattice constant in Å |
| `crystal.structure: must be zincblende or diamond, got …` | Use one of the two |
| `crystal.surface: must be 001 or 111, got …` | Use one of the two |
| `crystal.elements: zincblende needs exactly 2 different elements, got …` | For example `[Ga, As]` |
| `crystal.elements: diamond needs exactly 1 element, got …` | For example `[Si]` |
| `crystal.elements: must contain …, the element of layer …` | List the element that the reference layer has in the table |
| `cell: a1 and a2 must have two values each` | For example `a1: [2, 0]` |

### Coordinate table

| Message | Fix |
| --- | --- |
| `coordinates.reader: must be one of …` | Use `fractional`; the other readers load but are not built yet |
| `coordinates.columns: missing column '…'` | Add the column named in the message |
| `coordinates.columns: a column is listed twice` | Remove the duplicate |
| `coordinates.rows: needs at least one row` | The table is empty (`rows: []`); add the atoms |
| `coordinates.rows[…]: has … values, expected …` | Give the row one value per column |
| `coordinates.rows[…].…: is empty` | Fill in the element or label |
| `coordinates.rows[…].…: '…' is not a number` | Use a plain number with a decimal point |
| `coordinates.rows[…].…: '…' is not a whole number` | Use a whole number for the layer |

### Fixes, bulk and validation

| Message | Fix |
| --- | --- |
| `fixes[…].label: no row is labelled '…'` | Use a label from the table |
| `fixes[…].field: must be x, y, z or a number column, got …` | Name the column that the fix changes |
| `fixes[…].used: must be a number` | Give a finite number |
| `bulk.reference_offset: must have two numbers` | For example `[0.5, 0]` |
| `bulk.reference_z: must be a number` | Give a finite number |
| `bulk.reference_layer: is needed for complete_reference_layer and ideal_below` | Add the reference layer, or turn both options off |
| `bulk.reference_layer: must be 1 or more, got …` | Layers are counted from 1 |
| `bulk.reference_layer: no row is in layer …` | Choose a layer that is in the table |
| `bulk.reference_layer: layer … has more than one element (…)` | Choose a layer with one element |
| `validation.bonds[…]: has … items, expected 3 or 4` | Give two labels and the value, and a direction if needed |
| `validation.bonds[…]: the 4th item must be x or y, got …` | Use `x` or `y`, or leave the direction out |
| `validation.heights[…]: has … items, expected 3` | Give two labels and the value |
| `validation.bonds[…]: the 3rd item must be a number with a decimal point, got …` (same for `validation.heights`) | Give the value in Å, for example `2.51` |
| `validation.tolerance: must be a positive number, got …` | Give a value in Å, for example `0.05`, or leave it out to use 0.01 |

## A model loads but is not built

### Settings

| Message | Fix |
| --- | --- |
| `A0: must be larger than 0, got …` | Give a positive lattice constant |
| `vacuum: must be 0 or more, got …` | Give 0 or a positive value |
| `layers: … needs at least … layers, got …` | Use at least the number in the message |
| `layers: the table goes down to layer …, got …` | Use at least as many layers as the table has |

### Not supported yet

These model files can be correct; the builder just cannot handle them yet.

| Message | What works now |
| --- | --- |
| `crystal.surface '…': ideal layers are only supported for 001 yet` | (001), or (111) without `complete_reference_layer` and `ideal_below` |
| `cell: only rectangular cells (a1 along x, a2 along y) are supported by the builder yet` | `a1: [n, 0]` and `a2: [0, m]` |
| `coordinates.reader '…' is not supported by the builder yet` | `fractional` |
| `coordinates.xy_units '…': the fractional reader only supports 'cell' yet` | `cell` |
| `coordinates.z_units '…': the fractional reader only supports 'a0' yet` | `a0` |
| `coordinates.z_direction '…': the fractional reader only supports 'up' yet` | `up` |
| `symmetry.ops[…]: only mirror ops are supported by the builder yet` | `mirror` |

### Wrong value in the model file

These are only found when the model is built.

| Message | Fix |
| --- | --- |
| `cell.a1: must be a whole number of surface units, got …` (same for `cell.a2`) | Use 1, 2, 3, … |
| `symmetry.ops mirror.axis: must be x, y or z, got …` | Use one of the three |
| `symmetry.ops mirror.at: row '…' has no extra column '…'` | Add the column to the table or correct its name |
| `symmetry.ops mirror.at: expected a number or 'column NAME', got …` | For example `0.5`, or `column` and a column name |

## Messages in the TUI

| Message | Meaning | What to do |
| --- | --- | --- |
| `not built yet`, `build first` | The action needs a built slab | Choose Build |
| `settings changed · build again` | The old build no longer matches the settings | Choose Build again |
| `! nothing saved · … not written yet` | Only formats without a writer were chosen | Choose extxyz |
| `! not saved: …` | Windows refused to write the file; the reason follows | Close programs using the file and check access to `output/` |
| `! ASE viewer not found · install with: python -m pip install ase` | No Python with ASE and tkinter was found | Install ASE, then restart the TUI |
| `! not opened: …` | The temporary file for ASE could not be written | Check the free space and access to the temp folder |
| `not a valid number` | The input is not a number | Type it again |
| `must be larger than 0`, `must be at least …`, `must be 0 or more` | The A0, layers or vacuum value is out of range | Type it again |
| `must be two whole numbers from 1 to 20, for example 2x3` | The ASE repeat or Save repeat is not valid | Type it again; `2 3` and `2×3` also work |
| `! prebuilt file not opened: …` | The file in `prebuilt/` cannot be read; the reason follows, see [Reading an extxyz file](#reading-an-extxyz-file) | Use Build a model, or write the file again with `--prebuild` |
| `! prebuilt file is out of date · use Build a model` | The A0, layers, vacuum or fixes in the yaml were changed after the file was written | Use Build a model, or write the file again with `--prebuild` |
| `no prebuilt models` | No loaded model has a file in `prebuilt/` | Run `--prebuild`, and look for red lines on the home screen |
| `no models found` | No model could be loaded | Look for red lines on the home screen |
| `no reference values` | The model has nothing to compare with the paper | Add a `validation` block if the paper gives values |
| `coming soon` | This part is not made yet | |

In the check against the paper, `!` marks a value that is more than 0.01 Å off or could not be calculated. A model can set another limit with `tolerance` (in Å) in its `validation` block. `–` means that no such atom pair was found; check the labels in the `validation` block.

## Messages of `--build`

```
dotnet run --project src/SurfaceModels.Tui -- --build <model id> [--a0 x] [--layers n] [--vacuum v] [--repeat 2x3]
```

| Message | Fix |
| --- | --- |
| `! usage: --build …` | Give a model id after `--build` |
| `! no model with id '…'; known: …` | Use one of the ids in the message |
| `! unknown option '…'` | Use only `--a0`, `--layers`, `--vacuum` and `--repeat` |
| `! …: needs a value` | Give a value after the option |
| `! …: '…' is not a number` | Use a decimal point |
| `! …: '…' is not a whole number` | Use a whole number for `--layers` |
| `! --repeat: '…' is not two whole numbers from 1 to 20, for example 2x3` | Give both numbers, without spaces or in quotes |

## Messages of `--prebuild`

```
dotnet run --project src/SurfaceModels.Tui -- --prebuild
```

It builds all models and writes them to `prebuilt/`. It stops at the first problem with exit code 1; files written before that stay.

| Message | Fix |
| --- | --- |
| `! ….yaml: …` | That model file is wrong, see [A model file is wrong](#a-model-file-is-wrong) |
| `! <model id>: …` | That model cannot be built, see [A model loads but is not built](#a-model-loads-but-is-not-built) |
| Test message `prebuilt/… is missing` or `prebuilt/… differs from a fresh build` | Run `--prebuild` and commit the files |

## Reading an extxyz file

In the TUI these appear after `! prebuilt file not opened:`. Each message starts with the file name.

| Message | Cause |
| --- | --- |
| `line 1: expected the number of atoms` | The first line is not a whole number |
| `expected … atoms, found …` | Atom lines are missing |
| `line …: more than one frame is not supported` | There is more text after the last atom |
| `line 2: Lattice needs 9 numbers` | Wrong cell |
| `line 2: Properties must be name:type:count triples` | Wrong column description |
| `line 2: Properties needs species and pos` | The element or position column is missing |
| `line 2: pos needs 3 columns` | Not exactly x, y and z |
| `line 2: pbc needs 3 values` | For example `pbc="T T F"` is correct |
| `line …: has … values, expected …` | An atom line is too short or too long |
| `line …: origin '…' must be table, symmetry, ideal_bulk or inferred` | Wrong value in the `origin` column |
| `… has no atoms` | The prebuilt file is empty (0 atoms) |
| `line …: '…' is not a number` or `is not a whole number` | Wrong value in that line |
