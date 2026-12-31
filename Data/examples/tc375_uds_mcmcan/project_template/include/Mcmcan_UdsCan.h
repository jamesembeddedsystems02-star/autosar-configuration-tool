#ifndef MCMCAN_UDSCAN_H
#define MCMCAN_UDSCAN_H

#include "Std_Types.h"

typedef void (*UdsCan_RxCallbackType)(uint32 canId, const uint8 *data, uint8 length);

void UdsCan_Init(UdsCan_RxCallbackType callback);
void UdsCan_MainFunction(void);
Std_ReturnType UdsCan_Send(uint32 canId, const uint8 *data, uint8 length);

#ifdef UDS_HOST_SIM
void UdsCan_HostInject(uint32 canId, const uint8 *data, uint8 length);
boolean UdsCan_HostPopTx(uint32 *canId, uint8 *data, uint8 *length);
#endif

#endif
