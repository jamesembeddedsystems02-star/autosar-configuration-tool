# Adaptive AUTOSAR Studio — V2.3.0

This package adds an independent Adaptive AUTOSAR design and generation workflow while preserving the existing TC375 Classic AUTOSAR workflow.

## Dedicated Adaptive window

Open `Script → Adaptive → Studio → OpenAdaptiveAutosarStudio`. The existing executable loads this window dynamically, so no rebuild is required. A compiled first-class `Adaptive AUTOSAR` main-menu entry is also included in the source for rebuilt releases.

The separate window contains:

- Full Adaptive Platform functional-cluster tree
- Adaptive Software Component editor
- Service interface and service-instance editors
- Executable/process and machine deployment models
- Property editor for module enablement and implementation mapping
- Platform architecture view
- Validation, save, and generation workflow
- Hierarchical module → submodule → parameter editor
- Parameter metadata: data type, required flag, allowed values, minimum, maximum and description
- In-window generator selector for complete C++17 applications, ara::com skeletons, proxies, configuration headers or manifests

## Configuration catalog

`Data/adaptive/AdaptiveModuleCatalog.xml` contains the editable, vendor-neutral configuration model. The window persists parameter values directly to this catalog and validates required values, enumerations and numeric limits.

Covered configuration groups include Core, POSIX resources, ara::com, SOME/IP and SD, DDS, Execution Management, deterministic execution, State Management, ara::log, ara::diag and DoIP, PHM, Time Synchronization, ara::crypto, IAM, Persistency, UCM, Network Management, configuration datasets, deployment manifests and Adaptive Software Components.

## New menu workflows

1. `Script → Adaptive → Project → AdaptiveProjectEditor`
2. `Script → Adaptive → Model → AddServiceElement`
3. `Script → Adaptive → Validate → ValidateAdaptiveProject`
4. `Script → Generate → Adaptive → GenerateAdaptiveArtifacts`
5. `Script → Adaptive → Studio → OpenAdaptiveAutosarStudio`

## Supported model

- Adaptive project, AUTOSAR release, namespace, POSIX target and machine
- Service interfaces with methods, events and fields
- SOME/IP service, instance, method, event and event-group identifiers
- Provided/required service instances and UDP/TCP endpoint configuration
- Executables, processes, startup/restart policy and termination timeout
- Machine, execution and service-instance manifests
- AUTOSAR XML exchange output
- C++17 skeleton/proxy contracts and lifecycle application scaffold
- CMake host smoke build
- Dedicated Adaptive Software Component model (`AdaptiveApplicationSwComponentType`)
- Core, Communication, Execution, State, Diagnostics, PHM, Time Sync, Crypto, IAM, Persistency, UCM, Network Management, Log/Trace and deployment modules

## Platform boundary

The AURIX TC375 project remains a Classic AUTOSAR target. Adaptive output is generated under `Generated/AdaptivePlatform` for a Linux/POSIX HPC target. Communication between a TC375 Classic ECU and an Adaptive ECU can be integrated with SOME/IP through the existing Classic `Eth`, `TcpIp`, `SoAd`, `Sd`, and `SomeIpTp` configuration modules.

The generator is implementation-agnostic. Production deployment requires mapping its contracts and manifests to the exact generated APIs and manifest schema of a licensed Adaptive AUTOSAR stack such as EB corbos AdaptiveCore, Vector MICROSAR Adaptive, ETAS RTA-VRTE, or another conforming implementation.

## Quick start

Run the application, edit the bundled demo model, validate it, and generate artifacts. The result contains a portable C++17 smoke-build project plus integration guidance.
