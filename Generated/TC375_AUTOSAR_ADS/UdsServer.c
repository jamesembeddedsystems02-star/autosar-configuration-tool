#include "UdsServer.h"

#define UDS_POS_RSP(Sid)              ((uint8)((Sid) + 0x40U))
#define UDS_NEGATIVE_RESPONSE_SID     ((uint8)0x7FU)
#define UDS_NRC_SERVICE_NOT_SUPPORTED ((uint8)0x11U)
#define UDS_NRC_SUBFUNCTION           ((uint8)0x12U)
#define UDS_NRC_LENGTH                ((uint8)0x13U)
#define UDS_NRC_CONDITIONS            ((uint8)0x22U)
#define UDS_NRC_SEQUENCE              ((uint8)0x24U)
#define UDS_NRC_OUT_OF_RANGE          ((uint8)0x31U)
#define UDS_NRC_SECURITY_DENIED       ((uint8)0x33U)
#define UDS_NRC_INVALID_KEY           ((uint8)0x35U)

typedef enum
{
    UDS_SESSION_DEFAULT = 0x01U,
    UDS_SESSION_PROGRAMMING = 0x02U,
    UDS_SESSION_EXTENDED = 0x03U
} UdsSessionType;

typedef struct
{
    UdsSessionType session;
    boolean securityUnlocked;
    boolean seedRequested;
    boolean dtcSettingEnabled;
    uint8 writableDidValue;
    uint8 dtcStatus;
} UdsServer_StateType;

static UdsServer_StateType UdsServer_State;

static uint8 UdsServer_Nrc(uint8 sid, uint8 nrc, uint8 *response)
{
    response[0] = UDS_NEGATIVE_RESPONSE_SID;
    response[1] = sid;
    response[2] = nrc;
    return 3U;
}

void UdsServer_Init(void)
{
    UdsServer_State.session = UDS_SESSION_DEFAULT;
    UdsServer_State.securityUnlocked = FALSE;
    UdsServer_State.seedRequested = FALSE;
    UdsServer_State.dtcSettingEnabled = TRUE;
    UdsServer_State.writableDidValue = 0x00U;
    UdsServer_State.dtcStatus = 0x09U;
}

uint8 UdsServer_ProcessRequest(const uint8 *request, uint8 length, uint8 *response)
{
    uint8 sid;
    uint16 did;

    if ((request == NULL_PTR) || (response == NULL_PTR) || (length == 0U))
    {
        return 0U;
    }

    sid = request[0];

    switch (sid)
    {
        case 0x10U: /* DiagnosticSessionControl */
            if (length != 2U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            if ((request[1] < 1U) || (request[1] > 3U)) return UdsServer_Nrc(sid, UDS_NRC_SUBFUNCTION, response);
            UdsServer_State.session = (UdsSessionType)request[1];
            UdsServer_State.securityUnlocked = FALSE;
            response[0] = UDS_POS_RSP(sid); response[1] = request[1];
            response[2] = 0x00U; response[3] = 0x32U; response[4] = 0x01U; response[5] = 0xF4U;
            return 6U;

        case 0x11U: /* ECUReset - simulated */
            if (length != 2U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            if ((request[1] != 0x01U) && (request[1] != 0x03U)) return UdsServer_Nrc(sid, UDS_NRC_SUBFUNCTION, response);
            response[0] = UDS_POS_RSP(sid); response[1] = request[1]; return 2U;

        case 0x14U: /* ClearDiagnosticInformation */
            if (length != 4U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            UdsServer_State.dtcStatus = 0U;
            response[0] = UDS_POS_RSP(sid); return 1U;

        case 0x19U: /* ReadDTCInformation */
            if (length < 2U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            if (request[1] == 0x01U) /* Report number by status mask */
            {
                response[0] = 0x59U; response[1] = 0x01U; response[2] = 0xFFU;
                response[3] = 0x01U; response[4] = 0x00U;
                response[5] = (UdsServer_State.dtcStatus != 0U) ? 1U : 0U;
                return 6U;
            }
            if (request[1] == 0x02U) /* Report DTC by status mask */
            {
                response[0] = 0x59U; response[1] = 0x02U; response[2] = 0xFFU;
                response[3] = 0x12U; response[4] = 0x34U; response[5] = 0x56U;
                response[6] = UdsServer_State.dtcStatus;
                return 7U;
            }
            return UdsServer_Nrc(sid, UDS_NRC_SUBFUNCTION, response);

        case 0x22U: /* ReadDataByIdentifier */
            if (length != 3U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            did = (uint16)(((uint16)request[1] << 8U) | request[2]);
            response[0] = 0x62U; response[1] = request[1]; response[2] = request[2];
            if (did == 0xF186U) { response[3] = (uint8)UdsServer_State.session; return 4U; }
            if (did == 0xF187U) { response[3] = '1'; response[4] = '.'; response[5] = '0'; response[6] = '0'; return 7U; }
            if (did == 0xF18CU) { response[3] = 'T'; response[4] = 'C'; response[5] = '3'; response[6] = '7'; return 7U; }
            if (did == 0xF1A0U) { response[3] = UdsServer_State.writableDidValue; return 4U; }
            return UdsServer_Nrc(sid, UDS_NRC_OUT_OF_RANGE, response);

        case 0x27U: /* SecurityAccess - demonstration only */
            if (length < 2U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            if (request[1] == 0x01U)
            {
                UdsServer_State.seedRequested = TRUE;
                response[0] = 0x67U; response[1] = 0x01U;
                response[2] = 0x12U; response[3] = 0x34U; response[4] = 0x56U; response[5] = 0x78U;
                return 6U;
            }
            if (request[1] == 0x02U)
            {
                if ((UdsServer_State.seedRequested == FALSE) || (length != 6U)) return UdsServer_Nrc(sid, UDS_NRC_SEQUENCE, response);
                UdsServer_State.seedRequested = FALSE;
                if ((request[2] != 0xEDU) || (request[3] != 0xCBU) || (request[4] != 0xA9U) || (request[5] != 0x87U))
                    return UdsServer_Nrc(sid, UDS_NRC_INVALID_KEY, response);
                UdsServer_State.securityUnlocked = TRUE;
                response[0] = 0x67U; response[1] = 0x02U; return 2U;
            }
            return UdsServer_Nrc(sid, UDS_NRC_SUBFUNCTION, response);

        case 0x28U: /* CommunicationControl - simulated */
            if (length != 3U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            response[0] = 0x68U; response[1] = request[1]; return 2U;

        case 0x2EU: /* WriteDataByIdentifier */
            if (length != 4U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            if (UdsServer_State.securityUnlocked == FALSE) return UdsServer_Nrc(sid, UDS_NRC_SECURITY_DENIED, response);
            did = (uint16)(((uint16)request[1] << 8U) | request[2]);
            if (did != 0xF1A0U) return UdsServer_Nrc(sid, UDS_NRC_OUT_OF_RANGE, response);
            UdsServer_State.writableDidValue = request[3];
            response[0] = 0x6EU; response[1] = request[1]; response[2] = request[2]; return 3U;

        case 0x31U: /* RoutineControl: RID 0x0203 */
            if (length != 4U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            if (UdsServer_State.session == UDS_SESSION_DEFAULT) return UdsServer_Nrc(sid, UDS_NRC_CONDITIONS, response);
            if ((request[2] != 0x02U) || (request[3] != 0x03U)) return UdsServer_Nrc(sid, UDS_NRC_OUT_OF_RANGE, response);
            response[0] = 0x71U; response[1] = request[1]; response[2] = request[2]; response[3] = request[3];
            response[4] = 0x00U; return 5U;

        case 0x3EU: /* TesterPresent */
            if (length != 2U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            response[0] = 0x7EU; response[1] = request[1]; return 2U;

        case 0x85U: /* ControlDTCSetting */
            if (length != 2U) return UdsServer_Nrc(sid, UDS_NRC_LENGTH, response);
            if ((request[1] != 1U) && (request[1] != 2U)) return UdsServer_Nrc(sid, UDS_NRC_SUBFUNCTION, response);
            UdsServer_State.dtcSettingEnabled = (request[1] == 1U) ? TRUE : FALSE;
            response[0] = 0xC5U; response[1] = request[1]; return 2U;

        default:
            return UdsServer_Nrc(sid, UDS_NRC_SERVICE_NOT_SUPPORTED, response);
    }
}
