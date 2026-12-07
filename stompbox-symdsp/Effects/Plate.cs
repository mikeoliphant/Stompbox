using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A plate reverb: StdLib's Plate (Jon Dattorro's, from "Effect Design, Part 1", J. Audio Eng. Soc. 1997), dense
/// and smooth where the Reverb's Freeverb has distinct echoes.
/// - Time is the tail's length, in seconds to fall 60 dB.
/// - Tone is the damping: the cutoff of the tank's lowpasses, 1 to 20 kHz, so highs die faster than lows.
/// - Blend is the Reverb's mix: dry 1 - Blend², wet Blend × the plate at the Reverb's level.
/// </summary>
[DspEffectInfo(Name = "Plate", Description = "Plate reverb", Category = "Reverb")]
[DspMeta(StompboxMeta.BackgroundColor, "#5c6f7d")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class Plate : DspEffect
{
    // The Reverb's level fully wet (the plate is normalized to the input's level, as Freeverb).
    private const double WetLevel = 0.28;

    public override Signal Build(Signal input)
    {
        var time = Param("Time", defaultValue: 2.0, min: 0.1, max: 10, new()
        {
            Description = "Length of reverb decay",
            Format = "{0:0.0}s",
            Power = 2,
        });

        var blend = Param("Blend", defaultValue: 50, min: 0, max: 100, new()
        {
            Description = "Dry/wet effect blend",
            Format = "{0:0}",
            Step = 1,
        });

        var tone = Param("Tone", defaultValue: 0.6, min: 0, max: 1, new()
        {
            Description = "Brightness of the reverb tail",
            Format = "{0:0.00}",
        });

        // 1 kHz to 20 kHz, exponentially, as the Reverb.
        Signal dampingHz = 1000.0 * DspMath.Exp(tone * Math.Log(20.0));

        Signal plate = input.Plate(time, dampingHz);

        Signal wet = (blend * 0.01).SmoothControlFromFirst();
        Signal dry = 1.0 - (wet * wet);

        return (dry * input) + ((wet * WetLevel) * plate);
    }
}
