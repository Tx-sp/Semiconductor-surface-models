# Surface Models in C#

C# version of the surface model builder: a core library (`SurfaceModels.Core`) and a terminal UI (`SurfaceModels.Tui`). Each model is one yaml file in `models/`. The core reads those files and reads and writes extxyz. It cannot build a slab yet, so the preview in the TUI shows the output file of the Python script. Run from the repo root:

```
dotnet build
dotnet test
dotnet run --project src/SurfaceModels.Tui
```

The TUI looks best in a true-colour terminal that is at least 140 characters wide. PgUp/PgDn scrolls when a screen is taller than the window.
