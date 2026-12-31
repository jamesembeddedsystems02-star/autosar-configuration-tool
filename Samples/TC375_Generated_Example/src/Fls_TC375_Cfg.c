#include "Fls_TC375_Cfg.h"
const Tc375_EcucEntry Tc375_FlsEntries[9] =
{
    { "FlsConfigSet", "FlsDefaultMode", "/AUTOSAR/EcucDefs/Fls/FlsConfigSet/FlsDefaultMode", "TEXT", "MEMIF_MODE_SLOW" },
    { "FlsGeneral", "FlsAcLoadOnJobStart", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsAcLoadOnJobStart", "NUMERIC", "false" },
    { "FlsGeneral", "FlsBlankCheckApi", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsBlankCheckApi", "NUMERIC", "false" },
    { "FlsGeneral", "FlsDevErrorDetect", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsDevErrorDetect", "NUMERIC", "false" },
    { "FlsGeneral", "FlsEraseVerificationEnabled", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsEraseVerificationEnabled", "NUMERIC", "false" },
    { "FlsGeneral", "FlsTimeoutSupervisionEnabled", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsTimeoutSupervisionEnabled", "NUMERIC", "false" },
    { "FlsGeneral", "FlsUseInterrupts", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsUseInterrupts", "NUMERIC", "false" },
    { "FlsGeneral", "FlsVersionInfoApi", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsVersionInfoApi", "NUMERIC", "false" },
    { "FlsGeneral", "FlsWriteVerificationEnabled", "/AUTOSAR/EcucDefs/Fls/FlsGeneral/FlsWriteVerificationEnabled", "NUMERIC", "false" },
};
