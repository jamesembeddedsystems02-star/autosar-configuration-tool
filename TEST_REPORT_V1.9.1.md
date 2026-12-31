# Test Report — AUTOSAR Configurator V1.9.1

Test date: 2026-08-30

| Area | Verification | Result |
|---|---|---|
| Input archive | Safe path/member inspection; SHA-256 recorded | PASS |
| AUTOSAR XML | Parsed all 266 `.arxml` files | PASS — 0 errors |
| Module model | 99 definitions, 99 instances and 99 templates; semantic identity match | PASS |
| JSON metadata | Parsed all release JSON present during validation | PASS |
| Script catalog | Lexical state and delimiter scan of all 31 `.cs` scripts | PASS |
| IoHwAb populated C | GCC 13, C99, `-Wall -Wextra -Wpedantic -Wconversion -Wsign-conversion -Werror` | PASS |
| IoHwAb behavior | Digital polarity/direction/readback, ADC filtering/scaling, PWM limits, capture, safe state and negative paths | PASS |
| IoHwAb zero-signal C | Same strict GCC flags with empty generated arrays/configuration | PASS |
| Generic ECUC snapshot | 99 module sources plus registry compiled with strict C99 warnings-as-errors | PASS — 100 objects |
| TC375 UDS regression | Existing generated MCMCAN host project rebuilt and executed | PASS — 0 failures |
| Generated text | IoHwAb and UDS projects checked for unresolved template tokens | PASS |

## IoHwAb fixtures

The populated fixture contains two digital signals, one analog signal, one PWM signal and one capture signal. The zero-signal fixture proves that an intentionally empty active module still produces valid C. Expected negative-path DET calls are included in each host-test total and are not failures.

## Environment boundaries

The automated validation ran on Linux. A .NET SDK, PowerShell and Windows GUI runtime were not available, so the two new C# menu scripts received static lexical checks rather than an in-process Roslyn compile, and the PowerShell/WinForms workflows were not executed. Run `Validate-Release.cmd`, open the IoHwAb module, validate it and generate once on the intended Windows workstation as the final desktop acceptance test.

A proprietary TASKING/ADS build and TC375 hardware test were not possible without the user's licensed compiler, exact derivative/package, iLLD or MC-ISAR files, base project and board. The portable generated C and the existing UDS stack were compiled and exercised on the host; target pin/channel mappings remain an engineering acceptance item.
