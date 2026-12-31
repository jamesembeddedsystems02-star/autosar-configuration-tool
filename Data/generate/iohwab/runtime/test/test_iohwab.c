#include "IoHwAb.h"
#include "IoHwAb_Mcal_Host.h"
#include <math.h>
#include <stdio.h>

#define CHECK(expression) do { if (!(expression)) { \
    (void)printf("FAIL line %d: %s\n", __LINE__, #expression); return 1; } } while (0)

int main(void)
{
    uint16 index;
    IoHwAb_LevelType probeLevel = STD_LOW;
    Std_VersionInfoType version = { 0U, 0U, 0U, 0U, 0U };
    HostIoHwAb_Reset();
    CHECK(IoHwAb_ReadDigital((IoHwAb_SignalIdType)0U, &probeLevel) == E_NOT_OK);
    for (index = 0U; index < IoHwAb_DigitalSignalCount; ++index)
    {
        const IoHwAb_DigitalSignalConfigType *config = &IoHwAb_DigitalSignalConfig[index];
        if (config->direction == IOHWAB_DIGITAL_OUTPUT)
        {
            HostIoHwAb_FailNextDigitalWrite();
            IoHwAb_Init();
            CHECK(IoHwAb_ReadDigital(config->signalId, &probeLevel) == E_NOT_OK);
            break;
        }
    }
    IoHwAb_Init();
    CHECK(IoHwAb_ReadDigital((IoHwAb_SignalIdType)65535U, &probeLevel) == E_NOT_OK);
#if (IOHWAB_VERSION_INFO_API == STD_ON)
    IoHwAb_GetVersionInfo(&version);
    CHECK(version.moduleID == IOHWAB_MODULE_ID);
#else
    (void)version;
#endif

    for (index = 0U; index < IoHwAb_DigitalSignalCount; ++index)
    {
        const IoHwAb_DigitalSignalConfigType *config = &IoHwAb_DigitalSignalConfig[index];
        IoHwAb_LevelType level = STD_LOW;
        if (config->direction == IOHWAB_DIGITAL_OUTPUT)
        {
            CHECK(IoHwAb_WriteDigital(config->signalId, STD_HIGH) == E_OK);
            CHECK(IoHwAb_ReadDigital(config->signalId, &level) == E_OK);
            CHECK(level == STD_HIGH);
        }
        else
        {
            IoHwAb_LevelType physicalHigh = (config->polarity == IOHWAB_ACTIVE_LOW) ? (IoHwAb_LevelType)STD_LOW : (IoHwAb_LevelType)STD_HIGH;
            HostIoHwAb_SetDigital(config->mcalChannelId, physicalHigh);
            CHECK(IoHwAb_ReadDigital(config->signalId, &level) == E_OK);
            CHECK(level == STD_HIGH);
            CHECK(IoHwAb_WriteDigital(config->signalId, STD_HIGH) == E_NOT_OK);
        }
    }

    for (index = 0U; index < IoHwAb_AnalogSignalCount; ++index)
    {
        const IoHwAb_AnalogSignalConfigType *config = &IoHwAb_AnalogSignalConfig[index];
        IoHwAb_AdcValueType raw = config->rawMinimum + ((config->rawMaximum - config->rawMinimum) / 2U);
        IoHwAb_AdcValueType resultRaw = 0U;
        IoHwAb_PhysicalValueType scaled = 0.0F;
        IoHwAb_PhysicalValueType expected = config->physicalMinimum + ((config->physicalMaximum - config->physicalMinimum) * 0.5F);
        HostIoHwAb_SetAnalog(config->adcGroupId, config->adcChannelId, raw);
        CHECK(IoHwAb_ReadAnalogRaw(config->signalId, &resultRaw) == E_OK);
        CHECK(resultRaw == raw);
        CHECK(IoHwAb_ReadAnalogScaled(config->signalId, &scaled) == E_OK);
        CHECK(fabsf(scaled - expected) < 0.1F);
    }

    for (index = 0U; index < IoHwAb_PwmSignalCount; ++index)
    {
        const IoHwAb_PwmSignalConfigType *config = &IoHwAb_PwmSignalConfig[index];
        IoHwAb_DutyPermilleType duty = (IoHwAb_DutyPermilleType)((config->minimumDutyPermille + config->maximumDutyPermille) / 2U);
        IoHwAb_DutyPermilleType expected = (config->polarity == IOHWAB_ACTIVE_LOW) ? (IoHwAb_DutyPermilleType)(1000U - duty) : duty;
        CHECK(IoHwAb_SetPwmDuty(config->signalId, duty) == E_OK);
        CHECK(HostIoHwAb_GetPwm(config->mcalChannelId) == expected);
#if (IOHWAB_SAFETY_CHECKS == STD_ON)
        CHECK(IoHwAb_SetPwmDuty(config->signalId, (IoHwAb_DutyPermilleType)1001U) == E_NOT_OK);
#endif
    }

    for (index = 0U; index < IoHwAb_CaptureSignalCount; ++index)
    {
        const IoHwAb_CaptureSignalConfigType *config = &IoHwAb_CaptureSignalConfig[index];
        IoHwAb_CaptureValueType value = 0U;
        HostIoHwAb_SetCapture(config->mcalChannelId, 12345U);
        CHECK(IoHwAb_GetCapture(config->signalId, &value) == E_OK);
        CHECK(value == 12345U);
    }

    CHECK(IoHwAb_EnterSafeState() == E_OK);
    IoHwAb_DeInit();
    CHECK(IoHwAb_EnterSafeState() == E_NOT_OK);
    (void)printf("IoHwAb host regression PASS: digital=%u analog=%u pwm=%u capture=%u errors=%lu\n",
        (unsigned int)IOHWAB_DIGITAL_SIGNAL_COUNT,
        (unsigned int)IOHWAB_ANALOG_SIGNAL_COUNT,
        (unsigned int)IOHWAB_PWM_SIGNAL_COUNT,
        (unsigned int)IOHWAB_CAPTURE_SIGNAL_COUNT,
        (unsigned long)HostIoHwAb_GetErrorCount());
    return 0;
}
