# AUTOSAR Configurator V1.5.0 – Classic Platform Project Integration

This version extends V1.4.0 code generation by integrating the uploaded `classic-platform-master` AUTOSAR source tree.

## New project workflow

### Analyze project
`Script -> Project -> ClassicPlatform -> Analyze -> AnalyzeClassicPlatform`

Creates an inventory of:
- board profiles
- architecture/compiler information
- Classic Platform module tokens
- `.mod.mk` build fragments
- C/H source files
- existing configuration files

### Configure project
`Script -> Project -> ClassicPlatform -> Configure -> ConfigureClassicPlatform`

Select:
- board profile
- modules to enable/regenerate

The selection is stored in:
`Data/projects/classic-platform/ActiveProject.ini`

### Import existing Classic Platform configuration
`Script -> Project -> ClassicPlatform -> Sync -> ImportClassicConfig`

The importer:
- combines `boards/generic` with the selected board configuration
- parses simple `#define` values
- maps Classic module names to AUTOSAR modules
- matches compatible macro names to ECUC parameter names
- creates ECUC container/value entries in `Data/instance/*.arxml`
- backs up affected ARXML files before changes
- writes a CSV traceability report

Reload the configurator after this step.

### Regenerate Classic Platform overlay
`Script -> Generate -> ClassicPlatform -> Overlay -> GenerateClassicPlatformOverlay`

Output:
`Generated/ClassicPlatform/<board>/`

Contains:
- `config/` Classic Platform configuration baseline with recognized ECUC-backed macros regenerated
- `ecuc_generated/` ECUC bridge headers
- `build_config.generated.mk`
- `module_sources.generated.mk`
- detailed generation report

The integrated source tree is never overwritten.

## Existing V1.4 features retained

- ARXML import
- DBC import -> EcuC/Com/CanIf
- CDD import -> Dcm/Dem skeletons
- Crypto/CryIf/Csm/KeyM/SecOC configuration definitions
- generic ECUC C-code generation
- 98 provisioned BSWMD modules

## Important compatibility notes

The uploaded Classic Platform project is an Arctic Core-derived AUTOSAR 3.x-era implementation while the configurator's BSWMD uses R4.0 schema/definitions. The integration therefore synchronizes exact name-compatible simple parameters and preserves complex source configuration as baseline code.

The project includes Tricore/AURIX profiles for TC212L, TC264, TC297 and TC399, but not TC375. A TC375 production target requires a TC375-specific board/MCAL adapter and the exact Infineon MCAL/iLLD headers and build settings.

The uploaded project does not contain the modern AUTOSAR Crypto/CryIf/Csm/KeyM implementation stack. Those modules remain configurable in the generic configurator but are not claimed as source implementations from this Classic Platform tree.
