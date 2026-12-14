#include <algorithm>
#include <iostream>
#include <span>
#include <vector>
#include "AudioFile.h"
#include "AudioDecode/Decoder.h"
#include "AudioDecode/WavWriter.h"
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
	: recording(recordSeconds * (size_t)sampleRate)
{
	this->sampleRate = sampleRate;
	this->recordSeconds = recordSeconds;

	ResetRecording();
};

float WaveWriter::GetRecordSeconds()
{
	if (recordIsFull)
		return (float)recordSeconds;

	return ((float)recordPos / (float)recording.size()) * recordSeconds;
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
		recording[pos++] = samples[i];

		if (pos == recording.size())
		{
			recordIsFull = true;

			pos = 0;
		}
	}

	recordPos = pos;
};

void WaveWriter::WriteToFile(const std::filesystem::path& path)
{
	size_t pos = recordPos;
	size_t numSamples = recordIsFull ? recording.size() : pos;

	std::cout << "AudioFileRecorder saving " << numSamples << " samples" << std::endl;

	// A full recording wrapped around: the oldest sample first (the recording is reset after saving)
	if (recordIsFull)
		std::rotate(recording.begin(), recording.begin() + pos, recording.end());

	try
	{
		AudioDecode::WriteWav(path, std::span<const float>(recording.data(), numSamples), (uint32_t)sampleRate, 1,
			AudioDecode::WavSampleFormat::Int24);
	}
	catch (const std::exception& error)
	{
		std::cout << "AudioFileRecorder save failed: " << error.what() << std::endl;

		return;
	}

	std::cout << "AudioFileRecorder save finished" << std::endl;
}
