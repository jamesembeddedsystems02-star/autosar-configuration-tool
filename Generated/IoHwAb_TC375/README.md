# Generated IO Hardware Abstraction

This project contains a target-independent IoHwAb runtime and generated configuration for 0 digital, 0 analog, 0 PWM and 0 capture signals.

## Integration

1. Keep `include/IoHwAb_Cfg.h`, `include/IoHwAb*.h`, `src/IoHwAb.c` and `src/IoHwAb_Cfg.c` generated and read-only.
2. Copy `adapter/IoHwAb_Mcal_Tc375_iLLD.c.example` into the ECU project and implement every adapter function using verified TC375 iLLD or MC-ISAR symbols.
3. Include `build/Tasking_AurixStudio.mk` from the known-good ADS project or add the same sources/include path in the IDE.
4. Keep `test/IoHwAb_Mcal_Host.c` out of the ECU image; it is only for the host regression.
5. Verify channel ownership, initialization order, exclusive areas, PWM fail-safe behavior, DET/DEM routing and all physical scaling before flashing hardware.

## Host regression

Build `CMakeLists.txt` with a C99 compiler and run `iohwab_host_test`. The host adapter exercises polarity, readback, ADC filtering/scaling, PWM limits, capture and safe-state transitions without TC375 hardware.

IoHwAb is a project-specific ECU Abstraction component; this package does not claim a universal standardized AUTOSAR IoHwAb ECUC schema or include proprietary Infineon drivers.
