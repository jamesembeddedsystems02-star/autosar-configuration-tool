# AUTOSAR Configurator V1.9.0 — TC375 UDS/ADS

This release repairs Port-module editing and hardens configuration loading, saving, script execution, and Windows deployment. It is a self-contained Windows build: no separate .NET runtime is required.

## Supported Windows environment

- Windows 10 or Windows 11, including 64-bit editions
- `win-x86` process architecture (intentional)
- Extracted into a writable local folder

The bundled native `Autosar.dll` is 32-bit. Building the GUI as x86 avoids the architecture mismatch that occurs in an x64 process. The application runs normally as a 32-bit process on 64-bit Windows.

## Start the application

1. Extract the entire ZIP; do not run the executable from inside the ZIP.
2. Put the folder somewhere writable, for example `C:\AUTOSAR\Configurator-V1.9.0`.
3. Run `Run-AUTOSAR-Configurator.cmd`.
4. The bundled module descriptions and instances are loaded from `Data\bswmd` and `Data\instance`.

If startup fails, inspect `Logs\AutosarConfigurator-crash.log`.

## Configure and validate Port

1. Open the Port module and add/configure `PortConfigSet`, `PortContainer`, `PortPin`, and `PortGeneral` as required.
2. For multi-value `PortPinMode`, right-click the value list, choose **Add**, and select each allowed mode. The initial mode must also be one of the selected `PortPinMode` values.
3. To remove a mode, select its list entry and use **Delete**.
4. Save the configuration.
5. Run **Script → Port → Validate → ValidatePort.cs**. The report is written to `Generated\report\PortValidation.txt`.
6. You can also run `Validate-Port.cmd`; it checks the active `Data\instance\Port_Template.arxml`. Pass another ARXML path as its first argument to validate a separate file.

The validator checks structure, required values, counts, duplicate pin IDs, Boolean encodings, supported enumeration values, duplicate modes, and the initial/allowed-mode relationship. It cannot prove the physical pin mux for a particular device package. Confirm every pin ID and alternate mode against the selected TC375 package and the installed Infineon MCAL/iLLD pin map.

## Code-generation workflows

- Generic C: **Script → Generate → CCode → GenerateCCode.cs**
- TC375 UDS project: **Script → Generate → Infineon → TC375 → UDS → GenerateTC375UdsProject.cs**
- AURIX Development Studio project: first generate the UDS project, then run **ADSProject → GenerateTC375UdsAdsProject.cs** and select a locally working Infineon `MCMCAN_1_KIT_TC375_LK` ADS project.

The generated UDS example is in `Generated\TC375_UDS_MCMCAN`. Its host C99 smoke test covers diagnostic session control, multi-frame VIN reading, security access, DID write/read, and DTC reporting.

## Validate the package

Run `Validate-Release.cmd`. It parses all ARXML files and checks module identity consistency, required TC375 target content, the runtime target, and the Port regression fixture.

## Source and rebuilding

Patched source is included under `Source\Autosar-Configurator`. With the .NET 8 SDK installed, run `Build-Source-Windows.cmd`. The packaged executable does not need the SDK.

The source was reconstructed from the matching historical revision of the [DD-Silence AUTOSAR Configurator repository](https://github.com/DD-Silence/Autosar-Configurator); the bundled `Autosar.dll` was verified to match byte-for-byte before the fixes were applied.

## Important boundaries

- The Windows GUI was cross-built and statically/regression tested in a Linux build environment; interactive GUI execution must be smoke-tested on Windows.
- A proprietary TASKING/ADS target build was not run because the licensed compiler, installed iLLD, and board-specific base project are not part of this package.
- The generic generator is vendor-neutral and does not replace licensed Infineon MC-ISAR configuration generation.
- Before flashing hardware, verify CAN transceiver enable/wiring, CAN pin symbols, clocking, linker/startup content, and all Port mux selections against your exact board and installed toolchain.

See `CHANGELOG_V1.9.0.md` and `TEST_REPORT_V1.9.0.md` for the complete change and verification record.
