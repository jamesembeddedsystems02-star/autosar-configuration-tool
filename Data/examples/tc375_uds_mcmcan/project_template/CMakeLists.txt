cmake_minimum_required(VERSION 3.16)
project(TC375_UDS_MCMCAN_Host C)
set(CMAKE_C_STANDARD 99)
add_library(uds_host STATIC
    src/Mcmcan_UdsCan_Host.c
    src/CanIf_Uds.c
    src/CanTp_Uds.c
    src/PduR_Uds.c
    src/Dcm_Uds.c
    src/Dcm_App.c
    src/Dem_Uds.c
    src/Uds_Stack.c)
target_compile_definitions(uds_host PUBLIC UDS_HOST_SIM=1)
target_include_directories(uds_host PUBLIC include)
if (CMAKE_C_COMPILER_ID MATCHES "GNU|Clang")
    target_compile_options(uds_host PUBLIC -Wall -Wextra -Wpedantic)
endif()

enable_testing()
foreach(test uds_host_demo uds_regression)
    add_executable(${test} test/${test}.c)
    target_link_libraries(${test} PRIVATE uds_host)
    add_test(NAME ${test} COMMAND ${test})
endforeach()
