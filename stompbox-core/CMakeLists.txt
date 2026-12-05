file(GLOB_RECURSE SOURCES *.cpp *.c *.h)

add_library(stompbox-core OBJECT ${SOURCES})

target_compile_features(stompbox-core PUBLIC cxx_std_17)

set_property(TARGET stompbox-core PROPERTY POSITION_INDEPENDENT_CODE ON)

target_include_directories(stompbox-core SYSTEM PUBLIC ${STOMPBOX_DEPS_PATH}/denormal)
target_include_directories(stompbox-core SYSTEM PUBLIC ${STOMPBOX_DEPS_PATH}/dr_libs)

# Resampling (the consumer adds the AudioDsp target: Stompbox's root CMakeLists, Bazz's own)
target_link_libraries(stompbox-core PUBLIC AudioDsp)

source_group(TREE ${CMAKE_CURRENT_SOURCE_DIR} FILES ${SOURCES})

