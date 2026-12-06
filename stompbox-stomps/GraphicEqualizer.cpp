#include <math.h>
#include <algorithm>

#include "GraphicEqualizer.h"

GraphicEqualizer::GraphicEqualizer(int numBands, float* frequencies, float q)
{
	Name = "EQ";

	this->numBands = numBands;

	volume = 0;

	// Sized once: the band parameters' SourceVariables point into levels.
	bands.resize(numBands);
	levels.resize(numBands, 0.0f);

	for (int band = 0; band < numBands; band++)
	{
		float freq = frequencies[band];

		bands[band].Freq = freq;
		bands[band].Q = q;

		char name[80];

		if (freq < 1000)
		{
			snprintf(name, 80, "%d", (int)freq);
		}
		else
		{
			snprintf(name, 80, "%.1fk", freq / 1000);
		}

		auto& bandParam = AddParameter();

		bandParam.Name = name;
		bandParam.MinValue = -15;
		bandParam.MaxValue = 15;
		bandParam.SourceVariable = &levels[band];
		bandParam.DefaultValue = 0;
		bandParam.DisplayFormat = "{0:0.0}dB";
		bandParam.ParameterType = PARAMETER_TYPE_VSLIDER;
	}

	auto& volumeParam = AddParameter();
	volumeParam.Name = "Vol";
	volumeParam.MinValue = -15;
	volumeParam.MaxValue = 15;
	volumeParam.SourceVariable = &volume;
	volumeParam.DefaultValue = volume;
	volumeParam.ParameterType = PARAMETER_TYPE_VSLIDER;
}

void GraphicEqualizer::init(int samplingFreq)
{
	StompBox::init(samplingFreq);

	linearGain = (float)pow(10.0, (0.05 * volume));

	instanceConstants(samplingFreq);
	instanceClear();
}

void GraphicEqualizer::instanceConstants(int samplingFreq)
{
	fSamplingFreq = samplingFreq;

	for (int band = 0; band < numBands; band++)
	{
		bands[band].Prepare(samplingFreq);
	}
}

void GraphicEqualizer::instanceClear() {
	for (int band = 0; band < numBands; band++)
	{
		bands[band].Reset();
	}
}

void GraphicEqualizer::compute(int count, FAUSTFLOAT* input0, FAUSTFLOAT* output0) {
	for (int band = 0; band < numBands; band++)
	{
		bands[band].Level = levels[band];

		bands[band].Process(input0, input0, count);
	}

	float desiredGain = (float)pow(10.0, (0.05 * volume));

	for (int i = 0; i < count; i++)
	{
		linearGain = (linearGain * .99f) + (desiredGain * .01f);

		output0[i] = input0[i] * linearGain;
	}
}

