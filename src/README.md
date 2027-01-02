# Surface Models in C#

C# version of the surface model builder: a core library (`SurfaceModels.Core`) and a terminal UI (`SurfaceModels.Tui`). Each model is one yaml file in `models/`. The core reads those files, builds the slab (`StructureBuilder`, fractional reader so far) and reads and writes extxyz. The TUI build screen has a list of actions: build the slab, see the preview, check it against the paper, save it to `output/` or open it in ASE. Open in ASE needs Python with ASE (`python -m pip install ase`). Run from the repo root:

```
dotnet build
dotnet test
dotnet run --project src/SurfaceModels.Tui
dotnet run --project src/SurfaceModels.Tui -- --build gaas-001-beta2-2x4-garreau1996 [--a0 x] [--layers n] [--vacuum v] [--repeat 2x3]
dotnet run --project src/SurfaceModels.Tui -- --prebuild
```

`--repeat 2x3` saves 2 cells along the first and 3 along the second cell vector (1 to 20 each) to `output/<model id>_2x3.extxyz`. On the build screen, Save repeat does the same and ASE repeat sets the cells in the ASE viewer.

`--prebuild` builds all models with their default settings and writes them to `prebuilt/<material>/<model id>.extxyz`, the files that Browse models opens. That screen only saves a slab or opens it in ASE; to change settings, use Build a model. Run it after changing or adding a yaml and commit the files; a test fails if they are not up to date.

If something goes wrong, see [Troubleshooting](TROUBLESHOOTING.md).
