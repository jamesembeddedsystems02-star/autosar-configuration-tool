/* Auto-generated vendor-neutral ECUC configuration snapshot. */
#include "Adc_Cfg.h"

const Autosar_CfgEntry Adc_CfgEntries[] =
{
    { "AdcHwUnitId", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcHwUnitId", "AdcConfigSet/AdcHwUnit", AUTOSAR_CFG_VALUE_TEXT, "0" },
    { "AdcChannelId", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcChannel/AdcChannelId", "AdcConfigSet/AdcHwUnit/AdcChannel", AUTOSAR_CFG_VALUE_NUMERIC, "1" },
    { "AdcGroupAccessMode", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupAccessMode", "AdcConfigSet/AdcHwUnit/AdcGroup", AUTOSAR_CFG_VALUE_TEXT, "ADC_ACCESS_MODE_SINGLE" },
    { "AdcGroupConversionMode", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupConversionMode", "AdcConfigSet/AdcHwUnit/AdcGroup", AUTOSAR_CFG_VALUE_TEXT, "ADC_CONV_MODE_CONTINUOUS" },
    { "AdcGroupTriggSrc", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupTriggSrc", "AdcConfigSet/AdcHwUnit/AdcGroup", AUTOSAR_CFG_VALUE_TEXT, "ADC_TRIGG_SRC_HW" },
    { "AdcStreamingBufferMode", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcStreamingBufferMode", "AdcConfigSet/AdcHwUnit/AdcGroup", AUTOSAR_CFG_VALUE_TEXT, "ADC_STREAM_BUFFER_CIRCULAR" },
    { "AdcGroupId", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupId", "AdcConfigSet/AdcHwUnit/AdcGroup", AUTOSAR_CFG_VALUE_NUMERIC, "0" },
    { "AdcStreamingNumSamples", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcStreamingNumSamples", "AdcConfigSet/AdcHwUnit/AdcGroup", AUTOSAR_CFG_VALUE_NUMERIC, "1" }
};
const uint32_t Adc_CfgEntryCount = 8U;

const Autosar_CfgContainer Adc_CfgContainers[] =
{
    { "AdcConfigSet", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet", "AdcConfigSet", "", 0U },
    { "AdcHwUnit", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit", "AdcConfigSet/AdcHwUnit", "AdcConfigSet", 1U },
    { "AdcChannel", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcChannel", "AdcConfigSet/AdcHwUnit/AdcChannel", "AdcConfigSet/AdcHwUnit", 2U },
    { "AdcGroup", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup", "AdcConfigSet/AdcHwUnit/AdcGroup", "AdcConfigSet/AdcHwUnit", 3U }
};
const uint32_t Adc_CfgContainerCount = 4U;
