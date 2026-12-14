#pragma once

#include <limits.h>
#include <string.h>
#include <string>
#include <fstream>
#include <filesystem>
#include <vector>
#include <stdint.h>

enum class AudioFileChannels
{
	All,		// Keep every channel (interleaved)
	Average,	// Mix down to mono, averaging the channels
	First		// Mono from the first channel
};

// Reads an audio file (any format AudioDecode reads: WAV, Ogg Vorbis, MP3), resampled to desiredSampleRate. A file that can't
// be read leaves NumSamples 0 (and GetSamples() null).
class AudioFileReader
{
public:
	AudioFileReader(const std::filesystem::path& path, uint32_t desiredSampleRate, AudioFileChannels channelMode = AudioFileChannels::All);

	// Interleaved
	float* GetSamples()
	{
		return samples.empty() ? nullptr : samples.data();
	}

	size_t NumChannels = 0;
	uint32_t SampleRate = 0;
	size_t NumSamples = 0;		// Frames

private:
	std::vector<float> samples;
};

// Records mono audio, the last recordSeconds of it, and saves it as a 24-bit WAV file (by AudioDecode)
class WaveWriter
{
public:
	WaveWriter(int sampleRate, size_t recordSeconds);
	float GetRecordSeconds();
	void ResetRecording();
	void AddSamples(float* samples, size_t numSamples);
	void WriteToFile(const std::filesystem::path& path);

private:
	int sampleRate;
	size_t recordSeconds;
	// 24-bit samples (3 bytes each, little-endian) in a ring buffer: once full, the oldest sample is at recordPos
	std::vector<uint8_t> recording;
	size_t recordPos;	// In samples
	bool recordIsFull = false;
	bool needReset = false;
};