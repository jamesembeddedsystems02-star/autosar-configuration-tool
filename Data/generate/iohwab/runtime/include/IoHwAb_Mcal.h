/* Target adapter contract. Implement these functions against the selected TC375 iLLD or MCAL. */
#ifndef IOHWAB_MCAL_H
#define IOHWAB_MCAL_H

#include "IoHwAb_Types.h"

Std_ReturnType IoHwAb_Mcal_Init(void);
void IoHwAb_Mcal_DeInit(void);
Std_ReturnType IoHwAb_Mcal_ReadDigital(IoHwAb_McalChannelType channelId, IoHwAb_LevelType *level);
Std_ReturnType IoHwAb_Mcal_WriteDigital(IoHwAb_McalChannelType channelId, IoHwAb_LevelType level);
Std_ReturnType IoHwAb_Mcal_ReadAnalog(uint16 groupId, IoHwAb_McalChannelType channelId, IoHwAb_AdcValueType *value);
Std_ReturnType IoHwAb_Mcal_SetPwm(IoHwAb_McalChannelType channelId, IoHwAb_DutyPermilleType dutyPermille, uint32 periodTicks);
Std_ReturnType IoHwAb_Mcal_GetCapture(IoHwAb_McalChannelType channelId, IoHwAb_CaptureMeasurementType measurement, IoHwAb_CaptureValueType *value);
void IoHwAb_Mcal_MainFunction(void);
void IoHwAb_Mcal_EnterCritical(void);
void IoHwAb_Mcal_ExitCritical(void);
void IoHwAb_Mcal_ReportError(uint8 apiId, uint8 errorId);

#endif /* IOHWAB_MCAL_H */
