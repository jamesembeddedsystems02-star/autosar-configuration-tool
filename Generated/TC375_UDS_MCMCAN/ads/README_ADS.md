# AURIX Development Studio integration

This generated UDS project is designed to be applied to a **working Infineon `MCMCAN_1_KIT_TC375_LK` ADS project** so that the copied project keeps the exact iLLD, startup files, linker script, `.cproject`, `.ads` library metadata and compiler settings that match your installed ADS release.

## One-command preparation

From Windows Command Prompt:

```bat
ads\Prepare_ADS_Project.cmd "C:\path\to\MCMCAN_1_KIT_TC375_LK"
```

The script creates a sibling project named:

```text
TC375_UDS_MCMCAN_ADS
```

It does **not** modify your original MCMCAN example.

## What the script changes

- clones the complete working ADS MCMCAN example
- renames the Eclipse project to `TC375_UDS_MCMCAN_ADS`
- adds `UDS/include` to all compatible managed C configurations
- adds `UDS_TARGET_AURIX=1`
- copies the generated UDS/ISO-TP/DCM/DEM sources
- replaces `Cpu0_Main.c` with a TC375 startup + 1 ms UDS scheduler entry point
- disables the original loopback-only `MCMCAN.c` to avoid unrelated CAN ISRs
- keeps `Cpu1_Main.c`, `Cpu2_Main.c`, `Configurations`, linker files, `.ads`, `.settings` and `Libraries` from your working base project

## Import/build in ADS

1. File -> Import -> General -> Existing Projects into Workspace.
2. Select `TC375_UDS_MCMCAN_ADS`.
3. Select configuration `TriCore Debug (TASKING)`.
4. Project -> Clean.
5. Build Project.
6. Flash the `.elf` with the ADS Flash button.

## CAN hardware

The generated target adapter uses CAN0 Node 0 and the configured pin-map symbols. Confirm the physical transceiver on your board is wired/enabled for those pins. The official `MCMCAN_1_KIT_TC375_LK` example itself is a loopback demonstration, while this UDS project uses the **external CAN bus**.
