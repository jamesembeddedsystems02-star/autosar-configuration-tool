# TC375 Lite Kit MCAL + Periodic CAN Tx Guide

## Preconfigured target

The V2.0.2 target pack is preconfigured for the Infineon AURIX TC375 Lite Kit:

- MCU: TC375 / TriCore
- CAN module: MCMCAN / CAN0
- Node: Node 0
- Nominal bitrate: 500 kbit/s
- TX pin: P20.8 (`IfxCan_TXD00_P20_8_OUT`)
- RX pin: P20.7 (`IfxCan_RXD00B_P20_7_IN`)
- On-board TLE9251 standby: P20.6, LOW = normal operation
- Periodic standard CAN identifier: `0x123U`
- Period: 500 ms
- DLC: 8

## Generated MCAL subset

Run:

`Script -> Generate -> Infineon -> TC375 -> McalAdapter`

The generator writes `Generated\TC375` and includes:

- `Mcu.h/.c` - MCAL boundary while ADS startup owns PLL/clock programming
- `Port.h/.c` - configures the TLE9251 standby pin
- `Dio.h/.c` - minimal channel access for the transceiver standby pin
- `Can.h`, `Can.c`, `Can_PBcfg.c`, `Can_Cfg.h` - iLLD-backed CAN0 Node 0 driver
- `Tc375_Mcal.c` - initialization sequence
- `Tc375_PeriodicTx.c` - non-blocking STM scheduler and `Can_Write()` call
- `Tc375_PeriodicTx_Cfg.h` - message ID, period and DLC

The focused driver is intended to make the requested Lite Kit CAN transmit path operational. It is not a complete licensed Infineon MC-ISAR replacement and does not implement the full AUTOSAR Can SWS surface such as wakeup, bus-off recovery, DET/DEM, multi-controller handling, Tx confirmation callbacks or safety qualification.

## Generate an AURIX Development Studio project

1. First generate the TC375 MCAL output.
2. Run `Script -> Generate -> Infineon -> TC375 -> ADS -> GenerateTC375AutosarAdsProject.cs`.
3. Select a known-good TC375 AURIX Development Studio project. The supplied `MCMCAN_1_KIT_TC375_LK_uds` project is a suitable reference base because it already has matching TC375 startup, linker and iLLD content.
4. The generator clones the project, installs `Generated/Autosar/MCAL`, adds its include path, and patches `Cpu0_Main.c` to call:
   - `Tc375_Mcal_Init()`
   - `Tc375_PeriodicTx_Init()`
   - `Tc375_PeriodicTx_MainFunction()`
5. Import `Generated\TC375_AUTOSAR_ADS` into AURIX Development Studio and build the TriCore Debug (TASKING) configuration.

## Expected bus behavior

After flashing and connecting a CAN analyzer at 500 kbit/s, a standard CAN frame with identifier `0x123` should appear every 500 ms. The default eight-byte payload is:

`12 34 56 78 00 00 00 00`

The last four bytes are a little-endian transmit counter, so they increment on subsequent frames.

where the final four bytes are a little-endian transmit counter starting at zero.

## Change the message configuration

Use `Script -> Target -> Infineon -> TC375 -> Configure` and edit the CAN fields. The target form validates:

- standard 11-bit ID: `0x000..0x7FF`
- baudrate: 10,000..1,000,000 bit/s
- period: 1..60,000 ms
- DLC: 1..8

Regenerate MCAL and the ADS project after changing these values.

## Hardware checks

- Confirm your board is the TC375 Lite Kit variant using the same onboard TLE9251 routing.
- CANH/CANL require correct termination and a second active bus node/analyzer.
- Build with the same iLLD and device support files as the verified base project.
- The generated foreground scheduler does not disable watchdogs; watchdog policy remains owned by the base ADS startup/application.
