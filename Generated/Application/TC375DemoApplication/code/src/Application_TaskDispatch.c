/* OS task-to-runnable integration skeleton generated from application mappings. */
#include "Application_TaskDispatch.h"
#include "Rte_Type.h"
#include "VehicleStateProvider.h"
#include "TorqueController.h"
#include "DiagnosticManager.h"

/* Activated by the RTE, not dispatched here: Diagnostic_ReadData (OperationInvoked) */

void App_InitRunnables(void)
{
}

void AppTask_Task_10ms(void)
{
    VehicleStateProvider_10ms();
}

void AppTask_Task_10ms_Core1(void)
{
    TorqueController_10ms();
}

void AppTask_Task_Diag(void)
{
    /* No timing/background runnable mapped. */
}
