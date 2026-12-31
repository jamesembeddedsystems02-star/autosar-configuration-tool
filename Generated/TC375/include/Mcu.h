#ifndef MCU_H
#define MCU_H

#include "Std_Types.h"

typedef struct
{
    uint32 nominalCpuMHz;
} Mcu_ConfigType;

extern const Mcu_ConfigType Mcu_Config;
void Mcu_Init(const Mcu_ConfigType *ConfigPtr);

#endif
