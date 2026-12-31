# TC375 Lite Kit MCAL / Periodic CAN Validation Report

Overall static validation: **PASS**

> Scope: static source/configuration validation against the uploaded known-good TC375 Lite Kit iLLD project. A TASKING TriCore target build and physical CAN-bus flash test were not executable in this environment.

| Check | Status | Detail |
|---|---|---|
| XML/ARXML well-formed | **PASS** | 68 files parsed |
| ActiveTarget Board | **PASS** | KIT_A2G_TC375_LITE |
| ActiveTarget CanController | **PASS** | 0 |
| ActiveTarget CanNode | **PASS** | 0 |
| ActiveTarget CanBaudrate | **PASS** | 500000 |
| ActiveTarget CanTxId | **PASS** | 0x123U |
| ActiveTarget CanTxPeriodMs | **PASS** | 500 |
| ActiveTarget CanTxDlc | **PASS** | 8 |
| CAN nominal bitrate 500 kbit/s | **PASS** |  |
| CAN0 Node 0 Tx pin P20.8 | **PASS** |  |
| CAN0 Node 0 Rx pin P20.7 | **PASS** |  |
| TLE9251 STB P20.6 | **PASS** |  |
| Periodic CAN ID 0x123U | **PASS** |  |
| Periodic CAN period 500 ms | **PASS** |  |
| Periodic CAN DLC 8 | **PASS** |  |
| Reference confirms TX P20.8 symbol | **PASS** |  |
| Reference confirms RX P20.7 symbol | **PASS** |  |
| Reference confirms STB P20.6 | **PASS** |  |
| iLLD API exists: IfxCan_Can_initModuleConfig | **PASS** |  |
| iLLD API exists: IfxCan_Can_initModule | **PASS** |  |
| iLLD API exists: IfxCan_Can_initNodeConfig | **PASS** |  |
| iLLD API exists: IfxCan_Can_initNode | **PASS** |  |
| iLLD API exists: IfxCan_Can_sendMessage | **PASS** |  |
| iLLD API exists: IfxStm_getTicksFromMilliseconds | **PASS** |  |
| iLLD API exists: IfxStm_get | **PASS** |  |
| No unresolved generator tokens | **PASS** |  |
| CAN module uses CAN0 | **PASS** |  |
| CAN bus loopback disabled | **PASS** |  |
| CAN standard-ID limit enforced | **PASS** |  |
| Transceiver enters normal mode | **PASS** |  |
| Scheduler is non-blocking STM-based | **PASS** |  |
| Periodic payload counter present | **PASS** |  |
| ADS CPU0 calls MCAL init | **PASS** |  |
| ADS CPU0 calls periodic Tx init | **PASS** |  |
| ADS CPU0 services periodic Tx | **PASS** |  |
| Original CAN init disabled in ready ADS | **PASS** |  |
| TASKING Debug MCAL include injected | **PASS** | count=2 |
| ADS project renamed | **PASS** | TC375_AUTOSAR_ADS |
| C# lexical balance: GenerateTC375McalAdapter.cs | **PASS** | ():0, []:0, {}:0 |
| C# lexical balance: ConfigureTC375.cs | **PASS** | ():0, []:0, {}:0 |
| C# lexical balance: GenerateTC375AutosarAdsProject.cs | **PASS** | ():0, []:0, {}:0 |
| ADS generator finds CDT options by valueType | **PASS** |  |
| ADS generator uses workspace MCAL include | **PASS** |  |
