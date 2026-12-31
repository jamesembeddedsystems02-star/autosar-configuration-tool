#ifndef UDS_CFG_H
#define UDS_CFG_H

#include "Std_Types.h"

#define UDS_PROJECT_NAME                 "TC375_UDS_MCMCAN"
#define UDS_TARGET_DEVICE                "SAK-TC375TP-96F300W-AA"

#define UDS_CAN_CONTROLLER_ID            0u
#define UDS_CAN_NODE_ID                  0u
#define UDS_CAN_NOMINAL_BAUDRATE         500000u
#define UDS_CAN_DATA_BAUDRATE            2000000u
#define UDS_CAN_DLC                      8u
#define UDS_CAN_PHYSICAL_REQUEST_ID      0x7E0u
#define UDS_CAN_FUNCTIONAL_REQUEST_ID    0x7DFu
#define UDS_CAN_RESPONSE_ID              0x7E8u
#define UDS_CAN_ID_MASK                  0x7FFu

#define UDS_CANTP_BLOCK_SIZE             8u
#define UDS_CANTP_STMIN_MS               5u
#define UDS_CANTP_N_AS_MS                1000u
#define UDS_CANTP_N_BS_MS                1000u
#define UDS_CANTP_N_CS_MS                1000u
#define UDS_CANTP_N_AR_MS                1000u
#define UDS_CANTP_N_BR_MS                1000u
#define UDS_CANTP_N_CR_MS                1000u
#define UDS_CANTP_MAIN_PERIOD_MS         1u
#define UDS_DCM_MAIN_PERIOD_MS           1u
#define UDS_DCM_P2_MS                    50u
#define UDS_DCM_P2STAR_MS                5000u
#define UDS_DCM_S3_MS                    5000u
#define UDS_MAX_PAYLOAD                  1024u
#define UDS_PADDING_ENABLED              1u
#define UDS_PADDING_BYTE                 0x55u

#define UDS_SESSION_DEFAULT              0x01u
#define UDS_SESSION_PROGRAMMING          0x02u
#define UDS_SESSION_EXTENDED             0x03u
#define UDS_SECURITY_LEVEL_1             0x01u
#define UDS_SECURITY_MAX_ATTEMPTS        3u
#define UDS_SECURITY_DELAY_MS            10000u
#define UDS_DEMO_SECURITY_XOR_KEY        0xA55A5AA5u

#define UDS_CAN_RX_PORT_TEXT             "P20.7"
#define UDS_CAN_TX_PORT_TEXT             "P20.8"
#define UDS_MCMCAN_RX_ILLD_SYMBOL_TEXT   "IfxCan_RXD00B_P20_7_IN"
#define UDS_MCMCAN_TX_ILLD_SYMBOL_TEXT   "IfxCan_TXD00_P20_8_OUT"

#endif
