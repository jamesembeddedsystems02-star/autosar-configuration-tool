#include "Tc375_McalAdapter.h"
#include "Mcu_TC375_Cfg.h"
#include "Port_TC375_Cfg.h"
#include "Dio_TC375_Cfg.h"
#include "Can_TC375_Cfg.h"
const Tc375_ModuleDescriptor Tc375_ModuleTable[] = {
    { "Mcu", "MCU", "SCU/CCU/PLL", Tc375_McuEntries, MCU_TC375_ECUC_ENTRY_COUNT },
    { "Port", "PORT", "PORT", Tc375_PortEntries, PORT_TC375_ECUC_ENTRY_COUNT },
    { "Dio", "DIO", "PORT", Tc375_DioEntries, DIO_TC375_ECUC_ENTRY_COUNT },
    { "Can", "CAN", "MCMCAN", Tc375_CanEntries, CAN_TC375_ECUC_ENTRY_COUNT },
};
const uint32_t Tc375_ModuleTableCount=(uint32_t)(sizeof(Tc375_ModuleTable)/sizeof(Tc375_ModuleTable[0]));
