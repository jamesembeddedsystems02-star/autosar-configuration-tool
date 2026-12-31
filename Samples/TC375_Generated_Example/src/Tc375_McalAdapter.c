#include "Tc375_McalAdapter.h"
#include "Mcu_TC375_Cfg.h"
#include "Port_TC375_Cfg.h"
#include "Dio_TC375_Cfg.h"
#include "Adc_TC375_Cfg.h"
#include "Gpt_TC375_Cfg.h"
#include "Pwm_TC375_Cfg.h"
#include "Icu_TC375_Cfg.h"
#include "Spi_TC375_Cfg.h"
#include "Can_TC375_Cfg.h"
#include "Fls_TC375_Cfg.h"
#include "Wdg_TC375_Cfg.h"
#include "Crc_TC375_Cfg.h"
const Tc375_ModuleDescriptor Tc375_ModuleTable[] = {
    { "Mcu", "MCU", "SCU/CCU/PLL", Tc375_McuEntries, MCU_TC375_ECUC_ENTRY_COUNT },
    { "Port", "PORT", "PORT", Tc375_PortEntries, PORT_TC375_ECUC_ENTRY_COUNT },
    { "Dio", "DIO", "PORT", Tc375_DioEntries, DIO_TC375_ECUC_ENTRY_COUNT },
    { "Adc", "ADC", "EVADC", Tc375_AdcEntries, ADC_TC375_ECUC_ENTRY_COUNT },
    { "Gpt", "GPT", "GTM/STM/GPT12", Tc375_GptEntries, GPT_TC375_ECUC_ENTRY_COUNT },
    { "Pwm", "PWM", "GTM/CCU6", Tc375_PwmEntries, PWM_TC375_ECUC_ENTRY_COUNT },
    { "Icu", "ICU", "GTM/CCU6", Tc375_IcuEntries, ICU_TC375_ECUC_ENTRY_COUNT },
    { "Spi", "SPI", "QSPI", Tc375_SpiEntries, SPI_TC375_ECUC_ENTRY_COUNT },
    { "Can", "CAN", "MCMCAN", Tc375_CanEntries, CAN_TC375_ECUC_ENTRY_COUNT },
    { "Fls", "FLS", "PFLASH/DFLASH", Tc375_FlsEntries, FLS_TC375_ECUC_ENTRY_COUNT },
    { "Wdg", "WDG", "CPU/SAFETY WDT", Tc375_WdgEntries, WDG_TC375_ECUC_ENTRY_COUNT },
    { "Crc", "CRC", "FCE/software", Tc375_CrcEntries, CRC_TC375_ECUC_ENTRY_COUNT },
};
const uint32_t Tc375_ModuleTableCount=(uint32_t)(sizeof(Tc375_ModuleTable)/sizeof(Tc375_ModuleTable[0]));
