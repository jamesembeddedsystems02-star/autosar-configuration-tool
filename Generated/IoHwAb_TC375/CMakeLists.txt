cmake_minimum_required(VERSION 3.16)
project(iohwab_generated C)

add_library(iohwab_generated STATIC
    src/IoHwAb.c
    src/IoHwAb_Cfg.c)
target_include_directories(iohwab_generated PUBLIC include)
set_target_properties(iohwab_generated PROPERTIES C_STANDARD 99 C_STANDARD_REQUIRED YES C_EXTENSIONS NO)

option(IOHWAB_BUILD_HOST_TEST "Build generated host regression" ON)
if(IOHWAB_BUILD_HOST_TEST)
    add_executable(iohwab_host_test
        test/IoHwAb_Mcal_Host.c
        test/test_iohwab.c)
    target_include_directories(iohwab_host_test PRIVATE include test)
    target_link_libraries(iohwab_host_test PRIVATE iohwab_generated)
    if(MSVC)
        target_compile_options(iohwab_generated PRIVATE /W4)
        target_compile_options(iohwab_host_test PRIVATE /W4)
    else()
        target_link_libraries(iohwab_host_test PRIVATE m)
        target_compile_options(iohwab_generated PRIVATE -Wall -Wextra -Wpedantic -Werror)
        target_compile_options(iohwab_host_test PRIVATE -Wall -Wextra -Wpedantic -Werror)
    endif()
endif()
