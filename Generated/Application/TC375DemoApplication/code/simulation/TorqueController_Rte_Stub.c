/* Simulation/link stubs for generated RTE contracts. Do not compile with a real AUTOSAR RTE. */
#include "TorqueController_Rte.h"
Std_ReturnType Rte_Read_VehicleState_R_VehicleSpeed(VehicleSpeed_T *data)
{
    if (data != 0) { *data = 0; }
    return E_OK;
}
Std_ReturnType Rte_Read_VehicleState_R_IgnitionState(IgnitionState_T *data)
{
    if (data != 0) { *data = 0; }
    return E_OK;
}
Std_ReturnType Rte_Write_TorqueRequest_P_TorqueRequest(TorqueRequest_T data)
{
    return E_OK;
}
