#ifndef UDSSERVER_H_
#define UDSSERVER_H_

#include "Ifx_Types.h"

#define UDS_PHYSICAL_REQUEST_ID   ((uint32)0x7E0U)
#define UDS_PHYSICAL_RESPONSE_ID  ((uint32)0x7E8U)
#define UDS_FUNCTIONAL_REQUEST_ID ((uint32)0x7DFU)
#define UDS_MAX_SF_PAYLOAD        ((uint8)7U)

void UdsServer_Init(void);
uint8 UdsServer_ProcessRequest(const uint8 *request, uint8 requestLength, uint8 *response);

#endif
