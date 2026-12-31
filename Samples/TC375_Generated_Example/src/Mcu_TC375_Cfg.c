#include "Mcu_TC375_Cfg.h"
const Tc375_EcucEntry Tc375_McuEntries[4] =
{
    { "McuGeneralConfiguration", "McuDevErrorDetect", "/AUTOSAR/EcucDefs/Mcu/McuGeneralConfiguration/McuDevErrorDetect", "NUMERIC", "false" },
    { "McuGeneralConfiguration", "McuInitClock", "/AUTOSAR/EcucDefs/Mcu/McuGeneralConfiguration/McuInitClock", "NUMERIC", "true" },
    { "McuGeneralConfiguration", "McuNoPll", "/AUTOSAR/EcucDefs/Mcu/McuGeneralConfiguration/McuNoPll", "NUMERIC", "true" },
    { "McuGeneralConfiguration", "McuVersionInfoApi", "/AUTOSAR/EcucDefs/Mcu/McuGeneralConfiguration/McuVersionInfoApi", "NUMERIC", "false" },
};
