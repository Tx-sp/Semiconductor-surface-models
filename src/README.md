# Surface Models in C#

C# version of the surface model builder: a core library (`SurfaceModels.Core`) and a terminal UI (`SurfaceModels.Tui`). Each model is one yaml file in `models/`. The core reads those files, builds the slab (`StructureBuilder`, fractional reader so far) and reads and writes extxyz. The TUI build screen has a list of actions: build the slab, see the preview, check it against the paper, save it to `output/` or open it in ASE. Open in ASE needs Python with ASE (`python -m pip install ase`). Run from the repo root:

```
dotnet build
dotnet test
dotnet run --project src/SurfaceModels.Tui
dotnet run --project src/SurfaceModels.Tui -- --build gaas-001-beta2-2x4-garreau1996 [--a0 x] [--layers n] [--vacuum v]
```

If something goes wrong, see [Troubleshooting](TROUBLESHOOTING.md).
