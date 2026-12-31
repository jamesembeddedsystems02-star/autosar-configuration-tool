#ifndef STD_TYPES_H
#define STD_TYPES_H

/*
 * Minimal AUTOSAR-like standard types used by the generated UDS example.
 * On AURIX target builds, reuse Infineon iLLD scalar typedefs to avoid
 * duplicate uint8/uint16/uint32/boolean typedefs.
 */
#if defined(UDS_TARGET_AURIX)
#include "Ifx_Types.h"
typedef uint8 Std_ReturnType;
#else
#include <stdint.h>
#include <stddef.h>
#include <stdbool.h>
typedef uint8_t uint8;
typedef uint16_t uint16;
typedef uint32_t uint32;
typedef int8_t sint8;
typedef int16_t sint16;
typedef int32_t sint32;
typedef uint8 Std_ReturnType;
typedef uint8 boolean;
#endif

#ifndef TRUE
#define TRUE ((boolean)1u)
#endif
#ifndef FALSE
#define FALSE ((boolean)0u)
#endif
#ifndef E_OK
#define E_OK ((Std_ReturnType)0u)
#endif
#ifndef E_NOT_OK
#define E_NOT_OK ((Std_ReturnType)1u)
#endif

#endif
