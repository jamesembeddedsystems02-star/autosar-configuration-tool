#include "Dcm_App.h"
#include "Uds_Cfg.h"
#include <string.h>
#if defined(UDS_TARGET_AURIX)
#include "IfxScuRcu.h"
#include "IfxStm.h"
#endif

#define DCM_APP_NRC_INCORRECT_MESSAGE_LENGTH 0x13u
#define DCM_APP_NRC_RESPONSE_TOO_LONG        0x14u
#define DCM_APP_NRC_REQUEST_OUT_OF_RANGE     0x31u
#define DCM_APP_NRC_SECURITY_ACCESS_DENIED   0x33u

/* Generated from dids.csv. Session and Security apply to reading and writing. */
static uint8 g_did_F190[17] = { 0x57u, 0x56u, 0x57u, 0x54u, 0x33u, 0x37u, 0x35u, 0x55u, 0x44u, 0x53u, 0x44u, 0x45u, 0x4Du, 0x4Fu, 0x30u, 0x30u, 0x31u }; /* VIN */
static uint8 g_did_F187[12] = { 0x54u, 0x43u, 0x33u, 0x37u, 0x35u, 0x2Du, 0x55u, 0x44u, 0x53u, 0x2Du, 0x30u, 0x31u }; /* ECU_Part_Number */
static uint8 g_did_F18C[10] = { 0x53u, 0x4Eu, 0x33u, 0x37u, 0x35u, 0x30u, 0x30u, 0x30u, 0x30u, 0x31u }; /* ECU_Serial_Number */
static uint8 g_did_1234[2] = { 0x00u, 0x00u }; /* Retarder_Status */
static uint8 g_did_1235[2] = { 0x00u, 0x55u }; /* Temperature */

typedef struct
{
    uint16 did;
    uint8 *data;
    uint16 length;
    boolean readable;
    boolean writable;
    uint8 session;      /* 0: any session */
    boolean secured;
} Dcm_AppDidType;

static const Dcm_AppDidType g_dids[] =
{
    { 0xF190u, g_did_F190, 17u, TRUE, FALSE, 0u, FALSE },
    { 0xF187u, g_did_F187, 12u, TRUE, FALSE, 0u, FALSE },
    { 0xF18Cu, g_did_F18C, 10u, TRUE, FALSE, 0u, FALSE },
    { 0x1234u, g_did_1234, 2u, TRUE, TRUE, UDS_SESSION_EXTENDED, TRUE },
    { 0x1235u, g_did_1235, 2u, TRUE, FALSE, 0u, FALSE }
};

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

static const Dcm_AppDidType *Dcm_AppFindDid(uint16 did)
{
    uint16 i;
    for (i = 0u; i < (uint16)(sizeof(g_dids) / sizeof(g_dids[0])); ++i)
    {
        if (g_dids[i].did == did) return &g_dids[i];
    }
    return NULL;
}

static uint8 Dcm_AppCheckAccess(const Dcm_AppDidType *entry, uint8 session, boolean unlocked)
{
    if ((entry->session != 0u) && (entry->session != session)) return DCM_APP_NRC_REQUEST_OUT_OF_RANGE;
    if (entry->secured && !unlocked) return DCM_APP_NRC_SECURITY_ACCESS_DENIED;
    return 0u;
}

uint8 Dcm_AppReadDid(uint16 did, uint8 session, boolean unlocked,
                     uint8 *data, uint16 maxLength, uint16 *length)
{
    const Dcm_AppDidType *entry = Dcm_AppFindDid(did);
    uint8 nrc;
    if ((entry == NULL) || !entry->readable || (data == NULL) || (length == NULL)) return DCM_APP_NRC_REQUEST_OUT_OF_RANGE;
    nrc = Dcm_AppCheckAccess(entry, session, unlocked);
    if (nrc != 0u) return nrc;
    if (entry->length > maxLength) return DCM_APP_NRC_RESPONSE_TOO_LONG;
    (void)memcpy(data, entry->data, entry->length);
    *length = entry->length;
    return 0u;
}

uint8 Dcm_AppWriteDid(uint16 did, uint8 session, boolean unlocked,
                      const uint8 *data, uint16 length)
{
    const Dcm_AppDidType *entry = Dcm_AppFindDid(did);
    uint8 nrc;
    if ((entry == NULL) || !entry->writable || (data == NULL)) return DCM_APP_NRC_REQUEST_OUT_OF_RANGE;
    nrc = Dcm_AppCheckAccess(entry, session, unlocked);
    if (nrc != 0u) return nrc;
    if (length != entry->length) return DCM_APP_NRC_INCORRECT_MESSAGE_LENGTH;
    (void)memcpy(entry->data, data, length);
    return 0u;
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
