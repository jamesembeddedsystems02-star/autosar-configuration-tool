#include "Dem_Uds.h"
#include <string.h>

/* Generated from dtcs.csv. */
static const Dem_UdsDtcType g_initialDtcs[] =
{
    { 0xC10001u, 0x08u, "CAN_Communication_Fault" },
    { 0xC10101u, 0x00u, "Sensor_Plausibility" },
    { 0xC10201u, 0x00u, "Overtemperature" }
};

static Dem_UdsDtcType g_dtcs[sizeof(g_initialDtcs) / sizeof(g_initialDtcs[0])];

static boolean g_dtcSettingEnabled = TRUE;

void Dem_UdsInit(void)
{
    (void)memcpy(g_dtcs, g_initialDtcs, sizeof(g_dtcs));
    g_dtcSettingEnabled = TRUE;
}

Std_ReturnType Dem_UdsClearGroup(uint32 groupOfDtc)
{
    uint16 i;
    Std_ReturnType result = (groupOfDtc == DEM_UDS_GROUP_ALL) ? E_OK : E_NOT_OK;
    for (i = 0u; i < (uint16)(sizeof(g_dtcs) / sizeof(g_dtcs[0])); ++i)
    {
        if ((groupOfDtc == DEM_UDS_GROUP_ALL) || (g_dtcs[i].dtc == groupOfDtc))
        {
            g_dtcs[i].status = 0x00u;
            result = E_OK;
        }
    }
    return result;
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

Std_ReturnType Dem_UdsReportResult(uint32 dtc, boolean failed)
{
    uint16 i;
    if (!g_dtcSettingEnabled) return E_NOT_OK;
    for (i = 0u; i < (uint16)(sizeof(g_dtcs) / sizeof(g_dtcs[0])); ++i)
    {
        if (g_dtcs[i].dtc == dtc)
        {
            /* The test has completed: clear both testNotCompleted bits. */
            g_dtcs[i].status = (uint8)(g_dtcs[i].status & 0xAFu);
            if (failed)
            {
                /* testFailed, thisCycle, pending, confirmed, sinceLastClear */
                g_dtcs[i].status = (uint8)(g_dtcs[i].status | 0x2Fu);
            }
            else
            {
                g_dtcs[i].status = (uint8)(g_dtcs[i].status & 0xFEu);
            }
            return E_OK;
        }
    }
    return E_NOT_OK;
}

void Dem_UdsSetDtcSetting(boolean enabled)
{
    g_dtcSettingEnabled = enabled;
}

boolean Dem_UdsIsDtcSettingEnabled(void)
{
    return g_dtcSettingEnabled;
}
