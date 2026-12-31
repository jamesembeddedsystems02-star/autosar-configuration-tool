#include "Can_TC375_Cfg.h"
const Tc375_EcucEntry Tc375_CanEntries[16] =
{
    { "CanConfigSet/CanController_0", "CanControllerActivation", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerActivation", "NUMERIC", "true" },
    { "CanConfigSet/CanController_0", "CanControllerId", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerId", "NUMERIC", "0" },
    { "CanConfigSet/CanController_0", "CanWakeupFunctionalityAPI", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanWakeupFunctionalityAPI", "NUMERIC", "false" },
    { "CanConfigSet/CanController_0/CanControllerBaudrateConfig_500k", "CanControllerBaudRateConfigID", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig/CanControllerBaudRateConfigID", "NUMERIC", "0" },
    { "CanConfigSet/CanController_0/CanControllerBaudrateConfig_500k", "CanControllerBaudRate", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig/CanControllerBaudRate", "NUMERIC", "500" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanHandleType", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHandleType", "TEXT", "BASIC" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanHardwareObjectUsesPolling", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHardwareObjectUsesPolling", "NUMERIC", "true" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanHwObjectCount", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHwObjectCount", "NUMERIC", "1" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanIdType", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanIdType", "TEXT", "STANDARD" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanObjectId", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanObjectId", "NUMERIC", "0" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanObjectType", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanObjectType", "TEXT", "TRANSMIT" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanTriggerTransmitEnable", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanTriggerTransmitEnable", "NUMERIC", "false" },
    { "CanConfigSet/CanHardwareObject_Tx_0", "CanControllerRef", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanControllerRef", "REFERENCE", "/TC375Target/Can/CanConfigSet/CanController_0" },
    { "CanGeneral", "CanDevErrorDetect", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanDevErrorDetect", "NUMERIC", "false" },
    { "CanGeneral", "CanSetBaudrateApi", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanSetBaudrateApi", "NUMERIC", "false" },
    { "CanGeneral", "CanVersionInfoApi", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanVersionInfoApi", "NUMERIC", "false" },
};
