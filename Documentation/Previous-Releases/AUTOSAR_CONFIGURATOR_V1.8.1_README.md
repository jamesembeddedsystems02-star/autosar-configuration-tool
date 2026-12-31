# AUTOSAR Configurator V1.8.1 – TC375 UDS AURIX Development Studio Integration

V1.8.1 extends the V1.8 TC375 UDS/MCMCAN example with an AURIX Development Studio project builder.

## Workflow

1. In AURIX Development Studio, import Infineon's `MCMCAN_1_KIT_TC375_LK` example and verify it builds on your installation.
2. In AUTOSAR Configurator run:
   `Script -> Generate -> Infineon -> TC375 -> UDS -> GenerateTC375UdsProject`
3. Then run:
   `Script -> Generate -> Infineon -> TC375 -> UDS -> ADSProject -> GenerateTC375UdsAdsProject`
4. Select the working ADS MCMCAN project folder.
5. The configurator creates:
   `Generated/TC375_UDS_MCMCAN_ADS/`
6. Import that folder in ADS with:
   `File -> Import -> General -> Existing Projects into Workspace`
7. Build configuration: `TriCore Debug (TASKING)`.

## What is preserved from the working Infineon base project

- `.project` / `.cproject` managed-build settings
- `.ads` library metadata
- `.settings`
- `Configurations`
- `Libraries` / iLLD
- `Cpu1_Main.c` / `Cpu2_Main.c`
- TC37x linker files
- TASKING device/package/compiler configuration

## What is added/changed

- Eclipse project renamed to `TC375_UDS_MCMCAN_ADS`
- `UDS/include` added to managed C include paths
- `UDS_TARGET_AURIX=1` added to managed defines
- generated CanIf/CanTp/PduR/DCM/DEM/application code copied under `UDS/`
- `Cpu0_Main.c` replaced with TC375 startup plus 1 ms UDS scheduler
- original loopback-only `MCMCAN.c` renamed to `.disabled`
- MCMCAN target adapter updated to use external CAN, two standard acceptance filters, dedicated Rx buffers and TASKING/iLLD-compatible scalar types

## Hardware boundary

The official Infineon MCMCAN example uses internal loopback. This UDS example uses the external bus, so a real CAN transceiver must be connected/enabled. Confirm the configured CAN0 RX/TX pin symbols against the board schematic and installed `IfxCan_PinMap.h`.
