#ifndef CAN_CFG_H
#define CAN_CFG_H

#define CAN_TC375_CONTROLLER_ID            ((uint8)0U)
#define CAN_TC375_NODE_ID                  ((uint8)0U)
#define CAN_TC375_BAUDRATE                 ((uint32)500000U)
#define CAN_TC375_TX_HTH                   ((Can_HwHandleType)0U)
#define CAN_TC375_STANDARD_ID_MAX          ((Can_IdType)0x7FFU)
#define CAN_TC375_MAX_DLC                  ((uint8)8U)
#define CAN_TC375_TX_PIN_SYMBOL            IfxCan_TXD00_P20_8_OUT
#define CAN_TC375_RX_PIN_SYMBOL            IfxCan_RXD00B_P20_7_IN
#define CAN_TC375_STB_PORT                 MODULE_P20
#define CAN_TC375_STB_PIN                  ((uint8)6U)

#endif
