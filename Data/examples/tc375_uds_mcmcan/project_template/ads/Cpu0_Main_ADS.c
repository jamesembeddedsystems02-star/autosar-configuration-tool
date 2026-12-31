/**********************************************************************************************************************
 * \file Cpu0_Main.c
 * \brief TC375 UDS over MCMCAN integration entry point for AURIX Development Studio.
 *
 * Derived from the standard Infineon AURIX code-example startup pattern. The
 * base ADS project supplies Cpu1_Main.c, Cpu2_Main.c, startup configuration,
 * linker files and iLLD libraries.
 *********************************************************************************************************************/
#include "Ifx_Types.h"
#include "IfxCpu.h"
#include "IfxScuWdt.h"
#include "IfxStm.h"
#include "Uds_Stack.h"

IFX_ALIGN(4) IfxCpu_syncEvent g_cpuSyncEvent = 0;

void core0_main(void)
{
    uint32 lastTick;
    uint32 oneMsTicks;

    IfxCpu_enableInterrupts();

    /* Development example only. Production software should service watchdogs. */
    IfxScuWdt_disableCpuWatchdog(IfxScuWdt_getCpuWatchdogPassword());
    IfxScuWdt_disableSafetyWatchdog(IfxScuWdt_getSafetyWatchdogPassword());

    IfxCpu_emitEvent(&g_cpuSyncEvent);
    IfxCpu_waitEvent(&g_cpuSyncEvent, 1);

    Uds_StackInit();

    oneMsTicks = (uint32)IfxStm_getTicksFromMilliseconds(&MODULE_STM0, 1u);
    lastTick = IfxStm_getLower(&MODULE_STM0);

    while (1)
    {
        uint32 now = IfxStm_getLower(&MODULE_STM0);
        if ((uint32)(now - lastTick) >= oneMsTicks)
        {
            /* Advance by one period to avoid accumulating loop execution jitter. */
            lastTick += oneMsTicks;
            Uds_StackMainFunction1ms();
        }
    }
}
