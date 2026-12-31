#include "Tc375_PeriodicTx.h"
#include "Tc375_PeriodicTx_Cfg.h"
#include "Can.h"
#include "Can_Cfg.h"
#include "IfxStm.h"
#include "IfxStm_reg.h"

static uint64 g_nextTxTick = 0U;
static uint64 g_periodTicks = 0U;
static uint32 g_txCounter = 0U;
static uint32 g_successCount = 0U;
static uint32 g_busyCount = 0U;

void Tc375_PeriodicTx_Init(void)
{
    sint32 ticks = IfxStm_getTicksFromMilliseconds(&MODULE_STM0, TC375_PERIODIC_TX_PERIOD_MS);
    g_periodTicks = (ticks > 0) ? (uint64)(uint32)ticks : 1U;
    g_nextTxTick = IfxStm_get(&MODULE_STM0) + g_periodTicks;
}

void Tc375_PeriodicTx_MainFunction(void)
{
    uint64 now = IfxStm_get(&MODULE_STM0);

    if ((sint64)(now - g_nextTxTick) >= 0)
    {
        uint8 payload[8] =
        {
            0x12U, 0x34U, 0x56U, 0x78U,
            (uint8)(g_txCounter),
            (uint8)(g_txCounter >> 8U),
            (uint8)(g_txCounter >> 16U),
            (uint8)(g_txCounter >> 24U)
        };
        Can_PduType pdu;

        g_nextTxTick += g_periodTicks;
        if ((sint64)(now - g_nextTxTick) >= 0)
        {
            /* Resynchronize if the foreground loop was delayed for more than one cycle. */
            g_nextTxTick = now + g_periodTicks;
        }

        pdu.swPduHandle = (PduIdType)0U;
        pdu.length = TC375_PERIODIC_TX_DLC;
        pdu.id = (Can_IdType)TC375_PERIODIC_TX_CAN_ID;
        pdu.sdu = payload;

        if (Can_Write(CAN_TC375_TX_HTH, &pdu) == E_OK)
        {
            ++g_successCount;
            ++g_txCounter;
        }
        else
        {
            ++g_busyCount;
        }
    }
}

uint32 Tc375_PeriodicTx_GetSuccessCount(void)
{
    return g_successCount;
}

uint32 Tc375_PeriodicTx_GetBusyCount(void)
{
    return g_busyCount;
}
