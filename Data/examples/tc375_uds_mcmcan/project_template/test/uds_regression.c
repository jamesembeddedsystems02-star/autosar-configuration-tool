/* Host regression tests for the generated UDS stack. Exit code 0 means all passed. */
#include "CanTp_Uds.h"
#include "Dcm_App.h"
#include "Dcm_Uds.h"
#include "Dem_Uds.h"
#include "Mcmcan_UdsCan.h"
#include "Uds_Cfg.h"
#include "Uds_Stack.h"
#include <stdio.h>
#include <string.h>

static int g_failures = 0;
static uint8 g_frame[64];

#define CHECK(condition) \
    do { if (!(condition)) { printf("FAIL line %d: %s\n", __LINE__, #condition); g_failures++; } } while (0)

static void Run(uint32 ms)
{
    while (ms-- > 0u) Uds_StackMainFunction1ms();
}

/* Pops one response frame into g_frame. Returns FALSE if nothing was sent. */
static boolean Response(void)
{
    uint32 id;
    uint8 length;
    return UdsCan_HostPopTx(&id, g_frame, &length);
}

static boolean Request(uint32 id, const uint8 *payload, uint8 length)
{
    uint8 frame[8] = { 0u };
    while (Response()) { }
    frame[0] = length;
    (void)memcpy(&frame[1], payload, length);
    UdsCan_HostInject(id, frame, 8u);
    return Response();
}

#define PHYS(...) Request(UDS_CAN_PHYSICAL_REQUEST_ID, (const uint8[]){ __VA_ARGS__ }, (uint8)sizeof((const uint8[]){ __VA_ARGS__ }))
#define FUNC(...) Request(UDS_CAN_FUNCTIONAL_REQUEST_ID, (const uint8[]){ __VA_ARGS__ }, (uint8)sizeof((const uint8[]){ __VA_ARGS__ }))
#define IS_NRC(sid, nrc) ((g_frame[1] == 0x7Fu) && (g_frame[2] == (sid)) && (g_frame[3] == (nrc)))

static void TestResponseTooLong(void)
{
    /* Fills the response to a few bytes below the limit, then asks for one more VIN. */
    uint8 request[UDS_MAX_PAYLOAD];
    uint16 length = 0u;
    uint16 used = 1u;
    request[length++] = 0x22u;
    while ((uint16)(used + 19u) <= UDS_MAX_PAYLOAD)
    {
        request[length++] = 0xF1u; request[length++] = 0x90u;
        used = (uint16)(used + 19u);
    }
    while ((uint16)(used + 4u) <= (uint16)(UDS_MAX_PAYLOAD - 2u))
    {
        request[length++] = 0x12u; request[length++] = 0x35u;
        used = (uint16)(used + 4u);
    }
    request[length++] = 0xF1u; request[length++] = 0x90u;
    while (Response()) { }
    Dcm_UdsRxIndication(request, length, FALSE);
    CHECK(Response() && IS_NRC(0x22u, 0x14u));
}

static void TestIso14229Responses(void)
{
    CHECK(!PHYS(0x10u, 0x83u));
    CHECK(Dcm_UdsGetSession() == UDS_SESSION_EXTENDED);
    CHECK(!PHYS(0x85u, 0x82u));
    CHECK(!Dem_UdsIsDtcSettingEnabled());
    CHECK(Dem_UdsReportResult(0xC10101u, TRUE) == E_NOT_OK);
    CHECK(PHYS(0x10u, 0x01u));
    CHECK(Dem_UdsIsDtcSettingEnabled());
    CHECK(!FUNC(0x85u, 0x01u));
    CHECK(PHYS(0x85u, 0x01u) && IS_NRC(0x85u, 0x7Fu));

    CHECK(Dem_UdsReportResult(0xC10101u, TRUE) == E_OK);
    CHECK(PHYS(0x10u, 0x03u));
    CHECK(PHYS(0x14u, 0x12u, 0x34u, 0x56u) && IS_NRC(0x14u, 0x31u));
    CHECK(Dem_UdsCountByStatusMask(0x08u) == 2u);
    CHECK(PHYS(0x14u, 0xC1u, 0x01u, 0x01u) && (g_frame[1] == 0x54u));
    CHECK(Dem_UdsCountByStatusMask(0x08u) == 1u);
    CHECK(PHYS(0x14u, 0xFFu, 0xFFu, 0xFFu) && (g_frame[1] == 0x54u));
    CHECK(Dem_UdsCountByStatusMask(0xFFu) == 0u);
}

static void TestTransport(void)
{
    const uint8 tooLong[8] = { 0x1Fu, 0xFFu, 0x22u, 0xF1u, 0x90u, 0xF1u, 0x90u, 0xF1u };
    const uint8 functional[8] = { 0x10u, 0x14u, 0x22u, 0xF1u, 0x90u, 0xF1u, 0x90u, 0xF1u };
    while (Response()) { }
    UdsCan_HostInject(UDS_CAN_PHYSICAL_REQUEST_ID, tooLong, 8u);
    CHECK(Response() && (g_frame[0] == 0x32u));
    UdsCan_HostInject(UDS_CAN_FUNCTIONAL_REQUEST_ID, functional, 8u);
    CHECK(!Response());
    /* Single Frame that claims more bytes than the frame contains */
    UdsCan_HostInject(UDS_CAN_PHYSICAL_REQUEST_ID, (const uint8[]){ 0x02u, 0x3Eu }, 2u);
    CHECK(!Response());
}

static uint32 Seed(void)
{
    return ((uint32)g_frame[3] << 24u) | ((uint32)g_frame[4] << 16u) | ((uint32)g_frame[5] << 8u) | g_frame[6];
}

static boolean SendKey(uint32 key)
{
    return PHYS(0x27u, 0x02u, (uint8)(key >> 24u), (uint8)(key >> 16u), (uint8)(key >> 8u), (uint8)key);
}

static void TestSecurityAccess(void)
{
    uint32 attempt;
    Uds_StackInit();
    CHECK(PHYS(0x10u, 0x03u));
    CHECK(PHYS(0x27u, 0x01u) && IS_NRC(0x27u, 0x37u));
    Run(UDS_SECURITY_DELAY_MS);
    CHECK(PHYS(0x10u, 0x03u));
    for (attempt = 1u; attempt <= UDS_SECURITY_MAX_ATTEMPTS; ++attempt)
    {
        CHECK(PHYS(0x27u, 0x01u) && (g_frame[1] == 0x67u));
        CHECK(SendKey(Seed()));
        CHECK(IS_NRC(0x27u, (attempt == UDS_SECURITY_MAX_ATTEMPTS) ? 0x36u : 0x35u));
    }
    CHECK(PHYS(0x27u, 0x01u) && IS_NRC(0x27u, 0x37u));

    CHECK(PHYS(0x22u, 0x12u, 0x34u) && IS_NRC(0x22u, 0x33u));
    CHECK(PHYS(0x2Eu, 0x12u, 0x34u, 0x01u, 0x02u) && IS_NRC(0x2Eu, 0x33u));
    Run(UDS_SECURITY_DELAY_MS);
    CHECK(PHYS(0x10u, 0x03u));
    CHECK(PHYS(0x27u, 0x01u));
    CHECK(SendKey(Seed() ^ UDS_DEMO_SECURITY_XOR_KEY) && (g_frame[1] == 0x67u));
    CHECK(PHYS(0x27u, 0x01u) && (Seed() == 0u));
    CHECK(PHYS(0x2Eu, 0x12u, 0x34u, 0x01u) && IS_NRC(0x2Eu, 0x13u));
    CHECK(PHYS(0x2Eu, 0x12u, 0x34u, 0x01u, 0x02u) && (g_frame[1] == 0x6Eu));
}

static void TestSessionTimeoutAndReset(void)
{
    CHECK(PHYS(0x28u, 0x01u, 0x01u) && (g_frame[1] == 0x68u));
    CHECK(!Dcm_AppIsCommunicationEnabled());
    Run(UDS_DCM_S3_MS + 1u);
    CHECK(Dcm_UdsGetSession() == UDS_SESSION_DEFAULT);
    CHECK(Dcm_AppIsCommunicationEnabled());

    CHECK(PHYS(0x10u, 0x03u));
    CHECK(PHYS(0x11u, 0x01u) && (g_frame[1] == 0x51u));
    CHECK(Dcm_AppIsResetRequested());
    Run(50u);
    CHECK(!Dcm_AppIsResetRequested());
    CHECK(Dcm_UdsGetSession() == UDS_SESSION_DEFAULT);
}

int main(void)
{
    Uds_StackInit();
    TestResponseTooLong();
    TestIso14229Responses();
    TestTransport();
    TestSecurityAccess();
    TestSessionTimeoutAndReset();
    printf("UDS regression: %s (%d failures)\n", (g_failures == 0) ? "PASS" : "FAIL", g_failures);
    return (g_failures == 0) ? 0 : 1;
}
