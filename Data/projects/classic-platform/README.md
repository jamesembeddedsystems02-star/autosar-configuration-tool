# Classic Platform integration

This package integrates the uploaded `classic-platform-master` source tree as a project adapter for AUTOSAR Configurator.

The source tree identifies itself as a fork of Arctic Core and contains AUTOSAR 3.x-era BSW/MCAL-facing code, board build profiles, module make fragments, and C configuration examples. It contains no `.arxml` files, so the integration is intentionally a bridge rather than a direct ARXML import.

## Workflow

1. **Script -> Project -> ClassicPlatform -> Analyze -> AnalyzeClassicPlatform**
   - inventories boards, modules, source files, and configuration files.
2. **Script -> Project -> ClassicPlatform -> Configure -> ConfigureClassicPlatform**
   - select a board profile and the Classic Platform modules you want to enable/regenerate.
   - saves `ActiveProject.ini`.
3. **Script -> Project -> ClassicPlatform -> Sync -> ImportClassicConfig**
   - imports simple `#define` settings from the selected board/generic Classic Platform configuration into matching ECUC parameters.
   - creates backups before changing `Data/instance/*.arxml`.
   - reload the configurator afterward.
4. Edit supported ECUC modules in the configurator and/or import DBC/CDD/ARXML.
5. **Script -> Generate -> ClassicPlatform -> Overlay -> GenerateClassicPlatformOverlay**
   - creates a project-specific generated overlay under `Generated/ClassicPlatform/<board>/`.

## Generated overlay

- `config/` – generic + selected-board configuration baseline, with recognized simple preprocessor values patched from the current ECUC configuration.
- `ecuc_generated/` – traceable bridge headers containing the current ECUC values for selected mapped modules.
- `build_config.generated.mk` – selected `MOD_USE`/`USE_*` settings and `pb-pc-path` hint.
- `module_sources.generated.mk` – selected module source/include statements extracted from `.mod.mk` files.
- `report/ClassicPlatformGeneration.csv` – patch/copy traceability report.

## Limits

- Complex C tables/structures such as `CanIf_ConfigType`, `Com_ConfigType`, `CanTp_NSduType`, DCM service tables, DEM event tables, and vendor MCAL structures are not safely reconstructable from preprocessor macros alone. They are preserved from the baseline unless a module-specific generator is implemented.
- The integrated Classic Platform source is older than the R4.0 BSWMD used by this configurator. Only exact name-compatible parameters are automatically synchronized.
- The upstream source tree has AURIX/Tricore profiles including `tc212l_stkit`, `tc264_trb`, `tc297_trb`, and `tc399_trb`. This package adds the synthetic `tc375_mcal_adapter` selection profile described below; it is not a low-level TC375 driver implementation.
- Modern AUTOSAR Crypto/CryIf/Csm/KeyM implementations are not present in this Classic Platform source. The configurator's generic Crypto stack configuration remains available separately.

## License

The integrated source tree is kept under `Projects/classic-platform-master` with its original `README.md` and `LICENSE.md`. The configurator does not overwrite that source tree during generation.

## TC375 target adapter (V1.6)

A synthetic `tc375_mcal_adapter` board profile is installed under the integrated project and mirrored in `Data/targets/infineon/tc375/classic-platform/boards/`. It is a configuration/build-selection profile, not a TC375 low-level driver implementation. Use it together with the TC375 target-pack scripts and your iLLD or licensed MC-ISAR package.
