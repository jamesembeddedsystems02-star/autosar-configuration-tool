#ifndef DEM_UDS_H
#define DEM_UDS_H
#include "Std_Types.h"

#define DEM_UDS_GROUP_ALL 0xFFFFFFu

typedef struct
{
    uint32 dtc;
    uint8 status;
    const char *name;
} Dem_UdsDtcType;

void Dem_UdsInit(void);
/* Clears one DTC or all DTCs. Returns E_NOT_OK if the group is unknown. */
Std_ReturnType Dem_UdsClearGroup(uint32 groupOfDtc);
uint8 Dem_UdsGetAvailabilityMask(void);
uint16 Dem_UdsCountByStatusMask(uint8 mask);
boolean Dem_UdsGetByIndex(uint16 index, Dem_UdsDtcType *entry);
void Dem_UdsSetDtcSetting(boolean enabled);
boolean Dem_UdsIsDtcSettingEnabled(void);
#endif
