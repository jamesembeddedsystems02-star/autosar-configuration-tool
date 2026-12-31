/*
 * Integration example only. Merge these calls into your working AURIX
 * Development Studio / MCMCAN_1_KIT_TC375_LK Cpu0_Main.c instead of compiling
 * a second main() into the target project.
 */
#include "Uds_Stack.h"

void Uds_Example_StartupHook(void)
{
    Uds_StackInit();
}

void Uds_Example_1msTask(void)
{
    Uds_StackMainFunction1ms();
}
