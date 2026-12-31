cmake_minimum_required(VERSION 3.16)
project(GeneratedAutosarApplication C)
set(CMAKE_C_STANDARD 99)
include_directories(include)
file(GLOB APP_SRC src/*.c)
add_library(autosar_application STATIC ${APP_SRC})
# Simulation only: file(GLOB RTE_STUBS simulation/*.c) and add them to a separate test target.
