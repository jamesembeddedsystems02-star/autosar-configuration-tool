#ifndef CAN_CFG_H
#define CAN_CFG_H

#define CAN_TC375_CONTROLLER_ID            ((uint8)@CAN_CONTROLLER@U)
#define CAN_TC375_NODE_ID                  ((uint8)@CAN_NODE@U)
#define CAN_TC375_BAUDRATE                 ((uint32)@CAN_BAUDRATE@U)
#define CAN_TC375_TX_HTH                   ((Can_HwHandleType)0U)
#define CAN_TC375_STANDARD_ID_MAX          ((Can_IdType)0x7FFU)
#define CAN_TC375_MAX_DLC                  ((uint8)8U)
#define CAN_TC375_TX_PIN_SYMBOL            @CAN_TX_PIN@
#define CAN_TC375_RX_PIN_SYMBOL            @CAN_RX_PIN@
#define CAN_TC375_STB_PORT                 @CAN_STB_PORT@
#define CAN_TC375_STB_PIN                  ((uint8)@CAN_STB_PIN@U)

#endif
