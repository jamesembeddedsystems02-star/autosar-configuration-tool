#ifndef PDUR_UDS_H
#define PDUR_UDS_H
#include "Std_Types.h"
void PduR_UdsRxIndication(const uint8 *payload, uint16 length, boolean functionalRequest);
Std_ReturnType PduR_UdsTransmit(const uint8 *payload, uint16 length);
#endif
