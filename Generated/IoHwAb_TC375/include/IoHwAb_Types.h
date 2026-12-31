/* Auto-generated IoHwAb public and configuration types. */
#ifndef IOHWAB_TYPES_H
#define IOHWAB_TYPES_H

#include "Std_Types.h"

typedef uint16 IoHwAb_SignalIdType;
typedef uint16 IoHwAb_McalChannelType;
typedef uint8 IoHwAb_LevelType;
typedef uint16 IoHwAb_DutyPermilleType;
typedef uint32 IoHwAb_AdcValueType;
typedef uint32 IoHwAb_CaptureValueType;
typedef float IoHwAb_PhysicalValueType;

typedef enum
{
    IOHWAB_DIGITAL_INPUT = 0,
    IOHWAB_DIGITAL_OUTPUT = 1
} IoHwAb_DigitalDirectionType;

typedef enum
{
    IOHWAB_ACTIVE_HIGH = 0,
    IOHWAB_ACTIVE_LOW = 1
} IoHwAb_ActivePolarityType;

typedef enum
{
    IOHWAB_CAPTURE_PERIOD = 0,
    IOHWAB_CAPTURE_HIGH_TIME = 1,
    IOHWAB_CAPTURE_LOW_TIME = 2,
    IOHWAB_CAPTURE_EDGE_COUNT = 3
} IoHwAb_CaptureMeasurementType;

typedef enum
{
    IOHWAB_RETURN_ERROR = 0,
    IOHWAB_USE_DEFAULT = 1
} IoHwAb_InvalidSignalHandlingType;

typedef struct
{
    IoHwAb_SignalIdType signalId;
    IoHwAb_McalChannelType mcalChannelId;
    IoHwAb_DigitalDirectionType direction;
    IoHwAb_ActivePolarityType polarity;
    IoHwAb_LevelType defaultLevel;
    IoHwAb_LevelType safeLevel;
    boolean readbackEnabled;
    const char *name;
} IoHwAb_DigitalSignalConfigType;

typedef struct
{
    IoHwAb_SignalIdType signalId;
    uint16 adcGroupId;
    IoHwAb_McalChannelType adcChannelId;
    IoHwAb_AdcValueType rawMinimum;
    IoHwAb_AdcValueType rawMaximum;
    IoHwAb_PhysicalValueType physicalMinimum;
    IoHwAb_PhysicalValueType physicalMaximum;
    uint8 filterSamples;
    const char *unit;
    const char *name;
} IoHwAb_AnalogSignalConfigType;

typedef struct
{
    IoHwAb_SignalIdType signalId;
    IoHwAb_McalChannelType mcalChannelId;
    IoHwAb_DutyPermilleType defaultDutyPermille;
    IoHwAb_DutyPermilleType safeDutyPermille;
    IoHwAb_DutyPermilleType minimumDutyPermille;
    IoHwAb_DutyPermilleType maximumDutyPermille;
    uint32 periodTicks;
    IoHwAb_ActivePolarityType polarity;
    const char *name;
} IoHwAb_PwmSignalConfigType;

typedef struct
{
    IoHwAb_SignalIdType signalId;
    IoHwAb_McalChannelType mcalChannelId;
    IoHwAb_CaptureMeasurementType measurement;
    const char *name;
} IoHwAb_CaptureSignalConfigType;

#endif /* IOHWAB_TYPES_H */
