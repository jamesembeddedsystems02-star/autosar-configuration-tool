# AUTOSAR Configurator V1.6.0 – Infineon AURIX TC375 Target Integration

This version extends the V1.5 Classic Platform integration with a dedicated TC375 target pack for configuration, ARXML staging, MCAL module selection and target-oriented code generation.

## New TC375 workflow

### 1. Configure the target
`Script -> Target -> Infineon -> TC375 -> Configure -> ConfigureTC375`

The dialog lets you select:
- TC375 derivative string
- TASKING/AURIX Development Studio or external GCC profile
- iLLD root path
- licensed MC-ISAR/MCAL root path
- MCAL/security modules

By default the core set covers Mcu, Port, Dio, Adc, Gpt, Pwm, Icu, Spi, Can, Fls, Wdg plus Crc. Optional target modules include Eth, Lin, Ocu, Crypto, CryIf, Csm, KeyM and SecOC.

When **Activate TC375 starter ARXML** is selected, the tool backs up the affected generic files and replaces both `Data/instance/<Module>_Template.arxml` and `Data/template/<Module>_Template.arxml` with the matched TC375 starter so the configurator's template/instance dictionary stays synchronized. Restart the configurator afterwards.

### 2. TC375 ARXML pack

`Data/targets/infineon/tc375/arxml/starter/` contains individual AUTOSAR R4-schema ECUC starter files for 20 target-related modules.

The starters are generated from the BSWMD already bundled with this configurator. They contain required container skeletons and AUTOSAR-declared default values only. Register addresses, exact clock-tree values, flash geometry, pin muxing and board-specific timing are deliberately not invented.

A combined export/staging file is available at:
`Data/targets/infineon/tc375/arxml/combined/TC375_MCAL_Starter.arxml`

Do not put the combined file next to the individual active files under `Data/instance`, because that would create duplicate module identities.

### 3. Import genuine Infineon MCAL ARXML

`Script -> Import -> Infineon -> TC375MCAL -> ImportVendorArxml -> ImportVendorArxml`

The importer:
- accepts multiple `.arxml` / `.xml` files
- checks for an AUTOSAR root
- inventories ECUC module definitions/configurations
- identifies configurations using standard `/AUTOSAR/EcucDefs/...` references
- stages the original files under `Data/targets/infineon/tc375/arxml/vendor_imports/<timestamp>/`
- writes `VendorArxmlInventory.csv`

Vendor files are staged instead of force-merging into the included BSWMD. This avoids startup failures caused by mixing release-specific or vendor-specific definition references.

### 4. Generate TC375 configuration/adapter code

`Script -> Generate -> Infineon -> TC375 -> McalAdapter -> GenerateTC375McalAdapter`

Output is created under `Generated/TC375/` and contains:
- `include/Tc375_Target_Cfg.h`
- `include/Tc375_McalAdapter.h`
- `<Module>_TC375_Cfg.h`
- `src/Tc375_McalAdapter.c`
- `<Module>_TC375_Cfg.c`
- active ARXML snapshots
- `build/Tasking_AurixStudio.mk`
- `build/tc375_build_config.generated.mk`
- generation report and README

The generated code captures configured ECUC values/references and the TC375 peripheral intent (MCMCAN, EVADC, QSPI, ASCLIN, GTM/CCU6, GETH, HSM, etc.). It is a vendor-neutral adapter layer, not a fabricated MC-ISAR binary-compatible configuration structure.

### 5. Classic Platform integration

A new synthetic board profile is visible as:
`tc375_mcal_adapter`

It can be selected through the existing Classic Platform configuration dialog and is also selected automatically by the TC375 target dialog. The original 1,629 uploaded Classic Platform files remain unchanged; the V1.6 package adds two new board-profile files only.

The uploaded Classic Platform tree has no TC375 low-level MCAL driver sources. The TC375 board profile therefore drives module/configuration generation while the actual low-level driver layer must come from your iLLD, licensed Infineon MC-ISAR package, or your own implementation.

### 6. Restore generic templates

`Script -> Target -> Infineon -> TC375 -> Restore -> RestoreGenericMcal`

This restores the V1.5 generic instance/template ARXML for target-related modules.

## Target mappings

- `Can` -> MCMCAN
- `Adc` -> EVADC
- `Spi` -> QSPI
- `Lin` -> ASCLIN
- `Gpt/Pwm/Icu/Ocu` -> GTM / CCU6 / timer resources
- `Eth` -> GETH when present/enabled for the derivative
- `Crypto/CryIf/Csm/KeyM` -> HSM integration boundary
- `Fls` -> PFLASH/DFLASH integration boundary
- `Wdg` -> CPU/Safety watchdog
- `Crc` -> FCE/software mapping

## Important licensing/compatibility note

Infineon MC-ISAR MCAL and its exact vendor BSWMD/configuration data can be licensed/proprietary and are not bundled here. iLLD is also not copied into the package. Drop-in placeholder folders are provided under `External/Infineon/` and the target profile lets you point to your actual installed packages.

The configurator's included BSWMD remains its AUTOSAR 4.4 definition set. Do not silently mix an R24-11 vendor BSWMD into this executable without a release-compatibility adapter; stage it first with the vendor ARXML importer.

## Validation

Run:
`Data/tools/Check-TC375-Target.ps1`

The package is statically validated for XML integrity, script delimiter balance, active template/instance identity integrity, target-pack completeness and preservation of the original uploaded Classic Platform files. The Windows WPF/script runtime cannot be executed in the Linux packaging environment, so final runtime verification should be done on Windows after extraction.
