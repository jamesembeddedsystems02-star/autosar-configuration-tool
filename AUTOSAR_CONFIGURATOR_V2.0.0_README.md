# AUTOSAR Configurator V2.0.0 — TC375 / AURIX Development Studio production integration

This release upgrades the V1.9.1 TC375 UDS/IoHwAb workflow into an **AUTOSAR-to-AURIX Development Studio integration pipeline**.

## Key improvement

The configurator now has a dedicated:

**Generate → Infineon → TC375 → ADS → GenerateTC375AutosarAdsProject**

workflow.

It clones a **known-good TC375 AURIX Development Studio project**, preserves the approved device/startup/linker/toolchain configuration, and installs the generated AUTOSAR payload under:

`Generated\Autosar\`

This is safer than fabricating a generic TC375 linker/startup/project configuration.

## Production architecture

```text
AUTOSAR ARXML / ECUC
        |
        v
+-----------------------+
| AUTOSAR Configurator  |
| Validation             |
| Deterministic CodeGen  |
+-----------+-----------+
            |
            +---- UDS / CanTp / PduR / Dcm / Dem
            |
            +---- IoHwAb
            |
            +---- Generated ARXML + reports
            |
            v
+-------------------------------+
| Known-good ADS TC375 project  |
| .project / .cproject          |
| Startup / linker / iLLD/MCAL  |
| Device + debugger settings    |
+---------------+---------------+
                |
                v
      AURIX Development Studio
                |
                v
        TASKING / TriCore build
                |
                v
              ELF
```

## Important production boundary

The package is production-oriented, but a generated project must not be represented as a production ECU image until it passes the target build and hardware acceptance gates.

The generator intentionally does **not** invent:

- TC375 startup code
- linker/memory layout
- SFR definitions
- interrupt vector configuration
- exact MCMCAN pin mux
- exact ADC/PWM board mappings
- MCAL implementation
- watchdog/safety/security policy

Those must come from the approved ADS/iLLD/MCAL baseline for the exact ECU.

## Workflow

1. Open the configurator.
2. Load/validate the AUTOSAR ECUC/ARXML.
3. Generate the TC375 UDS/MCMCAN module.
4. Generate the TC375 IoHwAb module.
5. Run the new ADS integration generator.
6. Select the known-good TC375 ADS project.
7. Import the generated `Generated\TC375_AUTOSAR_ADS` folder into ADS.
8. Build using the same configuration as the base project.
9. Run `Tools\Validate-TC375-AUTOSAR-ADS.ps1`.
10. Run static analysis, unit tests, target tests, UDS/CAN tests and HIL regression.

## Files added in V2.0.0

- `Data\script\Generate\Infineon\TC375\ADS\GenerateTC375AutosarAdsProject.cs`
- `Data\target\Infineon\TC375\TC375_Autosar_ADS_Profile.template.json`
- `Documentation\TC375_ADS_PRODUCTION_GUIDE.md`
- `Tools\Validate-TC375-AUTOSAR-ADS.ps1`

## ADS compatibility

AURIX Development Studio is Eclipse/CDT based and uses managed build configuration stored in Eclipse project metadata. The generator therefore preserves the selected `.project`, `.cproject`, linker scripts, startup and device support rather than replacing them with an assumed universal makefile.

## Release acceptance

Before calling the ECU software production-ready:

- exact TC375 derivative/package verified
- approved ADS version verified
- approved TASKING/compiler configuration verified
- ECUC/ARXML validation passes
- no unresolved generator tokens
- deterministic regeneration verified
- MISRA/static analysis passes
- target ELF builds successfully
- map/memory limits pass
- CAN/MCMCAN physical test passes
- UDS positive and negative response tests pass
- watchdog/reset/error-path tests pass
- HIL regression passes
- project-specific ISO 26262 / ISO 21434 / ASPICE gates pass where applicable

See `Documentation\TC375_ADS_PRODUCTION_GUIDE.md`.
