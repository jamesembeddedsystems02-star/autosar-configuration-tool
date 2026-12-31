# AUTOSAR Configurator V2.0.1 — TC375 Fix

## Fixed

- Fixed `TypedValue` pattern exception when editing TC375 PortPin configuration.
- Added robust Boolean ECUC value normalization.
- Added automatic repair for legacy/imported Boolean values stored as textual ECUC values (`0`, `1`, `true`, `false`).
- Added backup creation before ARXML repair.
- Added a dedicated fixed launcher for TC375 configurations.

## Production safety

The repair is intentionally limited to parameters whose BSWMD definition is an `ECUC-BOOLEAN-PARAM-DEF`. It does not rewrite integer PortPin IDs, enumeration values, references, clocks, pin mappings, linker settings, or MCAL configuration.
