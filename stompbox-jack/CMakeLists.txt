if (CMAKE_SYSTEM_NAME STREQUAL "Windows")
	find_library(JACK_LIB
		NAMES libjack64.lib
		PATHS C:/Program\ Files/JACK2/lib)
else()
	find_library(JACK_LIB libjack.so)
	link_libraries(stdc++fs)
endif()

if(JACK_LIB)
	message("Jack library found - stombox-jack will be built")

	add_custom_target(copy_binaries ALL
		${CMAKE_COMMAND} -E copy "$<TARGET_FILE:stompbox-jack>" ./
		DEPENDS stompbox-jack
	)

	add_executable(stompbox-jack stompbox-jack.cpp)
	
	set(THREADS_PREFER_PTHREAD_FLAG ON)
	find_package(Threads REQUIRED)
	target_link_libraries(stompbox-jack PRIVATE Threads::Threads)

	# Should remove all of these - PluginProcessor.h pulls them in
	include_directories(stompbox-jack ${STOMPBOX_DEPS_PATH}/eigen)
	include_directories(stompbox-jack ${STOMPBOX_DEPS_PATH}/NeuralAmpModelerCore/NAM)
	include_directories(stompbox-jack ${STOMPBOX_DEPS_PATH}/json)
	include_directories(stompbox-jack ${STOMPBOX_DEPS_PATH}/denormal)
	include_directories(stompbox-jack ../stompbox-stomps)

	target_link_libraries(stompbox-jack PUBLIC ${JACK_LIB} PRIVATE stompbox-core stompbox-stomps NeuralAudio AudioDsp)

	target_compile_features(stompbox-jack PUBLIC cxx_std_17)

	set_target_properties(stompbox-jack
		PROPERTIES
		CXX_VISIBILITY_PRESET hidden
		INTERPROCEDURAL_OPTIMIZATION TRUE
		PREFIX ""
	)

	if (CMAKE_SYSTEM_NAME STREQUAL "Windows")
		include_directories(stompbox-jack C:/Program\ Files/JACK2/include)
	endif()

	if (MSVC)
		target_compile_options(stompbox-jack PRIVATE
			"$<$<CONFIG:DEBUG>:/W4>"
			"$<$<CONFIG:RELEASE>:/O2>"
		)
	else()
		target_compile_options(stompbox-jack PRIVATE
			-Wall -Wextra -Wpedantic -Wshadow -Wstrict-aliasing
			-Wunreachable-code -Wdouble-promotion -Weffc++ -Wconversion
			-Wsign-conversion
			"$<$<CONFIG:DEBUG>:-Og;-ggdb;-Werror>"
			"$<$<CONFIG:RELEASE>:-Ofast>"
		)
	endif()
else()
        message("Jack library not found - stombox-jack will not be built")
endif()
