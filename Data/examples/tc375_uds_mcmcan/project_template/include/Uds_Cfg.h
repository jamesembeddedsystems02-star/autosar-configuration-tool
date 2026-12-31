#ifndef UDS_CFG_H
#define UDS_CFG_H

#include "Std_Types.h"

#define UDS_PROJECT_NAME                 "@@PROJECT_NAME@@"
#define UDS_TARGET_DEVICE                "@@DEVICE@@"

#define UDS_CAN_CONTROLLER_ID            @@CAN_CONTROLLER_ID@@u
#define UDS_CAN_NODE_ID                  @@CAN_NODE@@u
#define UDS_CAN_NOMINAL_BAUDRATE         @@CAN_NOMINAL_BAUDRATE@@u
#define UDS_CAN_DATA_BAUDRATE            @@CAN_DATA_BAUDRATE@@u
#define UDS_CAN_DLC                      @@CAN_DLC@@u
#define UDS_CAN_PHYSICAL_REQUEST_ID      @@PHYSICAL_REQUEST_ID@@u
#define UDS_CAN_FUNCTIONAL_REQUEST_ID    @@FUNCTIONAL_REQUEST_ID@@u
#define UDS_CAN_RESPONSE_ID              @@RESPONSE_ID@@u
#define UDS_CAN_ID_MASK                  @@CAN_ID_MASK@@u

#define UDS_CANTP_BLOCK_SIZE             @@CANTP_BLOCK_SIZE@@u
#define UDS_CANTP_STMIN_MS               @@CANTP_STMIN_MS@@u
#define UDS_CANTP_N_AS_MS                @@CANTP_N_AS_MS@@u
#define UDS_CANTP_N_BS_MS                @@CANTP_N_BS_MS@@u
#define UDS_CANTP_N_CS_MS                @@CANTP_N_CS_MS@@u
#define UDS_CANTP_N_AR_MS                @@CANTP_N_AR_MS@@u
#define UDS_CANTP_N_BR_MS                @@CANTP_N_BR_MS@@u
#define UDS_CANTP_N_CR_MS                @@CANTP_N_CR_MS@@u
#define UDS_CANTP_MAIN_PERIOD_MS         @@CANTP_MAIN_MS@@u
#define UDS_DCM_MAIN_PERIOD_MS           @@DCM_MAIN_MS@@u
#define UDS_DCM_P2_MS                    @@DCM_P2_MS@@u
#define UDS_DCM_P2STAR_MS                @@DCM_P2STAR_MS@@u
#define UDS_DCM_S3_MS                    @@DCM_S3_MS@@u
#define UDS_MAX_PAYLOAD                  @@MAX_PAYLOAD@@u
#define UDS_PADDING_ENABLED              @@PADDING_ENABLED@@u
#define UDS_PADDING_BYTE                 @@PADDING_BYTE@@u

#define UDS_SESSION_DEFAULT              0x01u
#define UDS_SESSION_PROGRAMMING          0x02u
#define UDS_SESSION_EXTENDED             0x03u
#define UDS_SECURITY_LEVEL_1             0x01u
#define UDS_SECURITY_MAX_ATTEMPTS        3u
#define UDS_SECURITY_DELAY_MS            10000u
#define UDS_DEMO_SECURITY_XOR_KEY        @@SECURITY_XOR_KEY@@u

#define UDS_CAN_RX_PORT_TEXT             "@@RX_PORT@@"
#define UDS_CAN_TX_PORT_TEXT             "@@TX_PORT@@"
#define UDS_MCMCAN_RX_ILLD_SYMBOL_TEXT   "@@RX_ILLD_SYMBOL@@"
#define UDS_MCMCAN_TX_ILLD_SYMBOL_TEXT   "@@TX_ILLD_SYMBOL@@"

#endif
