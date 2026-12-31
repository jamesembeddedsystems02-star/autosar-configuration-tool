/* Auto-generated. Source: Port_Template.arxml */
/* Module definition: /AUTOSAR/EcucDefs/Port */
#ifndef PORT_CFG_H
#define PORT_CFG_H

#include "Autosar_CfgTypes.h"

#define PORT_CFG_GENERATED 1U
#define PORT_CFG_ENTRY_COUNT 12U
#define PORT_CFG_CONTAINER_COUNT 4U

#define PORT_CFG_CONTAINER_PORTCONFIGSET_INDEX 0U
#define PORT_CFG_CONTAINER_PORTCONFIGSET_PORTCONTAINER_INDEX 1U
#define PORT_CFG_CONTAINER_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_INDEX 2U
#define PORT_CFG_CONTAINER_PORTGENERAL_INDEX 3U

/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortNumberOfPortPins */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTNUMBEROFPORTPINS 4ULL
/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinDirection */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_PORTPINDIRECTION "PORT_PIN_OUT"
/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinInitialMode */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_PORTPININITIALMODE "PORT_PIN_MODE_DIO"
/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinLevelValue */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_PORTPINLEVELVALUE "PORT_PIN_LEVEL_HIGH"
/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinMode */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_PORTPINMODE "PORT_PIN_MODE_ADC"
/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinId */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_PORTPINID 1ULL
/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinDirectionChangeable */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_PORTPINDIRECTIONCHANGEABLE 0U
/* /AUTOSAR/EcucDefs/Port/PortConfigSet/PortContainer/PortPin/PortPinModeChangeable */
#define PORT_CFG_PORTCONFIGSET_PORTCONTAINER_PORTPIN8_PORTPINMODECHANGEABLE 0U
/* /AUTOSAR/EcucDefs/Port/PortGeneral/PortDevErrorDetect */
#define PORT_CFG_PORTGENERAL_PORTDEVERRORDETECT 0U
/* /AUTOSAR/EcucDefs/Port/PortGeneral/PortSetPinDirectionApi */
#define PORT_CFG_PORTGENERAL_PORTSETPINDIRECTIONAPI 0U
/* /AUTOSAR/EcucDefs/Port/PortGeneral/PortSetPinModeApi */
#define PORT_CFG_PORTGENERAL_PORTSETPINMODEAPI 0U
/* /AUTOSAR/EcucDefs/Port/PortGeneral/PortVersionInfoApi */
#define PORT_CFG_PORTGENERAL_PORTVERSIONINFOAPI 0U

extern const Autosar_CfgEntry Port_CfgEntries[];
extern const uint32_t Port_CfgEntryCount;
extern const Autosar_CfgContainer Port_CfgContainers[];
extern const uint32_t Port_CfgContainerCount;

#endif /* PORT_CFG_H */
