#ifndef DEM_UDS_H
#define DEM_UDS_H
#include "Std_Types.h"

typedef struct
{
    uint32 dtc;
    uint8 status;
    const char *name;
} Dem_UdsDtcType;

void Dem_UdsInit(void);
void Dem_UdsClearAll(void);
uint8 Dem_UdsGetAvailabilityMask(void);
uint16 Dem_UdsCountByStatusMask(uint8 mask);
boolean Dem_UdsGetByIndex(uint16 index, Dem_UdsDtcType *entry);
void Dem_UdsSetDtcSetting(boolean enabled);
boolean Dem_UdsIsDtcSettingEnabled(void);
#endif
