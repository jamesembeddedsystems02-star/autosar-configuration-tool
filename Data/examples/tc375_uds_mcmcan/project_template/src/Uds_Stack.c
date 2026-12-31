#include "Uds_Stack.h"
#include "CanIf_Uds.h"
#include "CanTp_Uds.h"
#include "Dcm_Uds.h"

void Uds_StackInit(void)
{
    CanTp_UdsInit();
    Dcm_UdsInit();
    CanIf_UdsInit();
}

void Uds_StackMainFunction1ms(void)
{
    CanIf_UdsMainFunction();
    CanTp_UdsMainFunction1ms();
    Dcm_UdsMainFunction1ms();
}
