add_subdirectory(${STOMPBOX_DEPS_PATH}/NeuralAudio NeuralAudio)

file(GLOB_RECURSE SOURCES CONFIGURE_DEPENDS *.cpp *.c *.h)

set(NA_SOURCES ${STOMPBOX_DEPS_PATH}/NeuralAudio/NeuralAudio/NeuralModel.h)

add_library(stompbox-stomps OBJECT ${SOURCES} ${NA_SOURCES})

target_include_directories(stompbox-stomps SYSTEM PUBLIC ../stompbox-core)
target_include_directories(stompbox-stomps SYSTEM PUBLIC ${STOMPBOX_DEPS_PATH}/NeuralAudio)

target_link_libraries(stompbox-stomps PRIVATE NeuralAudio)
target_link_libraries(stompbox-stomps PUBLIC AudioDsp)

set_property(TARGET stompbox-stomps PROPERTY POSITION_INDEPENDENT_CODE ON)

source_group(TREE ${CMAKE_CURRENT_SOURCE_DIR} FILES ${SOURCES})
source_group(NeuralAudio FILES ${NA_SOURCES})



