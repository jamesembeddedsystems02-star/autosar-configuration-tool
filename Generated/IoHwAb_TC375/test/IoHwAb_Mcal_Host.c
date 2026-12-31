#include "IoHwAb_Mcal.h"
#include "IoHwAb_Mcal_Host.h"
#include <string.h>

#define HOST_CHANNEL_COUNT 65536U
#define HOST_ANALOG_SLOT_COUNT 64U

typedef struct
{
    boolean used;
    uint16 groupId;
    IoHwAb_McalChannelType channelId;
    IoHwAb_AdcValueType value;
} HostIoHwAb_AnalogSlotType;

static IoHwAb_LevelType HostIoHwAb_Digital[HOST_CHANNEL_COUNT];
static IoHwAb_DutyPermilleType HostIoHwAb_Pwm[HOST_CHANNEL_COUNT];
static IoHwAb_CaptureValueType HostIoHwAb_Capture[HOST_CHANNEL_COUNT];
static HostIoHwAb_AnalogSlotType HostIoHwAb_Analog[HOST_ANALOG_SLOT_COUNT];
static uint32 HostIoHwAb_ErrorCount;
static boolean HostIoHwAb_FailDigitalWrite;

void HostIoHwAb_Reset(void)
{
    (void)memset(HostIoHwAb_Digital, 0, sizeof(HostIoHwAb_Digital));
    (void)memset(HostIoHwAb_Pwm, 0, sizeof(HostIoHwAb_Pwm));
    (void)memset(HostIoHwAb_Capture, 0, sizeof(HostIoHwAb_Capture));
    (void)memset(HostIoHwAb_Analog, 0, sizeof(HostIoHwAb_Analog));
    HostIoHwAb_ErrorCount = 0U;
    HostIoHwAb_FailDigitalWrite = FALSE;
}

void HostIoHwAb_FailNextDigitalWrite(void)
{
    HostIoHwAb_FailDigitalWrite = TRUE;
}

void HostIoHwAb_SetDigital(IoHwAb_McalChannelType channelId, IoHwAb_LevelType level)
{
    HostIoHwAb_Digital[channelId] = level;
}

IoHwAb_LevelType HostIoHwAb_GetDigital(IoHwAb_McalChannelType channelId)
{
    return HostIoHwAb_Digital[channelId];
}

void HostIoHwAb_SetAnalog(uint16 groupId, IoHwAb_McalChannelType channelId, IoHwAb_AdcValueType value)
{
    uint16 index;
    for (index = 0U; index < (uint16)HOST_ANALOG_SLOT_COUNT; ++index)
    {
        if ((HostIoHwAb_Analog[index].used == FALSE) ||
            ((HostIoHwAb_Analog[index].groupId == groupId) && (HostIoHwAb_Analog[index].channelId == channelId)))
        {
            HostIoHwAb_Analog[index].used = TRUE;
            HostIoHwAb_Analog[index].groupId = groupId;
            HostIoHwAb_Analog[index].channelId = channelId;
            HostIoHwAb_Analog[index].value = value;
            return;
        }
    }
}

IoHwAb_DutyPermilleType HostIoHwAb_GetPwm(IoHwAb_McalChannelType channelId)
{
    return HostIoHwAb_Pwm[channelId];
}

void HostIoHwAb_SetCapture(IoHwAb_McalChannelType channelId, IoHwAb_CaptureValueType value)
{
    HostIoHwAb_Capture[channelId] = value;
}

uint32 HostIoHwAb_GetErrorCount(void)
{
    return HostIoHwAb_ErrorCount;
}

Std_ReturnType IoHwAb_Mcal_Init(void)
{
    return E_OK;
}

void IoHwAb_Mcal_DeInit(void)
{
}

Std_ReturnType IoHwAb_Mcal_ReadDigital(IoHwAb_McalChannelType channelId, IoHwAb_LevelType *level)
{
    if (level == (IoHwAb_LevelType *)0)
    {
        return E_NOT_OK;
    }
    *level = HostIoHwAb_Digital[channelId];
    return E_OK;
}

Std_ReturnType IoHwAb_Mcal_WriteDigital(IoHwAb_McalChannelType channelId, IoHwAb_LevelType level)
{
    if (HostIoHwAb_FailDigitalWrite != FALSE)
    {
        HostIoHwAb_FailDigitalWrite = FALSE;
        return E_NOT_OK;
    }
    HostIoHwAb_Digital[channelId] = level;
    return E_OK;
}

Std_ReturnType IoHwAb_Mcal_ReadAnalog(uint16 groupId, IoHwAb_McalChannelType channelId, IoHwAb_AdcValueType *value)
{
    uint16 index;
    if (value == (IoHwAb_AdcValueType *)0)
    {
        return E_NOT_OK;
    }
    for (index = 0U; index < (uint16)HOST_ANALOG_SLOT_COUNT; ++index)
    {
        if ((HostIoHwAb_Analog[index].used != FALSE) &&
            (HostIoHwAb_Analog[index].groupId == groupId) &&
            (HostIoHwAb_Analog[index].channelId == channelId))
        {
            *value = HostIoHwAb_Analog[index].value;
            return E_OK;
        }
    }
    return E_NOT_OK;
}

Std_ReturnType IoHwAb_Mcal_SetPwm(IoHwAb_McalChannelType channelId, IoHwAb_DutyPermilleType dutyPermille, uint32 periodTicks)
{
    if ((dutyPermille > 1000U) || (periodTicks == 0U))
    {
        return E_NOT_OK;
    }
    HostIoHwAb_Pwm[channelId] = dutyPermille;
    return E_OK;
}

Std_ReturnType IoHwAb_Mcal_GetCapture(IoHwAb_McalChannelType channelId, IoHwAb_CaptureMeasurementType measurement, IoHwAb_CaptureValueType *value)
{
    (void)measurement;
    if (value == (IoHwAb_CaptureValueType *)0)
    {
        return E_NOT_OK;
    }
    *value = HostIoHwAb_Capture[channelId];
    return E_OK;
}

void IoHwAb_Mcal_MainFunction(void)
{
}

void IoHwAb_Mcal_EnterCritical(void)
{
}

void IoHwAb_Mcal_ExitCritical(void)
{
}

void IoHwAb_Mcal_ReportError(uint8 apiId, uint8 errorId)
{
    (void)apiId;
    (void)errorId;
    ++HostIoHwAb_ErrorCount;
}
