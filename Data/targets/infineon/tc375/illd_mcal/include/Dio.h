#ifndef DIO_H
#define DIO_H

#include "Std_Types.h"

typedef uint16 Dio_ChannelType;
typedef uint8 Dio_LevelType;

#define DIO_CHANNEL_CAN_STB ((Dio_ChannelType)0U)
#define STD_LOW  ((Dio_LevelType)0U)
#define STD_HIGH ((Dio_LevelType)1U)

Dio_LevelType Dio_ReadChannel(Dio_ChannelType ChannelId);
void Dio_WriteChannel(Dio_ChannelType ChannelId, Dio_LevelType Level);

#endif
