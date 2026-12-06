using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A soft-knee gate on each of four bands (LR4 crossover at 128 Hz, 1.2 kHz and 8 kHz), summed. From FaustStomp's
/// noisemulti.dsp. The "NoiseGate" plugin.
/// </summary>
[DspEffectInfo(Name = "MultiGate", Description = "Multi-band noise gate", Category = "Gate")]
[DspMeta(StompboxMeta.BackgroundColor, "#111111")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class MultiGate : DspEffect
{
    public override Signal Build(Signal input)
    {
        var thresholdDb = Param("Thresh", defaultValue: -70, min: -120, max: 0, new()
        {
            Description = "Gate threshold",
            Format = "{0:0}db",
            Power = 2,
        });

        var strengthDb = Param("Strength", defaultValue: 24, min: 1, max: 96, new()
        {
            Description = "Amount of gate attenuation",
            Format = "{0:0}dB",
        });

        var attackMs = Param("Attack", defaultValue: 10, min: 1, max: 50, new()
        {
            Description = "Reaction time for gate opening",
            Format = "{0:0}ms",
            Advanced = true,
        });

        var releaseMs = Param("Release", defaultValue: 10, min: 1, max: 50, new()
        {
            Description = "Reaction time for gate closing",
            Format = "{0:0}ms",
            Advanced = true,
        });

        var softnessDb = Param("Soft", defaultValue: 12, min: 1, max: 18, new()
        {
            Description = "dB range above threshold for smooth open/close",
            Format = "{0:0}dB",
            Advanced = true,
        });

        Signal attackSec = attackMs * 0.001;
        Signal releaseSec = releaseMs * 0.001;

        return input
            .Crossover4LR4(128, 1200, 8000)
            .Select(band => band.SimpleGate(thresholdDb, attackSec, releaseSec, softnessDb, strengthDb))
            .Aggregate((a, b) => a + b);
    }
}
