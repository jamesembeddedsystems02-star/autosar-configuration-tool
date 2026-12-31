# AUTOSAR Configurator V1.7.0 – Application Design & Development Workspace

V1.7 extends the working V1.6 TC375/Classic Platform package with an AUTOSAR Classic **application design and development workspace**. The workflow is comparable to the application-modeling part of commercial AUTOSAR developer tools, while remaining an independent implementation based on AUTOSAR concepts. It does not copy Vector source code, UI assets, help text or proprietary generators.

## What is new

### Application project/model management

- `Script -> Application -> Project -> NewApplication -> NewApplication`
- `Script -> Application -> Designer -> ApplicationDesigner`

The designer is a multi-tab editor for:

- Implementation/application data types
- Sender/receiver interfaces
- Client/server interfaces, operations and arguments
- Application SWCs
- Sensor/Actuator SWCs
- Service SWCs
- Complex Device Driver SWCs
- NvBlock and Parameter SWCs
- P-Port, R-Port and PR-Port prototypes
- Runnables and C symbols
- Timing events
- Init events
- Data-received events
- Operation-invoked events
- Runnable read/write data access points
- Composition SWCs
- SWC prototypes/instances
- Assembly connectors
- ECU/core/OS-task deployment mappings
- Application data -> COM signal mappings

The editable source model is:

`Data/application/ActiveApplication.xml`

It is deliberately separate from `Data/instance/*.arxml`, because the existing WPF configurator uses those files as ECUC module identities. This avoids application ARXML creating duplicate ECUC dictionary entries at startup.

A TC375 demo application is included as the initial model and as:

`Data/application/templates/ApplicationProject.example.xml`

## Import existing application ARXML

`Script -> Application -> Import -> ImportApplicationArxml`

The importer performs best-effort extraction of:

- `IMPLEMENTATION-DATA-TYPE`
- `SENDER-RECEIVER-INTERFACE`
- `CLIENT-SERVER-INTERFACE`
- Data elements and client/server arguments
- Atomic SWC types
- P/R/PR ports
- Runnables
- Timing/init/data-received/operation-invoked events
- Composition SWCs
- SWC prototypes
- Assembly connectors
- SWC-to-ECU mappings

Before changing the active application model, the importer creates a timestamped backup under:

`Data/application/backup/`

Imported ECU/core/task metadata should be reviewed in the Application Designer because system descriptions vary between projects and tools.

## Validate application design

`Script -> Application -> Validate -> ValidateApplication`

Checks include:

- Duplicate type/interface/SWC/composition names
- Unknown data type/interface/SWC references
- Invalid port directions
- Runnable/event consistency
- Timing-event period checks
- Data-access port/runnable references
- Composition prototype references
- Connector instance/port compatibility
- Provider/requester direction checks
- TC375 core range (0..2)
- OS task presence
- COM mapping references

A Windows-side checker is also included:

`Data\tools\Check-Application-Model.ps1`

## Architecture diagram

`Script -> Application -> Diagram -> GenerateArchitectureDiagram`

Generates an HTML/SVG architecture view under:

`Generated/Application/<Project>/diagram/ApplicationArchitecture.html`

It shows composition instances, SWC types, ports, connectors and ECU/core/task deployment information.

## DBC/COM -> application integration

The existing DBC importer remains available:

`Script -> Import -> DBC`

After COM signals have been created/configured, use:

`Script -> Application -> Integration -> AutoMapComSignals`

The mapper scans active COM ECUC signal containers and creates exact normalized-name matches between application interface elements and `ComSignal` names. The mapping is shown in the **COM Mapping** tab of the Application Designer.

The mapper does not guess IPdu routing when the target ECUC layout does not provide an unambiguous relationship; `ComIPdu` remains reviewable/editable.

## Generate AUTOSAR application ARXML

`Script -> Generate -> Application -> ARXML -> GenerateApplicationArxml`

Output:

`Generated/Application/<Project>/arxml/`

Generated files:

- `01_BaseTypesAndDataTypes.arxml`
- `02_PortInterfaces.arxml`
- `03_SoftwareComponents.arxml`
- `04_CompositionAndSystemMapping.arxml`
- `<Project>_ApplicationDesign_All.arxml`
- `ApplicationArxmlManifest.txt`

The generated model includes:

- `SW-BASE-TYPE`
- `IMPLEMENTATION-DATA-TYPE`
- Sender/receiver interfaces and variable data prototypes
- Client/server operations and arguments
- SWC types and port prototypes
- `SWC-INTERNAL-BEHAVIOR`
- Runnable entities
- Data read/write accesses
- Timing/init/data-received/operation-invoked events
- Composition SWCs
- SWC prototypes
- Assembly connectors
- ECU instances
- System/root composition information
- SWC-to-ECU mapping

The output is standards-oriented. For a production exchange, validate it against the exact AUTOSAR XSD and vendor release used by the receiving tool.

## Generate application C code / RTE contract

`Script -> Generate -> Application -> Code -> GenerateApplicationCode`

Output:

```
Generated/Application/<Project>/code/
├── include/
│   ├── Rte_Type.h
│   ├── Application_Cfg.h
│   ├── Application_EcuMapping.h
│   ├── Application_TaskDispatch.h
│   ├── <Swc>.h
│   └── <Swc>_Rte.h
├── src/
│   ├── <Swc>.c
│   └── Application_TaskDispatch.c
├── simulation/
│   └── <Swc>_Rte_Stub.c
├── report/
│   ├── Application_EcuOsMapping.csv
│   ├── Application_ComMapping.csv
│   └── Application_RunnableMap.csv
├── CMakeLists.txt
└── README.md
```

### Generated RTE APIs

Sender/receiver ports generate contracts such as:

```c
Std_ReturnType Rte_Read_VehicleState_R_VehicleSpeed(VehicleSpeed_T *data);
Std_ReturnType Rte_Write_TorqueRequest_P_TorqueRequest(TorqueRequest_T data);
```

Client ports generate client/server call contracts such as:

```c
Std_ReturnType Rte_Call_DiagnosticService_R_ReadData(uint16 Did, uint32 *Value);
```

Operation-invoked server runnables are generated with client/server operation arguments instead of a generic `void(void)` signature.

### Regeneration-safe user code

Generated SWC sources contain:

```c
/* USER CODE BEGIN <RunnableSymbol> */
/* your implementation */
/* USER CODE END <RunnableSymbol> */
```

When the same application code is regenerated, the generator reloads and preserves those runnable user-code blocks.

Generated input reads are placed before the user block and generated sender/write publication calls are placed after the user block. This gives a practical model -> code -> edit -> regenerate workflow.

### Simulation stubs

`simulation/*_Rte_Stub.c` provides optional host/link-test stubs for generated RTE contracts. Do **not** compile those stubs with a real generated production RTE.

## RTE ECUC application mapping

`Script -> Generate -> Application -> RTE -> GenerateRteEcucMapping`

Generates:

`Generated/Application/<Project>/ecuc/Rte_ApplicationMapping.arxml`

The overlay contains:

- `RteSwComponentInstance`
- `RteSoftwareComponentInstanceRef`
- `RteEventToTaskMapping`
- `RtePositionInTask`
- `RteEventRef`
- `RteMappedToTaskRef`

This output is kept outside `Data/instance` intentionally, so it cannot create a second active `Rte` module identity. Review the application event references and create matching `OsTask` containers before merging the overlay into the final Rte ECUC configuration.

## TC375 deployment workflow

A typical TC375 workflow is now:

1. `Target -> Infineon -> TC375 -> Configure -> ConfigureTC375`
2. Configure/import MCAL and BSW ECUC modules.
3. `Application -> Project -> NewApplication` or import application ARXML.
4. `Application -> Designer -> ApplicationDesigner`
5. Create data types/interfaces/SWCs/ports/runnables/events.
6. Build composition and connectors.
7. Map SWC instances to `TC375_ECU`, core `0/1/2`, and OS tasks.
8. Import DBC/CDD as required.
9. `Application -> Integration -> AutoMapComSignals`
10. `Application -> Validate -> ValidateApplication`
11. `Generate -> Application -> ARXML`
12. `Generate -> Application -> Code`
13. `Generate -> Application -> RTE -> GenerateRteEcucMapping`
14. Configure matching `OsTask` objects and review RTE event-to-task mappings.
15. Generate TC375 MCAL adapter / Classic Platform overlay with the existing V1.6 features.

Conceptually:

```
Application data types / interfaces
             ↓
       SWC architecture
             ↓
     Ports + Runnables
             ↓
       RTE Events
             ↓
 Composition + Connectors
             ↓
 ECU / TC375 Core / OS Task mapping
             ↓
      Application ARXML
             ↓
 RTE contracts + SWC C skeletons
             ↓
 Rte ECUC event-to-task overlay
             ↓
 COM / DCM / BSW / MCAL configuration
             ↓
        TC375 integration
```

## Existing V1.6 functionality retained

V1.7 keeps the working features from V1.6:

- 98 ECUC module definitions/instances/templates
- DBC import
- CDD import
- generic ARXML import
- generic ECUC C-code generation
- Crypto/CryIf/Csm/KeyM/SecOC support in the configurator model
- Classic Platform project integration
- TC375 target configuration
- TC375 starter MCAL ARXML pack
- user-supplied Infineon vendor ARXML staging
- TC375 MCAL adapter generation
- TASKING/AURIX Development Studio integration hooks

## Important production boundary

This feature provides application modeling, ARXML interchange, RTE contracts, runnable skeletons and ECU/task mapping support. It is not presented as a drop-in copy or replacement for a proprietary commercial AUTOSAR application/RTE generator.

For production delivery, especially safety-related software:

- validate ARXML with the project AUTOSAR XSD/release,
- use the target vendor's qualified RTE/OS/MCAL generator where required,
- review client/server semantics, modes, exclusive areas, calibration/measurement, E2E and data transformation requirements,
- review multicore/task scheduling and timing constraints,
- run static analysis, compiler checks, unit tests and integration tests.

The existing application workspace is designed so these production-specific generators can consume the generated application ARXML rather than hard-coding proprietary structures into this package.
