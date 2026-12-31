# TC375 AUTOSAR production-generation workflow for AURIX Development Studio

## Goal

Use the AUTOSAR Configurator as the **configuration and deterministic code-generation layer**, while AURIX Development Studio (ADS) remains the **target build/debug environment**.

This separation is intentional. ADS supplies the exact device startup, linker script, compiler, debugger, SFR definitions and Infineon iLLD/project metadata. The configurator generates the AUTOSAR-owned C/H/ARXML payload and installs it into a cloned ADS project.

## Supported target baseline

- MCU: Infineon AURIX TC375 / TC3xx
- CPU: TriCore
- IDE: AURIX Development Studio
- Toolchain: TASKING configuration supplied by the ADS installation/project
- Classic AUTOSAR payload: ECUC/ARXML driven
- Current project generators: UDS/MCMCAN and IoHwAb
- Target boundary: MCAL/iLLD remains project-owned and hardware-specific

ADS is an Eclipse/CDT environment and its managed-build configuration is stored in `.cproject`; ADS generates its build files from the project configuration. Therefore the generator should not replace ADS-generated makefiles with a fabricated universal makefile.

## Recommended workflow

1. Start with a known-good TC375 ADS project created/imported in the same ADS release that will be used for the ECU.
2. Verify the exact derivative, package, startup and linker configuration.
3. Configure AUTOSAR ECUC/ARXML in the configurator.
4. Run module validation.
5. Generate UDS/MCMCAN and IoHwAb payloads.
6. Run **Generate -> Infineon -> TC375 -> ADS -> GenerateTC375AutosarAdsProject**.
7. The generator clones the base ADS project and creates `Generated/Autosar`.
8. Import the generated project into ADS.
9. Build the same configuration used by the base project.
10. Run static analysis, unit tests, target smoke tests, CAN/UDS tests and HIL tests before release.

## What the generator owns

The generator owns:

- ECUC-derived configuration
- generated C/H source and include files
- generated ARXML snapshots
- generation manifests and reports
- generated UDS/IoHwAb application-facing integration

The generator does **not** invent:

- startup code
- linker scripts
- SFR headers
- interrupt vector layout
- exact MCMCAN pin mux
- exact ADC/PWM channel mapping
- MCAL implementation
- safety mechanisms
- watchdog policy
- memory protection policy

Those items must come from the approved TC375 ADS/MCAL baseline.

## Production gate

A generated package is not a production ECU image until all of the following are green:

- zero unresolved template tokens
- deterministic regeneration
- ECUC/ARXML validation
- exact TC375 derivative validation
- compiler warning policy
- MISRA/static-analysis policy
- unit/regression tests
- target build in the approved ADS version
- ELF/map size and memory checks
- CAN/MCMCAN physical-loop test
- UDS service tests and negative-response tests
- watchdog/reset/error-path tests
- HIL regression
- cybersecurity and functional-safety project gates where applicable

## Important ADS constraint

Do not assume that a hand-written makefile is a portable replacement for an ADS project. ADS managed build is tied to the Eclipse CDT project configuration. The generated project therefore preserves the known-good `.project`, `.cproject`, linker and device support rather than trying to recreate them from incomplete information.

## Exact hardware profile

Copy `Data/target/Infineon/TC375/TC375_Autosar_ADS_Profile.template.json` and replace every `REQUIRED`/`REPLACE_WITH_APPROVED_BOARD` value with project-approved values.

The production generator should refuse release generation if mandatory target values are unresolved.
