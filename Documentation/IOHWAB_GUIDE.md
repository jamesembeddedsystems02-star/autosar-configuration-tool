# IO Hardware Abstraction Guide

`IoHwAb` maps stable application-facing signal IDs to target adapter channels. Application code calls the generated API; only the `IoHwAb_Mcal` port knows the selected TC375 driver stack.

## Configurable signal classes

| Class | Required mapping | Runtime behavior |
|---|---|---|
| Digital | ID, adapter channel, input/output, polarity, default/safe level, optional readback | Logical/physical polarity conversion and direction enforcement |
| Analog | ID, ADC group/channel, raw limits, physical limits, filter samples, unit | N-sample average and linear raw-to-physical scaling |
| PWM | ID, adapter channel, default/safe/min/max duty, period, polarity | Duty validation, polarity conversion and safe-state output |
| Capture | ID, adapter channel, measurement mode | Period, high/low time or edge-count retrieval through the adapter |

Signal IDs are unique across all four classes. The generator also rejects names that collapse to the same C macro.

## Configure, validate and generate

1. Edit `Data\instance\IoHwAb_Template.arxml` in the configurator.
2. Run **Script → IoHwAb → Validate → ValidateIoHwAb.cs**, or run `Validate-IoHwAb.cmd [path-to-arxml]`.
3. Set input/output overrides in `Data\generate\IoHwAbGenerator.ini` if required.
4. Run **Script → Generate → IOHardwareAbstraction → GenerateIoHwAbCode.cs**.
5. Treat `Generated\IoHwAb_TC375` as generated output. The generator replaces only a directory bearing its ownership marker.

The retarder-oriented example is `Data\examples\iohwab_tc375\IoHwAb_TC375_Example.arxml`. Its numeric channels are illustrative and must not be copied to hardware without verification.

## Generated project

- `include\IoHwAb.h`: application API.
- `include\IoHwAb_Cfg.h` and `src\IoHwAb_Cfg.c`: deterministic configuration.
- `src\IoHwAb.c`: target-independent runtime.
- `include\IoHwAb_Mcal.h`: adapter contract.
- `adapter\IoHwAb_Mcal_Tc375_iLLD.c.example`: deliberately incomplete target adapter.
- `test`: host MCAL double and behavioral regression.
- `CMakeLists.txt`: host test build.
- `build\Tasking_AurixStudio.mk`: target-project source/include fragment.
- `report`: generation report and SHA-256 manifest.

## Implement the TC375 adapter

Implement every function declared in `IoHwAb_Mcal.h` using one coherent driver layer: either the exact iLLD version in the board project or the licensed MC-ISAR APIs/configuration. Do not mix example symbol names with production types.

Verify at minimum:

- peripheral initialization occurs before `IoHwAb_Init`;
- every adapter channel key has exactly one owner and a documented pin/peripheral mapping;
- digital output readback reads the electrically meaningful source;
- ADC result width, alignment, group triggering and unit scaling match the generated range;
- PWM period/duty units and active polarity match the selected timer driver;
- capture units, wraparound and edge mode are documented;
- critical-section hooks use the project OS/scheduler model and are bounded;
- error reporting is routed to the approved DET/DEM/application mechanism;
- safe outputs are independently confirmed for startup, deinitialization and detected failure.

`IoHwAb_Init` is fail-closed: an output-initialization error requests safe state, deinitializes the adapter and leaves the module uninitialized. That software behavior does not replace external hardware safety measures or a system-level safety analysis.

## Host regression

With a C99 toolchain, configure/build `Generated\IoHwAb_TC375\CMakeLists.txt` and run `iohwab_host_test`. Keep the host adapter and test source out of the ECU image.

The generated compatibility `Std_Types.h` is for the standalone host project. In an integrated AUTOSAR project, use the platform's reviewed `Std_Types.h` and resolve include order deliberately.
