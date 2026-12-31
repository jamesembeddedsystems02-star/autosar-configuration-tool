# Script Extensions

The configurator discovers C# scripts from this directory.

## Import
- `Import/ARXML/ImportARXML.cs`
- `Import/DBC/ImportDBC.cs`
- `Import/CDD/ImportCDD.cs`

## Security
- `Crypto/StackCheck/CryptoStack.cs`

## Generic generation
- `Generate/CCode/GenerateCCode.cs`

## Integrated Classic Platform project
- `Project/ClassicPlatform/Analyze/AnalyzeClassicPlatform.cs`
- `Project/ClassicPlatform/Configure/ConfigureClassicPlatform.cs`
- `Project/ClassicPlatform/Sync/ImportClassicConfig.cs`
- `Generate/ClassicPlatform/Overlay/GenerateClassicPlatformOverlay.cs`

Recommended Classic Platform workflow:

1. `Project -> ClassicPlatform -> Analyze -> AnalyzeClassicPlatform`
2. `Project -> ClassicPlatform -> Configure -> ConfigureClassicPlatform`
3. `Project -> ClassicPlatform -> Sync -> ImportClassicConfig`
4. Reload the configurator.
5. Edit/import AUTOSAR configuration as required.
6. `Generate -> ClassicPlatform -> Overlay -> GenerateClassicPlatformOverlay`

The generic `Generate -> CCode` command remains available and produces an atomically committed vendor-neutral ECUC snapshot under `Generated/EcucSnapshot/`. The generator refuses to overwrite an unowned directory.

## Infineon AURIX TC375 target pack

1. `Target -> Infineon -> TC375 -> Configure -> ConfigureTC375`
   - Select TC375 derivative/compiler and MCAL/security modules.
   - Writes `Data/targets/infineon/tc375/ActiveTarget.ini`.
   - Optionally activates TC375 starter ARXML into both `Data/instance` and `Data/template` with backup.
   - Selects the synthetic Classic Platform board `tc375_mcal_adapter`.
2. Restart the configurator after activating starter ARXML.
3. Configure/import ECUC values as required.
4. `Import -> Infineon -> TC375MCAL -> ImportVendorArxml -> ImportVendorArxml` stages genuine Infineon MCAL ARXML safely for inventory/review.
5. `Target -> Infineon -> TC375 -> Validate -> ValidateTC375` checks target integrity.
6. `Generate -> Infineon -> TC375 -> McalAdapter -> GenerateTC375McalAdapter` generates the TC375 ECUC/MCAL adapter output.
7. `Target -> Infineon -> TC375 -> Restore -> RestoreGenericMcal` restores the V1.5 generic module templates.

The TC375 pack does not redistribute licensed Infineon MC-ISAR source/BSWMD. It generates vendor-neutral target configuration and provides integration hooks for user-supplied iLLD/MC-ISAR packages.

## IO Hardware Abstraction (V1.9.1)

The `IoHwAb` module is an editable, project-specific ECU Abstraction model for logical digital, analog, PWM and capture signals.

1. Configure `IoHwAbGeneral` and add signal containers under the `IoHwAb` module.
2. Use a globally unique `IoHwAbSignalId` for every signal class.
3. Set `IoHwAbMcalChannelId`, ADC group/channel IDs, polarity, scaling, PWM limits and safe values to project adapter keys.
4. Run `IoHwAb -> Validate -> ValidateIoHwAb.cs`.
5. Run `Generate -> IOHardwareAbstraction -> GenerateIoHwAbCode.cs`.
6. Build and run the generated C99 host regression.
7. Implement `IoHwAb_Mcal.c` against verified TC375 iLLD or licensed MC-ISAR symbols, then add the generated sources through `build/Tasking_AurixStudio.mk`.

The generator emits a target-independent runtime, configuration tables, symbolic signal IDs, safe-state handling, host adapter/tests and a TC375 adapter starting point. The adapter remains the mandatory board-specific integration boundary.

## AUTOSAR Application Design & Development workspace (V1.7)

The V1.7 application workspace is intentionally separate from ECUC module identity loading, so SWC/application ARXML cannot break the existing ECUC dictionary.

### Create/design
1. `Application -> Project -> NewApplication -> NewApplication` (optional)
2. `Application -> Designer -> ApplicationDesigner`
   - Data types
   - Sender/receiver and client/server interfaces
   - Data elements / operation arguments
   - SWC types
   - P/R/PR ports
   - Runnables
   - Timing/init/data-received/operation-invoked events
   - Data access points
   - Compositions / instances / assembly connectors
   - ECU/core/OS-task mappings (TC375 cores 0..2 supported)
   - COM signal mappings

### Import/validate/visualize
- `Application -> Import -> ImportApplicationArxml`
- `Application -> Validate -> ValidateApplication`
- `Application -> Diagram -> GenerateArchitectureDiagram`
- `Application -> Integration -> AutoMapComSignals`

### Generate
- `Generate -> Application -> ARXML -> GenerateApplicationArxml`
  - base/application data types
  - port interfaces
  - SWC types and internal behaviors
  - runnables/events/data accesses
  - compositions/connectors
  - system/ECU mapping
- `Generate -> Application -> Code -> GenerateApplicationCode`
  - `Rte_Type.h`
  - per-SWC `*_Rte.h` contract headers
  - runnable C skeletons
  - client/server runnable signatures for operation-invoked events
  - ECU/core/OS-task mapping headers/reports
  - task dispatch skeleton
  - COM mapping report
  - optional simulation RTE stubs
  - `USER CODE BEGIN/END` runnable blocks are preserved when regenerating an existing generated SWC source file

Production RTE structures and exact vendor-specific schema constraints should still be regenerated/validated with the target AUTOSAR vendor toolchain.
- `Generate -> Application -> RTE -> GenerateRteEcucMapping`
  - Generates a separate Rte ECUC overlay with `RteSwComponentInstance` and `RteEventToTaskMapping` containers.
  - Maps application SWC prototypes/events to configured OS task names.
  - The overlay is intentionally not copied into `Data/instance`; review/merge it only after matching OS task containers exist.
