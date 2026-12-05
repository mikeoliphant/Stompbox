file(GLOB_RECURSE SOURCES *.cpp *.c *.h)

# r8brain uses its own FFT (R8B_PFFFT is 0), so its pffft.cpp is left out: SigDsp brings pffft, and two copies
# clash at link time
set(OTHER_SOURCES "${STOMPBOX_DEPS_PATH}/r8brain-free-src/r8bbase.cpp")

add_library(stompbox-core OBJECT ${SOURCES} ${OTHER_SOURCES})

target_compile_features(stompbox-core PUBLIC cxx_std_17)

set_property(TARGET stompbox-core PROPERTY POSITION_INDEPENDENT_CODE ON)

target_include_directories(stompbox-core SYSTEM PUBLIC ${STOMPBOX_DEPS_PATH}/denormal)
target_include_directories(stompbox-core SYSTEM PUBLIC ${STOMPBOX_DEPS_PATH}/dr_libs)
target_include_directories(stompbox-core SYSTEM PUBLIC ${STOMPBOX_DEPS_PATH}/r8brain-free-src)

source_group(TREE ${CMAKE_CURRENT_SOURCE_DIR} FILES ${SOURCES})

