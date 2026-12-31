#include "Port_TC375_Cfg.h"
const Tc375_EcucEntry Tc375_PortEntries[12] =
{
    { "PortConfigSet/PortContainer", "PortNumberOfPortPins", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortNumberOfPortPins", "NUMERIC", "4" },
    { "PortConfigSet/PortContainer/PortPin8", "PortPinDirection", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinDirection", "TEXT", "PORT_PIN_OUT" },
    { "PortConfigSet/PortContainer/PortPin8", "PortPinInitialMode", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinInitialMode", "TEXT", "PORT_PIN_MODE_DIO" },
    { "PortConfigSet/PortContainer/PortPin8", "PortPinLevelValue", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinLevelValue", "TEXT", "PORT_PIN_LEVEL_HIGH" },
    { "PortConfigSet/PortContainer/PortPin8", "PortPinMode", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinMode", "TEXT", "PORT_PIN_MODE_ADC" },
    { "PortConfigSet/PortContainer/PortPin8", "PortPinId", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinId", "NUMERIC", "1" },
    { "PortConfigSet/PortContainer/PortPin8", "PortPinDirectionChangeable", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinDirectionChangeable", "NUMERIC", "false" },
    { "PortConfigSet/PortContainer/PortPin8", "PortPinModeChangeable", "/AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinModeChangeable", "NUMERIC", "false" },
    { "PortGeneral", "PortDevErrorDetect", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortDevErrorDetect", "NUMERIC", "false" },
    { "PortGeneral", "PortSetPinDirectionApi", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortSetPinDirectionApi", "NUMERIC", "false" },
    { "PortGeneral", "PortSetPinModeApi", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortSetPinModeApi", "NUMERIC", "false" },
    { "PortGeneral", "PortVersionInfoApi", "/AUTOSAR/EcucDefs/Port/PortGeneral/PortVersionInfoApi", "NUMERIC", "false" },
};
