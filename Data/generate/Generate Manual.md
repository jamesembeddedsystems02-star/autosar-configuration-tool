# AUTOSAR C Code Generation

The extended configurator now provides an integrated generator under the application's **Script** menu:

`Generate -> CCode`

The generator reads the current ECUC configuration from `Data/instance/*.arxml` and writes a C configuration snapshot under `Generated/`.

## Generated output

- `Generated/include/Autosar_CfgTypes.h` – common vendor-neutral descriptor types.
- `Generated/include/<Module>_Cfg.h` – generated macros plus exported configuration tables.
- `Generated/src/<Module>_Cfg.c` – containers, parameter values, and reference values extracted from ECUC ARXML.
- `Generated/include/Autosar_CfgRegistry.h` and `Generated/src/Autosar_CfgRegistry.c` – registry of generated modules.
- `Generated/CMakeLists.txt` – optional standalone C99 compile target.
- `Generated/report/GenerationReport.txt` – module counts, warnings, and integration notes.
- `Generated/report/GenerationManifest.csv` – machine-readable generation summary.

The generator works for all ECUC modules represented by the tool, including Can/CanIf/CanTp/PduR/Com, Dcm/Dem, NvM/memory modules, Crypto/CryIf/Csm/KeyM/SecOC, MCAL modules, Ethernet, Xcp, OS, and others.

## Generator settings

Edit `Data/generate/GeneratorConfig.ini`:

- `OutputDirectory=Generated`
- `GenerateConfiguredOnly=false`
- `GenerateRegistry=true`
- `GenerateCMake=true`
- `CleanKnownGeneratedFiles=true`

## Important production note

AUTOSAR vendor stacks do not share one universal binary layout for generated `Can_ConfigType`, `Com_ConfigType`, `Dcm_ConfigType`, `Crypto_ConfigType`, etc. The integrated generator therefore emits a **compilable, vendor-neutral ECUC configuration snapshot** and deterministic macros. It deliberately does not invent proprietary vendor structure layouts.

For a production target, add a target code-generation adapter/template for the exact MCAL/BSW package and version (for example Infineon MC-ISAR, Vector MICROSAR, EB tresos stack, etc.).
