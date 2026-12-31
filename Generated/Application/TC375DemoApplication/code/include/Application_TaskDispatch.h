#ifndef APPLICATION_TASK_DISPATCH_H
#define APPLICATION_TASK_DISPATCH_H

/* Call once at startup, before the tasks run. */
void App_InitRunnables(void);

/* Activate this task with exactly this period. */
#define APPTASK_TASK_10MS_PERIOD_US 10000UL
void AppTask_Task_10ms(void);

/* Activate this task with exactly this period. */
#define APPTASK_TASK_10MS_CORE1_PERIOD_US 10000UL
void AppTask_Task_10ms_Core1(void);

void AppTask_Task_Diag(void);

#endif
