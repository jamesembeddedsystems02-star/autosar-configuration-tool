#ifndef TC375_PERIODIC_TX_H
#define TC375_PERIODIC_TX_H

#include "Std_Types.h"

void Tc375_PeriodicTx_Init(void);
void Tc375_PeriodicTx_MainFunction(void);
uint32 Tc375_PeriodicTx_GetSuccessCount(void);
uint32 Tc375_PeriodicTx_GetBusyCount(void);

#endif
