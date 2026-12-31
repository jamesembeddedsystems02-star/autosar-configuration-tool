AUTOSAR Configurator - Classic Platform generated overlay
========================================================

Board: tc375_mcal_adapter
Integrated source: C:\Users\JAMES\Downloads\Autosar-Configurator-TC375-AURIX-Studio-BuildReady\Autosar-Configurator-TC375-LiteKit-MCAL-CAN123\Projects\classic-platform-master
Selected module tokens: ADC CAN CPL CRC DIO FLS GPT IOHWAB KERNEL MCU PORT SPI WDG
Configuration files emitted: 5
Files patched from ECUC: 0
Simple macros patched: 0

Folders/files:
  config/                  Baseline Classic Platform config files with recognized simple #defines regenerated from ECUC.
  ecuc_generated/          Traceable ECUC bridge headers for selected mapped modules.
  build_config.generated.mk Module selection snippet for an application build_config.mk.
  module_sources.generated.mk Source/include statements extracted from the selected module *.mod.mk files.
  report/ClassicPlatformGeneration.csv Detailed patch/copy report.

The integrated Classic Platform project is an Arctic Core-derived AUTOSAR 3.x-era implementation. It does not contain ARXML configuration inputs. This adapter therefore performs a controlled bridge: simple preprocessor configuration is round-tripped to ECUC where names match, while complex C structures remain baseline code until module-specific generators are implemented.

The original Projects/classic-platform-master tree is never overwritten by generation.
