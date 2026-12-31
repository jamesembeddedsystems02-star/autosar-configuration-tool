#include "CanTp_Uds.h"
#include "CanIf_Uds.h"
#include "PduR_Uds.h"
#include "Uds_Cfg.h"
#include <string.h>

#define CANTP_FS_CTS      0u
#define CANTP_FS_OVERFLOW 2u

typedef enum
{
    CANTP_RX_IDLE = 0,
    CANTP_RX_WAIT_CF
} CanTp_RxStateType;

typedef enum
{
    CANTP_TX_IDLE = 0,
    CANTP_TX_WAIT_FC,
    CANTP_TX_SEND_CF
} CanTp_TxStateType;

static uint8 g_rxBuffer[UDS_MAX_PAYLOAD];
static uint16 g_rxExpectedLength;
static uint16 g_rxLength;
static uint8 g_rxNextSequence;
static uint8 g_rxBlockCounter;
static uint16 g_rxTimeoutMs;
static CanTp_RxStateType g_rxState;

static uint8 g_txBuffer[UDS_MAX_PAYLOAD];
static uint16 g_txLength;
static uint16 g_txOffset;
static uint8 g_txNextSequence;
static uint8 g_txBlockSize;
static uint8 g_txBlockCounter;
static uint8 g_txStMinMs;
static uint16 g_txDelayMs;
static uint16 g_txTimeoutMs;
static CanTp_TxStateType g_txState;

static void CanTp_FillPadding(uint8 *frame)
{
    uint8 i;
    if (UDS_PADDING_ENABLED != 0u)
    {
        for (i = 0u; i < UDS_CAN_DLC; ++i)
        {
            frame[i] = UDS_PADDING_BYTE;
        }
    }
    else
    {
        (void)memset(frame, 0, UDS_CAN_DLC);
    }
}

static void CanTp_SendFlowControl(uint8 flowStatus)
{
    uint8 frame[8];
    CanTp_FillPadding(frame);
    frame[0] = (uint8)(0x30u | flowStatus);
    frame[1] = UDS_CANTP_BLOCK_SIZE;
    frame[2] = UDS_CANTP_STMIN_MS;
    (void)CanIf_UdsTransmit(UDS_CAN_RESPONSE_ID, frame, UDS_CAN_DLC);
}

static void CanTp_AbortRx(void)
{
    g_rxState = CANTP_RX_IDLE;
    g_rxExpectedLength = 0u;
    g_rxLength = 0u;
    g_rxTimeoutMs = 0u;
}

static void CanTp_AbortTx(void)
{
    g_txState = CANTP_TX_IDLE;
    g_txLength = 0u;
    g_txOffset = 0u;
    g_txTimeoutMs = 0u;
}

void CanTp_UdsInit(void)
{
    CanTp_AbortRx();
    CanTp_AbortTx();
    g_rxNextSequence = 1u;
    g_rxBlockCounter = 0u;
    g_txNextSequence = 1u;
    g_txBlockSize = 0u;
    g_txBlockCounter = 0u;
    g_txStMinMs = UDS_CANTP_STMIN_MS;
    g_txDelayMs = 0u;
}

static void CanTp_HandleSingleFrame(uint32 canId, const uint8 *data, uint8 length)
{
    uint8 payloadLength = (uint8)(data[0] & 0x0Fu);
    if ((payloadLength == 0u) || (payloadLength > 7u) || ((uint8)(payloadLength + 1u) > length))
    {
        return;
    }
    PduR_UdsRxIndication(&data[1], payloadLength,
                          (canId == UDS_CAN_FUNCTIONAL_REQUEST_ID) ? TRUE : FALSE);
}

static void CanTp_HandleFirstFrame(uint32 canId, const uint8 *data, uint8 length)
{
    uint16 total;
    uint16 initial;
    /* Functional addressing allows Single Frames only (ISO 15765-2). */
    if ((length < 8u) || (canId == UDS_CAN_FUNCTIONAL_REQUEST_ID))
    {
        return;
    }
    total = (uint16)(((uint16)(data[0] & 0x0Fu) << 8u) | data[1]);
    if (total <= 7u)
    {
        return;
    }
    /* A new First Frame ends any reception in progress (ISO 15765-2). */
    CanTp_AbortRx();
    if (total > UDS_MAX_PAYLOAD)
    {
        CanTp_SendFlowControl(CANTP_FS_OVERFLOW);
        return;
    }

    initial = 6u;
    (void)memcpy(g_rxBuffer, &data[2], initial);
    g_rxExpectedLength = total;
    g_rxLength = initial;
    g_rxNextSequence = 1u;
    g_rxBlockCounter = 0u;
    g_rxTimeoutMs = UDS_CANTP_N_CR_MS;
    g_rxState = CANTP_RX_WAIT_CF;
    CanTp_SendFlowControl(CANTP_FS_CTS);
}

static void CanTp_HandleConsecutiveFrame(const uint8 *data, uint8 length)
{
    uint8 sequence;
    uint16 remaining;
    uint8 copyLength;
    if ((g_rxState != CANTP_RX_WAIT_CF) || (length < 2u))
    {
        return;
    }

    sequence = (uint8)(data[0] & 0x0Fu);
    if (sequence != g_rxNextSequence)
    {
        CanTp_AbortRx();
        return;
    }

    remaining = (uint16)(g_rxExpectedLength - g_rxLength);
    copyLength = (remaining > 7u) ? 7u : (uint8)remaining;
    if ((uint8)(copyLength + 1u) > length)
    {
        CanTp_AbortRx();
        return;
    }

    (void)memcpy(&g_rxBuffer[g_rxLength], &data[1], copyLength);
    g_rxLength = (uint16)(g_rxLength + copyLength);
    g_rxNextSequence = (uint8)((g_rxNextSequence + 1u) & 0x0Fu);
    g_rxBlockCounter++;
    g_rxTimeoutMs = UDS_CANTP_N_CR_MS;

    if (g_rxLength >= g_rxExpectedLength)
    {
        uint16 finalLength = g_rxExpectedLength;
        CanTp_AbortRx();
        PduR_UdsRxIndication(g_rxBuffer, finalLength, FALSE);
    }
    else if ((UDS_CANTP_BLOCK_SIZE != 0u) && (g_rxBlockCounter >= UDS_CANTP_BLOCK_SIZE))
    {
        g_rxBlockCounter = 0u;
        CanTp_SendFlowControl(CANTP_FS_CTS);
    }
}

static void CanTp_HandleFlowControl(const uint8 *data, uint8 length)
{
    uint8 flowStatus;
    uint8 stmin;
    if ((g_txState != CANTP_TX_WAIT_FC) || (length < 3u))
    {
        return;
    }

    flowStatus = (uint8)(data[0] & 0x0Fu);
    if (flowStatus == 0u) /* CTS */
    {
        g_txBlockSize = data[1];
        stmin = data[2];
        g_txStMinMs = (stmin <= 0x7Fu) ? stmin : UDS_CANTP_STMIN_MS;
        g_txBlockCounter = 0u;
        g_txDelayMs = 0u;
        g_txTimeoutMs = UDS_CANTP_N_CS_MS;
        g_txState = CANTP_TX_SEND_CF;
    }
    else if (flowStatus == 1u) /* WAIT */
    {
        g_txTimeoutMs = UDS_CANTP_N_BS_MS;
    }
    else
    {
        CanTp_AbortTx();
    }
}

void CanTp_UdsRxIndication(uint32 canId, const uint8 *data, uint8 length)
{
    uint8 pciType;
    if ((data == NULL) || (length == 0u))
    {
        return;
    }
    if ((canId != UDS_CAN_PHYSICAL_REQUEST_ID) && (canId != UDS_CAN_FUNCTIONAL_REQUEST_ID))
    {
        return;
    }

    pciType = (uint8)((data[0] >> 4u) & 0x0Fu);
    switch (pciType)
    {
        case 0x0u: CanTp_HandleSingleFrame(canId, data, length); break;
        case 0x1u: CanTp_HandleFirstFrame(canId, data, length); break;
        case 0x2u: CanTp_HandleConsecutiveFrame(data, length); break;
        case 0x3u: CanTp_HandleFlowControl(data, length); break;
        default: break;
    }
}

Std_ReturnType CanTp_UdsTransmit(const uint8 *payload, uint16 length)
{
    uint8 frame[8];
    if ((payload == NULL) || (length == 0u) || (length > UDS_MAX_PAYLOAD) || (g_txState != CANTP_TX_IDLE))
    {
        return E_NOT_OK;
    }

    if (length <= 7u)
    {
        CanTp_FillPadding(frame);
        frame[0] = (uint8)length;
        (void)memcpy(&frame[1], payload, length);
        return CanIf_UdsTransmit(UDS_CAN_RESPONSE_ID, frame, UDS_CAN_DLC);
    }

    (void)memcpy(g_txBuffer, payload, length);
    g_txLength = length;
    g_txOffset = 6u;
    g_txNextSequence = 1u;
    g_txBlockCounter = 0u;

    CanTp_FillPadding(frame);
    frame[0] = (uint8)(0x10u | ((length >> 8u) & 0x0Fu));
    frame[1] = (uint8)(length & 0xFFu);
    (void)memcpy(&frame[2], g_txBuffer, 6u);

    if (CanIf_UdsTransmit(UDS_CAN_RESPONSE_ID, frame, UDS_CAN_DLC) != E_OK)
    {
        CanTp_AbortTx();
        return E_NOT_OK;
    }

    g_txTimeoutMs = UDS_CANTP_N_BS_MS;
    g_txState = CANTP_TX_WAIT_FC;
    return E_OK;
}

static void CanTp_SendNextConsecutiveFrame(void)
{
    uint8 frame[8];
    uint16 remaining;
    uint8 copyLength;

    if (g_txOffset >= g_txLength)
    {
        CanTp_AbortTx();
        return;
    }

    remaining = (uint16)(g_txLength - g_txOffset);
    copyLength = (remaining > 7u) ? 7u : (uint8)remaining;
    CanTp_FillPadding(frame);
    frame[0] = (uint8)(0x20u | (g_txNextSequence & 0x0Fu));
    (void)memcpy(&frame[1], &g_txBuffer[g_txOffset], copyLength);

    if (CanIf_UdsTransmit(UDS_CAN_RESPONSE_ID, frame, UDS_CAN_DLC) != E_OK)
    {
        CanTp_AbortTx();
        return;
    }

    g_txOffset = (uint16)(g_txOffset + copyLength);
    g_txNextSequence = (uint8)((g_txNextSequence + 1u) & 0x0Fu);
    g_txBlockCounter++;
    g_txDelayMs = g_txStMinMs;
    g_txTimeoutMs = UDS_CANTP_N_CS_MS;

    if (g_txOffset >= g_txLength)
    {
        CanTp_AbortTx();
    }
    else if ((g_txBlockSize != 0u) && (g_txBlockCounter >= g_txBlockSize))
    {
        g_txBlockCounter = 0u;
        g_txTimeoutMs = UDS_CANTP_N_BS_MS;
        g_txState = CANTP_TX_WAIT_FC;
    }
}

void CanTp_UdsMainFunction1ms(void)
{
    if (g_rxState != CANTP_RX_IDLE)
    {
        if (g_rxTimeoutMs > 0u) g_rxTimeoutMs--;
        if (g_rxTimeoutMs == 0u) CanTp_AbortRx();
    }

    if (g_txState != CANTP_TX_IDLE)
    {
        if (g_txTimeoutMs > 0u) g_txTimeoutMs--;
        if (g_txTimeoutMs == 0u)
        {
            CanTp_AbortTx();
            return;
        }
    }

    if (g_txState == CANTP_TX_SEND_CF)
    {
        if (g_txDelayMs > 0u) g_txDelayMs--;
        if (g_txDelayMs == 0u) CanTp_SendNextConsecutiveFrame();
    }
}
