/* Generated target-independent IO Hardware Abstraction runtime. */
#include "IoHwAb.h"
#include "IoHwAb_Mcal.h"

static boolean IoHwAb_Initialized = FALSE;

static void IoHwAb_ReportError(uint8 apiId, uint8 errorId)
{
#if (IOHWAB_DEV_ERROR_DETECT == STD_ON)
    IoHwAb_Mcal_ReportError(apiId, errorId);
#else
    (void)apiId;
    (void)errorId;
#endif
}

static Std_ReturnType IoHwAb_RequireInitialized(uint8 apiId)
{
    if (IoHwAb_Initialized == FALSE)
    {
        IoHwAb_ReportError(apiId, IOHWAB_E_UNINIT);
        return E_NOT_OK;
    }
    return E_OK;
}

static IoHwAb_LevelType IoHwAb_ToPhysicalLevel(IoHwAb_LevelType logicalLevel, IoHwAb_ActivePolarityType polarity)
{
    IoHwAb_LevelType normalized = (logicalLevel == STD_LOW) ? (IoHwAb_LevelType)STD_LOW : (IoHwAb_LevelType)STD_HIGH;
    return (polarity == IOHWAB_ACTIVE_LOW) ? (IoHwAb_LevelType)(STD_HIGH - normalized) : normalized;
}

static IoHwAb_LevelType IoHwAb_ToLogicalLevel(IoHwAb_LevelType physicalLevel, IoHwAb_ActivePolarityType polarity)
{
    IoHwAb_LevelType normalized = (physicalLevel == STD_LOW) ? (IoHwAb_LevelType)STD_LOW : (IoHwAb_LevelType)STD_HIGH;
    return (polarity == IOHWAB_ACTIVE_LOW) ? (IoHwAb_LevelType)(STD_HIGH - normalized) : normalized;
}

static const IoHwAb_DigitalSignalConfigType *IoHwAb_FindDigital(IoHwAb_SignalIdType signalId)
{
    uint16 index;
    for (index = 0U; index < IoHwAb_DigitalSignalCount; ++index)
    {
        if (IoHwAb_DigitalSignalConfig[index].signalId == signalId)
        {
            return &IoHwAb_DigitalSignalConfig[index];
        }
    }
    return (const IoHwAb_DigitalSignalConfigType *)0;
}

static const IoHwAb_AnalogSignalConfigType *IoHwAb_FindAnalog(IoHwAb_SignalIdType signalId)
{
    uint16 index;
    for (index = 0U; index < IoHwAb_AnalogSignalCount; ++index)
    {
        if (IoHwAb_AnalogSignalConfig[index].signalId == signalId)
        {
            return &IoHwAb_AnalogSignalConfig[index];
        }
    }
    return (const IoHwAb_AnalogSignalConfigType *)0;
}

static const IoHwAb_PwmSignalConfigType *IoHwAb_FindPwm(IoHwAb_SignalIdType signalId)
{
    uint16 index;
    for (index = 0U; index < IoHwAb_PwmSignalCount; ++index)
    {
        if (IoHwAb_PwmSignalConfig[index].signalId == signalId)
        {
            return &IoHwAb_PwmSignalConfig[index];
        }
    }
    return (const IoHwAb_PwmSignalConfigType *)0;
}

static const IoHwAb_CaptureSignalConfigType *IoHwAb_FindCapture(IoHwAb_SignalIdType signalId)
{
    uint16 index;
    for (index = 0U; index < IoHwAb_CaptureSignalCount; ++index)
    {
        if (IoHwAb_CaptureSignalConfig[index].signalId == signalId)
        {
            return &IoHwAb_CaptureSignalConfig[index];
        }
    }
    return (const IoHwAb_CaptureSignalConfigType *)0;
}

void IoHwAb_Init(void)
{
    uint16 index;
    Std_ReturnType initializationResult = E_OK;
    if (IoHwAb_Initialized != FALSE)
    {
        return;
    }
    if (IoHwAb_Mcal_Init() != E_OK)
    {
        IoHwAb_ReportError(IOHWAB_INIT_ID, IOHWAB_E_MCAL);
        return;
    }

    IoHwAb_Initialized = TRUE;
    IoHwAb_Mcal_EnterCritical();
    for (index = 0U; index < IoHwAb_DigitalSignalCount; ++index)
    {
        const IoHwAb_DigitalSignalConfigType *config = &IoHwAb_DigitalSignalConfig[index];
        if (config->direction == IOHWAB_DIGITAL_OUTPUT)
        {
            IoHwAb_LevelType physical = IoHwAb_ToPhysicalLevel(config->defaultLevel, config->polarity);
            if (IoHwAb_Mcal_WriteDigital(config->mcalChannelId, physical) != E_OK)
            {
                initializationResult = E_NOT_OK;
                IoHwAb_ReportError(IOHWAB_INIT_ID, IOHWAB_E_MCAL);
            }
        }
    }
    for (index = 0U; index < IoHwAb_PwmSignalCount; ++index)
    {
        const IoHwAb_PwmSignalConfigType *config = &IoHwAb_PwmSignalConfig[index];
        IoHwAb_DutyPermilleType physicalDuty = config->defaultDutyPermille;
        if (config->polarity == IOHWAB_ACTIVE_LOW)
        {
            physicalDuty = (IoHwAb_DutyPermilleType)(1000U - physicalDuty);
        }
        if (IoHwAb_Mcal_SetPwm(config->mcalChannelId, physicalDuty, config->periodTicks) != E_OK)
        {
            initializationResult = E_NOT_OK;
            IoHwAb_ReportError(IOHWAB_INIT_ID, IOHWAB_E_MCAL);
        }
    }
    IoHwAb_Mcal_ExitCritical();
    if (initializationResult != E_OK)
    {
        (void)IoHwAb_EnterSafeState();
        IoHwAb_Mcal_DeInit();
        IoHwAb_Initialized = FALSE;
    }
}

void IoHwAb_DeInit(void)
{
    if (IoHwAb_Initialized != FALSE)
    {
        (void)IoHwAb_EnterSafeState();
        IoHwAb_Mcal_DeInit();
        IoHwAb_Initialized = FALSE;
    }
}

Std_ReturnType IoHwAb_ReadDigital(IoHwAb_SignalIdType signalId, IoHwAb_LevelType *level)
{
    const IoHwAb_DigitalSignalConfigType *config;
    IoHwAb_LevelType physical;
    if (level == (IoHwAb_LevelType *)0)
    {
        IoHwAb_ReportError(IOHWAB_READ_DIGITAL_ID, IOHWAB_E_PARAM_POINTER);
        return E_NOT_OK;
    }
    if (IoHwAb_RequireInitialized(IOHWAB_READ_DIGITAL_ID) != E_OK)
    {
        return E_NOT_OK;
    }
    config = IoHwAb_FindDigital(signalId);
    if (config == (const IoHwAb_DigitalSignalConfigType *)0)
    {
        IoHwAb_ReportError(IOHWAB_READ_DIGITAL_ID, IOHWAB_E_PARAM_SIGNAL);
        return E_NOT_OK;
    }
    if (IoHwAb_Mcal_ReadDigital(config->mcalChannelId, &physical) != E_OK)
    {
#if (IOHWAB_USE_DEFAULT_ON_FAILURE == STD_ON)
        *level = config->defaultLevel;
#endif
        IoHwAb_ReportError(IOHWAB_READ_DIGITAL_ID, IOHWAB_E_MCAL);
        return E_NOT_OK;
    }
    *level = IoHwAb_ToLogicalLevel(physical, config->polarity);
    return E_OK;
}

Std_ReturnType IoHwAb_WriteDigital(IoHwAb_SignalIdType signalId, IoHwAb_LevelType level)
{
    const IoHwAb_DigitalSignalConfigType *config;
    IoHwAb_LevelType physical;
    if (IoHwAb_RequireInitialized(IOHWAB_WRITE_DIGITAL_ID) != E_OK)
    {
        return E_NOT_OK;
    }
#if (IOHWAB_SAFETY_CHECKS == STD_ON)
    if ((level != STD_LOW) && (level != STD_HIGH))
    {
        IoHwAb_ReportError(IOHWAB_WRITE_DIGITAL_ID, IOHWAB_E_PARAM_VALUE);
        return E_NOT_OK;
    }
#endif
    config = IoHwAb_FindDigital(signalId);
    if (config == (const IoHwAb_DigitalSignalConfigType *)0)
    {
        IoHwAb_ReportError(IOHWAB_WRITE_DIGITAL_ID, IOHWAB_E_PARAM_SIGNAL);
        return E_NOT_OK;
    }
    if (config->direction != IOHWAB_DIGITAL_OUTPUT)
    {
        IoHwAb_ReportError(IOHWAB_WRITE_DIGITAL_ID, IOHWAB_E_DIRECTION);
        return E_NOT_OK;
    }
    physical = IoHwAb_ToPhysicalLevel(level, config->polarity);
    IoHwAb_Mcal_EnterCritical();
    if (IoHwAb_Mcal_WriteDigital(config->mcalChannelId, physical) != E_OK)
    {
        IoHwAb_Mcal_ExitCritical();
        IoHwAb_ReportError(IOHWAB_WRITE_DIGITAL_ID, IOHWAB_E_MCAL);
        return E_NOT_OK;
    }
    if (config->readbackEnabled != FALSE)
    {
        IoHwAb_LevelType readback = STD_LOW;
        if ((IoHwAb_Mcal_ReadDigital(config->mcalChannelId, &readback) != E_OK) || (readback != physical))
        {
            IoHwAb_Mcal_ExitCritical();
            IoHwAb_ReportError(IOHWAB_WRITE_DIGITAL_ID, IOHWAB_E_READBACK);
            return E_NOT_OK;
        }
    }
    IoHwAb_Mcal_ExitCritical();
    return E_OK;
}

Std_ReturnType IoHwAb_ReadAnalogRaw(IoHwAb_SignalIdType signalId, IoHwAb_AdcValueType *value)
{
    const IoHwAb_AnalogSignalConfigType *config;
    uint8 sample;
    uint64 accumulator = 0U;
    if (value == (IoHwAb_AdcValueType *)0)
    {
        IoHwAb_ReportError(IOHWAB_READ_ANALOG_RAW_ID, IOHWAB_E_PARAM_POINTER);
        return E_NOT_OK;
    }
    if (IoHwAb_RequireInitialized(IOHWAB_READ_ANALOG_RAW_ID) != E_OK)
    {
        return E_NOT_OK;
    }
    config = IoHwAb_FindAnalog(signalId);
    if (config == (const IoHwAb_AnalogSignalConfigType *)0)
    {
        IoHwAb_ReportError(IOHWAB_READ_ANALOG_RAW_ID, IOHWAB_E_PARAM_SIGNAL);
        return E_NOT_OK;
    }
    for (sample = 0U; sample < config->filterSamples; ++sample)
    {
        IoHwAb_AdcValueType current = 0U;
        if (IoHwAb_Mcal_ReadAnalog(config->adcGroupId, config->adcChannelId, &current) != E_OK)
        {
#if (IOHWAB_USE_DEFAULT_ON_FAILURE == STD_ON)
            *value = config->rawMinimum;
#endif
            IoHwAb_ReportError(IOHWAB_READ_ANALOG_RAW_ID, IOHWAB_E_MCAL);
            return E_NOT_OK;
        }
        accumulator += (uint64)current;
    }
    *value = (IoHwAb_AdcValueType)(accumulator / (uint64)config->filterSamples);
#if (IOHWAB_SAFETY_CHECKS == STD_ON)
    if ((*value < config->rawMinimum) || (*value > config->rawMaximum))
    {
        IoHwAb_ReportError(IOHWAB_READ_ANALOG_RAW_ID, IOHWAB_E_PARAM_VALUE);
        return E_NOT_OK;
    }
#endif
    return E_OK;
}

Std_ReturnType IoHwAb_ReadAnalogScaled(IoHwAb_SignalIdType signalId, IoHwAb_PhysicalValueType *value)
{
    const IoHwAb_AnalogSignalConfigType *config;
    IoHwAb_AdcValueType raw;
    IoHwAb_PhysicalValueType ratio;
    if (value == (IoHwAb_PhysicalValueType *)0)
    {
        IoHwAb_ReportError(IOHWAB_READ_ANALOG_SCALED_ID, IOHWAB_E_PARAM_POINTER);
        return E_NOT_OK;
    }
    if (IoHwAb_RequireInitialized(IOHWAB_READ_ANALOG_SCALED_ID) != E_OK)
    {
        return E_NOT_OK;
    }
    config = IoHwAb_FindAnalog(signalId);
    if (config == (const IoHwAb_AnalogSignalConfigType *)0)
    {
        IoHwAb_ReportError(IOHWAB_READ_ANALOG_SCALED_ID, IOHWAB_E_PARAM_SIGNAL);
        return E_NOT_OK;
    }
    if (IoHwAb_ReadAnalogRaw(signalId, &raw) != E_OK)
    {
#if (IOHWAB_USE_DEFAULT_ON_FAILURE == STD_ON)
        *value = config->physicalMinimum;
#endif
        return E_NOT_OK;
    }
    if ((raw < config->rawMinimum) || (raw > config->rawMaximum))
    {
        IoHwAb_ReportError(IOHWAB_READ_ANALOG_SCALED_ID, IOHWAB_E_PARAM_VALUE);
        return E_NOT_OK;
    }
    ratio = (IoHwAb_PhysicalValueType)(raw - config->rawMinimum) /
            (IoHwAb_PhysicalValueType)(config->rawMaximum - config->rawMinimum);
    *value = config->physicalMinimum + (ratio * (config->physicalMaximum - config->physicalMinimum));
    return E_OK;
}

Std_ReturnType IoHwAb_SetPwmDuty(IoHwAb_SignalIdType signalId, IoHwAb_DutyPermilleType dutyPermille)
{
    const IoHwAb_PwmSignalConfigType *config;
    IoHwAb_DutyPermilleType physicalDuty;
    if (IoHwAb_RequireInitialized(IOHWAB_SET_PWM_ID) != E_OK)
    {
        return E_NOT_OK;
    }
    config = IoHwAb_FindPwm(signalId);
    if (config == (const IoHwAb_PwmSignalConfigType *)0)
    {
        IoHwAb_ReportError(IOHWAB_SET_PWM_ID, IOHWAB_E_PARAM_SIGNAL);
        return E_NOT_OK;
    }
    if (dutyPermille > 1000U)
    {
        IoHwAb_ReportError(IOHWAB_SET_PWM_ID, IOHWAB_E_PARAM_VALUE);
        return E_NOT_OK;
    }
#if (IOHWAB_SAFETY_CHECKS == STD_ON)
    if ((dutyPermille < config->minimumDutyPermille) || (dutyPermille > config->maximumDutyPermille))
    {
        IoHwAb_ReportError(IOHWAB_SET_PWM_ID, IOHWAB_E_PARAM_VALUE);
        return E_NOT_OK;
    }
#endif
    physicalDuty = (config->polarity == IOHWAB_ACTIVE_LOW)
        ? (IoHwAb_DutyPermilleType)(1000U - dutyPermille)
        : dutyPermille;
    if (IoHwAb_Mcal_SetPwm(config->mcalChannelId, physicalDuty, config->periodTicks) != E_OK)
    {
        IoHwAb_ReportError(IOHWAB_SET_PWM_ID, IOHWAB_E_MCAL);
        return E_NOT_OK;
    }
    return E_OK;
}

Std_ReturnType IoHwAb_GetCapture(IoHwAb_SignalIdType signalId, IoHwAb_CaptureValueType *value)
{
    const IoHwAb_CaptureSignalConfigType *config;
    if (value == (IoHwAb_CaptureValueType *)0)
    {
        IoHwAb_ReportError(IOHWAB_GET_CAPTURE_ID, IOHWAB_E_PARAM_POINTER);
        return E_NOT_OK;
    }
    if (IoHwAb_RequireInitialized(IOHWAB_GET_CAPTURE_ID) != E_OK)
    {
        return E_NOT_OK;
    }
    config = IoHwAb_FindCapture(signalId);
    if (config == (const IoHwAb_CaptureSignalConfigType *)0)
    {
        IoHwAb_ReportError(IOHWAB_GET_CAPTURE_ID, IOHWAB_E_PARAM_SIGNAL);
        return E_NOT_OK;
    }
    if (IoHwAb_Mcal_GetCapture(config->mcalChannelId, config->measurement, value) != E_OK)
    {
#if (IOHWAB_USE_DEFAULT_ON_FAILURE == STD_ON)
        *value = 0U;
#endif
        IoHwAb_ReportError(IOHWAB_GET_CAPTURE_ID, IOHWAB_E_MCAL);
        return E_NOT_OK;
    }
    return E_OK;
}

Std_ReturnType IoHwAb_EnterSafeState(void)
{
    uint16 index;
    Std_ReturnType result = E_OK;
    if (IoHwAb_RequireInitialized(IOHWAB_ENTER_SAFE_STATE_ID) != E_OK)
    {
        return E_NOT_OK;
    }
    IoHwAb_Mcal_EnterCritical();
    for (index = 0U; index < IoHwAb_DigitalSignalCount; ++index)
    {
        const IoHwAb_DigitalSignalConfigType *config = &IoHwAb_DigitalSignalConfig[index];
        if (config->direction == IOHWAB_DIGITAL_OUTPUT)
        {
            IoHwAb_LevelType physical = IoHwAb_ToPhysicalLevel(config->safeLevel, config->polarity);
            if (IoHwAb_Mcal_WriteDigital(config->mcalChannelId, physical) != E_OK)
            {
                result = E_NOT_OK;
            }
        }
    }
    for (index = 0U; index < IoHwAb_PwmSignalCount; ++index)
    {
        const IoHwAb_PwmSignalConfigType *config = &IoHwAb_PwmSignalConfig[index];
        IoHwAb_DutyPermilleType physicalDuty = config->safeDutyPermille;
        if (config->polarity == IOHWAB_ACTIVE_LOW)
        {
            physicalDuty = (IoHwAb_DutyPermilleType)(1000U - physicalDuty);
        }
        if (IoHwAb_Mcal_SetPwm(config->mcalChannelId, physicalDuty, config->periodTicks) != E_OK)
        {
            result = E_NOT_OK;
        }
    }
    IoHwAb_Mcal_ExitCritical();
    if (result != E_OK)
    {
        IoHwAb_ReportError(IOHWAB_ENTER_SAFE_STATE_ID, IOHWAB_E_MCAL);
    }
    return result;
}

void IoHwAb_MainFunction(void)
{
    if (IoHwAb_Initialized != FALSE)
    {
        IoHwAb_Mcal_MainFunction();
    }
}

void IoHwAb_GetVersionInfo(Std_VersionInfoType *versionInfo)
{
#if (IOHWAB_VERSION_INFO_API == STD_ON)
    if (versionInfo == (Std_VersionInfoType *)0)
    {
        IoHwAb_ReportError(IOHWAB_GET_VERSION_INFO_ID, IOHWAB_E_PARAM_POINTER);
        return;
    }
    versionInfo->vendorID = IOHWAB_VENDOR_ID;
    versionInfo->moduleID = IOHWAB_MODULE_ID;
    versionInfo->sw_major_version = IOHWAB_SW_MAJOR_VERSION;
    versionInfo->sw_minor_version = IOHWAB_SW_MINOR_VERSION;
    versionInfo->sw_patch_version = IOHWAB_SW_PATCH_VERSION;
#else
    (void)versionInfo;
#endif
}
