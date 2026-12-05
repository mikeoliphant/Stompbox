#pragma once

#include <vector>
#include <string>

#include "StompBox.h"
#include "PitchShifter.h"

// Polyphonic pitch shift stomp (mono): the PitchShifter engine behind the usual StompBox parameters
class PitchShift : public StompBox
{
private:
	PitchShifter shifter;

	float shift = 0;
	float fine = 0;
	float window = (float)PitchShifter::DEFAULT_WINDOW;

	std::vector<std::string> windowValues;

	void UpdateShifter();

public:
	PitchShift();
	virtual ~PitchShift() {}
	virtual void init(int samplingFreq);
	virtual void compute(int count, float* input, float* output);
};
