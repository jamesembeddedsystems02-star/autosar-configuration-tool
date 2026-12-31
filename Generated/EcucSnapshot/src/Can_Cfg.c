/* Auto-generated vendor-neutral ECUC configuration snapshot. */
#include "Can_Cfg.h"

const Autosar_CfgEntry Can_CfgEntries[] =
{
    { "CanControllerActivation", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerActivation", "CanConfigSet/CanController_0", AUTOSAR_CFG_VALUE_NUMERIC, "true" },
    { "CanControllerId", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerId", "CanConfigSet/CanController_0", AUTOSAR_CFG_VALUE_NUMERIC, "0" },
    { "CanWakeupFunctionalityAPI", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanWakeupFunctionalityAPI", "CanConfigSet/CanController_0", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "CanControllerBaudRateConfigID", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig/CanControllerBaudRateConfigID", "CanConfigSet/CanController_0/CanControllerBaudrateConfig_500k", AUTOSAR_CFG_VALUE_NUMERIC, "0" },
    { "CanControllerBaudRate", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig/CanControllerBaudRate", "CanConfigSet/CanController_0/CanControllerBaudrateConfig_500k", AUTOSAR_CFG_VALUE_NUMERIC, "500" },
    { "CanHandleType", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHandleType", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_TEXT, "BASIC" },
    { "CanHardwareObjectUsesPolling", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHardwareObjectUsesPolling", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_NUMERIC, "true" },
    { "CanHwObjectCount", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHwObjectCount", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_NUMERIC, "1" },
    { "CanIdType", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanIdType", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_TEXT, "STANDARD" },
    { "CanObjectId", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanObjectId", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_NUMERIC, "0" },
    { "CanObjectType", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanObjectType", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_TEXT, "TRANSMIT" },
    { "CanTriggerTransmitEnable", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanTriggerTransmitEnable", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "CanControllerRef", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanControllerRef", "CanConfigSet/CanHardwareObject_Tx_0", AUTOSAR_CFG_VALUE_REFERENCE, "/TC375Target/Can/CanConfigSet/CanController_0" },
    { "CanDevErrorDetect", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanDevErrorDetect", "CanGeneral", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "CanSetBaudrateApi", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanSetBaudrateApi", "CanGeneral", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "CanVersionInfoApi", "/AUTOSAR/EcucDefs/Can/CanGeneral/CanVersionInfoApi", "CanGeneral", AUTOSAR_CFG_VALUE_NUMERIC, "false" }
};
const uint32_t Can_CfgEntryCount = 16U;

const Autosar_CfgContainer Can_CfgContainers[] =
{
    { "CanConfigSet", "/AUTOSAR/EcucDefs/Can/CanConfigSet", "CanConfigSet", "", 0U },
    { "CanController_0", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController", "CanConfigSet/CanController_0", "CanConfigSet", 1U },
    { "CanControllerBaudrateConfig_500k", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig", "CanConfigSet/CanController_0/CanControllerBaudrateConfig_500k", "CanConfigSet/CanController_0", 2U },
    { "CanHardwareObject_Tx_0", "/AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject", "CanConfigSet/CanHardwareObject_Tx_0", "CanConfigSet", 3U },
    { "CanGeneral", "/AUTOSAR/EcucDefs/Can/CanGeneral", "CanGeneral", "", 4U }
};
const uint32_t Can_CfgContainerCount = 5U;
