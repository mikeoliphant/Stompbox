#pragma once

#ifndef FAUSTFLOAT
#define FAUSTFLOAT float
#endif

#include <cmath>
#include <iostream>
#include <string>
#include <vector>
#include <functional>

#ifdef __linux__
#define __forceinline __attribute__((always_inline))
#endif

enum
{
	PARAMETER_TYPE_KNOB,
	PARAMETER_TYPE_BOOL,
	PARAMETER_TYPE_INT,
	PARAMETER_TYPE_VSLIDER,
	PARAMETER_TYPE_ENUM,
	PARAMETER_TYPE_FILE,
	PARAMETER_TYPE_POWER
};

class StompBox;

// A plugin's category (StompBox::Category): what the UI groups plugins by, and the alternatives it offers when swapping
// one. A plain string, so a client that doesn't know a category still shows it; these are the ones in use.
namespace PluginCategory
{
	constexpr const char* Drive = "Drive";
	constexpr const char* Amp = "Amp";
	constexpr const char* Cab = "Cab";
	constexpr const char* Dynamics = "Dynamics";
	constexpr const char* Gate = "Gate";
	constexpr const char* EQ = "EQ";
	constexpr const char* Modulation = "Modulation";
	constexpr const char* Delay = "Delay";
	constexpr const char* Reverb = "Reverb";
}

struct StompBoxParameter
{
	std::string Name = "Unnamed";
	std::string Description;
	StompBox* Stomp = nullptr;
	float* SourceVariable = nullptr;
	float MinValue = 0;
	float MaxValue = 1;
	float DefaultValue = 0.5;
	float RangePower = 1;
	const char* DisplayFormat = "{0:0.00}";
	float Step = 0.01f;
	int ParameterType = PARAMETER_TYPE_KNOB;
	bool CanSyncToHostBPM = false;
	int BPMSyncNumerator = 0;
	int BPMSyncDenominator = 0;
	bool IsAdvanced = false;
	bool IsOutput = false;
	std::string FilePath;	// File parameters: the folder, under the data path
	const std::vector<std::string>* EnumValues = nullptr;
	const std::vector<std::string>* FileExtensions = nullptr;	// File parameters: ".nam" and the like
	bool IsDirty = false;
	bool SuppressSave = false;
	float LastSentValue = NAN;	// Output parameters: the value last sent to the client (PluginProcessor::UpdateClient)
	float GetValue() const;
	void SetValue(float value);
	float GetMaxValue() const;	// A file parameter's from its list, which a rescan can change
};


class StompBox
{
protected:
	float samplingFreq = 0;
	float bpm;
	int bufferSize;

public:
	bool Enabled = true;
	std::vector<StompBoxParameter> Parameters;
	StompBox* InputGain = nullptr;
	StompBox* OutputVolume = nullptr;
	std::string Name;
	std::string ID;
	std::string Description;
	std::string Category;	// A PluginCategory; empty for none
	std::string BackgroundColor = "#eeeeee";
	std::string ForegroundColor = "#000000";
	bool IsUserSelectable = true;
	bool NeedsInit = true;
	bool EnabledIsDirty = false;
	bool ParamIsDirty = false;
	std::function<void(int, int, int)> MidiCallback = nullptr;

	StompBox();
	virtual ~StompBox();
	virtual StompBoxParameter& AddParameter()
	{
		auto& param = Parameters.emplace_back();

		param.Stomp = this;

		return param;
	}
	virtual StompBoxParameter& AddParameter(const StompBoxParameter toCopy)
	{
		return Parameters.emplace_back(toCopy);
	}
	virtual StompBoxParameter* GetParameter(const std::string& name);
	virtual void SetParameterValue(StompBoxParameter &param, float value);
	virtual float GetParameterValue(const StompBoxParameter& param);
	virtual void HandleCommand(const std::vector<std::string>& commandWords)
	{
		(void)commandWords;
	}
	virtual void SetBPM(float bpm);
	virtual void UpdateBPM();
	virtual void init(int samplingFreq);
	virtual void instanceConstants(int newSamplingFreq)
	{
		(void)newSamplingFreq;
	}
	virtual void instanceClear() {};
	virtual void compute(int count, float* input, float* output)
	{
		(void)count;
		(void)input;
		(void)output;
	}
};
