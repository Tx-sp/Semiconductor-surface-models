# Reconstructed Semiconductor Surfaces

> **Work in progress.** The C# tool is a first version and GaAs(001) beta2(2x4) and InAs(001) beta2(2x4) are the only models in it so far. All other models are ready to use from the [Python scripts](python/README.md).

Atomic models of reconstructed Si, Ge, InAs and GaAs surfaces, built from published structural data. They are meant as starting geometries for DFT and machine-learning calculations.

The repository has two parts:

- **C# tool** (`src/`): a terminal program where you pick a model, set the lattice constant, layers and vacuum, compare the bond lengths with the paper and save the slab. See [how it works](src/README.md).
- **Python scripts** (`python/`): the scripts from my bachelor's thesis at Aalto University (2026) and the models added after it, with the saved structures and the MACE relaxations. See [Python models](python/README.md).

## Install

Install [Git](https://git-scm.com/downloads) and the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). On Windows:

```
winget install Git.Git
winget install Microsoft.DotNet.SDK.10
```

Then open a new terminal:

```
git clone https://github.com/Tx-sp/Semiconductor-surface-models; cd Semiconductor-surface-models; dotnet run --project src/SurfaceModels.Tui
```

After compiling, run from the repository folder:

```
dotnet run --project src/SurfaceModels.Tui
```

To open a slab in the ASE viewer, Python with ASE is needed:

 ```
 python -m pip install ase
 ```

If error, see [Troubleshooting](src/TROUBLESHOOTING.md).

The finished models are in `prebuilt/` and can be opened with Browse models or directly in ASE.

## Models

| Surface | Reconstruction | Source | C# tool | Python |
| --- | --- | --- | --- | --- |
| GaAs(001) | beta2(2x4) | Garreau et al. (1996) | yes | [GaAs](python/GaAs/README.md) |
| InAs(001) | beta2(2x4) | Göthelid et al. (1999) | yes | [InAs](python/InAs/README.md) |
| InAs(001) | c(8x2) | Kumpf et al. (2001) | in progress | [InAs](python/InAs/README.md) |
| InAs(001) | zeta(4x2) | Miwa et al. (2003) | in progress | [InAs](python/InAs/README.md) |
| Si(100) | p(2x1)s, p(2x1)a, p(2x2), c(4x2) | Ramstad et al. (1995) | in progress | [Si100](python/Si100/README.md) |
| Si(111) | (2x1) modified Pandey chain | Xu et al. (2004) | in progress | [Si111](python/Si111/README.md) |
| Si(111) | (7x7) DAS, LEED and ideal | Tong et al. (1988) | in progress | [Si111](python/Si111/README.md) |
| Ge(100) | c(4x2) | Ferrer et al. (1995) | in progress | [Ge100](python/Ge100/README.md) |
| Ge(100) | p(2x1)s, p(2x1)a | Rossmann et al. (1992) | in progress | [Ge100](python/Ge100/README.md) |

The full references are in the [Python README](python/README.md#references). The version used in the thesis is the tag [`thesis-v1`](https://github.com/Tx-sp/Semiconductor-surface-models/tree/thesis-v1).

## License

MIT, see [LICENSE](LICENSE).

