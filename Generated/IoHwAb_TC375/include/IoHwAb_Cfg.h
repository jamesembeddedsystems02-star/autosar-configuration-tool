/* Auto-generated from IoHwAb ECUC. Do not edit. */
#ifndef IOHWAB_CFG_H
#define IOHWAB_CFG_H

#include "IoHwAb_Types.h"

#define IOHWAB_DEV_ERROR_DETECT STD_ON
#define IOHWAB_VERSION_INFO_API STD_ON
#define IOHWAB_SAFETY_CHECKS STD_ON
#define IOHWAB_MAIN_FUNCTION_PERIOD_MS 10U
#define IOHWAB_INVALID_SIGNAL_HANDLING IOHWAB_RETURN_ERROR
#define IOHWAB_USE_DEFAULT_ON_FAILURE STD_OFF

#define IOHWAB_DIGITAL_SIGNAL_COUNT 0U
#define IOHWAB_ANALOG_SIGNAL_COUNT 0U
#define IOHWAB_PWM_SIGNAL_COUNT 0U
#define IOHWAB_CAPTURE_SIGNAL_COUNT 0U

extern const IoHwAb_DigitalSignalConfigType IoHwAb_DigitalSignalConfig[(IOHWAB_DIGITAL_SIGNAL_COUNT > 0U) ? IOHWAB_DIGITAL_SIGNAL_COUNT : 1U];
extern const IoHwAb_AnalogSignalConfigType IoHwAb_AnalogSignalConfig[(IOHWAB_ANALOG_SIGNAL_COUNT > 0U) ? IOHWAB_ANALOG_SIGNAL_COUNT : 1U];
extern const IoHwAb_PwmSignalConfigType IoHwAb_PwmSignalConfig[(IOHWAB_PWM_SIGNAL_COUNT > 0U) ? IOHWAB_PWM_SIGNAL_COUNT : 1U];
extern const IoHwAb_CaptureSignalConfigType IoHwAb_CaptureSignalConfig[(IOHWAB_CAPTURE_SIGNAL_COUNT > 0U) ? IOHWAB_CAPTURE_SIGNAL_COUNT : 1U];
extern const uint16 IoHwAb_DigitalSignalCount;
extern const uint16 IoHwAb_AnalogSignalCount;
extern const uint16 IoHwAb_PwmSignalCount;
extern const uint16 IoHwAb_CaptureSignalCount;

#endif /* IOHWAB_CFG_H */
