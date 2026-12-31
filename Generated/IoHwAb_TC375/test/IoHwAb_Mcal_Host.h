#ifndef IOHWAB_MCAL_HOST_H
#define IOHWAB_MCAL_HOST_H

#include "IoHwAb_Types.h"

void HostIoHwAb_Reset(void);
void HostIoHwAb_FailNextDigitalWrite(void);
void HostIoHwAb_SetDigital(IoHwAb_McalChannelType channelId, IoHwAb_LevelType level);
IoHwAb_LevelType HostIoHwAb_GetDigital(IoHwAb_McalChannelType channelId);
void HostIoHwAb_SetAnalog(uint16 groupId, IoHwAb_McalChannelType channelId, IoHwAb_AdcValueType value);
IoHwAb_DutyPermilleType HostIoHwAb_GetPwm(IoHwAb_McalChannelType channelId);
void HostIoHwAb_SetCapture(IoHwAb_McalChannelType channelId, IoHwAb_CaptureValueType value);
uint32 HostIoHwAb_GetErrorCount(void);

#endif /* IOHWAB_MCAL_HOST_H */
