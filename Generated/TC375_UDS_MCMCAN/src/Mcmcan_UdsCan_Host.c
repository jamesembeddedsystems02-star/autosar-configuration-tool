#include "Mcmcan_UdsCan.h"
#include <string.h>

#ifdef UDS_HOST_SIM

typedef struct
{
    boolean valid;
    uint32 canId;
    uint8 length;
    uint8 data[64];
} HostCanFrame;

static UdsCan_RxCallbackType g_rxCallback;
static HostCanFrame g_txQueue[32];
static uint8 g_txHead;
static uint8 g_txTail;

void UdsCan_Init(UdsCan_RxCallbackType callback)
{
    uint8 i;
    g_rxCallback = callback;
    g_txHead = 0u;
    g_txTail = 0u;
    for (i = 0u; i < 32u; ++i)
    {
        g_txQueue[i].valid = FALSE;
    }
}

void UdsCan_MainFunction(void)
{
    /* Host backend is event driven. */
}

Std_ReturnType UdsCan_Send(uint32 canId, const uint8 *data, uint8 length)
{
    uint8 next;
    if ((data == NULL) || (length > 64u))
    {
        return E_NOT_OK;
    }

    next = (uint8)((g_txHead + 1u) % 32u);
    if (next == g_txTail)
    {
        return E_NOT_OK;
    }

    g_txQueue[g_txHead].canId = canId;
    g_txQueue[g_txHead].length = length;
    (void)memcpy(g_txQueue[g_txHead].data, data, length);
    g_txQueue[g_txHead].valid = TRUE;
    g_txHead = next;
    return E_OK;
}

void UdsCan_HostInject(uint32 canId, const uint8 *data, uint8 length)
{
    if ((g_rxCallback != NULL) && (data != NULL))
    {
        g_rxCallback(canId, data, length);
    }
}

boolean UdsCan_HostPopTx(uint32 *canId, uint8 *data, uint8 *length)
{
    if ((g_txTail == g_txHead) || !g_txQueue[g_txTail].valid)
    {
        return FALSE;
    }

    if (canId != NULL) *canId = g_txQueue[g_txTail].canId;
    if (length != NULL) *length = g_txQueue[g_txTail].length;
    if ((data != NULL) && (g_txQueue[g_txTail].length > 0u))
    {
        (void)memcpy(data, g_txQueue[g_txTail].data, g_txQueue[g_txTail].length);
    }
    g_txQueue[g_txTail].valid = FALSE;
    g_txTail = (uint8)((g_txTail + 1u) % 32u);
    return TRUE;
}

#endif
