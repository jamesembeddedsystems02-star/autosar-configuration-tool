/* Auto-generated vendor-neutral ECUC configuration snapshot. */
#include "EcuC_Cfg.h"

const Autosar_CfgEntry EcuC_CfgEntries[] =
{
    { "PduIdTypeEnum", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/PduIdTypeEnum", "EcucConfigSet/EcucPduCollection", AUTOSAR_CFG_VALUE_TEXT, "UINT16" },
    { "PduLengthTypeEnum", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/PduLengthTypeEnum", "EcucConfigSet/EcucPduCollection", AUTOSAR_CFG_VALUE_TEXT, "UINT16" },
    { "PduLength", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/Pdu/PduLength", "EcucConfigSet/EcucPduCollection/Pdu", AUTOSAR_CFG_VALUE_NUMERIC, "8" },
    { "MetaDataItemType", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/MetaDataType/MetaDataItem/MetaDataItemType", "EcucConfigSet/EcucPduCollection/MetaDataType/MetaDataItem", AUTOSAR_CFG_VALUE_TEXT, "ADDRESS_EXTENSION_8" },
    { "MetaDataItemLength", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/MetaDataType/MetaDataItem/MetaDataItemLength", "EcucConfigSet/EcucPduCollection/MetaDataType/MetaDataItem", AUTOSAR_CFG_VALUE_NUMERIC, "1" },
    { "EcucPartitionBswModuleExecution", "/AUTOSAR/EcucDefs/EcuC/EcucPartitionCollection/EcucPartition/EcucPartitionBswModuleExecution", "EcucPartitionCollection/EcucPartition", AUTOSAR_CFG_VALUE_NUMERIC, "false" },
    { "EcucPartitionQmBswModuleExecution", "/AUTOSAR/EcucDefs/EcuC/EcucPartitionCollection/EcucPartition/EcucPartitionQmBswModuleExecution", "EcucPartitionCollection/EcucPartition", AUTOSAR_CFG_VALUE_NUMERIC, "true" },
    { "PartitionCanBeRestarted", "/AUTOSAR/EcucDefs/EcuC/EcucPartitionCollection/EcucPartition/PartitionCanBeRestarted", "EcucPartitionCollection/EcucPartition", AUTOSAR_CFG_VALUE_NUMERIC, "false" }
};
const uint32_t EcuC_CfgEntryCount = 8U;

const Autosar_CfgContainer EcuC_CfgContainers[] =
{
    { "EcucConfigSet", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet", "EcucConfigSet", "", 0U },
    { "EcucPduCollection", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection", "EcucConfigSet/EcucPduCollection", "EcucConfigSet", 1U },
    { "Pdu", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/Pdu", "EcucConfigSet/EcucPduCollection/Pdu", "EcucConfigSet/EcucPduCollection", 2U },
    { "MetaDataType", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/MetaDataType", "EcucConfigSet/EcucPduCollection/MetaDataType", "EcucConfigSet/EcucPduCollection", 3U },
    { "MetaDataItem", "/AUTOSAR/EcucDefs/EcuC/EcucConfigSet/EcucPduCollection/MetaDataType/MetaDataItem", "EcucConfigSet/EcucPduCollection/MetaDataType/MetaDataItem", "EcucConfigSet/EcucPduCollection/MetaDataType", 4U },
    { "EcucHardware", "/AUTOSAR/EcucDefs/EcuC/EcucHardware", "EcucHardware", "", 5U },
    { "EcucPartitionCollection", "/AUTOSAR/EcucDefs/EcuC/EcucPartitionCollection", "EcucPartitionCollection", "", 6U },
    { "EcucPartition", "/AUTOSAR/EcucDefs/EcuC/EcucPartitionCollection/EcucPartition", "EcucPartitionCollection/EcucPartition", "EcucPartitionCollection", 7U },
    { "EcucPostBuildVariants", "/AUTOSAR/EcucDefs/EcuC/EcucPostBuildVariants", "EcucPostBuildVariants", "", 8U }
};
const uint32_t EcuC_CfgContainerCount = 9U;
