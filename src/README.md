# Surface Models in C#

C# version of the surface model builder: a core library (`SurfaceModels.Core`) and a terminal UI (`SurfaceModels.Tui`). Each model is one yaml file in `models/`. The core reads those files, builds the slab (`StructureBuilder`, fractional reader so far) and reads and writes extxyz. In the TUI build screen `s` saves to `output/<model id>.extxyz`. Run from the repo root:

```
dotnet build
dotnet test
dotnet run --project src/SurfaceModels.Tui
dotnet run --project src/SurfaceModels.Tui -- --build gaas-001-beta2-2x4-garreau1996 [--a0 x] [--layers n] [--vacuum v]
```

