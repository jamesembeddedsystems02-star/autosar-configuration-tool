#include "Can.h"
#include "Can_Cfg.h"
#include "IfxCan_Can.h"
#include "IfxCan.h"
#include "IfxPort.h"

static IfxCan_Can g_canModule;
static IfxCan_Can_Node g_canNode;
static boolean g_canInitialized = FALSE;

static const IfxCan_Can_Pins g_canPins =
{
    &CAN_TC375_TX_PIN_SYMBOL,
    IfxPort_OutputMode_pushPull,
    &CAN_TC375_RX_PIN_SYMBOL,
    IfxPort_InputMode_noPullDevice,
    IfxPort_PadDriver_cmosAutomotiveSpeed2
};

void Can_Init(const Can_ConfigType *ConfigPtr)
{
    IfxCan_Can_Config moduleConfig;
    IfxCan_Can_NodeConfig nodeConfig;
    const Can_ConfigType *cfg = (ConfigPtr != NULL_PTR) ? ConfigPtr : &Can_Config;

    IfxCan_Can_initModuleConfig(&moduleConfig, &MODULE_CAN0);
    IfxCan_Can_initModule(&g_canModule, &moduleConfig);

    IfxCan_Can_initNodeConfig(&nodeConfig, &g_canModule);
    nodeConfig.busLoopbackEnabled = FALSE;
    nodeConfig.nodeId = IfxCan_NodeId_0;
    nodeConfig.baudRate.baudrate = cfg->baudrate;
    nodeConfig.pins = &g_canPins;
    nodeConfig.frame.type = IfxCan_FrameType_transmit;

    IfxCan_Can_initNode(&g_canNode, &nodeConfig);
    g_canInitialized = TRUE;
}

Std_ReturnType Can_Write(Can_HwHandleType Hth, const Can_PduType *PduInfo)
{
    IfxCan_Message txMessage;
    uint32 txData[2] = { 0U, 0U };
    uint8 i;

    if ((g_canInitialized == FALSE) || (Hth != CAN_TC375_TX_HTH) ||
        (PduInfo == NULL_PTR) || (PduInfo->sdu == NULL_PTR) ||
        (PduInfo->length > CAN_TC375_MAX_DLC) ||
        (PduInfo->id > CAN_TC375_STANDARD_ID_MAX))
    {
        return E_NOT_OK;
    }

    for (i = 0U; i < PduInfo->length; ++i)
    {
        txData[i / 4U] |= ((uint32)PduInfo->sdu[i]) << (8U * (i % 4U));
    }

    IfxCan_Can_initMessage(&txMessage);
    txMessage.messageId = (uint32)PduInfo->id;
    txMessage.messageIdLength = IfxCan_MessageIdLength_standard;
    txMessage.dataLengthCode = (IfxCan_DataLengthCode)PduInfo->length;

    if (IfxCan_Can_sendMessage(&g_canNode, &txMessage, txData) == IfxCan_Status_notSentBusy)
    {
        return E_NOT_OK;
    }

    return E_OK;
}
