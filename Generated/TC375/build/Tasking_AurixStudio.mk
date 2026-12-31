# Generated TC375 TASKING/AURIX Development Studio integration variables
TC375_ILLD_ROOT ?= External/Infineon/iLLD
TC375_MCAL_ROOT ?= External/Infineon/MC-ISAR
TC375_GENERATED_INC := $(CURDIR)/../include
TC375_GENERATED_SRC := $(CURDIR)/../src
TC375_AUTOSAR_MODULES := Mcu Port Dio Can

# Add the exact iLLD/MC-ISAR include/source paths from your installed Infineon package here.
# The configurator deliberately does not guess proprietary library locations or source file lists.
