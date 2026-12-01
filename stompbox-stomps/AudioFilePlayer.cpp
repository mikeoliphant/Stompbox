#include "AudioFilePlayer.h"

AudioFilePlayer::AudioFilePlayer(const FileType& fileType) :
	fileLoader(fileType)
{
	Name = "AudioFilePlayer";

	auto& fileParam = AddParameter();
	fileParam.Name = "File";
	fileParam.SourceVariable = &fileIndex;
	fileType.BindParameter(fileParam);

	auto& levelParam = AddParameter();
	levelParam.Name = "Level";
	levelParam.SourceVariable = &level;
	levelParam.MaxValue = 1.5;
	levelParam.DefaultValue = level;

	auto& playingParam = AddParameter();
	playingParam.Name = "Playing";
	playingParam.ParameterType = PARAMETER_TYPE_BOOL;
	playingParam.SourceVariable = &playing;
	playingParam.DefaultValue = playing;
	playingParam.SuppressSave = true;

	auto& positionParam = AddParameter();
	positionParam.Name = "Position";
	positionParam.SourceVariable = &position;
	positionParam.DefaultValue = position;
	positionParam.SuppressSave = true;
}

void AudioFilePlayer::SetParameterValue(StompBoxParameter& param, float value)
{
	StompBox::SetParameterValue(param, value);

	if (param.Name == "File")
	{
		fileLoader.LoadIndex((int)fileIndex);
	}
	else if (param.Name == "Position")
	{
		// Applied by the audio thread, which owns the current file
		needSeek = true;
	}
}

void AudioFilePlayer::HandleCommand(const std::vector<std::string>& commandWords)
{
	if (commandWords.size() > 2)
	{
		if (commandWords[2] == "ArmRecord")
		{
			if (playing == 1)
			{
				recordArmed = true;
				haveRecording = false;
				recording = false;

				fprintf(stderr, "AudioFilePlayer record armed\n");
			}
		}
	}
}

void AudioFilePlayer::init(int newSamplingFreq)
{
	StompBox::init(newSamplingFreq);

	if (fileLoader.SetSampleRate((uint32_t)newSamplingFreq))
		fileLoader.Reload();
}

void AudioFilePlayer::compute(int count, float* input, float* output)
{
	PlayerFile* file = fileLoader.GetCurrentData();

	if (file != currentFile)
	{
		currentFile = file;

		recordArmed = false;
		recording = false;
		haveRecording = false;
		readPosition = 0;
	}

	if (needSeek.exchange(false) && (file != nullptr))
	{
		readPosition = std::min((size_t)(file->Reader.NumSamples * std::clamp(position, 0.0f, 1.0f)), file->Reader.NumSamples);
	}

	if ((playing != 1) || (file == nullptr))
	{
		for (int i = 0; i < count; i++)
		{
			output[i] = input[i];
		}

		return;
	}

	size_t numSamples = file->Reader.NumSamples;
	float* waveData = file->Reader.GetWaveData();	// Mono: WaveChannels::Average
	float* recordBuffer = file->RecordBuffer;

	float linearLevel = (float)(pow(10, level) - 1) / 9;

	size_t leftToRead = count;
	size_t outputPos = 0;

	float* recordInput = input;

	while (leftToRead > 0)
	{
		size_t toRead = std::min(leftToRead, numSamples - readPosition);

		if (recording)
		{
			memcpy(recordBuffer + readPosition, recordInput, toRead * sizeof(float));

			recordInput += toRead;
		}

		for (size_t i = 0; i < toRead; i++)
		{
			output[outputPos] = input[outputPos] + (waveData[readPosition + i] * linearLevel);

			if (haveRecording)
			{
				output[outputPos] += recordBuffer[readPosition + i];
			}

			outputPos++;
		}

		leftToRead -= toRead;
		readPosition += toRead;

		if (leftToRead > 0)
		{
			// Wrap back to beginning of file

			readPosition = 0;

			if (recording)
			{
				// If we are recording, stop

				recordArmed = recording = false;
				haveRecording = true;

				fprintf(stderr, "AudioFilePlayer record finished\n");
			}
			else
			{
				// If recording is armed, turn it on when the file loops around
				if (recordArmed)
				{
					recording = true;

					fprintf(stderr, "AudioFilePlayer record started\n");
				}
			}
		}
	}
}
