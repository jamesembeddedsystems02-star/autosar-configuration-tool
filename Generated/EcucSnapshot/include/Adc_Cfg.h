/* Auto-generated. Source: Adc_Template.arxml */
/* Module definition: /AUTOSAR/EcucDefs/Adc */
#ifndef ADC_CFG_H
#define ADC_CFG_H

#include "Autosar_CfgTypes.h"

#define ADC_CFG_GENERATED 1U
#define ADC_CFG_ENTRY_COUNT 8U
#define ADC_CFG_CONTAINER_COUNT 4U

#define ADC_CFG_CONTAINER_ADCCONFIGSET_INDEX 0U
#define ADC_CFG_CONTAINER_ADCCONFIGSET_ADCHWUNIT_INDEX 1U
#define ADC_CFG_CONTAINER_ADCCONFIGSET_ADCHWUNIT_ADCCHANNEL_INDEX 2U
#define ADC_CFG_CONTAINER_ADCCONFIGSET_ADCHWUNIT_ADCGROUP_INDEX 3U

/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcHwUnitId */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCHWUNITID "0"
/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcChannel/AdcChannelId */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCCHANNEL_ADCCHANNELID 1ULL
/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupAccessMode */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCGROUP_ADCGROUPACCESSMODE "ADC_ACCESS_MODE_SINGLE"
/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupConversionMode */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCGROUP_ADCGROUPCONVERSIONMODE "ADC_CONV_MODE_CONTINUOUS"
/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupTriggSrc */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCGROUP_ADCGROUPTRIGGSRC "ADC_TRIGG_SRC_HW"
/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcStreamingBufferMode */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCGROUP_ADCSTREAMINGBUFFERMODE "ADC_STREAM_BUFFER_CIRCULAR"
/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcGroupId */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCGROUP_ADCGROUPID 0ULL
/* /AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcStreamingNumSamples */
#define ADC_CFG_ADCCONFIGSET_ADCHWUNIT_ADCGROUP_ADCSTREAMINGNUMSAMPLES 1ULL

extern const Autosar_CfgEntry Adc_CfgEntries[];
extern const uint32_t Adc_CfgEntryCount;
extern const Autosar_CfgContainer Adc_CfgContainers[];
extern const uint32_t Adc_CfgContainerCount;

#endif /* ADC_CFG_H */
