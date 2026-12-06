using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A mono chorus (FaustStomp's chorus_mono.dsp as the hand-edited Faust stomp used it: level 1, fully wet, a
/// 10 ms delay swept by ±Depth with a sine LFO, added to the input). Fixed rather than copied: the swept delay
/// is read with linear interpolation, where Faust's de.sdelay jumped between whole-sample taps with a 1 ms
/// crossfade each time (a stepped, slightly gritty sweep; sdelay is meant for occasional delay changes); Depth is
/// smoothed (a jump moved the delay at once).
/// </summary>
[DspEffectInfo(Name = "Chorus", Description = "Chorus effect", Category = "Modulation")]
[DspMeta(StompboxMeta.BackgroundColor, "#00c5c5")]
public class Chorus : DspEffect
{
    private const double CenterSeconds = 0.01;

    public override Signal Build(Signal input)
    {
        var rateHz = Param("Rate", defaultValue: 2.5, min: 0, max: 5, new()
        {
            Description = "Speed of the chorus effect",
        });

        var depth = Param("Depth", defaultValue: 0.1, min: 0, max: 0.2, new()
        {
            Description = "How pronounced the effect is",
        });

        Signal lfo = DspMath.Sin(rateHz.Phasor() * (2.0 * Math.PI));

        // CenterSeconds × (1 ± Depth): 8 to 12 ms at the most.
        Signal delaySamples = (1.0 + (depth.SmoothControl() * lfo)) * (CenterSeconds * DspGraph.SampleRate);

        Signal chorused = input.LinearDelay(delaySamples, maxSeconds: (CenterSeconds * 1.2) + 0.001);

        return input + chorused;
    }
}
