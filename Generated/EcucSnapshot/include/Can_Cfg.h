/* Auto-generated. Source: Can_Template.arxml */
/* Module definition: /AUTOSAR/EcucDefs/Can */
#ifndef CAN_CFG_H
#define CAN_CFG_H

#include "Autosar_CfgTypes.h"

#define CAN_CFG_GENERATED 1U
#define CAN_CFG_ENTRY_COUNT 16U
#define CAN_CFG_CONTAINER_COUNT 5U

#define CAN_CFG_CONTAINER_CANCONFIGSET_INDEX 0U
#define CAN_CFG_CONTAINER_CANCONFIGSET_CANCONTROLLER_0_INDEX 1U
#define CAN_CFG_CONTAINER_CANCONFIGSET_CANCONTROLLER_0_CANCONTROLLERBAUDRATECONFIG_500K_INDEX 2U
#define CAN_CFG_CONTAINER_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_INDEX 3U
#define CAN_CFG_CONTAINER_CANGENERAL_INDEX 4U

/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerActivation */
#define CAN_CFG_CANCONFIGSET_CANCONTROLLER_0_CANCONTROLLERACTIVATION 1U
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerId */
#define CAN_CFG_CANCONFIGSET_CANCONTROLLER_0_CANCONTROLLERID 0ULL
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanWakeupFunctionalityAPI */
#define CAN_CFG_CANCONFIGSET_CANCONTROLLER_0_CANWAKEUPFUNCTIONALITYAPI 0U
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig/CanControllerBaudRateConfigID */
#define CAN_CFG_CANCONFIGSET_CANCONTROLLER_0_CANCONTROLLERBAUDRATECONFIG_500K_CANCONTROLLERBAUDRATECONFIGID 0ULL
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanController/CanControllerBaudrateConfig/CanControllerBaudRate */
#define CAN_CFG_CANCONFIGSET_CANCONTROLLER_0_CANCONTROLLERBAUDRATECONFIG_500K_CANCONTROLLERBAUDRATE 500ULL
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHandleType */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANHANDLETYPE "BASIC"
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHardwareObjectUsesPolling */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANHARDWAREOBJECTUSESPOLLING 1U
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanHwObjectCount */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANHWOBJECTCOUNT 1ULL
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanIdType */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANIDTYPE "STANDARD"
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanObjectId */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANOBJECTID 0ULL
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanObjectType */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANOBJECTTYPE "TRANSMIT"
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanTriggerTransmitEnable */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANTRIGGERTRANSMITENABLE 0U
/* /AUTOSAR/EcucDefs/Can/CanConfigSet/CanHardwareObject/CanControllerRef */
#define CAN_CFG_CANCONFIGSET_CANHARDWAREOBJECT_TX_0_CANCONTROLLERREF "/TC375Target/Can/CanConfigSet/CanController_0"
/* /AUTOSAR/EcucDefs/Can/CanGeneral/CanDevErrorDetect */
#define CAN_CFG_CANGENERAL_CANDEVERRORDETECT 0U
/* /AUTOSAR/EcucDefs/Can/CanGeneral/CanSetBaudrateApi */
#define CAN_CFG_CANGENERAL_CANSETBAUDRATEAPI 0U
/* /AUTOSAR/EcucDefs/Can/CanGeneral/CanVersionInfoApi */
#define CAN_CFG_CANGENERAL_CANVERSIONINFOAPI 0U

extern const Autosar_CfgEntry Can_CfgEntries[];
extern const uint32_t Can_CfgEntryCount;
extern const Autosar_CfgContainer Can_CfgContainers[];
extern const uint32_t Can_CfgContainerCount;

#endif /* CAN_CFG_H */
