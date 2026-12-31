# Test Report — AUTOSAR Configurator V1.9.0

Test date: 2026-08-28

| Area | Verification | Result |
|---|---|---|
| Archive | Original ZIP safety inspection (2,898 members) | PASS |
| Native compatibility | Packaged and source `Autosar.dll` SHA-256 match | PASS |
| Application source | .NET 8 Release build, `win-x86` | PASS — 0 warnings, 0 errors |
| Windows publication | Self-contained PE32 GUI; .NETCore/WindowsDesktop 8.0.30 | PASS |
| Script catalog | All 29 `.cs` scripts compiled against the repaired application API | PASS — 0 warnings, 0 errors |
| AUTOSAR XML | All 261 `.arxml` files parsed | PASS — 0 errors |
| Module data | 98 instances and 98 templates; bidirectional filename match | PASS |
| Port regression | 2 pins, 3 multi-mode values, `false` and `0` Boolean encodings | PASS |
| Generated TC375 UDS | GCC C99 build with `-Wall -Wextra -Wpedantic -Werror` | PASS — 0 warnings |
| UDS behavior | Host diagnostic smoke suite | PASS — 0 failures |
| Source hygiene | `git diff --check` | PASS |

## Defects reproduced and corrected

The Port definition declares `PortPinMode` as a multi-value enumeration. The old UI attempted to render it through the single-enumeration label path, which has no label for this parameter and throws `Can not find label PortPinMode`. V1.9.0 renders it as an editable list and adds only valid enumeration candidates.

Regression review also identified broken deletion paths, incorrect Boolean decoding (`false` became true), stale instance/reference indexes after deletion or retargeting, a first-run instance-path assignment error, working-directory-dependent data paths, and two scripts that did not compile. These paths were corrected and included in the build/script/data checks above.

## Environment limitations

The build and automated tests ran in Linux using the .NET 8 Windows cross-targeting toolchain. The PE executable was inspected but the WinForms interface was not interactively executed because Wine/Windows was unavailable. The included `Validate-Release.cmd` and `Validate-Port.cmd` are intended for the final Windows smoke pass.

The ADS/TASKING target build was not executed: it requires a licensed compiler, an installed Infineon iLLD/device package, and a known-good local ADS MCMCAN base project. The generated portable UDS sources were compiled and exercised on the host. Hardware pin mux, CAN transceiver wiring, linker/startup files, and target timing remain board/toolchain acceptance items.
