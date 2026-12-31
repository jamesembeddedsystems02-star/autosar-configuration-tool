/* Generated-project compatibility types. Replace with the platform Std_Types.h when integrating an AUTOSAR stack. */
#ifndef STD_TYPES_H
#define STD_TYPES_H

#include <stdint.h>

typedef uint8_t uint8;
typedef uint16_t uint16;
typedef uint32_t uint32;
typedef uint64_t uint64;
typedef int8_t sint8;
typedef int16_t sint16;
typedef int32_t sint32;
typedef uint8 boolean;
typedef uint8 Std_ReturnType;

#ifndef TRUE
#define TRUE 1U
#endif
#ifndef FALSE
#define FALSE 0U
#endif
#ifndef STD_HIGH
#define STD_HIGH 1U
#endif
#ifndef STD_LOW
#define STD_LOW 0U
#endif
#ifndef STD_ON
#define STD_ON 1U
#endif
#ifndef STD_OFF
#define STD_OFF 0U
#endif
#ifndef E_OK
#define E_OK ((Std_ReturnType)0U)
#endif
#ifndef E_NOT_OK
#define E_NOT_OK ((Std_ReturnType)1U)
#endif

typedef struct
{
    uint16 vendorID;
    uint16 moduleID;
    uint8 sw_major_version;
    uint8 sw_minor_version;
    uint8 sw_patch_version;
} Std_VersionInfoType;

#endif /* STD_TYPES_H */
