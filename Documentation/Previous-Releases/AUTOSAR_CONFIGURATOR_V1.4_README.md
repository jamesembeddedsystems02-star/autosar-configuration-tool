# AUTOSAR Configurator V1.4.0 – Code Generation Update

## New feature

The configurator now contains an integrated AUTOSAR ECUC-to-C generator.

Run:

**Script -> Generate -> CCode**

Output is created in `Generated/`:

- `include/<Module>_Cfg.h`
- `src/<Module>_Cfg.c`
- `Autosar_CfgTypes.h`
- `Autosar_CfgRegistry.h/.c`
- `CMakeLists.txt`
- generation report and CSV manifest

The generator reads all current configuration in `Data/instance/*.arxml`, including data imported from DBC, CDD, or ARXML and data edited in the configurator.

Configuration options are in `Data/generate/GeneratorConfig.ini`.

### Important

This is a vendor-neutral code generator. It creates compilable C representation of ECUC containers, parameters, and references. Production vendor-specific AUTOSAR structures such as Infineon/Vector/EB `Can_ConfigType`, `Com_ConfigType`, `Dcm_ConfigType`, etc. need a target-specific adapter/template based on the exact MCAL/BSW package and headers.
