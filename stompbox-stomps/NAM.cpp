#include "NAM.h"

NAM::NAM(const FileType& fileType) :
    namLoader(fileType)
{
    Name = "NAM";
    Description = "Neural Amp Modeler capture playback";

    auto& modelParam = AddParameter();
    modelParam.Name = "Model";
    modelParam.SourceVariable = &modelIndex;
    modelParam.Description = "Selected NAM model";
    fileType.BindParameter(modelParam);

    auto& qualityParam = AddParameter();
    qualityParam.Name = "Quality";
    qualityParam.SourceVariable = &qualityScale;
    qualityParam.ParameterType = PARAMETER_TYPE_KNOB;
    qualityParam.DefaultValue = 1.0f;
    qualityParam.Description = "Model quality scale factor";
    qualityParam.MinValue = 0.0f;
    qualityParam.MaxValue = 1.0f;
    qualityParam.IsAdvanced = true;
}

void NAM::init(int samplingFreq)
{
    StompBox::init(samplingFreq);

    // The model's rate conversion is set up as it loads
    if (namLoader.SetSampleRate(samplingFreq))
        namLoader.Reload();
}

void NAM::SetParameterValue(StompBoxParameter& parameter, float value)
{
    StompBox::SetParameterValue(parameter, value);

    if (parameter.Name == "Model")
    {
        namLoader.LoadIndex((int)modelIndex);
    }
}

void NAM::compute(int count, float* input, float* output)
{
    auto nam = namLoader.GetCurrentData();

    if (nam == nullptr)
    {
        memcpy(output, input, count * sizeof(float));

        return;
    }

    NeuralAudio::NeuralModel* activeModel = nam->Model.get();

    if (qualityScale != currentQualityScale)
    {
        activeModel->SetQualityScaleFactor(qualityScale);

        currentQualityScale = qualityScale;
    }

    // At the model's rate (straight through when it matches the device's)
    nam->Adapter.Process(std::span<const float>(input, count), std::span<float>(output, count),
        [activeModel](std::span<const float> in, std::span<float> out)
        {
            activeModel->Process(in.data(), out.data(), in.size());
        });

    float adjustDB = activeModel->GetRecommendedOutputDBAdjustment();

    float modelLoudnessAdjustmentGain = (float)pow(10.0, adjustDB / 20.0);

    for (int i = 0; i < count; i++)
    {
        output[i] *= modelLoudnessAdjustmentGain;
    }
}