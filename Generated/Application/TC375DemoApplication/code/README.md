# Generated AUTOSAR application code skeleton

Project: `TC375DemoApplication`
Target: `Infineon_AURIX_TC375`

- `include/*_Rte.h`: RTE contract prototypes inferred from ports/interfaces.
- `src/*.c`: runnable implementation skeletons and OS task dispatch skeleton.
- `simulation/*_Rte_Stub.c`: optional host-test stubs; never combine with a real generated RTE.
- `report/Application_EcuOsMapping.csv`: SWC instance to ECU/core/task mapping.
- `report/Application_ComMapping.csv`: application data to COM signal mapping.

This is an application/RTE contract generator, not a production replacement for a qualified vendor RTE generator. Import the generated application ARXML into the target AUTOSAR toolchain and regenerate the production RTE/OS integration there.
