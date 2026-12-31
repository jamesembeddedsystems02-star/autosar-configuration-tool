# AURIX TC375 target pack

This target pack adds TC375-oriented AUTOSAR configuration and generation to the existing configurator. It is based on the public TC37x peripheral architecture and the AUTOSAR 4.4 ECUC definitions already bundled with the tool.

## Included
- Target profile for TC375 / TriCore / TASKING-AURIX Development Studio workflows.
- Standard AUTOSAR MCAL starter ARXML for Mcu, Port, Dio, Adc, Gpt, Pwm, Icu, Spi, Can, Fls, Wdg, Eth, Lin and Ocu.
- Project-specific IoHwAb starter ARXML plus a module generator for logical digital, analog, PWM and capture signals.
- Security stack starter ARXML for Crypto/CryIf/Csm/KeyM/SecOC.
- Mapping of MCMCAN, EVADC, QSPI, ASCLIN, GTM/CCU6, GETH, HSM and related TC375 resources to AUTOSAR modules.
- Synthetic Classic Platform board profile `tc375_mcal_adapter`.
- Vendor ARXML staging area and scripts.

## TC375 Lite Kit CAN implementation
V2.0.2 adds a focused iLLD-backed MCAL subset for the requested CAN transmit use case. When `Can` is selected, the generator emits Mcu/Port/Dio/Can source plus a non-blocking periodic Tx service. The default board profile is CAN0 Node 0 at 500 kbit/s using P20.8 TX, P20.7 RX and the onboard TLE9251 standby on P20.6. The default periodic standard CAN ID is `0x123U` every 500 ms.

## Boundary
Infineon MC-ISAR is licensed software and is not bundled. The generated iLLD-backed subset is intentionally focused on the TC375 Lite Kit transmit path and does not claim to replace the full proprietary MC-ISAR feature/conformance surface.

The starter ARXML intentionally contains required container skeletons and AUTOSAR-declared default values only. Hardware-specific register addresses, clock trees, pin muxing, flash sector geometry and timing values must be configured from the exact TC375 derivative, board design and vendor driver package.

IoHwAb is not represented as a universal standard AUTOSAR ECUC module. Its bundled definition is an explicit project extension. The generated runtime remains target-independent, while `IoHwAb_Mcal.h` defines the port that must be implemented against the exact iLLD or MC-ISAR project.
