/* Auto-generated target metadata and vendor-neutral ECUC bridge types. */
#ifndef TC375_MCAL_ADAPTER_H
#define TC375_MCAL_ADAPTER_H
#include <stdint.h>
#define TC375_DEVICE_NAME "TC375"
#define TC375_DERIVATIVE "SAK-TC375TP-96F300W-AA"
#define TC375_CPU_CORES 3U
#define TC375_NOMINAL_CPU_MHZ 300U
typedef struct { const char *containerPath; const char *name; const char *definitionRef; const char *kind; const char *value; } Tc375_EcucEntry;
typedef struct { const char *autosarModule; const char *classicToken; const char *peripheral; const Tc375_EcucEntry *entries; uint32_t entryCount; } Tc375_ModuleDescriptor;
extern const Tc375_ModuleDescriptor Tc375_ModuleTable[];
extern const uint32_t Tc375_ModuleTableCount;
#endif
