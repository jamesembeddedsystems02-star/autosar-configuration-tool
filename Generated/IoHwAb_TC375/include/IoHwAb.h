/* Generated IO Hardware Abstraction API. */
#ifndef IOHWAB_H
#define IOHWAB_H

#include "IoHwAb_Cfg.h"

#define IOHWAB_VENDOR_ID 0U
#define IOHWAB_MODULE_ID 254U

#define IOHWAB_SW_MAJOR_VERSION 1U
#define IOHWAB_SW_MINOR_VERSION 0U
#define IOHWAB_SW_PATCH_VERSION 0U

#define IOHWAB_INIT_ID 0x00U
#define IOHWAB_DEINIT_ID 0x01U
#define IOHWAB_READ_DIGITAL_ID 0x10U
#define IOHWAB_WRITE_DIGITAL_ID 0x11U
#define IOHWAB_READ_ANALOG_RAW_ID 0x20U
#define IOHWAB_READ_ANALOG_SCALED_ID 0x21U
#define IOHWAB_SET_PWM_ID 0x30U
#define IOHWAB_GET_CAPTURE_ID 0x40U
#define IOHWAB_ENTER_SAFE_STATE_ID 0x50U
#define IOHWAB_MAIN_FUNCTION_ID 0x60U
#define IOHWAB_GET_VERSION_INFO_ID 0x70U

#define IOHWAB_E_UNINIT 0x01U
#define IOHWAB_E_PARAM_POINTER 0x02U
#define IOHWAB_E_PARAM_SIGNAL 0x03U
#define IOHWAB_E_PARAM_VALUE 0x04U
#define IOHWAB_E_DIRECTION 0x05U
#define IOHWAB_E_MCAL 0x06U
#define IOHWAB_E_READBACK 0x07U

void IoHwAb_Init(void);
void IoHwAb_DeInit(void);
Std_ReturnType IoHwAb_ReadDigital(IoHwAb_SignalIdType signalId, IoHwAb_LevelType *level);
Std_ReturnType IoHwAb_WriteDigital(IoHwAb_SignalIdType signalId, IoHwAb_LevelType level);
Std_ReturnType IoHwAb_ReadAnalogRaw(IoHwAb_SignalIdType signalId, IoHwAb_AdcValueType *value);
Std_ReturnType IoHwAb_ReadAnalogScaled(IoHwAb_SignalIdType signalId, IoHwAb_PhysicalValueType *value);
Std_ReturnType IoHwAb_SetPwmDuty(IoHwAb_SignalIdType signalId, IoHwAb_DutyPermilleType dutyPermille);
Std_ReturnType IoHwAb_GetCapture(IoHwAb_SignalIdType signalId, IoHwAb_CaptureValueType *value);
Std_ReturnType IoHwAb_EnterSafeState(void);
void IoHwAb_MainFunction(void);
void IoHwAb_GetVersionInfo(Std_VersionInfoType *versionInfo);

#endif /* IOHWAB_H */
