#ifndef STD_TYPES_H
#define STD_TYPES_H

#include "Ifx_Types.h"

typedef uint8 Std_ReturnType;

#ifndef E_OK
#define E_OK     ((Std_ReturnType)0U)
#endif
#ifndef E_NOT_OK
#define E_NOT_OK ((Std_ReturnType)1U)
#endif

#ifndef STD_ON
#define STD_ON   1U
#endif
#ifndef STD_OFF
#define STD_OFF  0U
#endif

typedef uint16 PduIdType;

#endif
