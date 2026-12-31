# TC375 IoHwAb example

`IoHwAb_TC375_Example.arxml` is a regression and learning configuration for the generated IO Hardware Abstraction module. It demonstrates:

- logical digital input and output signals;
- active-low handling and output readback;
- EVADC raw-to-physical scaling;
- retarder high-side PWM limits and a fail-safe duty;
- an ICU/input-capture measurement.

The numeric channel IDs are illustrative adapter keys, not TC375 register numbers or verified Infineon pin mappings. Before a target build, implement `IoHwAb_Mcal.c` against the selected iLLD or MC-ISAR configuration and verify every mapping against the exact board, derivative, package and safety concept.

To use the example in the GUI, first back up `Data/instance/IoHwAb_Template.arxml`, replace it with this file, reload the configurator, validate IoHwAb, and generate the runtime. Restore the original file when finished.
