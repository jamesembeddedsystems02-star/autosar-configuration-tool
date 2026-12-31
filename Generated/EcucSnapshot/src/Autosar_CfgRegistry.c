/* Auto-generated AUTOSAR ECUC module registry. */
#include "Autosar_CfgRegistry.h"
#include "Adc_Cfg.h"
#include "ArtiGeneric_Cfg.h"
#include "ArtiHardware_Cfg.h"
#include "Arti_Cfg.h"
#include "BswM_Cfg.h"
#include "CanIf_Cfg.h"
#include "CanNm_Cfg.h"
#include "CanSM_Cfg.h"
#include "CanTp_Cfg.h"
#include "CanTrcv_Cfg.h"
#include "CanTSyn_Cfg.h"
#include "Can_Cfg.h"
#include "Cdd_Cfg.h"
#include "ComM_Cfg.h"
#include "Com_Cfg.h"
#include "CorTst_Cfg.h"
#include "Crc_Cfg.h"
#include "CryIf_Cfg.h"
#include "Crypto_Cfg.h"
#include "Csm_Cfg.h"
#include "Dcm_Cfg.h"
#include "Dem_Cfg.h"
#include "Det_Cfg.h"
#include "Dio_Cfg.h"
#include "Dlt_Cfg.h"
#include "DoIP_Cfg.h"
#include "Ea_Cfg.h"
#include "EcuC_Cfg.h"
#include "EcuM_Cfg.h"
#include "Eep_Cfg.h"
#include "EthIf_Cfg.h"
#include "EthSM_Cfg.h"
#include "EthSwt_Cfg.h"
#include "EthTrcv_Cfg.h"
#include "EthTSyn_Cfg.h"
#include "Eth_Cfg.h"
#include "Fee_Cfg.h"
#include "FiM_Cfg.h"
#include "FlsTst_Cfg.h"
#include "Fls_Cfg.h"
#include "FrArTp_Cfg.h"
#include "FrIf_Cfg.h"
#include "FrNm_Cfg.h"
#include "FrSM_Cfg.h"
#include "FrTp_Cfg.h"
#include "FrTrcv_Cfg.h"
#include "FrTSyn_Cfg.h"
#include "Fr_Cfg.h"
#include "Gpt_Cfg.h"
#include "HTTMS_Cfg.h"
#include "Icu_Cfg.h"
#include "IoHwAb_Cfg.h"
#include "IpduM_Cfg.h"
#include "J1939Dcm_Cfg.h"
#include "J1939Nm_Cfg.h"
#include "J1939Rm_Cfg.h"
#include "J1939Tp_Cfg.h"
#include "KeyM_Cfg.h"
#include "LdCom_Cfg.h"
#include "LinIf_Cfg.h"
#include "LinNm_Cfg.h"
#include "LinSM_Cfg.h"
#include "LinTp_Cfg.h"
#include "LinTrcv_Cfg.h"
#include "Lin_Cfg.h"
#include "Mcu_Cfg.h"
#include "MemIf_Cfg.h"
#include "MemMap_Cfg.h"
#include "Mirror_Cfg.h"
#include "Nm_Cfg.h"
#include "NvM_Cfg.h"
#include "Ocu_Cfg.h"
#include "ArtiOs_Cfg.h"
#include "PduR_Cfg.h"
#include "Port_Cfg.h"
#include "Pwm_Cfg.h"
#include "RamTst_Cfg.h"
#include "Rte_Cfg.h"
#include "Sd_Cfg.h"
#include "SecOC_Cfg.h"
#include "SoAd_Cfg.h"
#include "SomeIpTp_Cfg.h"
#include "Spi_Cfg.h"
#include "StbM_Cfg.h"
#include "Os_Cfg.h"
#include "TcpIp_Cfg.h"
#include "Tm_Cfg.h"
#include "UdpNm_Cfg.h"
#include "V2xBtp_Cfg.h"
#include "V2xFac_Cfg.h"
#include "V2xGn_Cfg.h"
#include "V2xM_Cfg.h"
#include "WdgIf_Cfg.h"
#include "WdgM_Cfg.h"
#include "Wdg_Cfg.h"
#include "WEthTrcv_Cfg.h"
#include "WEth_Cfg.h"
#include "Xcp_Cfg.h"
#include "Xfrm_Cfg.h"

const Autosar_CfgModuleDescriptor Autosar_CfgModules[] =
{
    { "Adc", "/AUTOSAR/EcucDefs/Adc", Adc_CfgEntries, ADC_CFG_ENTRY_COUNT, Adc_CfgContainers, ADC_CFG_CONTAINER_COUNT },
    { "ArtiGeneric", "/AUTOSAR/EcucDefs/ArtiGeneric", ArtiGeneric_CfgEntries, ARTIGENERIC_CFG_ENTRY_COUNT, ArtiGeneric_CfgContainers, ARTIGENERIC_CFG_CONTAINER_COUNT },
    { "ArtiHardware", "/AUTOSAR/EcucDefs/ArtiHardware", ArtiHardware_CfgEntries, ARTIHARDWARE_CFG_ENTRY_COUNT, ArtiHardware_CfgContainers, ARTIHARDWARE_CFG_CONTAINER_COUNT },
    { "Arti", "/AUTOSAR/EcucDefs/Arti", Arti_CfgEntries, ARTI_CFG_ENTRY_COUNT, Arti_CfgContainers, ARTI_CFG_CONTAINER_COUNT },
    { "BswM", "/AUTOSAR/EcucDefs/BswM", BswM_CfgEntries, BSWM_CFG_ENTRY_COUNT, BswM_CfgContainers, BSWM_CFG_CONTAINER_COUNT },
    { "CanIf", "/AUTOSAR/EcucDefs/CanIf", CanIf_CfgEntries, CANIF_CFG_ENTRY_COUNT, CanIf_CfgContainers, CANIF_CFG_CONTAINER_COUNT },
    { "CanNm", "/AUTOSAR/EcucDefs/CanNm", CanNm_CfgEntries, CANNM_CFG_ENTRY_COUNT, CanNm_CfgContainers, CANNM_CFG_CONTAINER_COUNT },
    { "CanSM", "/AUTOSAR/EcucDefs/CanSM", CanSM_CfgEntries, CANSM_CFG_ENTRY_COUNT, CanSM_CfgContainers, CANSM_CFG_CONTAINER_COUNT },
    { "CanTp", "/AUTOSAR/EcucDefs/CanTp", CanTp_CfgEntries, CANTP_CFG_ENTRY_COUNT, CanTp_CfgContainers, CANTP_CFG_CONTAINER_COUNT },
    { "CanTrcv", "/AUTOSAR/EcucDefs/CanTrcv", CanTrcv_CfgEntries, CANTRCV_CFG_ENTRY_COUNT, CanTrcv_CfgContainers, CANTRCV_CFG_CONTAINER_COUNT },
    { "CanTSyn", "/AUTOSAR/EcucDefs/CanTSyn", CanTSyn_CfgEntries, CANTSYN_CFG_ENTRY_COUNT, CanTSyn_CfgContainers, CANTSYN_CFG_CONTAINER_COUNT },
    { "Can", "/AUTOSAR/EcucDefs/Can", Can_CfgEntries, CAN_CFG_ENTRY_COUNT, Can_CfgContainers, CAN_CFG_CONTAINER_COUNT },
    { "Cdd", "/AUTOSAR/EcucDefs/Cdd", Cdd_CfgEntries, CDD_CFG_ENTRY_COUNT, Cdd_CfgContainers, CDD_CFG_CONTAINER_COUNT },
    { "ComM", "/AUTOSAR/EcucDefs/ComM", ComM_CfgEntries, COMM_CFG_ENTRY_COUNT, ComM_CfgContainers, COMM_CFG_CONTAINER_COUNT },
    { "Com", "/AUTOSAR/EcucDefs/Com", Com_CfgEntries, COM_CFG_ENTRY_COUNT, Com_CfgContainers, COM_CFG_CONTAINER_COUNT },
    { "CorTst", "/AUTOSAR/EcucDefs/CorTst", CorTst_CfgEntries, CORTST_CFG_ENTRY_COUNT, CorTst_CfgContainers, CORTST_CFG_CONTAINER_COUNT },
    { "Crc", "/AUTOSAR/EcucDefs/Crc", Crc_CfgEntries, CRC_CFG_ENTRY_COUNT, Crc_CfgContainers, CRC_CFG_CONTAINER_COUNT },
    { "CryIf", "/AUTOSAR/EcucDefs/CryIf", CryIf_CfgEntries, CRYIF_CFG_ENTRY_COUNT, CryIf_CfgContainers, CRYIF_CFG_CONTAINER_COUNT },
    { "Crypto", "/AUTOSAR/EcucDefs/Crypto", Crypto_CfgEntries, CRYPTO_CFG_ENTRY_COUNT, Crypto_CfgContainers, CRYPTO_CFG_CONTAINER_COUNT },
    { "Csm", "/AUTOSAR/EcucDefs/Csm", Csm_CfgEntries, CSM_CFG_ENTRY_COUNT, Csm_CfgContainers, CSM_CFG_CONTAINER_COUNT },
    { "Dcm", "/AUTOSAR/EcucDefs/Dcm", Dcm_CfgEntries, DCM_CFG_ENTRY_COUNT, Dcm_CfgContainers, DCM_CFG_CONTAINER_COUNT },
    { "Dem", "/AUTOSAR/EcucDefs/Dem", Dem_CfgEntries, DEM_CFG_ENTRY_COUNT, Dem_CfgContainers, DEM_CFG_CONTAINER_COUNT },
    { "Det", "/AUTOSAR/EcucDefs/Det", Det_CfgEntries, DET_CFG_ENTRY_COUNT, Det_CfgContainers, DET_CFG_CONTAINER_COUNT },
    { "Dio", "/AUTOSAR/EcucDefs/Dio", Dio_CfgEntries, DIO_CFG_ENTRY_COUNT, Dio_CfgContainers, DIO_CFG_CONTAINER_COUNT },
    { "Dlt", "/AUTOSAR/EcucDefs/Dlt", Dlt_CfgEntries, DLT_CFG_ENTRY_COUNT, Dlt_CfgContainers, DLT_CFG_CONTAINER_COUNT },
    { "DoIP", "/AUTOSAR/EcucDefs/DoIP", DoIP_CfgEntries, DOIP_CFG_ENTRY_COUNT, DoIP_CfgContainers, DOIP_CFG_CONTAINER_COUNT },
    { "Ea", "/AUTOSAR/EcucDefs/Ea", Ea_CfgEntries, EA_CFG_ENTRY_COUNT, Ea_CfgContainers, EA_CFG_CONTAINER_COUNT },
    { "EcuC", "/AUTOSAR/EcucDefs/EcuC", EcuC_CfgEntries, ECUC_CFG_ENTRY_COUNT, EcuC_CfgContainers, ECUC_CFG_CONTAINER_COUNT },
    { "EcuM", "/AUTOSAR/EcucDefs/EcuM", EcuM_CfgEntries, ECUM_CFG_ENTRY_COUNT, EcuM_CfgContainers, ECUM_CFG_CONTAINER_COUNT },
    { "Eep", "/AUTOSAR/EcucDefs/Eep", Eep_CfgEntries, EEP_CFG_ENTRY_COUNT, Eep_CfgContainers, EEP_CFG_CONTAINER_COUNT },
    { "EthIf", "/AUTOSAR/EcucDefs/EthIf", EthIf_CfgEntries, ETHIF_CFG_ENTRY_COUNT, EthIf_CfgContainers, ETHIF_CFG_CONTAINER_COUNT },
    { "EthSM", "/AUTOSAR/EcucDefs/EthSM", EthSM_CfgEntries, ETHSM_CFG_ENTRY_COUNT, EthSM_CfgContainers, ETHSM_CFG_CONTAINER_COUNT },
    { "EthSwt", "/AUTOSAR/EcucDefs/EthSwt", EthSwt_CfgEntries, ETHSWT_CFG_ENTRY_COUNT, EthSwt_CfgContainers, ETHSWT_CFG_CONTAINER_COUNT },
    { "EthTrcv", "/AUTOSAR/EcucDefs/EthTrcv", EthTrcv_CfgEntries, ETHTRCV_CFG_ENTRY_COUNT, EthTrcv_CfgContainers, ETHTRCV_CFG_CONTAINER_COUNT },
    { "EthTSyn", "/AUTOSAR/EcucDefs/EthTSyn", EthTSyn_CfgEntries, ETHTSYN_CFG_ENTRY_COUNT, EthTSyn_CfgContainers, ETHTSYN_CFG_CONTAINER_COUNT },
    { "Eth", "/AUTOSAR/EcucDefs/Eth", Eth_CfgEntries, ETH_CFG_ENTRY_COUNT, Eth_CfgContainers, ETH_CFG_CONTAINER_COUNT },
    { "Fee", "/AUTOSAR/EcucDefs/Fee", Fee_CfgEntries, FEE_CFG_ENTRY_COUNT, Fee_CfgContainers, FEE_CFG_CONTAINER_COUNT },
    { "FiM", "/AUTOSAR/EcucDefs/FiM", FiM_CfgEntries, FIM_CFG_ENTRY_COUNT, FiM_CfgContainers, FIM_CFG_CONTAINER_COUNT },
    { "FlsTst", "/AUTOSAR/EcucDefs/FlsTst", FlsTst_CfgEntries, FLSTST_CFG_ENTRY_COUNT, FlsTst_CfgContainers, FLSTST_CFG_CONTAINER_COUNT },
    { "Fls", "/AUTOSAR/EcucDefs/Fls", Fls_CfgEntries, FLS_CFG_ENTRY_COUNT, Fls_CfgContainers, FLS_CFG_CONTAINER_COUNT },
    { "FrArTp", "/AUTOSAR/EcucDefs/FrArTp", FrArTp_CfgEntries, FRARTP_CFG_ENTRY_COUNT, FrArTp_CfgContainers, FRARTP_CFG_CONTAINER_COUNT },
    { "FrIf", "/AUTOSAR/EcucDefs/FrIf", FrIf_CfgEntries, FRIF_CFG_ENTRY_COUNT, FrIf_CfgContainers, FRIF_CFG_CONTAINER_COUNT },
    { "FrNm", "/AUTOSAR/EcucDefs/FrNm", FrNm_CfgEntries, FRNM_CFG_ENTRY_COUNT, FrNm_CfgContainers, FRNM_CFG_CONTAINER_COUNT },
    { "FrSM", "/AUTOSAR/EcucDefs/FrSM", FrSM_CfgEntries, FRSM_CFG_ENTRY_COUNT, FrSM_CfgContainers, FRSM_CFG_CONTAINER_COUNT },
    { "FrTp", "/AUTOSAR/EcucDefs/FrTp", FrTp_CfgEntries, FRTP_CFG_ENTRY_COUNT, FrTp_CfgContainers, FRTP_CFG_CONTAINER_COUNT },
    { "FrTrcv", "/AUTOSAR/EcucDefs/FrTrcv", FrTrcv_CfgEntries, FRTRCV_CFG_ENTRY_COUNT, FrTrcv_CfgContainers, FRTRCV_CFG_CONTAINER_COUNT },
    { "FrTSyn", "/AUTOSAR/EcucDefs/FrTSyn", FrTSyn_CfgEntries, FRTSYN_CFG_ENTRY_COUNT, FrTSyn_CfgContainers, FRTSYN_CFG_CONTAINER_COUNT },
    { "Fr", "/AUTOSAR/EcucDefs/Fr", Fr_CfgEntries, FR_CFG_ENTRY_COUNT, Fr_CfgContainers, FR_CFG_CONTAINER_COUNT },
    { "Gpt", "/AUTOSAR/EcucDefs/Gpt", Gpt_CfgEntries, GPT_CFG_ENTRY_COUNT, Gpt_CfgContainers, GPT_CFG_CONTAINER_COUNT },
    { "HTTMS", "/AUTOSAR/EcucDefs/HTTMS", HTTMS_CfgEntries, HTTMS_CFG_ENTRY_COUNT, HTTMS_CfgContainers, HTTMS_CFG_CONTAINER_COUNT },
    { "Icu", "/AUTOSAR/EcucDefs/Icu", Icu_CfgEntries, ICU_CFG_ENTRY_COUNT, Icu_CfgContainers, ICU_CFG_CONTAINER_COUNT },
    { "IoHwAb", "/AutosarConfigurator/EcucDefs/IoHwAb", IoHwAb_CfgEntries, IOHWAB_CFG_ENTRY_COUNT, IoHwAb_CfgContainers, IOHWAB_CFG_CONTAINER_COUNT },
    { "IpduM", "/AUTOSAR/EcucDefs/IpduM", IpduM_CfgEntries, IPDUM_CFG_ENTRY_COUNT, IpduM_CfgContainers, IPDUM_CFG_CONTAINER_COUNT },
    { "J1939Dcm", "/AUTOSAR/EcucDefs/J1939Dcm", J1939Dcm_CfgEntries, J1939DCM_CFG_ENTRY_COUNT, J1939Dcm_CfgContainers, J1939DCM_CFG_CONTAINER_COUNT },
    { "J1939Nm", "/AUTOSAR/EcucDefs/J1939Nm", J1939Nm_CfgEntries, J1939NM_CFG_ENTRY_COUNT, J1939Nm_CfgContainers, J1939NM_CFG_CONTAINER_COUNT },
    { "J1939Rm", "/AUTOSAR/EcucDefs/J1939Rm", J1939Rm_CfgEntries, J1939RM_CFG_ENTRY_COUNT, J1939Rm_CfgContainers, J1939RM_CFG_CONTAINER_COUNT },
    { "J1939Tp", "/AUTOSAR/EcucDefs/J1939Tp", J1939Tp_CfgEntries, J1939TP_CFG_ENTRY_COUNT, J1939Tp_CfgContainers, J1939TP_CFG_CONTAINER_COUNT },
    { "KeyM", "/AUTOSAR/EcucDefs/KeyM", KeyM_CfgEntries, KEYM_CFG_ENTRY_COUNT, KeyM_CfgContainers, KEYM_CFG_CONTAINER_COUNT },
    { "LdCom", "/AUTOSAR/EcucDefs/LdCom", LdCom_CfgEntries, LDCOM_CFG_ENTRY_COUNT, LdCom_CfgContainers, LDCOM_CFG_CONTAINER_COUNT },
    { "LinIf", "/AUTOSAR/EcucDefs/LinIf", LinIf_CfgEntries, LINIF_CFG_ENTRY_COUNT, LinIf_CfgContainers, LINIF_CFG_CONTAINER_COUNT },
    { "LinNm", "/AUTOSAR/EcucDefs/LinNm", LinNm_CfgEntries, LINNM_CFG_ENTRY_COUNT, LinNm_CfgContainers, LINNM_CFG_CONTAINER_COUNT },
    { "LinSM", "/AUTOSAR/EcucDefs/LinSM", LinSM_CfgEntries, LINSM_CFG_ENTRY_COUNT, LinSM_CfgContainers, LINSM_CFG_CONTAINER_COUNT },
    { "LinTp", "/AUTOSAR/EcucDefs/LinTp", LinTp_CfgEntries, LINTP_CFG_ENTRY_COUNT, LinTp_CfgContainers, LINTP_CFG_CONTAINER_COUNT },
    { "LinTrcv", "/AUTOSAR/EcucDefs/LinTrcv", LinTrcv_CfgEntries, LINTRCV_CFG_ENTRY_COUNT, LinTrcv_CfgContainers, LINTRCV_CFG_CONTAINER_COUNT },
    { "Lin", "/AUTOSAR/EcucDefs/Lin", Lin_CfgEntries, LIN_CFG_ENTRY_COUNT, Lin_CfgContainers, LIN_CFG_CONTAINER_COUNT },
    { "Mcu", "/AUTOSAR/EcucDefs/Mcu", Mcu_CfgEntries, MCU_CFG_ENTRY_COUNT, Mcu_CfgContainers, MCU_CFG_CONTAINER_COUNT },
    { "MemIf", "/AUTOSAR/EcucDefs/MemIf", MemIf_CfgEntries, MEMIF_CFG_ENTRY_COUNT, MemIf_CfgContainers, MEMIF_CFG_CONTAINER_COUNT },
    { "MemMap", "/AUTOSAR/EcucDefs/MemMap", MemMap_CfgEntries, MEMMAP_CFG_ENTRY_COUNT, MemMap_CfgContainers, MEMMAP_CFG_CONTAINER_COUNT },
    { "Mirror", "/AUTOSAR/EcucDefs/Mirror", Mirror_CfgEntries, MIRROR_CFG_ENTRY_COUNT, Mirror_CfgContainers, MIRROR_CFG_CONTAINER_COUNT },
    { "Nm", "/AUTOSAR/EcucDefs/Nm", Nm_CfgEntries, NM_CFG_ENTRY_COUNT, Nm_CfgContainers, NM_CFG_CONTAINER_COUNT },
    { "NvM", "/AUTOSAR/EcucDefs/NvM", NvM_CfgEntries, NVM_CFG_ENTRY_COUNT, NvM_CfgContainers, NVM_CFG_CONTAINER_COUNT },
    { "Ocu", "/AUTOSAR/EcucDefs/Ocu", Ocu_CfgEntries, OCU_CFG_ENTRY_COUNT, Ocu_CfgContainers, OCU_CFG_CONTAINER_COUNT },
    { "ArtiOs", "/AUTOSAR/EcucDefs/ArtiOs", ArtiOs_CfgEntries, ARTIOS_CFG_ENTRY_COUNT, ArtiOs_CfgContainers, ARTIOS_CFG_CONTAINER_COUNT },
    { "PduR", "/AUTOSAR/EcucDefs/PduR", PduR_CfgEntries, PDUR_CFG_ENTRY_COUNT, PduR_CfgContainers, PDUR_CFG_CONTAINER_COUNT },
    { "Port", "/AUTOSAR/EcucDefs/Port", Port_CfgEntries, PORT_CFG_ENTRY_COUNT, Port_CfgContainers, PORT_CFG_CONTAINER_COUNT },
    { "Pwm", "/AUTOSAR/EcucDefs/Pwm", Pwm_CfgEntries, PWM_CFG_ENTRY_COUNT, Pwm_CfgContainers, PWM_CFG_CONTAINER_COUNT },
    { "RamTst", "/AUTOSAR/EcucDefs/RamTst", RamTst_CfgEntries, RAMTST_CFG_ENTRY_COUNT, RamTst_CfgContainers, RAMTST_CFG_CONTAINER_COUNT },
    { "Rte", "/AUTOSAR/EcucDefs/Rte", Rte_CfgEntries, RTE_CFG_ENTRY_COUNT, Rte_CfgContainers, RTE_CFG_CONTAINER_COUNT },
    { "Sd", "/AUTOSAR/EcucDefs/Sd", Sd_CfgEntries, SD_CFG_ENTRY_COUNT, Sd_CfgContainers, SD_CFG_CONTAINER_COUNT },
    { "SecOC", "/AUTOSAR/EcucDefs/SecOC", SecOC_CfgEntries, SECOC_CFG_ENTRY_COUNT, SecOC_CfgContainers, SECOC_CFG_CONTAINER_COUNT },
    { "SoAd", "/AUTOSAR/EcucDefs/SoAd", SoAd_CfgEntries, SOAD_CFG_ENTRY_COUNT, SoAd_CfgContainers, SOAD_CFG_CONTAINER_COUNT },
    { "SomeIpTp", "/AUTOSAR/EcucDefs/SomeIpTp", SomeIpTp_CfgEntries, SOMEIPTP_CFG_ENTRY_COUNT, SomeIpTp_CfgContainers, SOMEIPTP_CFG_CONTAINER_COUNT },
    { "Spi", "/AUTOSAR/EcucDefs/Spi", Spi_CfgEntries, SPI_CFG_ENTRY_COUNT, Spi_CfgContainers, SPI_CFG_CONTAINER_COUNT },
    { "StbM", "/AUTOSAR/EcucDefs/StbM", StbM_CfgEntries, STBM_CFG_ENTRY_COUNT, StbM_CfgContainers, STBM_CFG_CONTAINER_COUNT },
    { "Os", "/AUTOSAR/EcucDefs/Os", Os_CfgEntries, OS_CFG_ENTRY_COUNT, Os_CfgContainers, OS_CFG_CONTAINER_COUNT },
    { "TcpIp", "/AUTOSAR/EcucDefs/TcpIp", TcpIp_CfgEntries, TCPIP_CFG_ENTRY_COUNT, TcpIp_CfgContainers, TCPIP_CFG_CONTAINER_COUNT },
    { "Tm", "/AUTOSAR/EcucDefs/Tm", Tm_CfgEntries, TM_CFG_ENTRY_COUNT, Tm_CfgContainers, TM_CFG_CONTAINER_COUNT },
    { "UdpNm", "/AUTOSAR/EcucDefs/UdpNm", UdpNm_CfgEntries, UDPNM_CFG_ENTRY_COUNT, UdpNm_CfgContainers, UDPNM_CFG_CONTAINER_COUNT },
    { "V2xBtp", "/AUTOSAR/EcucDefs/V2xBtp", V2xBtp_CfgEntries, V2XBTP_CFG_ENTRY_COUNT, V2xBtp_CfgContainers, V2XBTP_CFG_CONTAINER_COUNT },
    { "V2xFac", "/AUTOSAR/EcucDefs/V2xFac", V2xFac_CfgEntries, V2XFAC_CFG_ENTRY_COUNT, V2xFac_CfgContainers, V2XFAC_CFG_CONTAINER_COUNT },
    { "V2xGn", "/AUTOSAR/EcucDefs/V2xGn", V2xGn_CfgEntries, V2XGN_CFG_ENTRY_COUNT, V2xGn_CfgContainers, V2XGN_CFG_CONTAINER_COUNT },
    { "V2xM", "/AUTOSAR/EcucDefs/V2xM", V2xM_CfgEntries, V2XM_CFG_ENTRY_COUNT, V2xM_CfgContainers, V2XM_CFG_CONTAINER_COUNT },
    { "WdgIf", "/AUTOSAR/EcucDefs/WdgIf", WdgIf_CfgEntries, WDGIF_CFG_ENTRY_COUNT, WdgIf_CfgContainers, WDGIF_CFG_CONTAINER_COUNT },
    { "WdgM", "/AUTOSAR/EcucDefs/WdgM", WdgM_CfgEntries, WDGM_CFG_ENTRY_COUNT, WdgM_CfgContainers, WDGM_CFG_CONTAINER_COUNT },
    { "Wdg", "/AUTOSAR/EcucDefs/Wdg", Wdg_CfgEntries, WDG_CFG_ENTRY_COUNT, Wdg_CfgContainers, WDG_CFG_CONTAINER_COUNT },
    { "WEthTrcv", "/AUTOSAR/EcucDefs/WEthTrcv", WEthTrcv_CfgEntries, WETHTRCV_CFG_ENTRY_COUNT, WEthTrcv_CfgContainers, WETHTRCV_CFG_CONTAINER_COUNT },
    { "WEth", "/AUTOSAR/EcucDefs/WEth", WEth_CfgEntries, WETH_CFG_ENTRY_COUNT, WEth_CfgContainers, WETH_CFG_CONTAINER_COUNT },
    { "Xcp", "/AUTOSAR/EcucDefs/Xcp", Xcp_CfgEntries, XCP_CFG_ENTRY_COUNT, Xcp_CfgContainers, XCP_CFG_CONTAINER_COUNT },
    { "Xfrm", "/AUTOSAR/EcucDefs/Xfrm", Xfrm_CfgEntries, XFRM_CFG_ENTRY_COUNT, Xfrm_CfgContainers, XFRM_CFG_CONTAINER_COUNT }
};
const uint32_t Autosar_CfgModuleCount = 99U;
