#include <algorithm>
#include <cmath>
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


namespace
{

// A sample as 24-bit, as AudioDecode's Int24 WAV writing does it: scaled by 2^23, rounded, clipped
int32_t ToInt24(float sample)
{
	if (std::isnan(sample))
		return 0;

	float scaled = sample * 8388608.0f;

	if (scaled >= 8388607.0f)
		return 8388607;

	if (scaled <= -8388608.0f)
		return -8388608;

	return (int32_t)std::lrint(scaled);
}

}

WaveWriter::WaveWriter(int sampleRate, size_t recordSeconds)
	: recording(recordSeconds * (size_t)sampleRate * 3)
{
	this->sampleRate = sampleRate;
	this->recordSeconds = recordSeconds;

	ResetRecording();
};

float WaveWriter::GetRecordSeconds()
{
	if (recordIsFull)
		return (float)recordSeconds;

	return ((float)recordPos / (float)(recording.size() / 3)) * recordSeconds;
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
	size_t size = recording.size() / 3;

	for (size_t i = 0; i < numSamples; i++)
	{
		int32_t value = ToInt24(samples[i]);
		uint8_t* bytes = recording.data() + (pos * 3);

		bytes[0] = (uint8_t)value;
		bytes[1] = (uint8_t)(value >> 8);
		bytes[2] = (uint8_t)(value >> 16);

		if (++pos == size)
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
	size_t size = recording.size() / 3;
	bool isFull = recordIsFull;

	std::cout << "AudioFileRecorder saving " << (isFull ? size : pos) << " samples" << std::endl;

	try
	{
		AudioDecode::WavFileWriter writer(path, (uint32_t)sampleRate, 1, AudioDecode::WavSampleFormat::Int24);

		// The buffer is already the file's 24-bit samples. A full recording wrapped around: the oldest samples, from pos
		// to the end, then the start up to pos.
		std::span<const uint8_t> bytes(recording);

		if (isFull)
			writer.WriteRaw(bytes.subspan(pos * 3));

		writer.WriteRaw(bytes.subspan(0, pos * 3));

		writer.Close();
	}
	catch (const std::exception& error)
	{
		std::cout << "AudioFileRecorder save failed: " << error.what() << std::endl;

		return;
	}

	std::cout << "AudioFileRecorder save finished" << std::endl;
}
