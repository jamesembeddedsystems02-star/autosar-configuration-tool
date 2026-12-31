#include "Can_TC375_Cfg.h"
const Tc375_EcucEntry Tc375_CanEntries[10] =
{
    { "CanConfigSet/CanController", "CanWakeupFunctionalityAPI", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanWakeupFunctionalityAPI", "NUMERIC", "false" },
    { "CanConfigSet/CanController/CanControllerBaudrateConfig", "CanControllerBaudRateConfigID", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig/CanControllerBaudRateConfigID", "NUMERIC", "0" },
    { "CanConfigSet/CanHardwareObject", "CanFdPaddingValue", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanFdPaddingValue", "NUMERIC", "0" },
    { "CanConfigSet/CanHardwareObject", "CanHardwareObjectUsesPolling", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHardwareObjectUsesPolling", "NUMERIC", "false" },
    { "CanConfigSet/CanHardwareObject", "CanHwObjectCount", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHwObjectCount", "NUMERIC", "1" },
    { "CanConfigSet/CanHardwareObject", "CanTriggerTransmitEnable", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanTriggerTransmitEnable", "NUMERIC", "false" },
    { "CanGeneral", "CanDevErrorDetect", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanDevErrorDetect", "NUMERIC", "false" },
    { "CanGeneral", "CanPublicIcomSupport", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanPublicIcomSupport", "NUMERIC", "false" },
    { "CanGeneral", "CanSetBaudrateApi", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanSetBaudrateApi", "NUMERIC", "false" },
    { "CanGeneral", "CanVersionInfoApi", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanVersionInfoApi", "NUMERIC", "false" },
};
