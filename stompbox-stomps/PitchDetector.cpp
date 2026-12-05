#include <math.h>
#include <algorithm>
#include "PitchDetector.h"

PitchDetector::PitchDetector(int bufferSize)
{
	this->bufferSize = bufferSize;
	this->bufferSizeTimesTwo = bufferSize * 2;

	Name = "PitchDetector";

	auto& muteParam = AddParameter();
	muteParam.Name = "Mute";
	muteParam.SourceVariable = &muteOutput;
	muteParam.IsAdvanced = true;
	muteParam.ParameterType = PARAMETER_TYPE_BOOL;
	muteParam.MinValue = 0;
	muteParam.MaxValue = 1;
	muteParam.DefaultValue = 1;

	auto& pitchParam = AddParameter();
	pitchParam.Name = "Pitch";
	pitchParam.SourceVariable = &currentPitch;
	pitchParam.IsOutput = true;
	pitchParam.MinValue = 0;
	pitchParam.MaxValue = 10000;
	pitchParam.DefaultValue = currentPitch;

	buffer = new float[bufferSizeTimesTwo]();

	bufIndex = 0;
}

float PitchDetector::GetCurrentPitch()
{
	return (float)currentPitch;
}

void PitchDetector::init(int newSamplingFreq)
{
	StompBox::init(newSamplingFreq);

	detector.Init(newSamplingFreq, (size_t)bufferSize);
}

void PitchDetector::compute(int count, float* input0, float* output0)
{
	for (int i = 0; i < count; i++)
	{
		float val = (float)input0[i];

		buffer[(bufIndex + bufferSize) % bufferSizeTimesTwo] = val;
		buffer[bufIndex++] = val;

		output0[i] = (muteOutput == 1) ? 0 : input0[i];

		if (bufIndex == bufferSize)
		{
			bufIndex = 0;
		}
	}

	int offset = bufIndex - bufferSize;
	
	if (offset < 0)
		offset += bufferSize;

	// Ten detections a second
	samplesSinceDetect += count;

	if (samplesSinceDetect > (samplingFreq / 10))
	{
		currentPitch = detector.DetectPitch(std::span<const float>(buffer + offset, (size_t)bufferSize));

		samplesSinceDetect = 0;
	}

	//if (bufIndex == bufferSize)
	//{
	//	currentPitch = pitchMPM->getPitch(buffer);

		//if (currentPitch > 0)
		//{
		//	float note = (log(currentPitch / 440.0) / log(2) * 12 + 69) + 12;

		//	note = round(note);

		//	if (!noteOn || (lastNote != note))
		//	{
		//		if (noteOn)
		//			MidiCallback(0x80, lastNote, 0);

		//		MidiCallback(0x90, note, 127);

		//		noteOn = true;
		//		lastNote = note;
		//	}
		//}
		//else
		//{
		//	if (noteOn)
		//	{
		//		MidiCallback(0x80, lastNote, 0);

		//		noteOn = false;
		//	}
		//}

		//float pitch = pitchMPM->getPitch(buffer);

		//if (pitch > 0)
		//{
		//	int factor = std::min(10, numDetects);

		//	currentPitch = ((factor * currentPitch) + pitch) / (double)(factor + 1);

		//	numDetects++;
		//}
		//else
		//{
		//	numFailures++;

		//	if (numFailures > 10)
		//	{
		//		numDetects = 0;
		//		currentPitch = -1;
		//	}
		//}

	//	bufIndex = 0;
	//}
}