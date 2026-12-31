# AUTOSAR Configuration Tool

Windows desktop tool for configuring AUTOSAR projects, version 2.3.0. It covers three areas:

- **Classic AUTOSAR:** BSW and MCAL module configuration from ECUC/BSWMD ARXML, with validation and C code generation. The main target is the Infineon AURIX TC375.
- **Application design:** software component modelling with ARXML and code generation.
- **Adaptive AUTOSAR:** module catalog, service interfaces, deployment models, and C++17 and manifest generation.

## Run

On Windows, run `Run-AUTOSAR-Configurator.cmd`. The .NET runtime is included.

To open the Adaptive window, use `Script > Adaptive > Studio > OpenAdaptiveAutosarStudio`.

## Build

Install the .NET 8 SDK, then run `Build-Source-Windows.cmd`. The C# source is in `Source/Autosar-Configurator`.

GitHub Actions builds the app on every push. To get the latest build, open the newest run on the Actions tab and download `Autosar-Configurator-V2.3.0-win-x86`.

The executable stored in this repository is older than the source. It opens the Adaptive window through the script above; a rebuilt version also has an `Adaptive AUTOSAR` main-menu entry.

## Folders

| Folder | Contents |
|---|---|
| `Source` | C# source |
| `Data` | Module definitions, templates, scripts, Adaptive catalog |
| `Generated`, `Samples` | Example generated output, including AURIX Development Studio projects |
| `Projects/classic-platform-master` | Arctic Core source tree |
| `Documentation` | Guides and earlier release notes |

See also `ADAPTIVE_AUTOSAR_README.md`, `Documentation/TC375_ADS_PRODUCTION_GUIDE.md` and `CHANGELOG_V2.3.0.md`.

## Origin and licences

This is a modified version of [DD-Silence/Autosar-Configurator](https://github.com/DD-Silence/Autosar-Configurator) by DJS Studio. The changes are listed in the `CHANGELOG_*.md` files.

- Configurator: GPL-3.0, see `LICENSE`
- Arctic Core (`Projects/classic-platform-master`): GPL-2.0 or a commercial ArcCore licence, see its `LICENSE.md`. Bundled third-party code such as lwIP keeps its own licence.
- Infineon iLLD (in the generated ADS projects): Boost Software License 1.0, see the file headers
- .NET runtime files: Microsoft's .NET licence terms
- AUTOSAR specification files: copyright AUTOSAR, subject to the disclaimer inside each file

Infineon MC-ISAR MCAL is not included and must be licensed separately.
