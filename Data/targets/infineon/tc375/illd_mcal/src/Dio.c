#include "Dio.h"
#include "Can_Cfg.h"
#include "IfxPort.h"

Dio_LevelType Dio_ReadChannel(Dio_ChannelType ChannelId)
{
    if (ChannelId == DIO_CHANNEL_CAN_STB)
    {
        return IfxPort_getPinState(&CAN_TC375_STB_PORT, CAN_TC375_STB_PIN) ? STD_HIGH : STD_LOW;
    }
    return STD_LOW;
}

void Dio_WriteChannel(Dio_ChannelType ChannelId, Dio_LevelType Level)
{
    if (ChannelId == DIO_CHANNEL_CAN_STB)
    {
        IfxPort_setPinState(&CAN_TC375_STB_PORT,
                            CAN_TC375_STB_PIN,
                            (Level == STD_HIGH) ? IfxPort_State_high : IfxPort_State_low);
    }
}
