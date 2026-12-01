#pragma once

#include <math.h>
#include <algorithm>
#include <atomic>
#include <sys/stat.h>
#include <fstream>
#include <filesystem>
#include <limits.h>

#include "StompBox.h"
#include "AudioFile.h"
#include "FileType.h"

// A loaded file: its samples (mono) and a buffer as long, for recording over it
struct PlayerFile
{
	WaveReader Reader;
	float* RecordBuffer;

	PlayerFile(const std::filesystem::path& path, uint32_t sampleRate) :
		Reader(path.string(), sampleRate, WaveChannels::Average),
		RecordBuffer(new float[Reader.NumSamples]())
	{
	}

	~PlayerFile()
	{
		delete[] RecordBuffer;
	}
};

// Loads on the thread setting the parameter; the audio thread only takes the result (FileLoader)
class PlayerFileLoader : public FileLoader<PlayerFile>
{
private:
	uint32_t sampleRate = 0;

protected:
	PlayerFile* LoadFromFile(const std::filesystem::path& loadPath) override
	{
		// Not before the sample rate is known: init loads it again
		if (sampleRate == 0)
			return nullptr;

		PlayerFile* file = new PlayerFile(loadPath, sampleRate);

		if (file->Reader.NumSamples == 0)
		{
			delete file;

			return nullptr;
		}

		return file;
	}

public:
	PlayerFileLoader(const FileType& fileType) :
		FileLoader<PlayerFile>(fileType)
	{
	}

	// True if the rate changed
	bool SetSampleRate(uint32_t newSampleRate)
	{
		if (newSampleRate == sampleRate)
			return false;

		sampleRate = newSampleRate;

		return true;
	}
};

class AudioFilePlayer : public StompBox
{
private:
	float fileIndex = -1;
	float level = 0.5;
	float playing = 0;
	float position = 0;
	PlayerFileLoader fileLoader;
	PlayerFile* currentFile = nullptr;	// The audio thread's
	std::atomic<bool> needSeek = false;
	bool recordArmed = false;
	bool recording = false;
	bool haveRecording = false;
	size_t readPosition = 0;

public:
	AudioFilePlayer(const FileType& fileType);
	~AudioFilePlayer() {}
	void SetParameterValue(StompBoxParameter& parameter, float value) override;
	void HandleCommand(const std::vector<std::string>& commandWords) override;

	virtual void init(int samplingFreq) override;
	virtual void compute(int count, float* input, float* output) override;
};
