#include "Dcm_App.h"
#include "Uds_Cfg.h"
#include <string.h>
#if defined(UDS_TARGET_AURIX)
#include "IfxScuRcu.h"
#include "IfxStm.h"
#endif

#define DCM_APP_NRC_RESPONSE_TOO_LONG    0x14u
#define DCM_APP_NRC_REQUEST_OUT_OF_RANGE 0x31u

static uint8 g_vin[17] = { 'W','V','W','T','3','7','5','U','D','S','D','E','M','O','0','0','1' };
static uint8 g_partNumber[12] = { 'T','C','3','7','5','-','U','D','S','-','0','1' };
static uint8 g_serial[10] = { 'S','N','3','7','5','0','0','0','0','1' };
static uint8 g_retarderStatus[2] = { 0x00u, 0x00u };
static uint8 g_temperature[2] = { 0x00u, 0x55u };
static uint32 g_seed = 0x13572468u;
static boolean g_resetRequested = FALSE;
static boolean g_commEnabled = TRUE;
static uint8 g_routineState = 0u;

void Dcm_AppInit(void)
{
    g_seed = 0x13572468u;
    g_resetRequested = FALSE;
    g_commEnabled = TRUE;
    g_routineState = 0u;
}

static uint8 CopyDid(const uint8 *src, uint16 srcLength, uint8 *data, uint16 maxLength, uint16 *length)
{
    if ((src == NULL) || (data == NULL) || (length == NULL)) return DCM_APP_NRC_REQUEST_OUT_OF_RANGE;
    if (srcLength > maxLength) return DCM_APP_NRC_RESPONSE_TOO_LONG;
    (void)memcpy(data, src, srcLength);
    *length = srcLength;
    return 0u;
}

uint8 Dcm_AppReadDid(uint16 did, uint8 *data, uint16 maxLength, uint16 *length)
{
    switch (did)
    {
        case 0xF190u: return CopyDid(g_vin, (uint16)sizeof(g_vin), data, maxLength, length);
        case 0xF187u: return CopyDid(g_partNumber, (uint16)sizeof(g_partNumber), data, maxLength, length);
        case 0xF18Cu: return CopyDid(g_serial, (uint16)sizeof(g_serial), data, maxLength, length);
        case 0x1234u: return CopyDid(g_retarderStatus, (uint16)sizeof(g_retarderStatus), data, maxLength, length);
        case 0x1235u: return CopyDid(g_temperature, (uint16)sizeof(g_temperature), data, maxLength, length);
        default: return DCM_APP_NRC_REQUEST_OUT_OF_RANGE;
    }
}

Std_ReturnType Dcm_AppWriteDid(uint16 did, const uint8 *data, uint16 length)
{
    if ((did != 0x1234u) || (data == NULL) || (length != 2u)) return E_NOT_OK;
    (void)memcpy(g_retarderStatus, data, 2u);
    return E_OK;
}

uint32 Dcm_AppGetSeed(void)
{
    /* Demo-only deterministic LFSR-like update; not cryptographically secure. */
#if defined(UDS_TARGET_AURIX)
    g_seed ^= IfxStm_getLower(&MODULE_STM0); /* differs after each start */
#endif
    g_seed = (g_seed << 5u) ^ (g_seed >> 3u) ^ 0x6D2B79F5u;
    if (g_seed == 0u) g_seed = 0x13572468u;
    return g_seed;
}

boolean Dcm_AppVerifyKey(uint32 key)
{
    return (key == (g_seed ^ UDS_DEMO_SECURITY_XOR_KEY)) ? TRUE : FALSE;
}

Std_ReturnType Dcm_AppRoutineControl(uint8 subFunction, uint16 routineId,
                                     const uint8 *requestData, uint16 requestLength,
                                     uint8 *responseData, uint16 *responseLength)
{
    (void)requestData;
    (void)requestLength;
    if ((routineId != 0x0203u) || (responseData == NULL) || (responseLength == NULL)) return E_NOT_OK;

    switch (subFunction)
    {
        case 0x01u: /* start */
            g_routineState = 1u;
            responseData[0] = 0x00u;
            *responseLength = 1u;
            return E_OK;
        case 0x02u: /* stop */
            g_routineState = 0u;
            responseData[0] = 0x00u;
            *responseLength = 1u;
            return E_OK;
        case 0x03u: /* result */
            responseData[0] = g_routineState;
            responseData[1] = 0x00u;
            *responseLength = 2u;
            return E_OK;
        default:
            return E_NOT_OK;
    }
}

void Dcm_AppRequestReset(void)
{
    g_resetRequested = TRUE;
}

boolean Dcm_AppIsResetRequested(void)
{
    return g_resetRequested;
}

void Dcm_AppPerformReset(void)
{
#if defined(UDS_TARGET_AURIX)
    IfxScuRcu_performReset(IfxScuRcu_ResetType_system, 0u); /* does not return */
#endif
}

void Dcm_AppSetCommunicationEnabled(boolean enabled)
{
    g_commEnabled = enabled;
}

boolean Dcm_AppIsCommunicationEnabled(void)
{
    return g_commEnabled;
}
