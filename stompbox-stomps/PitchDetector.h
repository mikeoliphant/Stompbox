#pragma once

#include "StompBox.h"
#include "AudioDsp/PitchDetector.h"

class PitchDetector : public StompBox
{
private:
	AudioDsp::PitchDetector<float> detector;
	int bufferSize;
	int bufferSizeTimesTwo;
	float* buffer;
	int bufIndex;
	int samplesSinceDetect = 0;
	float currentPitch = 0;
	int numDetects = 0;
	int numFailures = 0;
	bool noteOn = false;
	int lastNote = 0;
	float muteOutput = 1;
public:
	PitchDetector(int bufferSize);
	~PitchDetector()
	{
		delete[] buffer;
	}

	virtual void init(int samplingFreq);
	virtual void compute(int count, float* input, float* output);

	float GetCurrentPitch();
};
