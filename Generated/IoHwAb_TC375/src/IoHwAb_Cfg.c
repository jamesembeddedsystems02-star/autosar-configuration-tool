/* Auto-generated from IoHwAb ECUC. Do not edit. */
#include "IoHwAb_Cfg.h"

const IoHwAb_DigitalSignalConfigType IoHwAb_DigitalSignalConfig[(IOHWAB_DIGITAL_SIGNAL_COUNT > 0U) ? IOHWAB_DIGITAL_SIGNAL_COUNT : 1U] =
{
    { 0U, 0U, IOHWAB_DIGITAL_INPUT, IOHWAB_ACTIVE_HIGH, STD_LOW, STD_LOW, FALSE, "" }
};
const uint16 IoHwAb_DigitalSignalCount = (uint16)IOHWAB_DIGITAL_SIGNAL_COUNT;

const IoHwAb_AnalogSignalConfigType IoHwAb_AnalogSignalConfig[(IOHWAB_ANALOG_SIGNAL_COUNT > 0U) ? IOHWAB_ANALOG_SIGNAL_COUNT : 1U] =
{
    { 0U, 0U, 0U, 0U, 1U, 0.0F, 1.0F, 1U, "", "" }
};
const uint16 IoHwAb_AnalogSignalCount = (uint16)IOHWAB_ANALOG_SIGNAL_COUNT;

const IoHwAb_PwmSignalConfigType IoHwAb_PwmSignalConfig[(IOHWAB_PWM_SIGNAL_COUNT > 0U) ? IOHWAB_PWM_SIGNAL_COUNT : 1U] =
{
    { 0U, 0U, 0U, 0U, 0U, 1000U, 1U, IOHWAB_ACTIVE_HIGH, "" }
};
const uint16 IoHwAb_PwmSignalCount = (uint16)IOHWAB_PWM_SIGNAL_COUNT;

const IoHwAb_CaptureSignalConfigType IoHwAb_CaptureSignalConfig[(IOHWAB_CAPTURE_SIGNAL_COUNT > 0U) ? IOHWAB_CAPTURE_SIGNAL_COUNT : 1U] =
{
    { 0U, 0U, IOHWAB_CAPTURE_PERIOD, "" }
};
const uint16 IoHwAb_CaptureSignalCount = (uint16)IOHWAB_CAPTURE_SIGNAL_COUNT;
