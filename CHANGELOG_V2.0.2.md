# AUTOSAR Configurator V2.0.2 — TC375 Lite Kit MCAL + Periodic CAN

## Added

- Concrete iLLD-backed MCAL subset for the TC375 Lite Kit: Mcu, Port, Dio and Can.
- CAN0 Node 0 physical-bus configuration using P20.8 TX and P20.7 RX.
- TLE9251 standby control on P20.6, driven LOW for normal operation.
- Focused `Can_Init()` and `Can_Write()` implementation for classical CAN transmission.
- Non-blocking STM-based periodic transmit service.
- Default periodic standard CAN ID `0x123U`, 500 ms period, DLC 8, 500 kbit/s.
- TC375 target configuration UI fields for baudrate, Tx CAN ID, period and DLC.
- ADS generator integration of the generated MCAL payload and CPU0 scheduler hook.
- Updated ADS validator for CAN-only MCAL projects; UDS and IoHwAb are now optional.

## Scope

This is a practical iLLD-backed MCAL subset for the requested TC375 Lite Kit transmit use case, not a complete or licensed Infineon MC-ISAR implementation. Production acceptance must still cover bus-off handling, wakeup, callbacks, DET/DEM, watchdog policy, safety mechanisms, multi-controller support and project-specific AUTOSAR conformance requirements.
