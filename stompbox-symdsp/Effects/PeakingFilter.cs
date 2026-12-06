using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A peaking (bell) filter, from FaustStomp's peaking.dsp (fi.peak_eq, bandwidth Freq / Q, the level smoothed).
/// A building block, not a plugin: GraphicEqualizer.cpp runs one per band and sets Freq and Q in C++.
/// </summary>
[DspEffectInfo(Name = "Peaking", Description = "Peaking filter")]
public class PeakingFilter : DspEffect
{
    // The Faust version's smoothing pole, fixed rather than from the sample rate (an older Faust si.smoo).
    private const double LevelPole = 0.999;

    public override Signal Build(Signal input)
    {
        var levelDb = Param("Level", defaultValue: 0, min: -15, max: 15, new() { Format = "{0:0.0}dB" });
        var freqHz = Param("Freq", defaultValue: 1000, min: 20, max: 20000, new() { Format = "{0:0}hz" });
        var q = Param("Q", defaultValue: 1, min: 0.1, max: 10);

        return input.PeakEq(levelDb.Smooth(LevelPole), freqHz, freqHz / q);
    }
}
