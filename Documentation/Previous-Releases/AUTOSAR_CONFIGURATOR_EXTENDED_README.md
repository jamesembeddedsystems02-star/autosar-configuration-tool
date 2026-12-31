# AUTOSAR Configurator V1.4.0 – Extended Modules, Import & C Code Generation

This build keeps the V1.3.1 dictionary-key compatibility fix and adds an integrated **C code-generation feature**.

## C code generation

Use the application menu:

**Script -> Generate -> CCode**

The generator reads the current ECUC module configurations from `Data/instance/*.arxml` and writes output under `Generated/` by default.

Generated files include:

- `Generated/include/Autosar_CfgTypes.h`
- `Generated/include/<Module>_Cfg.h`
- `Generated/src/<Module>_Cfg.c`
- `Generated/include/Autosar_CfgRegistry.h`
- `Generated/src/Autosar_CfgRegistry.c`
- `Generated/CMakeLists.txt`
- `Generated/report/GenerationReport.txt`
- `Generated/report/GenerationManifest.csv`

The code generator is generic across all 98 provisioned ECUC modules, including:

- Communication: Can, CanIf, CanTp, PduR, Com, ComM, CanSM, CanNm
- Diagnostics: Dcm, Dem, FiM, Det
- Crypto/security: Crypto, CryIf, Csm, KeyM, SecOC, Crc
- Memory: NvM, MemIf, Fee, Ea, Fls, Eep
- Watchdog: Wdg, WdgIf, WdgM
- MCAL/support: Mcu, Port, Dio, Adc, Spi, Pwm, Gpt, Icu, Ocu
- Ethernet/DoIP: Eth, EthIf, EthSM, EthTrcv, EthSwt, TcpIp, SoAd, DoIP, Sd, SomeIpTp
- Xcp, OS/Rte/BswM/EcuM, LIN, FlexRay, J1939, timing and remaining BSWMD modules.

### Generator behavior

For each ECUC module, the generator preserves:

- module identity and definition reference
- container hierarchy
- numerical parameters
- textual/enumeration parameters
- ECUC reference values
- deterministic generated macro names
- source ARXML traceability

The generated C files are compilable C99 configuration snapshots with common descriptor types and a module registry. Settings are in:

`Data/generate/GeneratorConfig.ini`

By default the generator emits files for every provisioned module. Set `GenerateConfiguredOnly=true` to generate only modules that currently contain configuration data.

## Production integration note

AUTOSAR vendors use different generated C structure layouts and symbols. For example, `Can_ConfigType`, `Com_ConfigType`, `Dcm_ConfigType`, `Crypto_ConfigType`, post-build tables, callbacks, section mapping, and MCAL-specific object layouts differ between Infineon MC-ISAR, Vector MICROSAR, EB tresos stacks, and other implementations.

Therefore V1.4.0 deliberately generates a **vendor-neutral ECUC C representation** instead of fabricating proprietary structures. It can be compiled and used as a configuration snapshot/adapter input. A vendor-specific generator profile can be added once the exact target BSW/MCAL headers and version are available.

## Import features retained

- **Import -> DBC**: CAN messages/signals to EcuC, Com and CanIf skeleton configuration.
- **Import -> CDD**: best-effort DID/DTC extraction to Dcm/Dem skeleton configuration.
- **Import -> ARXML**: safe ECUC payload merge into provisioned module identities.
- **Crypto -> StackCheck**: checks Crypto/CryIf/Csm/KeyM/SecOC/Crc provisioning.

After an import, use **Reload** in the configurator before generating C code.

## V1.3.1 compatibility fix retained

- No duplicate `ArtiOs` ECUC identity.
- Standard `Os` retained separately from vendor `ArtiOs`.
- BswM, Cdd, ComM, Dio, Fee and OS template/instance identities reconciled.
- Safe ARXML merge prevents unknown imported modules from corrupting the startup dictionary.
- `Data/tools/Check-ConfiguratorData.ps1` remains available for data integrity checking.

## Validation performed

- 98 ECUC instance identities present.
- 98 matching template identities present.
- 0 duplicate semantic identities.
- 0 template/instance identity mismatches.
- Code-generator source delimiter/static structure check passed.
- Generated C smoke-test representation: **98 module C sources plus registry compiled successfully as C99 with GCC** in the validation environment.

The original WPF executable is still the supplied compiled application; new functionality is integrated using its existing C# script-extension mechanism.

## V1.5 Classic Platform project integration

The uploaded `classic-platform-master` source tree is now included under `Projects/classic-platform-master` and connected through Script-menu adapters.

Use:

1. `Project -> ClassicPlatform -> Analyze -> AnalyzeClassicPlatform`
2. `Project -> ClassicPlatform -> Configure -> ConfigureClassicPlatform`
3. `Project -> ClassicPlatform -> Sync -> ImportClassicConfig`
4. Reload the configurator.
5. `Generate -> ClassicPlatform -> Overlay -> GenerateClassicPlatformOverlay`

The adapter discovers board/module build metadata, round-trips exact-name-compatible simple C `#define` settings to ECUC parameters, and regenerates a non-destructive Classic Platform configuration overlay. Complex C structure tables are preserved from the project baseline until module-specific generators are implemented.

See `AUTOSAR_CONFIGURATOR_V1.5_README.md` and `Data/projects/classic-platform/README.md`.


## V1.6 Infineon AURIX TC375 target integration

V1.6 adds a dedicated target pack under `Data/targets/infineon/tc375` with TC375 MCAL/security starter ARXML, MCMCAN/EVADC/QSPI/ASCLIN/GTM/GETH/HSM mappings, a synthetic `tc375_mcal_adapter` Classic Platform board profile, safe vendor-ARXML staging, target validation and TC375-specific configuration/adapter generation. See `AUTOSAR_CONFIGURATOR_V1.6_README.md`.

Licensed Infineon MC-ISAR source/BSWMD and iLLD are not redistributed; placeholder integration directories are provided under `External/Infineon/`.
