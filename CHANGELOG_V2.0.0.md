# V2.0.0

## TC375 / AURIX Development Studio production integration

### Added

- Dedicated TC375 AUTOSAR -> AURIX Development Studio project generator.
- Known-good ADS project cloning instead of fabricated startup/linker/toolchain content.
- Generated AUTOSAR payload installed under `Generated/Autosar`.
- Eclipse `.project` project-name update.
- `.cproject` integration for generated include paths and target defines where matching managed-build options are available.
- Generation manifest recording target and source project information.
- Ownership marker preventing accidental replacement of unrelated output.
- TC375 ADS production workflow documentation.
- TC375 target profile template.
- PowerShell ADS project contract validator.
- Explicit production acceptance gates.

### Safety / quality intent

The generator refuses an ADS base project that lacks `.project`, `.cproject`, `Libraries`, a TriCore/TASKING configuration or a linker script. It preserves the base project's startup, linker, device and MCAL/iLLD boundary.

### Not claimed

The generator does not claim that generic generated IoHwAb or MCMCAN mappings are safe for a real ECU. Exact board pins, channels, clocks, interrupt routing, transceiver and MCAL configuration must be supplied and reviewed for the target hardware.
