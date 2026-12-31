cmake_minimum_required(VERSION 3.16)
project(TC375_UDS_MCMCAN_Host C)
set(CMAKE_C_STANDARD 99)
add_executable(uds_host_demo
    src/Mcmcan_UdsCan_Host.c
    src/CanIf_Uds.c
    src/CanTp_Uds.c
    src/PduR_Uds.c
    src/Dcm_Uds.c
    src/Dcm_App.c
    src/Dem_Uds.c
    src/Uds_Stack.c
    test/uds_host_demo.c)
target_compile_definitions(uds_host_demo PRIVATE UDS_HOST_SIM=1)
target_include_directories(uds_host_demo PRIVATE include)
if (CMAKE_C_COMPILER_ID MATCHES "GNU|Clang")
    target_compile_options(uds_host_demo PRIVATE -Wall -Wextra -Wpedantic)
endif()
