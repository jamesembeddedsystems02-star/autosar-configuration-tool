#ifndef DCM_UDS_H
#define DCM_UDS_H
#include "Std_Types.h"
void Dcm_UdsInit(void);
void Dcm_UdsRxIndication(const uint8 *payload, uint16 length, boolean functionalRequest);
void Dcm_UdsMainFunction1ms(void);
uint8 Dcm_UdsGetSession(void);
boolean Dcm_UdsIsSecurityUnlocked(void);
#endif
