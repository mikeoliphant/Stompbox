#pragma once

#include <vector>

#include "StompBox.h"
#include "SymDsp/PeakingFilterDsp.h"

class GraphicEqualizer : public StompBox
{
private:
	int fSamplingFreq;

	float volume;
	int numBands;
	std::vector<PeakingFilterDsp> bands;	// SymDsp blocks (stompbox-symdsp/Effects/PeakingFilter.cs)
	std::vector<float> levels;	// The band parameters' values, in dB
	float linearGain;

public:
	GraphicEqualizer(int numBands, float* frequencies, float q);
	virtual ~GraphicEqualizer() {}
	virtual void init(int samplingFreq);
	virtual void instanceConstants(int samplingFreq);
	virtual void instanceClear();
	virtual void compute(int count, FAUSTFLOAT* input, FAUSTFLOAT* output);
};
