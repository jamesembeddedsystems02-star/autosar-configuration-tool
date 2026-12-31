#ifndef CAN_H
#define CAN_H

#include "Std_Types.h"

typedef uint16 Can_HwHandleType;
typedef uint32 Can_IdType;

typedef struct
{
    PduIdType swPduHandle;
    uint8 length;
    Can_IdType id;
    uint8 *sdu;
} Can_PduType;

typedef struct
{
    uint32 baudrate;
    uint8 controllerId;
    uint8 nodeId;
} Can_ConfigType;

extern const Can_ConfigType Can_Config;

void Can_Init(const Can_ConfigType *ConfigPtr);
Std_ReturnType Can_Write(Can_HwHandleType Hth, const Can_PduType *PduInfo);

#endif
