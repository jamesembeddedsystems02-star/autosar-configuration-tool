/* Generated SWC implementation skeleton. USER CODE blocks are preserved on regeneration. */
#include "VehicleStateProvider.h"

void VehicleStateProvider_10ms(void)
{
    VehicleSpeed_T VehicleSpeed_value = (VehicleSpeed_T)0;
    IgnitionState_T IgnitionState_value = (IgnitionState_T)0;
    /* USER CODE BEGIN VehicleStateProvider_10ms */
    /* TODO: implement VehicleStateProvider_10ms. */
    /* USER CODE END VehicleStateProvider_10ms */
    (void)Rte_Write_VehicleState_P_VehicleSpeed(VehicleSpeed_value);
    (void)Rte_Write_VehicleState_P_IgnitionState(IgnitionState_value);
}
