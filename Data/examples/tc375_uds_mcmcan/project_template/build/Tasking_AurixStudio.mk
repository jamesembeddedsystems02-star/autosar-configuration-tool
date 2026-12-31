# Add this generated UDS layer to your AURIX Development Studio project.
# The existing MCMCAN/iLLD project remains responsible for startup/linker/iLLD sources.
UDS_INC += $(UDS_ROOT)/include
UDS_SRC += \
  $(UDS_ROOT)/src/Mcmcan_UdsCan_Aurix.c \
  $(UDS_ROOT)/src/CanIf_Uds.c \
  $(UDS_ROOT)/src/CanTp_Uds.c \
  $(UDS_ROOT)/src/PduR_Uds.c \
  $(UDS_ROOT)/src/Dcm_Uds.c \
  $(UDS_ROOT)/src/Dcm_App.c \
  $(UDS_ROOT)/src/Dem_Uds.c \
  $(UDS_ROOT)/src/Uds_Stack.c \
  $(UDS_ROOT)/src/Cpu0_Main_Integration.c

# Target compile define
UDS_DEFINES += UDS_TARGET_AURIX=1
