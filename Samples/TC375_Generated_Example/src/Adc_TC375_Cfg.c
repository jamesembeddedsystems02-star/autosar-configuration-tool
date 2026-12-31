#include "Adc_TC375_Cfg.h"
const Tc375_EcucEntry Tc375_AdcEntries[5] =
{
    { "AdcConfigSet/AdcHwUnit/AdcGroup", "AdcStreamingNumSamples", "/AUTOSAR/EcucDefs/Adc/AdcConfigSet/AdcHwUnit/AdcGroup/AdcStreamingNumSamples", "NUMERIC", "1" },
    { "AdcGeneral", "AdcDevErrorDetect", "/AUTOSAR/EcucDefs/Adc/AdcGeneral/AdcDevErrorDetect", "NUMERIC", "false" },
    { "AdcGeneral", "AdcLowPowerStatesSupport", "/AUTOSAR/EcucDefs/Adc/AdcGeneral/AdcLowPowerStatesSupport", "NUMERIC", "false" },
    { "AdcGeneral", "AdcPowerStateAsynchTransitionMode", "/AUTOSAR/EcucDefs/Adc/AdcGeneral/AdcPowerStateAsynchTransitionMode", "NUMERIC", "false" },
    { "AdcGeneral", "AdcVersionInfoApi", "/AUTOSAR/EcucDefs/Adc/AdcGeneral/AdcVersionInfoApi", "NUMERIC", "false" },
};
