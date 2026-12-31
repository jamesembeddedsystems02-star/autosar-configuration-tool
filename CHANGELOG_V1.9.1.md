# Changelog — AUTOSAR Configurator V1.9.1

Release date: 2026-08-30

## Added

- Editable project-specific `IoHwAb` BSWMD, active instance, template, TC375 starter and combined target configuration.
- Logical digital, analog, PWM and capture signal configuration with globally unique IDs.
- Dedicated IoHwAb C generator, C99 runtime, public API, generated configuration, MCAL adapter contract, host adapter and regression test.
- Safe-state handling for digital and PWM outputs, output readback, active-polarity conversion, ADC averaging/scaling, PWM limits, capture input, error hooks and critical-section hooks.
- TC375 retarder-oriented example with two digital signals, one ADC signal, one PWM signal and one capture signal.
- CMake host build and TASKING/AURIX Development Studio integration fragment.
- `Validate-IoHwAb.cmd`, PowerShell validator and GUI validation entry.
- SHA-256 manifest for every generated IoHwAb artifact.

## Changed

- Generic C output moved to `Generated\EcucSnapshot` so it cannot collide with other generated projects.
- Generic and IoHwAb generation now use validated dedicated paths, ownership markers, staging directories, atomic commit and rollback.
- Generic generation now rejects missing definition references, duplicate container paths, colliding C identifiers, empty configured-only results and unresolved output tokens.
- CMake output uses deterministic explicit source lists and strict C99 settings.
- TC375 module maps, target profile, Classic Platform adapter board and manifests include `IOHWAB`/`IoHwAb`.
- Release validation expects 99 modules and 31 menu scripts and checks both empty and populated IoHwAb configurations.

## Compatibility

- The packaged executable and all V1.9.0 Port/UDS functionality are retained.
- No proprietary Infineon MCAL, iLLD, TASKING compiler or board mapping is bundled.
- The target adapter contract is deliberately independent of vendor driver types.
