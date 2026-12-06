using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A high pass and a low pass, both 2nd-order Butterworth, with the cutoffs smoothed. From FaustStomp's
/// highlowpass.dsp (fi.highpass(2) : fi.lowpass(2), each frequency through si.smoo).
/// </summary>
[DspEffectInfo(Name = "HighPass", Description = "Dual high/low pass filter", Category = "EQ")]
public class HighLowFilter : DspEffect
{
    public override Signal Build(Signal input)
    {
        var lowHz = Param("Low", defaultValue: 1, min: 1, max: 500, new()
        {
            Description = "Low cut (high pass) frequency",
            Format = "{0:0}hz",
            Power = 3,
        });

        var highHz = Param("High", defaultValue: 20000, min: 1000, max: 20000, new()
        {
            Description = "High cut (low pass) frequency",
            Format = "{0:0}hz",
            Power = 2,
        });

        return input.ButterworthHP2(lowHz.SmoothControl()).ButterworthLP2(highHz.SmoothControl());
    }
}
