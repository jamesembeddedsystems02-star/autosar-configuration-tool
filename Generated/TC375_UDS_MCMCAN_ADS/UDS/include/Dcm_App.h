#ifndef DCM_APP_H
#define DCM_APP_H
#include "Std_Types.h"

void Dcm_AppInit(void);
/* Copies at most maxLength bytes. Returns 0 on success, otherwise the UDS negative response code. */
uint8 Dcm_AppReadDid(uint16 did, uint8 session, boolean unlocked,
                     uint8 *data, uint16 maxLength, uint16 *length);
uint8 Dcm_AppWriteDid(uint16 did, uint8 session, boolean unlocked,
                      const uint8 *data, uint16 length);
uint32 Dcm_AppGetSeed(void);
boolean Dcm_AppVerifyKey(uint32 key);
Std_ReturnType Dcm_AppRoutineControl(uint8 subFunction, uint16 routineId,
                                     const uint8 *requestData, uint16 requestLength,
                                     uint8 *responseData, uint16 *responseLength);
void Dcm_AppRequestReset(void);
boolean Dcm_AppIsResetRequested(void);
void Dcm_AppPerformReset(void);
void Dcm_AppSetCommunicationEnabled(boolean enabled);
/* Check this before sending normal (non-diagnostic) messages; service 0x28 controls it. */
boolean Dcm_AppIsCommunicationEnabled(void);
#endif
