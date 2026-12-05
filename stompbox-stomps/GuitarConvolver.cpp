#include "GuitarConvolver.h"

GuitarConvolver::GuitarConvolver(const FileType& fileType) :
    irLoader(fileType)

{
    Name = "Cabinet";
    Description = "Cabinet impulse response playback";

    auto& impulseParam = AddParameter();
    impulseParam.Name = "Impulse";
    impulseParam.SourceVariable = &impulseIndex;
    impulseParam.Description = "Selected impulse response";
    fileType.BindParameter(impulseParam);

    auto& dryParam = AddParameter();
    dryParam.Name = "Dry";
    dryParam.SourceVariable = &dry;
    dryParam.DefaultValue = 0;
    dryParam.Description = "Strength of original signal";

    auto& wetParam = AddParameter();
    wetParam.Name = "Wet";
    wetParam.SourceVariable = &wet;
    wetParam.DefaultValue = 1;
    wetParam.Description = "Strength of impulse response output";
}

void GuitarConvolver::init(int samplingFreq)
{
    StompBox::init(samplingFreq);

    // The IR is resampled to the rate as it loads
    if (irLoader.SetSampleRate(samplingFreq))
        irLoader.Reload();
}

void GuitarConvolver::SetParameterValue(StompBoxParameter &parameter, float value)
{
    StompBox::SetParameterValue(parameter, value);

    if (parameter.Name == "Impulse")
    {
        irLoader.LoadIndex((int)impulseIndex);
    }
}

void GuitarConvolver::compute(int count, float* input, float* output)
{
    auto conv = irLoader.GetCurrentData();

    if (conv == nullptr)
    {
        memcpy(output, input, count * sizeof(float));

        return;
    }

    if ((wet == 1) && (dry == 0))
    {
        conv->Process(std::span<const float>(input, count), std::span<float>(output, count));

        return;
    }

    // Mixed: convolve a chunk at a time into a buffer, as input and output may be the same
    constexpr int CHUNK = 256;
    float wetBuffer[CHUNK];

    for (int pos = 0; pos < count; pos += CHUNK)
    {
        int chunk = std::min(CHUNK, count - pos);

        conv->Process(std::span<const float>(input + pos, chunk), std::span<float>(wetBuffer, chunk));

        for (int sample = 0; sample < chunk; sample++)
        {
            output[pos + sample] = (wetBuffer[sample] * wet) + (input[pos + sample] * dry);
        }
    }
}
