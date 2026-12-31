# AUTOSAR Application Design Workspace

This workspace adds standards-oriented AUTOSAR Classic application modeling to the configurator.

The editable source model is `ActiveApplication.xml`. It is intentionally kept separate from ECUC `Data/instance/*.arxml` so application design objects cannot collide with ECUC module identities used by the existing WPF configurator.

## Model objects

- Implementation/application data types
- Sender/receiver interfaces and data elements
- Client/server interfaces, operations and arguments
- Application, sensor/actuator, service, CDD, NvBlock and parameter SWC types
- P/R/PR ports
- Runnables and symbols
- Timing, init, data-received and operation-invoked events
- Runnable data read/write access points
- Composition types and SWC prototypes
- Assembly connectors
- SWC instance -> ECU/core/OS task mapping
- Application data -> COM signal mapping

## Workflow

1. `Application -> Project -> NewApplication -> NewApplication` (optional)
2. `Application -> Designer -> ApplicationDesigner`
3. `Application -> Validate -> ValidateApplication`
4. `Application -> Diagram -> GenerateArchitectureDiagram`
5. `Generate -> Application -> ARXML -> GenerateApplicationArxml`
6. `Generate -> Application -> Code -> GenerateApplicationCode`

Existing application ARXML can be imported with:
`Application -> Import -> ImportApplicationArxml`

After DBC/COM configuration is available, run:
`Application -> Integration -> AutoMapComSignals`

## Production boundary

The application ARXML generator is standards-oriented and designed for interchange/review. Production delivery should validate generated ARXML against the exact AUTOSAR XSD and downstream vendor tool release. The generated `*_Rte.h` files and runnable C files are application contracts/skeletons; use the qualified production RTE generator from the target AUTOSAR stack when required by the project.
