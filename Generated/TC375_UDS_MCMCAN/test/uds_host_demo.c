#include "Uds_Stack.h"
#include "Mcmcan_UdsCan.h"
#include "Uds_Cfg.h"
#include "Dcm_App.h"
#include <stdio.h>
#include <string.h>

static int g_failures = 0;

static void PrintFrame(const char *prefix, uint32 id, const uint8 *data, uint8 len)
{
    uint8 i;
    printf("%s %03lX [%u]", prefix, (unsigned long)id, (unsigned)len);
    for (i = 0u; i < len; ++i) printf(" %02X", data[i]);
    printf("\n");
}

static boolean PopFrame(uint32 *id, uint8 *data, uint8 *len)
{
    boolean ok = UdsCan_HostPopTx(id, data, len);
    if (ok) PrintFrame("TX", *id, data, *len);
    return ok;
}

static void InjectSingleFrame(const uint8 *payload, uint8 payloadLen)
{
    uint8 frame[8] = { UDS_PADDING_BYTE, UDS_PADDING_BYTE, UDS_PADDING_BYTE, UDS_PADDING_BYTE,
                       UDS_PADDING_BYTE, UDS_PADDING_BYTE, UDS_PADDING_BYTE, UDS_PADDING_BYTE };
    frame[0] = payloadLen;
    memcpy(&frame[1], payload, payloadLen);
    PrintFrame("RX", UDS_CAN_PHYSICAL_REQUEST_ID, frame, 8u);
    UdsCan_HostInject(UDS_CAN_PHYSICAL_REQUEST_ID, frame, 8u);
}

static void ExpectByte(const char *name, uint8 actual, uint8 expected)
{
    if (actual != expected)
    {
        printf("FAIL %s: actual=%02X expected=%02X\n", name, actual, expected);
        g_failures++;
    }
}

static void TestSessionControl(void)
{
    uint8 request[] = { 0x10u, 0x03u };
    uint8 frame[8]; uint8 len; uint32 id;
    InjectSingleFrame(request, (uint8)sizeof(request));
    if (!PopFrame(&id, frame, &len)) { printf("FAIL no 0x10 response\n"); g_failures++; return; }
    ExpectByte("0x10 PCI", frame[0], 0x06u);
    ExpectByte("0x10 SID", frame[1], 0x50u);
    ExpectByte("0x10 session", frame[2], 0x03u);
}

static void TestReadVinMultiFrame(void)
{
    uint8 request[] = { 0x22u, 0xF1u, 0x90u };
    uint8 frame[8]; uint8 len; uint32 id;
    uint8 fc[8] = { 0x30u, 0x00u, 0x00u, 0x55u, 0x55u, 0x55u, 0x55u, 0x55u };
    int guard = 50;

    InjectSingleFrame(request, (uint8)sizeof(request));
    if (!PopFrame(&id, frame, &len)) { printf("FAIL no 0x22 first frame\n"); g_failures++; return; }
    ExpectByte("0x22 FF type", (uint8)(frame[0] & 0xF0u), 0x10u);
    ExpectByte("0x22 positive SID", frame[2], 0x62u);

    PrintFrame("RX", UDS_CAN_PHYSICAL_REQUEST_ID, fc, 8u);
    UdsCan_HostInject(UDS_CAN_PHYSICAL_REQUEST_ID, fc, 8u);
    while (guard-- > 0)
    {
        Uds_StackMainFunction1ms();
        while (PopFrame(&id, frame, &len)) { }
    }
}

static void WaitSecurityDelay(void)
{
    uint32 i;
    for (i = 0u; i < UDS_SECURITY_DELAY_MS; ++i) Uds_StackMainFunction1ms();
}

static void TestSecurityAndWriteDid(void)
{
    uint8 seedReq[] = { 0x27u, 0x01u };
    uint8 frame[8]; uint8 len; uint32 id;
    uint32 seed; uint32 key;
    uint8 keyReq[6];
    uint8 writeReq[] = { 0x2Eu, 0x12u, 0x34u, 0x12u, 0x34u };
    uint8 readReq[] = { 0x22u, 0x12u, 0x34u };

    InjectSingleFrame(seedReq, (uint8)sizeof(seedReq));
    if (!PopFrame(&id, frame, &len)) { printf("FAIL no seed response\n"); g_failures++; return; }
    ExpectByte("seed positive SID", frame[1], 0x67u);
    seed = ((uint32)frame[3] << 24u) | ((uint32)frame[4] << 16u) |
           ((uint32)frame[5] << 8u) | frame[6];
    key = seed ^ UDS_DEMO_SECURITY_XOR_KEY;
    keyReq[0] = 0x27u; keyReq[1] = 0x02u;
    keyReq[2] = (uint8)(key >> 24u); keyReq[3] = (uint8)(key >> 16u);
    keyReq[4] = (uint8)(key >> 8u); keyReq[5] = (uint8)key;
    InjectSingleFrame(keyReq, 6u);
    if (!PopFrame(&id, frame, &len)) { printf("FAIL no key response\n"); g_failures++; return; }
    ExpectByte("key positive SID", frame[1], 0x67u);

    InjectSingleFrame(writeReq, (uint8)sizeof(writeReq));
    if (!PopFrame(&id, frame, &len)) { printf("FAIL no write response\n"); g_failures++; return; }
    ExpectByte("write positive SID", frame[1], 0x6Eu);

    InjectSingleFrame(readReq, (uint8)sizeof(readReq));
    if (!PopFrame(&id, frame, &len)) { printf("FAIL no read response\n"); g_failures++; return; }
    ExpectByte("read status SID", frame[1], 0x62u);
    ExpectByte("read status data0", frame[4], 0x12u);
    ExpectByte("read status data1", frame[5], 0x34u);
}

static void TestDtcInformation(void)
{
    uint8 request[] = { 0x19u, 0x0Au };
    uint8 frame[8]; uint8 len; uint32 id;
    InjectSingleFrame(request, (uint8)sizeof(request));
    if (!PopFrame(&id, frame, &len)) { printf("FAIL no DTC response\n"); g_failures++; return; }
    ExpectByte("DTC positive SID", frame[2], 0x59u); /* response is multi-frame */
}

int main(void)
{
    printf("TC375 UDS/MCMCAN generated-project host smoke test\n");
    Uds_StackInit();
    TestSessionControl();
    TestReadVinMultiFrame();
    WaitSecurityDelay();
    TestSessionControl();
    TestSecurityAndWriteDid();
    TestDtcInformation();
    printf("Result: %s (%d failure%s)\n", g_failures == 0 ? "PASS" : "FAIL", g_failures, g_failures == 1 ? "" : "s");
    return g_failures == 0 ? 0 : 1;
}
