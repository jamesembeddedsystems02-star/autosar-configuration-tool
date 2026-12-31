# TC375 UDS over MCMCAN example pack

This example pack adds a configurable diagnostic project generator to the AUTOSAR Configurator.

## Tool menu

1. `Script -> Project -> TC375 -> UDS -> Configure -> ConfigureTC375Uds`
2. Edit `uds_services.csv`, `dids.csv`, and `dtcs.csv` if required.
3. `Script -> Project -> TC375 -> UDS -> Validate -> ValidateTC375Uds`
4. `Script -> Generate -> Infineon -> TC375 -> UDS -> GenerateTC375UdsProject`
5. Open `Generated/<ProjectName>/`.

## Default example

- TC375 CAN0 / MCMCAN node 0
- 500 kbit/s Classical CAN, DLC 8
- Physical request 0x7E0
- Functional request 0x7DF
- Response 0x7E8
- ISO-TP BS 8, STmin 5 ms
- DCM P2 50 ms, P2* 5000 ms, S3 5000 ms
- Services 0x10, 0x11, 0x14, 0x19, 0x22, 0x27, 0x28, 0x2E, 0x31, 0x3E, 0x85
- DIDs F190, F187, F18C, 1234, 1235
- DTCs C10001, C10101, C10201

The MCMCAN target wrapper uses CAN0 node 0 and the TC375 P20.7/P20.8 intent from the bundled TC375 reference configuration. The exact iLLD pin symbol must be checked against the installed TC37x device pack.

The code includes a host backend and smoke test so the UDS/ISO-TP/DCM logic can be validated independently from TC375 hardware.
