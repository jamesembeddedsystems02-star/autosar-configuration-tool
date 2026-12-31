#include "Mcu.h"

const Mcu_ConfigType Mcu_Config =
{
    300U
};

void Mcu_Init(const Mcu_ConfigType *ConfigPtr)
{
    /* ADS startup/SSW owns PLL and clock setup for the verified TC375 base project.
       Keep this MCAL boundary explicit without reprogramming clocks behind the startup code. */
    (void)ConfigPtr;
}
