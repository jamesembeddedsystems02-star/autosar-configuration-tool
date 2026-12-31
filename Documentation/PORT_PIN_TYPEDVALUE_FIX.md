# PortPin TypedValue / Pattern Fix — V2.0.1

## Symptom

When opening the TC375 `Port -> PortConfigSet -> PortContainer -> PortPin` configuration, the configurator can report:

> Failed to set value on the property `TypedValue` ... Given Value `0` violates Restrictions: Pattern = `([a-zA-Z][a-zA-Z0-9_]*)`

## Root cause

AUTOSAR Boolean ECUC parameters are represented as `ECUC-NUMERICAL-PARAM-VALUE`. Some imported/legacy ECUC files can contain a Boolean parameter as `ECUC-TEXTUAL-PARAM-VALUE` with `0` or `1`. The configurator's UI binding then treats that value as a normal textual parameter and can attempt to assign it to an AUTOSAR `IDENTIFIER`-restricted typed value.

The fix has two layers:

1. `EcucData.Value` now normalizes Boolean values independent of whether the loaded instance is numerical or legacy textual.
2. `Repair-AUTOSAR-BooleanValues.ps1` converts malformed textual Boolean ECUC values to numerical Boolean values before the GUI loads the configuration.

## Required usage

Start the application with:

`Run-AUTOSAR-Configurator-FIXED.cmd`

Do not use the old launcher for affected configurations.

The repair script creates a `.pre-boolean-repair.bak` backup before modifying an ARXML file.

## Expected result

The TC375 PortPin editor can display and edit:

- `PortPinDirection`
- `PortPinDirectionChangeable`
- `PortPinId`
- `PortPinInitialMode`
- `PortPinLevelValue`
- multi-value `PortPinMode`
- `PortPinModeChangeable`
- `PortPinEcucPartitionRef`

without converting Boolean values into identifier strings.

## AUTOSAR correctness

Boolean ECUC values are normalized to `true` / `false` in the numerical parameter representation. AUTOSAR ECUC definitions and XML persistence rules remain the source of truth; the repair does not change PortPin IDs, alternate modes, or hardware mappings.
