using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A digital delay with filtered repeats (FaustStomp's Delay.dsp and the hand-edited stomp's Warm/HiLo mapping):
/// each repeat goes through a Butterworth high-pass and low-pass, and FBack sends it back into the line.
/// Fixed or changed rather than copied:
/// - A time change glides (repeats bend in pitch while it moves, like analog and tape delays); Faust crossfaded
///   between whole-sample taps over 100 ms, stepping and lagging while the knob turned. The glide starts at
///   the set time, so nothing sweeps when the effect starts.
/// - FBack stops at 0.95: at 1 the filters held the loop gain just under 1, so repeats barely decayed and piled
///   up toward clipping.
/// - The loop is exactly the delay time; Faust's ~ added a sample to every repeat.
/// - Mix, FBack, Warm and HiLo are smoothed (Faust's filter coefficients jumped once a block).
/// </summary>
[DspEffectInfo(Name = "Delay", Description = "Signal delay effect", Category = "Delay")]
[DspMeta(StompboxMeta.BackgroundColor, "#ecdac6")]
public class Delay : DspEffect
{
    private const double MaxDelaySeconds = 1.0;

    // The glide's time constant: a change is 63% done after 0.1 s.
    private const double GlideSeconds = 0.1;

    public override Signal Build(Signal input)
    {
        var delayMs = Param("Delay", defaultValue: 250, min: 1, max: 1000, new()
        {
            Description = "Delay time",
            Format = "{0:0}ms",
            Meta = { [StompboxMeta.CanSyncToHostBpm] = "true" },
        });

        var mix = Param("Mix", defaultValue: 0.5, min: 0, max: 1.2, new()
        {
            Description = "Delay volume",
        });

        var feedback = Param("FBack", defaultValue: 0.5, min: 0, max: 0.95, new()
        {
            Description = "Amount of delay decay",
        });

        var warmth = Param("Warm", defaultValue: 0.5, min: 0, max: 1, new()
        {
            Description = "Amount of frequency filtering in the decay",
            Advanced = true,
        });

        var hiLo = Param("HiLo", defaultValue: 0.5, min: 0, max: 1, new()
        {
            Description = "Bias of filtering toward low/high frequencies",
            Advanced = true,
        });

        Signal delaySamples = GlideFromFirst(delayMs * (0.001 * DspGraph.SampleRate));

        Signal smoothedWarmth = warmth.SmoothControl();
        Signal warmthSquared = smoothedWarmth * smoothedWarmth;
        Signal bias = hiLo.SmoothControl();

        Signal highPassHz = 20.0 + ((500.0 * warmthSquared) * bias);
        Signal lowPassHz = 10500.0 - ((10000.0 * warmthSquared) * (1.0 - bias));

        Signal smoothedFeedback = feedback.SmoothControl();
        Signal repeats = default;

        input.DelayLoop((x, loop) =>
        {
            repeats = loop.LinearDelay(delaySamples, maxSeconds: MaxDelaySeconds + 0.001)
                .ButterworthHP2(highPassHz)
                .ButterworthLP2(lowPassHz);

            return x + (smoothedFeedback * repeats);
        });

        return input + (mix.SmoothControl() * repeats);
    }

    /// <summary>A one-pole glide that starts at its first value instead of sweeping up from 0 (delay lengths
    /// are always positive, so -1 marks "not started").</summary>
    private static Signal GlideFromFirst(Signal target)
    {
        Signal pole = DspMath.Exp(-1.0 / (GlideSeconds * DspGraph.SampleRate));

        return target.Feedback(
            (x, previous) => DspMath.Select(previous < 0.0, x, x + ((previous - x) * pole)),
            initialValue: -1.0);
    }
}
