#include "Dem_Uds.h"

static Dem_UdsDtcType g_dtcs[] =
{
    { 0xC10001u, 0x08u, "CAN_Communication_Fault" },
    { 0xC10101u, 0x00u, "Sensor_Plausibility" },
    { 0xC10201u, 0x00u, "Overtemperature" }
};

static boolean g_dtcSettingEnabled = TRUE;

void Dem_UdsInit(void)
{
    g_dtcs[0].status = 0x08u;
    g_dtcs[1].status = 0x00u;
    g_dtcs[2].status = 0x00u;
    g_dtcSettingEnabled = TRUE;
}

void Dem_UdsClearAll(void)
{
    uint16 i;
    for (i = 0u; i < (uint16)(sizeof(g_dtcs) / sizeof(g_dtcs[0])); ++i)
    {
        g_dtcs[i].status = 0x00u;
    }
}

uint8 Dem_UdsGetAvailabilityMask(void)
{
    return 0xFFu;
}

uint16 Dem_UdsCountByStatusMask(uint8 mask)
{
    uint16 i;
    uint16 count = 0u;
    for (i = 0u; i < (uint16)(sizeof(g_dtcs) / sizeof(g_dtcs[0])); ++i)
    {
        if ((g_dtcs[i].status & mask) != 0u) count++;
    }
    return count;
}

boolean Dem_UdsGetByIndex(uint16 index, Dem_UdsDtcType *entry)
{
    uint16 count = (uint16)(sizeof(g_dtcs) / sizeof(g_dtcs[0]));
    if ((entry == NULL) || (index >= count)) return FALSE;
    *entry = g_dtcs[index];
    return TRUE;
}

void Dem_UdsSetDtcSetting(boolean enabled)
{
    g_dtcSettingEnabled = enabled;
}

boolean Dem_UdsIsDtcSettingEnabled(void)
{
    return g_dtcSettingEnabled;
}
