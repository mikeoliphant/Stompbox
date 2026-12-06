#include <iostream>
#include <vector>
#include "AudioFile.h"
#include "AudioDecode/Decoder.h"
#include "AudioDsp/Resampler.h"

AudioFileReader::AudioFileReader(const std::filesystem::path& path, const uint32_t desiredSampleRate, const AudioFileChannels channelMode)
{
	AudioDecode::DecodedAudio audio;

	try
	{
		audio = AudioDecode::DecodeFile(path);
	}
	catch (const AudioDecode::DecodeError& error)
	{
		// Left empty (NumSamples 0); the message names the file
		std::cout << error.what() << std::endl;

		return;
	}

	size_t channels = audio.NumChannels;
	uint32_t sampleRate = audio.SampleRate;
	size_t numFrames = audio.GetNumFrames();
	float* fileData = audio.Samples.data();

	if ((numFrames == 0) || (channels == 0))
		return;

	if ((channelMode != AudioFileChannels::All) && (channels > 1))
	{
		// Mono in place: frame i is written at i, read from i * channels or later

		for (size_t frame = 0; frame < numFrames; frame++)
		{
			if (channelMode == AudioFileChannels::First)
			{
				fileData[frame] = fileData[frame * channels];
			}
			else
			{
				float sum = 0;

				for (size_t channel = 0; channel < channels; channel++)
					sum += fileData[(frame * channels) + channel];

				fileData[frame] = sum / channels;
			}
		}

		channels = 1;

		audio.Samples.resize(numFrames);
	}

	NumChannels = channels;

	if (sampleRate == desiredSampleRate)
	{
		samples = std::move(audio.Samples);

		NumSamples = numFrames;
		SampleRate = sampleRate;
	}
	else
	{
		// The data is interleaved: resample each channel on its own

		size_t resampledFrames = AudioDsp::GetResampledLength(numFrames, sampleRate, desiredSampleRate);
		std::vector<float> channelIn(numFrames);

		samples.resize(resampledFrames * channels);

		for (size_t channel = 0; channel < channels; channel++)
		{
			for (size_t frame = 0; frame < numFrames; frame++)
				channelIn[frame] = fileData[(frame * channels) + channel];

			std::vector<float> channelOut = AudioDsp::Resample<float>(channelIn, sampleRate, desiredSampleRate);

			for (size_t frame = 0; frame < resampledFrames; frame++)
				samples[(frame * channels) + channel] = channelOut[frame];
		}

		NumSamples = resampledFrames;
		SampleRate = desiredSampleRate;
	}
};


WaveWriter::WaveWriter(int sampleRate, size_t recordSeconds)
{
	this->sampleRate = sampleRate;
	this->recordSeconds = recordSeconds;

	waveDataSize = (size_t)(recordSeconds * sampleRate * 3);

	waveData = new char[waveDataSize];

	ResetRecording();
};

WaveWriter::~WaveWriter()
{
	delete[] waveData;
}

float WaveWriter::GetRecordSeconds()
{
	if (recordIsFull)
		return (float)recordSeconds;

	return ((float)recordPos / (float)waveDataSize) * recordSeconds;
}

void WaveWriter::ResetRecording()
{
	needReset = true;
}

void WaveWriter::AddSamples(float* samples, size_t numSamples)
{
	if (needReset)
	{
		recordPos = 0;
		recordIsFull = false;

		needReset = false;
	}

	size_t pos = recordPos;	// Make a copy in case recordPos gets changed while we're writing

	for (size_t i = 0; i < numSamples; i++)
	{
		int32_t intSample = (int32_t)(samples[i] * INT32_MAX);

		waveData[pos++] = ((intSample >> 8) & 0xff);
		waveData[pos++] = ((intSample >> 16) & 0xff);
		waveData[pos++] = ((intSample >> 24) & 0xff);

		if (pos == waveDataSize)
		{
			recordIsFull = true;

			pos = 0;
		}
	}

	recordPos = pos;
};

void WaveWriter::WriteToFile(const std::filesystem::path& path)
{
	WaveHeader waveHeader;

	size_t recordDataSize;

	if (recordIsFull)
		recordDataSize = waveDataSize;
	else
	{
		recordDataSize = recordPos;
	}

	std::cout << "AudioFileRecorder saving " << recordDataSize << " bytes" << std::endl;

	memcpy((char*)waveHeader.fmt, "fmt ", 4);
	waveHeader.Subchunk1Size = 16;
	waveHeader.AudioFormat = 1;
	waveHeader.NumOfChan = 1;
	waveHeader.SamplesPerSec = sampleRate;
	waveHeader.blockAlign = 3;
	waveHeader.bytesPerSec = sampleRate * waveHeader.blockAlign;
	waveHeader.bitsPerSample = 3 * 8;


	memcpy((char*)waveHeader.RIFF, "RIFF", 4);
	memcpy((char*)waveHeader.WAVE, "WAVE", 4);

	waveHeader.ChunkSize = (uint32_t)(36 + recordDataSize);

	std::ofstream waveFile;

	waveFile.open(path, std::ios::trunc | std::ios::binary);

	waveFile.write((char*)&waveHeader, sizeof(waveHeader));

	waveFile.write("data", 4);
	waveFile.write((char*)&recordDataSize, 4);

	if (recordIsFull)
	{
		waveFile.write(waveData + recordPos, (std::streamsize)waveDataSize - recordPos);
	}

	waveFile.write(waveData, recordPos);

	waveFile.close();

	std::cout << "AudioFileRecorder save finished" << std::endl;
}
