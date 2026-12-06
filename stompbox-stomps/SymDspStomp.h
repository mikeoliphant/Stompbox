#pragma once

#include <cassert>
#include <cstring>
#include <vector>

#include "StompBox.h"
#include "SymDsp/SymDspInfo.h"

// The "stompbox.*" meta keys (stompbox-symdsp/StompboxMeta.cs has the C# side).
namespace SymDspStompMeta
{
	// The value for a key, or nullptr.
	inline const char* Find(const SymDsp::MetaEntry* meta, int count, const char* key)
	{
		for (int i = 0; i < count; i++)
		{
			if (strcmp(meta[i].Key, key) == 0)
				return meta[i].Value;
		}

		return nullptr;
	}

	inline int ParameterType(const char* name)
	{
		if (strcmp(name, "knob") == 0)
			return PARAMETER_TYPE_KNOB;

		if (strcmp(name, "vslider") == 0)
			return PARAMETER_TYPE_VSLIDER;

		if (strcmp(name, "power") == 0)
			return PARAMETER_TYPE_POWER;

		assert(!"Unknown stompbox.parameterType");

		return PARAMETER_TYPE_KNOB;
	}
}

// A stomp around a SymDsp-generated class (stompbox-symdsp, headers in SymDsp/). Names, description, category,
// colors and parameters come from the generated descriptor, so regenerating never needs changes here or per effect.
template <typename TDsp>
class SymDspStomp : public StompBox
{
public:
	SymDspStomp()
	{
		const SymDsp::EffectInfo& info = TDsp::GetEffectInfo();

		Name = info.Name;

		if (info.Description != nullptr)
			Description = info.Description;

		if (info.Category != nullptr)
			Category = info.Category;

		if (const char* color = SymDspStompMeta::Find(info.Meta, info.NumMeta, "stompbox.backgroundColor"))
			BackgroundColor = color;

		if (const char* color = SymDspStompMeta::Find(info.Meta, info.NumMeta, "stompbox.foregroundColor"))
			ForegroundColor = color;

		// Sized once: each parameter's SourceVariable points into it.
		values.resize(TDsp::NumParameters);

		const SymDsp::ParameterInfo* params = TDsp::GetParameterInfo();

		for (int i = 0; i < TDsp::NumParameters; i++)
		{
			const SymDsp::ParameterInfo& p = params[i];

			values[i] = (float)p.DefaultValue;

			auto& param = AddParameter();

			param.Name = p.Name;
			param.MinValue = (float)p.MinValue;
			param.MaxValue = (float)p.MaxValue;
			param.DefaultValue = (float)p.DefaultValue;
			param.SourceVariable = &values[i];
			param.RangePower = (float)p.Power;
			param.IsAdvanced = p.Advanced;
			param.IsOutput = p.IsOutput;

			if (p.Description != nullptr)
				param.Description = p.Description;

			if (p.Format != nullptr)
				param.DisplayFormat = p.Format;

			if (p.Step > 0)
				param.Step = (float)p.Step;

			if (const char* type = SymDspStompMeta::Find(p.Meta, p.NumMeta, "stompbox.parameterType"))
				param.ParameterType = SymDspStompMeta::ParameterType(type);

			if (const char* sync = SymDspStompMeta::Find(p.Meta, p.NumMeta, "stompbox.canSyncToHostBPM"))
				param.CanSyncToHostBPM = (strcmp(sync, "true") == 0);
		}
	}

	virtual ~SymDspStomp() {}

	virtual void init(int samplingFreq) override
	{
		StompBox::init(samplingFreq);

		dsp.Prepare(samplingFreq);

		instanceClear();
	}

	virtual void instanceClear() override
	{
		dsp.Reset();
	}

	virtual void compute(int count, float* input, float* output) override
	{
		const SymDsp::ParameterInfo* params = TDsp::GetParameterInfo();

		// Inputs go in; output parameters (set by Process) come back out.
		for (int i = 0; i < TDsp::NumParameters; i++)
		{
			if (!params[i].IsOutput)
				dsp.SetParameter(i, values[i]);
		}

		dsp.Process(input, output, count);

		for (int i = 0; i < TDsp::NumParameters; i++)
		{
			if (params[i].IsOutput)
				values[i] = (float)dsp.GetParameter(i);
		}
	}

private:
	TDsp dsp;
	std::vector<float> values;
};
