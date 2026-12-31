#ifndef PORT_H
#define PORT_H

#include "Std_Types.h"

typedef struct
{
    uint8 canTransceiverStbPin;
} Port_ConfigType;

extern const Port_ConfigType Port_Config;
void Port_Init(const Port_ConfigType *ConfigPtr);

#endif
