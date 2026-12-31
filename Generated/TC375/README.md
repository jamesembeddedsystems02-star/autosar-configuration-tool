# Generated AURIX TC375 configuration adapter

Derivative: `SAK-TC375TP-96F300W-AA`
Compiler profile: `TASKING_AURIX_DEVELOPMENT_STUDIO`
Modules: 4; ECUC values/references captured: 28.

This output captures the configured AUTOSAR ECUC data and TC375 peripheral mapping. When the Can module is selected, the generator also emits a focused iLLD-backed MCAL subset for the TC375 Lite Kit (Mcu/Port/Dio/Can) plus a non-blocking periodic CAN transmit service. It is not a complete Infineon MC-ISAR replacement; production projects still require your safety, DET/DEM, wakeup, bus-off, multi-controller and vendor qualification requirements.

Peripheral intent:
- Mcu -> SCU/CCU/PLL (ADS startup owns clock programming; generated iLLD MCAL boundary provided for Lite Kit CAN path)
- Port -> PORT (Generated iLLD driver configures TC375 Lite Kit TLE9251 standby pin P20.6)
- Dio -> PORT (Generated focused Dio access for TC375 Lite Kit CAN transceiver standby channel)
- Can -> MCMCAN (Generated iLLD-backed CAN0 Node 0 driver for TC375 Lite Kit; P20.8 TX/P20.7 RX; periodic 0x123 profile)
