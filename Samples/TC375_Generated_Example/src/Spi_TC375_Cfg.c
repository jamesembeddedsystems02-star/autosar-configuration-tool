#include "Spi_TC375_Cfg.h"
const Tc375_EcucEntry Tc375_SpiEntries[4] =
{
    { "SpiDriver/SpiExternalDevice", "SpiCsSelection", "/AUTOSAR/EcucDefs/Spi/SpiDriver/SpiExternalDevice/SpiCsSelection", "TEXT", "CS_VIA_PERIPHERAL_ENGINE" },
    { "SpiGeneral", "SpiDevErrorDetect", "/AUTOSAR/EcucDefs/Spi/SpiGeneral/SpiDevErrorDetect", "NUMERIC", "false" },
    { "SpiGeneral", "SpiMainFunctionPeriod", "/AUTOSAR/EcucDefs/Spi/SpiGeneral/SpiMainFunctionPeriod", "NUMERIC", "0.01" },
    { "SpiGeneral", "SpiVersionInfoApi", "/AUTOSAR/EcucDefs/Spi/SpiGeneral/SpiVersionInfoApi", "NUMERIC", "false" },
};
