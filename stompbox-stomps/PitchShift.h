#pragma once

#include <vector>
#include <string>

#include "StompBox.h"
#include "AudioDsp/PitchShifter.h"

// Polyphonic pitch shift stomp (mono): the PitchShifter engine behind the usual StompBox parameters
class PitchShift : public StompBox
{
private:
	using Shifter = AudioDsp::PitchShifter<float>;

	Shifter shifter;

	float shift = 0;
	float fine = 0;
	float window = (float)Shifter::DEFAULT_WINDOW;

	std::vector<std::string> windowValues;

	void UpdateShifter();

public:
	PitchShift();
	virtual ~PitchShift() {}
	virtual void init(int samplingFreq);
	virtual void compute(int count, float* input, float* output);
};
