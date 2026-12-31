/* OS task-to-runnable integration skeleton generated from application mappings. */
#include "Application_TaskDispatch.h"
#include "VehicleStateProvider.h"
#include "TorqueController.h"
#include "DiagnosticManager.h"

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
