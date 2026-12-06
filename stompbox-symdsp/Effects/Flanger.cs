using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A feedback flanger (FaustStomp's flanger_mono.dsp): a delay swept by a sine LFO between 1 and 11 ms, with
/// feedback through the swept tap, mixed with the input. Fixed rather than copied: the output is normalized by
/// 1 + Depth instead of halved, so Depth 0 is unity gain (it was -6 dB) and Depth 1 is as before; FBack stops at
/// 0.95 (at 1 the loop has no loss at low frequencies, only the interpolation's damping, and it built up to
/// about 3x the input); Depth and FBack are smoothed. Faust's loop also fed back one sample later than it tapped
/// (its ~ adds a sample); here the feedback reads the same tap as the output, the usual flanger.
/// </summary>
[DspEffectInfo(Name = "Flanger", Description = "Flanging effect", Category = "Modulation")]
[DspMeta(StompboxMeta.BackgroundColor, "#94008c")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class Flanger : DspEffect
{
    private const double MinDelaySeconds = 0.001;
    private const double SweepSeconds = 0.01;

    public override Signal Build(Signal input)
    {
        var rateHz = Param("Rate", defaultValue: 0.2, min: 0, max: 5, new()
        {
            Description = "Rate of frequency modulation",
        });

        var depth = Param("Depth", defaultValue: 1, min: 0, max: 1, new()
        {
            Description = "Strength of frequency modulation",
        });

        var feedback = Param("FBack", defaultValue: 0.5, min: 0, max: 0.95, new()
        {
            Description = "System feedback level",
        });

        // 1 to 11 ms, starting in the middle and rising.
        Signal lfo = (1.0 + DspMath.Sin(rateHz.Phasor() * (2.0 * Math.PI))) * 0.5;
        Signal delaySamples = (MinDelaySeconds + (SweepSeconds * lfo)) * DspGraph.SampleRate;

        Signal smoothedFeedback = feedback.SmoothControl();
        Signal flanged = default;

        input.DelayLoop((x, loop) =>
        {
            flanged = loop.LinearDelay(delaySamples, maxSeconds: MinDelaySeconds + SweepSeconds + 0.001);

            return x + (smoothedFeedback * flanged);
        });

        Signal mix = depth.SmoothControl();

        return (input + (mix * flanged)) / (1.0 + mix);
    }
}
