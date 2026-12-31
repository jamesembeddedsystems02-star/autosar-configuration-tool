/* Auto-generated vendor-neutral ECUC configuration snapshot. */
#include "Port_Cfg.h"

const Autosar_CfgEntry Port_CfgEntries[] =
{
    { "PortNumberOfPortPins", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortNumberOfPortPins", "PortConfigSet/PortContainer", AUTOSAR_CFG_VALUE_NUMERIC, "4" },
    { "PortPinDirection", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinDirection", "PortConfigSet/PortContainer/PortPin8", AUTOSAR_CFG_VALUE_TEXT, "PORT_PIN_OUT" },
    { "PortPinInitialMode", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinInitialMode", "PortConfigSet/PortContainer/PortPin8", AUTOSAR_CFG_VALUE_TEXT, "PORT_PIN_MODE_DIO" },
    { "PortPinLevelValue", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinLevelValue", "PortConfigSet/PortContainer/PortPin8", AUTOSAR_CFG_VALUE_TEXT, "PORT_PIN_LEVEL_HIGH" },
    { "PortPinMode", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinMode", "PortConfigSet/PortContainer/PortPin8", AUTOSAR_CFG_VALUE_TEXT, "PORT_PIN_MODE_ADC" },
    { "PortPinId", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinId", "PortConfigSet/PortContainer/PortPin8", AUTOSAR_CFG_VALUE_NUMERIC, "1" },
    { "PortPinDirectionChangeable", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinDirectionChangeable", "PortConfigSet/PortContainer/PortPin8", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "PortPinModeChangeable", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinModeChangeable", "PortConfigSet/PortContainer/PortPin8", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "PortDevErrorDetect", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortDevErrorDetect", "PortGeneral", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "PortSetPinDirectionApi", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortSetPinDirectionApi", "PortGeneral", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "PortSetPinModeApi", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortSetPinModeApi", "PortGeneral", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "PortVersionInfoApi", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortVersionInfoApi", "PortGeneral", AUTOSAR_CFG_VALUE_NUMERIC, "false" }
};
const uint32_t Port_CfgEntryCount = 12U;

const Autosar_CfgContainer Port_CfgContainers[] =
{
    { "PortConfigSet", "/AUTOSAR/EcucDefs/Port/PortConfigSet", "PortConfigSet", "", 0U },
    { "PortContainer", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer", "PortConfigSet/PortContainer", "PortConfigSet", 1U },
    { "PortPin8", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin", "PortConfigSet/PortContainer/PortPin8", "PortConfigSet/PortContainer", 2U },
    { "PortGeneral", "/AUTOSAR/EcucDefs/Port/PortGeneral", "PortGeneral", "", 3U }
};
const uint32_t Port_CfgContainerCount = 4U;
