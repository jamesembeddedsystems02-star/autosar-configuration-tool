#include "Tc375_Mcal.h"
#include "Mcu.h"
#include "Port.h"
#include "Can.h"

void Tc375_Mcal_Init(void)
{
    Mcu_Init(&Mcu_Config);
    Port_Init(&Port_Config);
    Can_Init(&Can_Config);
}
