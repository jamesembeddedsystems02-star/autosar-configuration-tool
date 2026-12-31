#include "Dcm_Uds.h"
#include "Dcm_App.h"
#include "Dem_Uds.h"
#include "PduR_Uds.h"
#include "Uds_Cfg.h"
#include <string.h>

#define DCM_NRC_SERVICE_NOT_SUPPORTED                 0x11u
#define DCM_NRC_SUBFUNCTION_NOT_SUPPORTED             0x12u
#define DCM_NRC_INCORRECT_MESSAGE_LENGTH              0x13u
#define DCM_NRC_RESPONSE_TOO_LONG                      0x14u
#define DCM_NRC_CONDITIONS_NOT_CORRECT                0x22u
#define DCM_NRC_REQUEST_SEQUENCE_ERROR                0x24u
#define DCM_NRC_REQUEST_OUT_OF_RANGE                  0x31u
#define DCM_NRC_SECURITY_ACCESS_DENIED                 0x33u
#define DCM_NRC_INVALID_KEY                            0x35u
#define DCM_NRC_EXCEEDED_NUMBER_OF_ATTEMPTS            0x36u
#define DCM_NRC_REQUIRED_TIME_DELAY_NOT_EXPIRED        0x37u
#define DCM_NRC_SUBFUNCTION_NOT_SUPPORTED_IN_ACTIVE_SESSION 0x7Eu
#define DCM_NRC_SERVICE_NOT_SUPPORTED_IN_ACTIVE_SESSION 0x7Fu

/* Time for the positive response to 0x11 to leave the CAN buffer. */
#define DCM_RESET_DELAY_MS 20u

static uint8 g_session;
static uint8 g_resetDelayMs;
static boolean g_securityUnlocked;
static uint16 g_s3TimerMs;
static boolean g_seedIssued;
static uint8 g_failedKeys;
static uint16 g_securityDelayMs;
static boolean g_suppressPositive;

/* Every session change relocks security. Returning to the default session also
   ends communication control and DTC setting changes (ISO 14229-1). */
static void Dcm_EnterSession(uint8 session)
{
    g_session = session;
    g_securityUnlocked = FALSE;
    g_seedIssued = FALSE;
    if (session == UDS_SESSION_DEFAULT)
    {
        Dcm_AppSetCommunicationEnabled(TRUE);
        Dem_UdsSetDtcSetting(TRUE);
    }
}

/* Services whose second byte is a sub-function with the suppressPosRspMsgIndicationBit. */
static boolean Dcm_HasSubFunction(uint8 sid)
{
    switch (sid)
    {
        case 0x10u: case 0x11u: case 0x19u: case 0x27u: case 0x28u:
        case 0x31u: case 0x3Eu: case 0x85u:
            return TRUE;
        default:
            return FALSE;
    }
}

static void Dcm_Send(const uint8 *data, uint16 length)
{
    if (g_suppressPositive && (data[0] != 0x7Fu)) return;
    (void)PduR_UdsTransmit(data, length);
}

static void Dcm_Negative(uint8 sid, uint8 nrc, boolean functionalRequest)
{
    uint8 response[3];
    /* ISO 14229-1: these codes are not sent in reply to functional requests. */
    if (functionalRequest && ((nrc == DCM_NRC_SERVICE_NOT_SUPPORTED) ||
                              (nrc == DCM_NRC_SUBFUNCTION_NOT_SUPPORTED) ||
                              (nrc == DCM_NRC_REQUEST_OUT_OF_RANGE) ||
                              (nrc == DCM_NRC_SUBFUNCTION_NOT_SUPPORTED_IN_ACTIVE_SESSION) ||
                              (nrc == DCM_NRC_SERVICE_NOT_SUPPORTED_IN_ACTIVE_SESSION)))
    {
        return;
    }
    response[0] = 0x7Fu;
    response[1] = sid;
    response[2] = nrc;
    Dcm_Send(response, 3u);
}

static boolean Dcm_RequireExtended(uint8 sid, boolean functionalRequest)
{
    if (g_session != UDS_SESSION_EXTENDED)
    {
        Dcm_Negative(sid, DCM_NRC_SERVICE_NOT_SUPPORTED_IN_ACTIVE_SESSION, functionalRequest);
        return FALSE;
    }
    return TRUE;
}

static boolean Dcm_RequireSecurity(uint8 sid, boolean functionalRequest)
{
    if (!g_securityUnlocked)
    {
        Dcm_Negative(sid, DCM_NRC_SECURITY_ACCESS_DENIED, functionalRequest);
        return FALSE;
    }
    return TRUE;
}

static void Dcm_Service10(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[6];
    uint8 sub;
    uint16 p2StarUnits;
    if (len != 2u)
    {
        Dcm_Negative(0x10u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    sub = (uint8)(req[1] & 0x7Fu);
    if ((sub != UDS_SESSION_DEFAULT) && (sub != UDS_SESSION_PROGRAMMING) && (sub != UDS_SESSION_EXTENDED))
    {
        Dcm_Negative(0x10u, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
        return;
    }

    Dcm_EnterSession(sub);
    g_s3TimerMs = UDS_DCM_S3_MS;

    p2StarUnits = (uint16)(UDS_DCM_P2STAR_MS / 10u);
    response[0] = 0x50u;
    response[1] = sub;
    response[2] = (uint8)((UDS_DCM_P2_MS >> 8u) & 0xFFu);
    response[3] = (uint8)(UDS_DCM_P2_MS & 0xFFu);
    response[4] = (uint8)((p2StarUnits >> 8u) & 0xFFu);
    response[5] = (uint8)(p2StarUnits & 0xFFu);
    Dcm_Send(response, 6u);
}

static void Dcm_Service11(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[2];
    if (len != 2u)
    {
        Dcm_Negative(0x11u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if (!Dcm_RequireExtended(0x11u, functional)) return;
    if ((req[1] & 0x7Fu) != 0x01u)
    {
        Dcm_Negative(0x11u, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
        return;
    }
    response[0] = 0x51u;
    response[1] = 0x01u;
    Dcm_Send(response, 2u);
    g_resetDelayMs = DCM_RESET_DELAY_MS;
    Dcm_AppRequestReset();
}

static void Dcm_Service14(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response = 0x54u;
    if (len != 4u)
    {
        Dcm_Negative(0x14u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if (!Dcm_RequireExtended(0x14u, functional)) return;
    if (Dem_UdsClearGroup(((uint32)req[1] << 16u) | ((uint32)req[2] << 8u) | req[3]) != E_OK)
    {
        Dcm_Negative(0x14u, DCM_NRC_REQUEST_OUT_OF_RANGE, functional);
        return;
    }
    Dcm_Send(&response, 1u);
}

static void Dcm_Service19(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[UDS_MAX_PAYLOAD];
    uint8 sub;
    uint8 mask;
    uint16 out = 0u;
    uint16 i;
    Dem_UdsDtcType entry;

    if (len < 2u)
    {
        Dcm_Negative(0x19u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    sub = (uint8)(req[1] & 0x7Fu);

    if (sub == 0x01u)
    {
        uint16 count;
        if (len != 3u)
        {
            Dcm_Negative(0x19u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
            return;
        }
        mask = req[2];
        count = Dem_UdsCountByStatusMask(mask);
        response[0] = 0x59u;
        response[1] = 0x01u;
        response[2] = Dem_UdsGetAvailabilityMask();
        response[3] = 0x01u; /* ISO 14229 DTC format identifier example */
        response[4] = (uint8)(count >> 8u);
        response[5] = (uint8)(count & 0xFFu);
        Dcm_Send(response, 6u);
        return;
    }

    if ((sub == 0x02u) || (sub == 0x0Au))
    {
        if ((sub == 0x02u) && (len != 3u))
        {
            Dcm_Negative(0x19u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
            return;
        }
        if ((sub == 0x0Au) && (len != 2u))
        {
            Dcm_Negative(0x19u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
            return;
        }
        mask = (sub == 0x02u) ? req[2] : 0x00u;
        response[out++] = 0x59u;
        response[out++] = sub;
        response[out++] = Dem_UdsGetAvailabilityMask();
        for (i = 0u; Dem_UdsGetByIndex(i, &entry); ++i)
        {
            if ((sub == 0x0Au) || ((entry.status & mask) != 0u))
            {
                if ((uint16)(out + 4u) > UDS_MAX_PAYLOAD) break;
                response[out++] = (uint8)((entry.dtc >> 16u) & 0xFFu);
                response[out++] = (uint8)((entry.dtc >> 8u) & 0xFFu);
                response[out++] = (uint8)(entry.dtc & 0xFFu);
                response[out++] = entry.status;
            }
        }
        Dcm_Send(response, out);
        return;
    }

    Dcm_Negative(0x19u, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
}

static void Dcm_Service22(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[UDS_MAX_PAYLOAD];
    uint16 out = 1u;
    uint16 pos;
    if ((len < 3u) || (((len - 1u) % 2u) != 0u))
    {
        Dcm_Negative(0x22u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    response[0] = 0x62u;
    for (pos = 1u; pos < len; pos = (uint16)(pos + 2u))
    {
        uint16 did = (uint16)(((uint16)req[pos] << 8u) | req[pos + 1u]);
        uint16 didLength = 0u;
        uint8 nrc;
        if ((uint16)(out + 2u) > UDS_MAX_PAYLOAD)
        {
            Dcm_Negative(0x22u, DCM_NRC_RESPONSE_TOO_LONG, functional);
            return;
        }
        response[out++] = req[pos];
        response[out++] = req[pos + 1u];
        nrc = Dcm_AppReadDid(did, g_session, g_securityUnlocked, &response[out], (uint16)(UDS_MAX_PAYLOAD - out), &didLength);
        if (nrc != 0u)
        {
            Dcm_Negative(0x22u, nrc, functional);
            return;
        }
        out = (uint16)(out + didLength);
    }
    Dcm_Send(response, out);
}

static void Dcm_Service27(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[6];
    uint8 sub;
    if (len < 2u)
    {
        Dcm_Negative(0x27u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if (!Dcm_RequireExtended(0x27u, functional)) return;
    sub = (uint8)(req[1] & 0x7Fu);

    if (sub == 0x01u)
    {
        uint32 seed;
        if (len != 2u)
        {
            Dcm_Negative(0x27u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
            return;
        }
        if (g_securityUnlocked)
        {
            seed = 0u; /* ISO 14229-1: a zero seed means already unlocked */
        }
        else if (g_securityDelayMs > 0u)
        {
            Dcm_Negative(0x27u, DCM_NRC_REQUIRED_TIME_DELAY_NOT_EXPIRED, functional);
            return;
        }
        else
        {
            seed = Dcm_AppGetSeed();
            g_seedIssued = TRUE;
        }
        response[0] = 0x67u;
        response[1] = 0x01u;
        response[2] = (uint8)(seed >> 24u);
        response[3] = (uint8)(seed >> 16u);
        response[4] = (uint8)(seed >> 8u);
        response[5] = (uint8)seed;
        Dcm_Send(response, 6u);
        return;
    }

    if (sub == 0x02u)
    {
        uint32 key;
        if (len != 6u)
        {
            Dcm_Negative(0x27u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
            return;
        }
        if (!g_seedIssued)
        {
            Dcm_Negative(0x27u, DCM_NRC_REQUEST_SEQUENCE_ERROR, functional);
            return;
        }
        key = ((uint32)req[2] << 24u) | ((uint32)req[3] << 16u) |
              ((uint32)req[4] << 8u) | req[5];
        if (!Dcm_AppVerifyKey(key))
        {
            g_seedIssued = FALSE;
            g_failedKeys++;
            if (g_failedKeys >= UDS_SECURITY_MAX_ATTEMPTS)
            {
                g_failedKeys = 0u;
                g_securityDelayMs = UDS_SECURITY_DELAY_MS;
                Dcm_Negative(0x27u, DCM_NRC_EXCEEDED_NUMBER_OF_ATTEMPTS, functional);
                return;
            }
            Dcm_Negative(0x27u, DCM_NRC_INVALID_KEY, functional);
            return;
        }
        g_seedIssued = FALSE;
        g_failedKeys = 0u;
        g_securityUnlocked = TRUE;
        response[0] = 0x67u;
        response[1] = 0x02u;
        Dcm_Send(response, 2u);
        return;
    }

    Dcm_Negative(0x27u, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
}

static void Dcm_Service28(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[3];
    uint8 sub;
    if (len != 3u)
    {
        Dcm_Negative(0x28u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if (!Dcm_RequireExtended(0x28u, functional) || !Dcm_RequireSecurity(0x28u, functional)) return;
    sub = (uint8)(req[1] & 0x7Fu);
    if ((sub != 0x00u) && (sub != 0x01u))
    {
        Dcm_Negative(0x28u, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
        return;
    }
    Dcm_AppSetCommunicationEnabled((sub == 0x00u) ? TRUE : FALSE);
    response[0] = 0x68u;
    response[1] = sub;
    response[2] = req[2];
    Dcm_Send(response, 3u);
}

static void Dcm_Service2E(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[3];
    uint16 did;
    uint8 nrc;
    if (len < 4u)
    {
        Dcm_Negative(0x2Eu, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if (g_session == UDS_SESSION_DEFAULT)
    {
        Dcm_Negative(0x2Eu, DCM_NRC_SERVICE_NOT_SUPPORTED_IN_ACTIVE_SESSION, functional);
        return;
    }
    did = (uint16)(((uint16)req[1] << 8u) | req[2]);
    nrc = Dcm_AppWriteDid(did, g_session, g_securityUnlocked, &req[3], (uint16)(len - 3u));
    if (nrc != 0u)
    {
        Dcm_Negative(0x2Eu, nrc, functional);
        return;
    }
    response[0] = 0x6Eu;
    response[1] = req[1];
    response[2] = req[2];
    Dcm_Send(response, 3u);
}

static void Dcm_Service31(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[UDS_MAX_PAYLOAD];
    uint16 routineId;
    uint16 appLength = 0u;
    uint8 sub;
    if (len < 4u)
    {
        Dcm_Negative(0x31u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if (!Dcm_RequireExtended(0x31u, functional) || !Dcm_RequireSecurity(0x31u, functional)) return;
    sub = (uint8)(req[1] & 0x7Fu);
    if ((sub < 0x01u) || (sub > 0x03u))
    {
        Dcm_Negative(0x31u, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
        return;
    }
    routineId = (uint16)(((uint16)req[2] << 8u) | req[3]);
    if (Dcm_AppRoutineControl(sub, routineId, &req[4], (uint16)(len - 4u),
                              &response[4], &appLength) != E_OK)
    {
        Dcm_Negative(0x31u, DCM_NRC_REQUEST_OUT_OF_RANGE, functional);
        return;
    }
    response[0] = 0x71u;
    response[1] = sub;
    response[2] = req[2];
    response[3] = req[3];
    Dcm_Send(response, (uint16)(4u + appLength));
}

static void Dcm_Service3E(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[2];
    if (len != 2u)
    {
        Dcm_Negative(0x3Eu, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if ((req[1] & 0x7Fu) != 0x00u)
    {
        Dcm_Negative(0x3Eu, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
        return;
    }
    g_s3TimerMs = UDS_DCM_S3_MS;
    response[0] = 0x7Eu;
    response[1] = 0x00u;
    Dcm_Send(response, 2u);
}

static void Dcm_Service85(const uint8 *req, uint16 len, boolean functional)
{
    uint8 response[2];
    uint8 sub;
    if (len != 2u)
    {
        Dcm_Negative(0x85u, DCM_NRC_INCORRECT_MESSAGE_LENGTH, functional);
        return;
    }
    if (!Dcm_RequireExtended(0x85u, functional)) return;
    sub = (uint8)(req[1] & 0x7Fu);
    if ((sub != 0x01u) && (sub != 0x02u))
    {
        Dcm_Negative(0x85u, DCM_NRC_SUBFUNCTION_NOT_SUPPORTED, functional);
        return;
    }
    Dem_UdsSetDtcSetting((sub == 0x01u) ? TRUE : FALSE);
    response[0] = 0xC5u;
    response[1] = sub;
    Dcm_Send(response, 2u);
}

void Dcm_UdsInit(void)
{
    g_session = UDS_SESSION_DEFAULT;
    g_securityUnlocked = FALSE;
    g_s3TimerMs = 0u;
    g_seedIssued = FALSE;
    g_suppressPositive = FALSE;
    g_resetDelayMs = 0u;
    g_failedKeys = 0u;
    /* The attempt counter is not stored, so a reset must not skip the delay. */
    g_securityDelayMs = UDS_SECURITY_DELAY_MS;
    Dcm_AppInit();
    Dem_UdsInit();
}

void Dcm_UdsRxIndication(const uint8 *payload, uint16 length, boolean functionalRequest)
{
    uint8 sid;
    if ((payload == NULL) || (length == 0u)) return;
    if (Dcm_AppIsResetRequested()) return;
    sid = payload[0];
    g_suppressPositive = (Dcm_HasSubFunction(sid) && (length >= 2u) && ((payload[1] & 0x80u) != 0u)) ? TRUE : FALSE;
    if (g_session != UDS_SESSION_DEFAULT) g_s3TimerMs = UDS_DCM_S3_MS;

    switch (sid)
    {
        case 0x10u: Dcm_Service10(payload, length, functionalRequest); break;
        case 0x11u: Dcm_Service11(payload, length, functionalRequest); break;
        case 0x14u: Dcm_Service14(payload, length, functionalRequest); break;
        case 0x19u: Dcm_Service19(payload, length, functionalRequest); break;
        case 0x22u: Dcm_Service22(payload, length, functionalRequest); break;
        case 0x27u: Dcm_Service27(payload, length, functionalRequest); break;
        case 0x28u: Dcm_Service28(payload, length, functionalRequest); break;
        case 0x2Eu: Dcm_Service2E(payload, length, functionalRequest); break;
        case 0x31u: Dcm_Service31(payload, length, functionalRequest); break;
        case 0x3Eu: Dcm_Service3E(payload, length, functionalRequest); break;
        case 0x85u: Dcm_Service85(payload, length, functionalRequest); break;
        default: Dcm_Negative(sid, DCM_NRC_SERVICE_NOT_SUPPORTED, functionalRequest); break;
    }
}

void Dcm_UdsMainFunction1ms(void)
{
    if (Dcm_AppIsResetRequested())
    {
        if (g_resetDelayMs > 0u)
        {
            g_resetDelayMs--;
        }
        else
        {
            Dcm_AppPerformReset();
            Dcm_UdsInit(); /* reached only on the host build */
        }
        return;
    }

    if (g_securityDelayMs > 0u) g_securityDelayMs--;

    if ((g_session != UDS_SESSION_DEFAULT) && (g_s3TimerMs > 0u))
    {
        g_s3TimerMs--;
        if (g_s3TimerMs == 0u)
        {
            Dcm_EnterSession(UDS_SESSION_DEFAULT);
        }
    }
}

uint8 Dcm_UdsGetSession(void)
{
    return g_session;
}

boolean Dcm_UdsIsSecurityUnlocked(void)
{
    return g_securityUnlocked;
}
