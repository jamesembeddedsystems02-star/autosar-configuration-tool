#include "Port.h"
#include "Can_Cfg.h"
#include "IfxPort.h"

const Port_ConfigType Port_Config =
{
    CAN_TC375_STB_PIN
};

void Port_Init(const Port_ConfigType *ConfigPtr)
{
    (void)ConfigPtr;

    /* TC375 Lite Kit onboard TLE9251: P20.6 STB is active-high.
       Drive it LOW before switching the pin to output to enter normal operation safely. */
    IfxPort_setPinLow(&CAN_TC375_STB_PORT, CAN_TC375_STB_PIN);
    IfxPort_setPinModeOutput(&CAN_TC375_STB_PORT,
                             CAN_TC375_STB_PIN,
                             IfxPort_OutputMode_pushPull,
                             IfxPort_OutputIdx_general);
    IfxPort_setPinPadDriver(&CAN_TC375_STB_PORT,
                            CAN_TC375_STB_PIN,
                            IfxPort_PadDriver_cmosAutomotiveSpeed1);
}
