#pragma once

#include <string>
#include <filesystem>

// The engine's strings (file and preset names, commands, the C API) are UTF-8. A path converts with these, not
// path::string() and path(std::string), which use the ANSI code page on Windows (and throw on characters it lacks).

inline std::string PathToUtf8(const std::filesystem::path& path)
{
	auto utf8 = path.u8string();	// std::u8string in C++20, std::string before

	return std::string(utf8.begin(), utf8.end());
}

inline std::filesystem::path Utf8ToPath(const std::string& utf8)
{
#if defined(__cpp_char8_t)
	return std::filesystem::path(std::u8string(utf8.begin(), utf8.end()));
#else
	return std::filesystem::u8path(utf8);
#endif
}
