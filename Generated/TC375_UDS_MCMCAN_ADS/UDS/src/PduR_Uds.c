#include "PduR_Uds.h"
#include "CanTp_Uds.h"
#include "Dcm_Uds.h"

void PduR_UdsRxIndication(const uint8 *payload, uint16 length, boolean functionalRequest)
{
    Dcm_UdsRxIndication(payload, length, functionalRequest);
}

Std_ReturnType PduR_UdsTransmit(const uint8 *payload, uint16 length)
{
    return CanTp_UdsTransmit(payload, length);
}
