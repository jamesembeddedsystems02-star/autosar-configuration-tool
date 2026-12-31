#include "CanIf_Uds.h"
#include "Mcmcan_UdsCan.h"
#include "CanTp_Uds.h"

void CanIf_UdsInit(void)
{
    UdsCan_Init(CanIf_UdsRxIndication);
}

void CanIf_UdsMainFunction(void)
{
    UdsCan_MainFunction();
}

void CanIf_UdsRxIndication(uint32 canId, const uint8 *data, uint8 length)
{
    CanTp_UdsRxIndication(canId, data, length);
}

Std_ReturnType CanIf_UdsTransmit(uint32 canId, const uint8 *data, uint8 length)
{
    return UdsCan_Send(canId, data, length);
}
