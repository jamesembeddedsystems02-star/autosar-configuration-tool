/*
 * TC375 MCMCAN/iLLD adapter for UDS over Classical CAN.
 * Targeted at the iLLD structure used by Infineon's MCMCAN_1_KIT_TC375_LK
 * example (TC37A family).  The exact pin symbols remain configurable.
 */
#include "Mcmcan_UdsCan.h"
#include "Uds_Cfg.h"

#if defined(UDS_TARGET_AURIX)

#include "IfxCan_Can.h"
#include "IfxCan.h"
#include "IfxCan_PinMap.h"
#include "IfxPort.h"
#include "IfxStm.h"
#include <string.h>

#ifndef UDS_MCMCAN_RX_PIN
#define UDS_MCMCAN_RX_PIN IfxCan_RXD00B_P20_7_IN
#endif
#ifndef UDS_MCMCAN_TX_PIN
#define UDS_MCMCAN_TX_PIN IfxCan_TXD00_P20_8_OUT
#endif

/* A classical CAN frame takes about 0.25 ms at 500 kbit/s. */
#define UDS_CAN_TX_TIMEOUT_MS 2u

static IfxCan_Can g_canModule;
static IfxCan_Can_Node g_canNode;
static UdsCan_RxCallbackType g_rxCallback;

static void UdsCan_ConfigureFilter(uint8 filterNumber, uint32 canId, IfxCan_RxBufferId bufferId)
{
    IfxCan_Filter filter;
    (void)memset(&filter, 0, sizeof(filter));
    filter.number = filterNumber;
    filter.elementConfiguration = IfxCan_FilterElementConfiguration_storeInRxBuffer;
    filter.id1 = canId;
    filter.rxBufferOffset = bufferId;
    IfxCan_Can_setStandardFilter(&g_canNode, &filter);
}

void UdsCan_Init(UdsCan_RxCallbackType callback)
{
    IfxCan_Can_Config canConfig;
    IfxCan_Can_NodeConfig nodeConfig;

    static const IfxCan_Can_Pins pins =
    {
        &UDS_MCMCAN_TX_PIN, IfxPort_OutputMode_pushPull,
        &UDS_MCMCAN_RX_PIN, IfxPort_InputMode_pullUp,
        IfxPort_PadDriver_cmosAutomotiveSpeed1
    };

    g_rxCallback = callback;

    IfxCan_Can_initModuleConfig(&canConfig, &MODULE_CAN0);
    IfxCan_Can_initModule(&g_canModule, &canConfig);

    IfxCan_Can_initNodeConfig(&nodeConfig, &g_canModule);
    nodeConfig.nodeId = IfxCan_NodeId_0;
    nodeConfig.frame.type = IfxCan_FrameType_transmitAndReceive;
    nodeConfig.frame.mode = IfxCan_FrameMode_standard;
    nodeConfig.baudRate.baudrate = UDS_CAN_NOMINAL_BAUDRATE;
    nodeConfig.filterConfig.standardListSize = 2u;
    nodeConfig.rxConfig.rxMode = IfxCan_RxMode_dedicatedBuffers;
    nodeConfig.rxConfig.rxBufferDataFieldSize = IfxCan_DataFieldSize_8;
    nodeConfig.txConfig.txMode = IfxCan_TxMode_dedicatedBuffers;
    nodeConfig.txConfig.dedicatedTxBuffersNumber = 2u;
    nodeConfig.txConfig.txBufferDataFieldSize = IfxCan_DataFieldSize_8;
    nodeConfig.pins = &pins;

    IfxCan_Can_initNode(&g_canNode, &nodeConfig);

    /* M_CAN joins the bus by itself once it is idle. Startup must not wait for
       it, because the bus may be disconnected. */
    UdsCan_ConfigureFilter(0u, UDS_CAN_PHYSICAL_REQUEST_ID, IfxCan_RxBufferId_0);
    UdsCan_ConfigureFilter(1u, UDS_CAN_FUNCTIONAL_REQUEST_ID, IfxCan_RxBufferId_1);
}

static void UdsCan_ReadBuffer(IfxCan_RxBufferId bufferId, uint32 configuredCanId)
{
    IfxCan_Message rxMessage;
    uint32 rxData[2] = { 0u, 0u };
    uint8 bytes[8];
    uint8 length;

    if (IfxCan_Can_isNewDataReceived(&g_canNode, bufferId) != TRUE)
    {
        return;
    }

    IfxCan_Can_initMessage(&rxMessage);
    rxMessage.bufferNumber = bufferId;
    IfxCan_Can_readMessage(&g_canNode, &rxMessage, rxData);
    (void)memcpy(bytes, rxData, sizeof(bytes));

    /* DLC codes 0..8 equal the byte count; classical CAN carries at most 8 bytes. */
    length = (rxMessage.dataLengthCode > IfxCan_DataLengthCode_8) ? 8u : (uint8)rxMessage.dataLengthCode;
    if (g_rxCallback != NULL)
    {
        g_rxCallback(configuredCanId, bytes, length);
    }
}

void UdsCan_MainFunction(void)
{
    UdsCan_ReadBuffer(IfxCan_RxBufferId_0, UDS_CAN_PHYSICAL_REQUEST_ID);
    UdsCan_ReadBuffer(IfxCan_RxBufferId_1, UDS_CAN_FUNCTIONAL_REQUEST_ID);
}

Std_ReturnType UdsCan_Send(uint32 canId, const uint8 *data, uint8 length)
{
    IfxCan_Message txMessage;
    uint32 txData[2] = { 0u, 0u };
    IfxCan_Status status;
    uint32 startTick;
    uint32 timeoutTicks;
    uint8 frame[8] = { 0u };

    if ((data == NULL) || (length > 8u))
    {
        return E_NOT_OK;
    }

    (void)memcpy(frame, data, length);
    (void)memcpy(txData, frame, sizeof(frame));

    IfxCan_Can_initMessage(&txMessage);
    txMessage.messageId = canId;
    txMessage.bufferNumber = 0u;
    txMessage.dataLengthCode = IfxCan_DataLengthCode_8;

    /* The buffer stays busy while no other node acknowledges, or in bus-off. */
    startTick = IfxStm_getLower(&MODULE_STM0);
    timeoutTicks = (uint32)IfxStm_getTicksFromMilliseconds(&MODULE_STM0, UDS_CAN_TX_TIMEOUT_MS);
    do
    {
        status = IfxCan_Can_sendMessage(&g_canNode, &txMessage, txData);
    } while ((status == IfxCan_Status_notSentBusy) &&
             ((uint32)(IfxStm_getLower(&MODULE_STM0) - startTick) < timeoutTicks));

    return (status == IfxCan_Status_ok) ? E_OK : E_NOT_OK;
}

#endif
