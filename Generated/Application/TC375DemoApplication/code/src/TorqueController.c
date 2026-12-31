/* Generated SWC implementation skeleton. USER CODE blocks are preserved on regeneration. */
#include "TorqueController.h"

void TorqueController_10ms(void)
{
    VehicleSpeed_T VehicleSpeed_value = (VehicleSpeed_T)0;
    (void)Rte_Read_VehicleState_R_VehicleSpeed(&VehicleSpeed_value);
    TorqueRequest_T TorqueRequest_value = (TorqueRequest_T)0;
    /* USER CODE BEGIN TorqueController_10ms */
    /* TODO: implement TorqueController_10ms. */
    /* USER CODE END TorqueController_10ms */
    (void)Rte_Write_TorqueRequest_P_TorqueRequest(TorqueRequest_value);
}
