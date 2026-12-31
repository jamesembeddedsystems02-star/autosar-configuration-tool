#ifndef STD_TYPES_H
#define STD_TYPES_H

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

#ifndef TRUE
#define TRUE ((boolean)1u)
#endif
#ifndef FALSE
#define FALSE ((boolean)0u)
#endif
#define E_OK ((Std_ReturnType)0u)
#define E_NOT_OK ((Std_ReturnType)1u)

#endif
