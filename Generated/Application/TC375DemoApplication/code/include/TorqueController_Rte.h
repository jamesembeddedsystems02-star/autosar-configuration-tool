/* Generated RTE contract for TorqueController. */
#ifndef TORQUECONTROLLER_RTE_H
#define TORQUECONTROLLER_RTE_H
#include "Rte_Type.h"
Std_ReturnType Rte_Read_VehicleState_R_VehicleSpeed(VehicleSpeed_T *data);
Std_ReturnType Rte_Read_VehicleState_R_IgnitionState(IgnitionState_T *data);
Std_ReturnType Rte_Write_TorqueRequest_P_TorqueRequest(TorqueRequest_T data);
#endif
