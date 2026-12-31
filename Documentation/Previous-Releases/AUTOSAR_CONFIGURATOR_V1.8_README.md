# AUTOSAR Configurator V1.8.0 – TC375 UDS over MCMCAN Example Generator

This version keeps all V1.7 functionality and adds a configurable, generated example project for UDS diagnostics on Infineon AURIX TC375 using an iLLD/MCMCAN adapter.

## New tool workflow

1. `Script -> Project -> TC375 -> UDS -> Configure -> ConfigureTC375Uds`
2. Optionally edit:
   - `Data/examples/tc375_uds_mcmcan/uds_services.csv`
   - `Data/examples/tc375_uds_mcmcan/dids.csv`
   - `Data/examples/tc375_uds_mcmcan/dtcs.csv`
3. `Script -> Project -> TC375 -> UDS -> Validate -> ValidateTC375Uds`
4. `Script -> Generate -> Infineon -> TC375 -> UDS -> GenerateTC375UdsProject`
5. Generated output is written to `Generated/<ProjectName>/`.

A default generated project is already included at `Generated/TC375_UDS_MCMCAN/`.

## Default diagnostic configuration

| Item | Default |
|---|---|
| Target | SAK-TC375TP-96F300W-AA |
| CAN peripheral | MCMCAN CAN0, node 0 |
| CAN nominal rate | 500 kbit/s |
| CAN format | Classical CAN, 11-bit IDs, DLC 8 |
| RX pin intent | P20.7 |
| TX pin intent | P20.8 |
| Physical request | 0x7E0 |
| Functional request | 0x7DF |
| Response | 0x7E8 |
| ISO-TP block size | 8 |
| ISO-TP STmin | 5 ms |
| CanTp main period | 1 ms |
| DCM main period | 1 ms |
| P2 server max | 50 ms |
| P2* server max | 5000 ms |
| S3 server | 5000 ms |
| Max diagnostic payload | 1024 bytes |
| Padding | enabled, 0x55 |

The 500 kbit/s CAN0 setup aligns with the TC375 reference configuration already used by this tool. The generated target adapter keeps pin symbols configurable because the exact iLLD pin-map symbol must match the installed TC37x device pack.

## Implemented example UDS services

- `0x10` DiagnosticSessionControl – default/programming/extended session selection
- `0x11` ECUReset – hard-reset request flag example
- `0x14` ClearDiagnosticInformation
- `0x19` ReadDTCInformation – subfunctions `0x01`, `0x02`, `0x0A`
- `0x22` ReadDataByIdentifier
- `0x27` SecurityAccess – demo level 1 seed/key
- `0x28` CommunicationControl – demo state control
- `0x2E` WriteDataByIdentifier
- `0x31` RoutineControl – demo routine `0x0203`
- `0x3E` TesterPresent, including suppress-positive-response bit
- `0x85` ControlDTCSetting

`0x34`, `0x36`, and `0x37` are listed but disabled. The example deliberately performs no flash programming.

## Example DIDs

- `0xF190` VIN, 17 bytes
- `0xF187` ECU part number
- `0xF18C` ECU serial number
- `0x1234` retarder status, read/write after extended session + security unlock
- `0x1235` temperature

## Example DTCs

- `0xC10001` CAN communication fault
- `0xC10101` sensor plausibility
- `0xC10201` overtemperature

The included DEM layer is an in-memory example for demonstrating UDS 0x14/0x19 behavior, not a production DEM replacement.

## Generated source architecture

```text
MCMCAN / iLLD
    |
    v
Mcmcan_UdsCan
    |
    v
CanIf_Uds
    |
    v
CanTp_Uds        ISO 15765-2 SF / FF / CF / FC
    |
    v
PduR_Uds
    |
    v
Dcm_Uds
   / \
  v   v
Dcm_App  Dem_Uds
```

Generated files include:

```text
Generated/TC375_UDS_MCMCAN/
├── arxml/TC375_UDS_MCMCAN_ECUC.arxml
├── config/
│   ├── UdsProjectConfig.ini
│   ├── uds_services.csv
│   ├── dids.csv
│   └── dtcs.csv
├── include/
│   ├── Uds_Cfg.h
│   ├── Mcmcan_UdsCan.h
│   ├── CanIf_Uds.h
│   ├── CanTp_Uds.h
│   ├── PduR_Uds.h
│   ├── Dcm_Uds.h
│   ├── Dcm_App.h
│   ├── Dem_Uds.h
│   └── Uds_Stack.h
├── src/
│   ├── Mcmcan_UdsCan_Aurix.c
│   ├── Mcmcan_UdsCan_Host.c
│   ├── CanIf_Uds.c
│   ├── CanTp_Uds.c
│   ├── PduR_Uds.c
│   ├── Dcm_Uds.c
│   ├── Dcm_App.c
│   ├── Dem_Uds.c
│   ├── Uds_Stack.c
│   └── Cpu0_Main_Integration.c
├── vectors/
│   ├── TC375_UDS.dbc
│   └── UDS_TestVectors.csv
├── test/uds_host_demo.c
├── build/Tasking_AurixStudio.mk
└── CMakeLists.txt
```

## MCMCAN / AURIX integration

The generated `Mcmcan_UdsCan_Aurix.c` follows the public Infineon MCMCAN example flow rather than copying its source:

- `IfxCan_Can_initModuleConfig()` / `IfxCan_Can_initModule()`
- `IfxCan_Can_initNodeConfig()` / `IfxCan_Can_initNode()`
- standard ID filters for physical and functional diagnostic requests
- `IfxCan_Can_initMessage()`
- `IfxCan_Can_sendMessage()`
- new-data/read-message polling

Reference: `https://github.com/Infineon/AURIX_code_examples/tree/master/code_examples/MCMCAN_1_KIT_TC375_LK`

For the hardware project, add the generated sources to the existing working MCMCAN/iLLD AURIX Development Studio project, define `UDS_TARGET_AURIX=1`, call `Uds_Example_StartupHook()` after hardware initialization, and call `Uds_Example_1msTask()` every 1 ms.

## Host validation

The generated diagnostic stack contains a desktop backend so its protocol logic can be exercised without TC375 hardware:

```sh
cmake -S . -B build-host
cmake --build build-host
./build-host/uds_host_demo
```

The supplied default output has been compiled as C99 and its host smoke test passes. The smoke test covers extended-session entry, a multi-frame VIN response, SecurityAccess seed/key, write/read DID, and ReadDTCInformation.

## Production boundary

This is an example/integration implementation, not an AUTOSAR-qualified or ISO 14229 conformance-certified DCM/CanTp/DEM stack. In particular:

- replace the demo XOR SecurityAccess algorithm with the OEM security design;
- add attempt counters, lockout/delay handling, secure key storage and crypto as required;
- validate all ISO-TP timing/state-machine corner cases for production;
- integrate NvM/Fee/Fls if DTCs or writable DIDs must persist;
- implement bootloader/download programming only with the required memory, authenticity, rollback and safety controls;
- validate the exact MCMCAN pin mapping, clocking, interrupts/message RAM and iLLD version on the real TC375 board.
