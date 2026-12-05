#pragma once

#include <filesystem>

#if _WIN32
#include "windows.h"
#endif

#include <math.h>
#include <algorithm>
#include <memory.h>
#include <sys/stat.h>
#include <fstream>
#include <iostream>
#include <memory>
#include <limits.h>

#include "StompBox.h"
#include "FileType.h"

#include "NeuralAudio/NeuralModel.h"
#include "AudioDsp/Resampler.h"

// A loaded model, and the conversion between the device's rate and the model's (straight through when they match)
struct NAMModel
{
	std::unique_ptr<NeuralAudio::NeuralModel> Model;
	AudioDsp::RateAdapter<float> Adapter;
};

class NAMLoader : public FileLoader<NAMModel>
{
private:
	// The most samples the adapter converts at once (larger blocks go in pieces)
	static constexpr size_t MAX_BLOCK = 1024;

	int sampleRate = 0;	// Unknown until init: a preset sets the model before that

protected:
	NAMModel* LoadFromFile(const std::filesystem::path& loadPath) override
	{
		// Not before the sample rate is known: init loads it again
		if (sampleRate == 0)
			return nullptr;

		NeuralAudio::NeuralModel* model = modelLoader.CreateFromFile(loadPath);

		if (model == nullptr)
			return nullptr;

		NAMModel* nam = new NAMModel();

		nam->Model.reset(model);

		// Run the model at the rate it was trained at
		double modelRate = (model->GetSampleRate() > 0) ? model->GetSampleRate() : 48000;

		nam->Adapter.Init(sampleRate, modelRate, MAX_BLOCK);

		if (modelRate != sampleRate)
			std::cout << "NAM model rate " << modelRate << ", resampling from " << sampleRate << std::endl;

		return nam;
	}

public:
	NAMLoader(const FileType& fileType) :
		FileLoader<NAMModel>(fileType)
	{
	}

	// True if the rate changed
	bool SetSampleRate(int newSampleRate)
	{
		if (newSampleRate == sampleRate)
			return false;

		sampleRate = newSampleRate;

		return true;
	}

private:
	NeuralAudio::NeuralModelLoader modelLoader;
};

class NAM : public StompBox
{
private:
	float modelIndex = -1;
	float prevDCInput = 0;
	double prevDCOutput = 0;
	float qualityScale = 1.0f;
	float currentQualityScale = 1.0f;
	NAMLoader namLoader;

public:

	NAM(const FileType& fileType);
	virtual ~NAM() {}
	virtual void init(int samplingFreq) override;
	void SetParameterValue(StompBoxParameter& parameter, float value) override;
	virtual void compute(int count, float* input, float* output) override;
};
