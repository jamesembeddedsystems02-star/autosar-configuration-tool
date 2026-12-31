# Generated module source/include manifest from Classic Platform *.mod.mk files
# drivers\Fls\fls.mod.mk
obj-$(USE_FLS)-$(CFG_PPC) += Fls_mpc5xxx.o
obj-$(USE_FLS)-$(CFG_TMS570) += Fls_tms570.o
obj-$(USE_FLS)-$(CFG_STM32) += Fls_stm32.o
obj-$(USE_FLS)-$(CFG_JACINTO) += Fls_jacinto.o
obj-$(USE_FLS)-$(CFG_ZYNQ) += Fls_zynq.o
obj-$(USE_FLS)-$(CFG_GNULINUX) += Fls_gnulinux.o
obj-$(USE_FLS) += Fls_Cfg.o
obj-$(USE_FLS) += flash_c55.o
inc-$(USE_FLS) += $(ROOTDIR)/drivers/Fls
vpath-$(USE_FLS) += $(ROOTDIR)/drivers/Fls
vpath-$(USE_FLS) += $(ROOTDIR)/mcal/Fls/src
inc-$(USE_FLS) += $(ROOTDIR)/mcal/Fls/inc
inc-$(USE_FLS) += $(ROOTDIR)/mcal/Fls/src

# drivers\kernel.mod.mk
obj-$(USE_KERNEL) += mpc5xxx_handlers.o
obj-$(USE_KERNEL) += mpc5xxx_handlers_asm.o
obj-$(USE_KERNEL)-$(CFG_MPC5516) += os_mpu_mpc5516.o
obj-$(USE_KERNEL)-$(CFG_MPC5643L) += os_mpu_mpc5643l.o
obj-$(USE_KERNEL)-$(CFG_SPC56XL70) += os_mpu_spc56xl70.o
obj-$(USE_KERNEL)-$(CFG_MPC5744P) += os_mpu_mpc5744p.o
obj-$(USE_KERNEL)-$(CFG_MPC560X) += os_mpu_mpc560x.o
obj-$(USE_KERNEL) += mpc5xxx_callout_stubs.o
obj-$(USE_KERNEL) += arm_cortex_mx_handlers.o
obj-$(USE_KERNEL) += arm_cortex_mx_callout_stubs.o
obj-$(USE_KERNEL)-$(CFG_TMS570) += os_mpu_tms570.o
obj-$(USE_KERNEL)-$(CFG_TMS570) += armv7ar_callout_stubs.o
obj-$(USE_KERNEL)-$(CFG_TRAVEO) += armv7ar_callout_stubs.o
obj-$(USE_KERNEL)-$(CFG_AURIX) += tcxxx_trap_asm.o
obj-$(USE_KERNEL)-$(CFG_AURIX) += tcxxx_trap.o
obj-$(USE_KERNEL)-$(CFG_TC2XX) += os_mpu_tc297.o
obj-$(USE_KERNEL)-$(CFG_TC2XX) += tc2xx_trap_handlers.o
obj-$(USE_KERNEL)-$(CFG_TC2XX) += tc2xx_callout_stubs.o

# Peripherals\IoHwAb\IoHwAb.mod.mk
obj-$(USE_IOHWAB) += IoHwAb_Digital.o
obj-$(USE_IOHWAB) += IoHwAb_Analog.o
obj-$(USE_IOHWAB) += IoHwAb_Pwm.o
vpath-$(USE_IOHWAB) += $(ROOTDIR)/Peripherals/IoHwAb/src
inc-$(USE_IOHWAB) += $(ROOTDIR)/Peripherals/IoHwAb/src
inc-$(USE_IOHWAB) += $(ROOTDIR)/Peripherals/IoHwAb/inc

# safety_security\SafeLib\Crc\Crc.mod.mk
obj-$(USE_CRC) += Crc.o
obj-$(USE_CRC) += Crc_8.o
obj-$(USE_CRC) += Crc_16.o
obj-$(USE_CRC) += Crc_32.o
obj-$(USE_CRC) += Crc_32P4.o
inc-$(USE_CRC) += $(ROOTDIR)/safety_security/SafeLib/Crc/inc
inc-$(USE_CRC) += $(ROOTDIR)/safety_security/SafeLib/Crc/src
vpath-$(USE_CRC) += $(ROOTDIR)/safety_security/SafeLib/Crc/src

# system\Cpl\Cpl.mod.mk
obj-$(USE_CPL) += Cpl_Mac.o
obj-$(USE_CPL) += hmac_sha2.o
obj-$(USE_CPL) += sha2.o
inc-$(USE_CPL) += $(ROOTDIR)/system/Cpl
inc-$(USE_CPL) += $(ROOTDIR)/system/Cpl/src
inc-$(USE_CPL) += $(ROOTDIR)/system/Cpl/crypto
vpath-$(USE_CPL) += $(ROOTDIR)/system/Cpl/src
vpath-$(USE_CPL) += $(ROOTDIR)/system/Cpl/crypto

# system\LinuxOs\LinuxOs.mod.mk
obj-$(USE_LINUXOS) += Os_Cfg.o sys_tick.o os_linos.o linos_logger.o linos_time.o os_main.o os_stubs.o
obj-$(USE_LINUXOS) += pmc_sync_status_common.o pmc_sync_status_reader.o
obj-$(USE_LINUXOS) += os_task_linos.o arch.o LinuxOs_StbM.o
obj-$(USE_LINUXOS) += os_counter_linos.o os_alarm_linos.o os_init_linos.o os_event_linos.o
inc-$(USE_LINUXOS) += $(ROOTDIR)/$(OSAL_ARCH)/gnulinux/gnulinux/kernel
vpath-$(USE_LINUXOS) += $(ROOTDIR)/$(OSAL_ARCH)/gnulinux/gnulinux/kernel
vpath-$(USE_LINUXOS) += $(ROOTDIR)/mcal/Mcu/src
inc-$(USE_LINUXOS) += $(ROOTDIR)/system/LinuxOs/inc
inc-$(USE_LINUXOS) += $(ROOTDIR)/system/LinuxOs/src
inc-$(USE_LINUXOS) += $(ROOTDIR)/system/LinuxOs/pmc_sync_status_reader
inc-$(USE_LINUXOS) += $(ROOTDIR)/system/StbM
inc-$(USE_LINUXOS) += $(ROOTDIR)/system/Os/rtos/inc
inc-$(USE_LINUXOS) += $(ROOTDIR)/system/Os/rtos/integration
inc-$(USE_LINUXOS) += $(ROOTDIR)/system/Os/rtos/src
vpath-$(USE_LINUXOS) += $(ROOTDIR)/system/LinuxOs/src
vpath-$(USE_LINUXOS) += $(ROOTDIR)/system/LinuxOs/pmc_sync_status_reader
obj-$(USE_LINUXOS) += Mcu_gnulinux.o
    obj-$(USE_LINUXOS_DB) += database.o

