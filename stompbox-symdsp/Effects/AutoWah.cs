using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// An envelope-controlled wah (FaustStomp's autowah.dsp: ve.autowah, a <see cref="CryBaby"/> whose pedal
/// follows the input's level, mixed with the dry signal by Level). Fixed rather than copied: the envelope is
/// limited to 1, the pedal's full travel (Faust passed it on as is: an input peak above about 2.5 pushed the
/// resonance past Nyquist and the filter blew up); Level is smoothed; the coefficient smoothing takes the same time
/// at any sample rate.
/// </summary>
[DspEffectInfo(Name = "AutoWah", Description = "Wah effect with auto open/close", Category = "Modulation")]
[DspMeta(StompboxMeta.BackgroundColor, "#e00095")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class AutoWah : DspEffect
{
    private const double ReleaseSeconds = 0.1;

    public override Signal Build(Signal input)
    {
        var level = Param("Level", defaultValue: 0.5, min: 0, max: 1, new()
        {
            Description = "Wah effect strength",
        });

        // Faust's an.amp_follower: instant attack, 0.1 s release.
        Signal release = DspMath.Exp(-1.0 / (ReleaseSeconds * DspGraph.SampleRate));
        Signal rectified = DspMath.Abs(input);

        Signal envelope = rectified.Feedback(
            (x, previous) => DspMath.Max(x, (release * previous) + ((1.0 - release) * x)));

        Signal wah = CryBaby.Build(input, DspMath.Min(envelope, 1.0));

        return input.DryWetMix(wah, level.SmoothControl());
    }
}
