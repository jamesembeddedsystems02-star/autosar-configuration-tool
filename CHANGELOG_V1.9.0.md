# Changelog — V1.9.0

## Port-module repairs

- Fixed the Port editor crash reported as `Can not find label PortPinMode`.
- Routed multi-value enumeration parameters to a list control instead of a single-value combo box.
- Added candidate-aware **Add** entries for `PortPinMode`; already-selected values are disabled.
- Kept empty multi-value controls enabled so their first value can be created.
- Fixed deletion to use the parameter short path and selected raw value.
- Preserved and displayed every configured enumeration value instead of returning an empty list.
- Normalized Boolean handling: `false` and `0` are false; `true` and `1` are true. Invalid Boolean text is rejected.
- Added an in-application Port validation script, a command-line PowerShell validator, and a two-pin/multi-mode regression fixture.

## Data-model and stability repairs

- Removed stale ASR-path, BSWMD-path, parameter, reference, and reference-target registrations when values or containers are deleted.
- Updated reference-target indexes whenever a reference value changes.
- Fixed subcontainer registration and short-path container deletion.
- Made text, Boolean, and enumeration edits update the model immediately.
- Added safe fallback paths for missing, invalid, relocated, or malformed application settings.
- Made data/script paths relative to the executable directory instead of the process working directory.
- Added deterministic, case-insensitive file/menu ordering and safe handling of absent directories or empty model trees.
- Added guarded configuration reload/save and script compile/execute error handling.
- Added process-wide UI/background exception capture to `Logs\AutosarConfigurator-crash.log`.

## Build and script repairs

- Upgraded the Windows target from .NET 6 to supported .NET 8 (`8.0.30` runtime in this package).
- Published self-contained for `win-x86`, matching the native 32-bit `Autosar.dll` and remaining compatible with 64-bit Windows.
- Fixed two pre-existing script compiler errors: invalid numeric `return` tokens and chained `var` declarations.
- Included rebuild, package-validation, and Port-validation commands.
- Included the complete patched source tree under `Source`.
