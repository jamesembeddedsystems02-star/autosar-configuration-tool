#ifndef CANIF_UDS_H
#define CANIF_UDS_H
#include "Std_Types.h"
void CanIf_UdsInit(void);
void CanIf_UdsMainFunction(void);
void CanIf_UdsRxIndication(uint32 canId, const uint8 *data, uint8 length);
Std_ReturnType CanIf_UdsTransmit(uint32 canId, const uint8 *data, uint8 length);
#endif
