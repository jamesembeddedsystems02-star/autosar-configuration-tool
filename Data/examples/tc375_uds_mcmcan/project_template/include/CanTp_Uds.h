#ifndef CANTP_UDS_H
#define CANTP_UDS_H
#include "Std_Types.h"
void CanTp_UdsInit(void);
void CanTp_UdsRxIndication(uint32 canId, const uint8 *data, uint8 length);
void CanTp_UdsMainFunction1ms(void);
Std_ReturnType CanTp_UdsTransmit(const uint8 *payload, uint16 length);
#endif
