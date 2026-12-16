#include "AudioFilePlayer.h"

// The level knobs' taper: 0 is silent, 1 unity, 1.5 (their maximum) 3.4x
static float LevelToGain(float level)
{
	return (float)(pow(10, level) - 1) / 9;
}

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

	auto& recordStateParam = AddParameter();
	recordStateParam.Name = "RecordState";
	recordStateParam.ParameterType = PARAMETER_TYPE_INT;
	recordStateParam.SourceVariable = &recordState;
	recordStateParam.MinValue = RECORD_STATE_IDLE;
	recordStateParam.MaxValue = RECORD_STATE_RECORDING;
	recordStateParam.DefaultValue = RECORD_STATE_IDLE;
	recordStateParam.IsOutput = true;
	recordStateParam.SuppressSave = true;

	auto& recordLevelParam = AddParameter();
	recordLevelParam.Name = "RecLevel";
	recordLevelParam.SourceVariable = &recordLevel;
	recordLevelParam.MaxValue = 1.5;
	recordLevelParam.DefaultValue = recordLevel;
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
	else if (param.Name == "Playing")
	{
		// Stopping drops an armed or unfinished recording (the audio thread does it when it next runs)
		if (playing != 1)
			needRecordStop = true;
	}
}

void AudioFilePlayer::HandleCommand(const std::vector<std::string>& commandWords)
{
	if (commandWords.size() > 2)
	{
		// "Record" arms recording, or cancels it if it's armed or recording ("ArmRecord" is the older clients' name)
		if ((commandWords[2] == "Record") || (commandWords[2] == "ArmRecord"))
		{
			if (playing == 1)
				needRecordToggle = true;
		}
	}
}

// Back to idle: a recording cut short has written over part of the last one, so neither is kept
void AudioFilePlayer::StopRecord()
{
	if (recordState == RECORD_STATE_RECORDING)
		haveRecording = false;

	recordState = RECORD_STATE_IDLE;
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

		recordState = RECORD_STATE_IDLE;
		haveRecording = false;
		readPosition = 0;
	}

	if (needRecordStop.exchange(false))
	{
		needRecordToggle = false;

		StopRecord();
	}

	if (needRecordToggle.exchange(false) && (file != nullptr))
	{
		if (recordState == RECORD_STATE_IDLE)
		{
			recordState = RECORD_STATE_ARMED;

			fprintf(stderr, "AudioFilePlayer record armed\n");
		}
		else
		{
			StopRecord();

			fprintf(stderr, "AudioFilePlayer record cancelled\n");
		}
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
	float* waveData = file->Reader.GetSamples();	// Mono: AudioFileChannels::Average
	float* recordBuffer = file->RecordBuffer;

	float fileGain = LevelToGain(level);
	float recordGain = LevelToGain(recordLevel);

	size_t leftToRead = count;
	size_t outputPos = 0;

	while (leftToRead > 0)
	{
		size_t toRead = std::min(leftToRead, numSamples - readPosition);

		if (recordState == RECORD_STATE_RECORDING)
		{
			memcpy(recordBuffer + readPosition, input + outputPos, toRead * sizeof(float));
		}

		for (size_t i = 0; i < toRead; i++)
		{
			output[outputPos] = input[outputPos] + (waveData[readPosition + i] * fileGain);

			if (haveRecording)
			{
				output[outputPos] += recordBuffer[readPosition + i] * recordGain;
			}

			outputPos++;
		}

		leftToRead -= toRead;
		readPosition += toRead;

		if (leftToRead > 0)
		{
			// Wrap back to beginning of file

			readPosition = 0;

			if (recordState == RECORD_STATE_RECORDING)
			{
				// One pass recorded: play it from now on

				recordState = RECORD_STATE_IDLE;
				haveRecording = true;

				fprintf(stderr, "AudioFilePlayer record finished\n");
			}
			else if (recordState == RECORD_STATE_ARMED)
			{
				// Armed: record this pass, over the last recording (which stops playing now)

				recordState = RECORD_STATE_RECORDING;
				haveRecording = false;

				fprintf(stderr, "AudioFilePlayer record started\n");
			}
		}
	}
}
