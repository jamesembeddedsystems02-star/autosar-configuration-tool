# AUTOSAR Configurator V1.9.1 — TC375 UDS/ADS + IoHwAb

V1.9.1 adds a proper, guarded code-generation workflow and a project-specific IO Hardware Abstraction module while preserving the self-contained Windows x86 configurator and the existing TC375 UDS/ADS project.

## Start the application

1. Extract the complete ZIP into a writable local folder; do not run it from inside the ZIP.
2. On Windows 10 or 11, run `Run-AUTOSAR-Configurator.cmd`.
3. Use `Validate-Release.cmd` for the package checks.

The executable remains a self-contained .NET 8 `win-x86` application because the bundled native `Autosar.dll` is 32-bit.

## Generate IO Hardware Abstraction code

1. Configure `Data\instance\IoHwAb_Template.arxml` in the GUI, or start from `Data\examples\iohwab_tc375\IoHwAb_TC375_Example.arxml`.
2. Run **Script → IoHwAb → Validate → ValidateIoHwAb.cs**.
3. Run **Script → Generate → IOHardwareAbstraction → GenerateIoHwAbCode.cs**.
4. Review `Generated\IoHwAb_TC375\report` and build its C99 host regression.
5. Implement `IoHwAb_Mcal` against the exact TC375 board and selected iLLD or licensed MC-ISAR configuration.

The module supports logical digital input/output, active polarity, output readback, sampled ADC input with physical scaling, bounded PWM output, capture input, safe-state transitions, DET/error hooks and critical-section hooks. The active empty configuration is deliberate: it lets a project enable only the signals it actually owns. A populated, compiled example is included under `Generated\IoHwAb_TC375`.

## Generation safety

Both generators now write only to dedicated owned subdirectories below `Generated`, validate identifiers and input structure before output, generate into a staging directory, and publish with an atomic directory swap. They refuse a non-owned output folder or a reparse-point/symlink target. This prevents one generator from erasing another project and prevents a partially written result from being treated as valid.

The generic workflow is **Script → Generate → CCode → GenerateCCode.cs** and writes to `Generated\EcucSnapshot`. It produces a deterministic, compilable vendor-neutral ECUC snapshot. It does not fabricate proprietary MCAL structure layouts.

## Existing workflows

- Port validation: **Script → Port → Validate → ValidatePort.cs** or `Validate-Port.cmd`.
- TC375 UDS/MCMCAN: **Script → Generate → Infineon → TC375 → UDS → GenerateTC375UdsProject.cs**.
- ADS wrapper: generate UDS first, then run **ADSProject → GenerateTC375UdsAdsProject.cs** against a known-good local ADS project.
- TC375 target pack validation: **Script → Target → Infineon → TC375 → Validate → ValidateTC375.cs**.

## Hardware boundary

The bundled IoHwAb definition is an explicit project extension, not a claim of a universal standardized AUTOSAR IoHwAb ECUC schema. Numeric channel IDs in the starter/example are adapter keys, not verified register addresses or Infineon pin symbols. The adapter example intentionally returns `E_NOT_OK` until every function is implemented with real, reviewed board mappings.

Before flashing hardware, verify derivative/package, clock and peripheral initialization, channel ownership, pin mux, ADC range/scaling, PWM polarity and fail-safe level, capture timing, exclusive areas, watchdog interaction, linker/startup content, DET/DEM routing and the system safety concept.

## Source rebuild

Patched application source is included under `Source\Autosar-Configurator`. With a .NET 8 SDK installed on Windows, run `Build-Source-Windows.cmd`; it publishes the x86 application and copies the matching Data, generated regression projects, Classic Platform project and documentation into a complete build folder.

See `Documentation\IOHWAB_GUIDE.md`, `CHANGELOG_V1.9.1.md` and `TEST_REPORT_V1.9.1.md` for details.


## V2.0.0 ADS integration
For the production-oriented TC375 AUTOSAR -> AURIX Development Studio workflow, use `AUTOSAR_CONFIGURATOR_V2.0.0_README.md` and `Generate -> Infineon -> TC375 -> ADS -> GenerateTC375AutosarAdsProject`.
