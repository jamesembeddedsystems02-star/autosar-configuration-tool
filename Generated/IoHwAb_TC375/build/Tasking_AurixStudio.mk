# Generated AURIX Development Studio/TASKING integration fragment.
# Include this file from the known-good TC375 project and add one completed IoHwAb_Mcal implementation.

IOHWAB_GENERATED_ROOT ?= $(CURDIR)/..
IOHWAB_GENERATED_INC := $(IOHWAB_GENERATED_ROOT)/include
IOHWAB_GENERATED_SRC := \
    $(IOHWAB_GENERATED_ROOT)/src/IoHwAb.c \
    $(IOHWAB_GENERATED_ROOT)/src/IoHwAb_Cfg.c

# Add $(IOHWAB_GENERATED_INC) to the TASKING include search path.
# Add $(IOHWAB_GENERATED_SRC) and the project-specific IoHwAb_Mcal_Tc375_iLLD.c to the build.
# Do not compile test/IoHwAb_Mcal_Host.c into the target ECU image.
