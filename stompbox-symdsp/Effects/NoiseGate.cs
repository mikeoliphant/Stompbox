using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A hard gate with hold, from FaustStomp's noisegate.dsp (ef.gate_mono). The "SimpleGate" plugin.
/// </summary>
[DspEffectInfo(Name = "NoiseGate", Description = "Simple noise gate", Category = "Gate")]
[DspMeta(StompboxMeta.BackgroundColor, "#111111")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class NoiseGate : DspEffect
{
    public override Signal Build(Signal input)
    {
        var thresholdDb = Param("Thresh", defaultValue: -60, min: -100, max: 0, new()
        {
            Description = "Signal level that gate closes below",
            Format = "{0:0}db",
        });

        var attackMs = Param("Attack", defaultValue: 5, min: 1, max: 100, new()
        {
            Description = "Time (ms) for gate to fully open",
            Format = "{0:0}ms",
            Advanced = true,
        });

        var holdMs = Param("Hold", defaultValue: 10, min: 1, max: 100, new()
        {
            Description = "Minimum time (ms) gate stays open",
            Format = "{0:0}ms",
            Advanced = true,
        });

        var releaseMs = Param("Release", defaultValue: 50, min: 1, max: 100, new()
        {
            Description = "Time (ms) for gate to fully close",
            Format = "{0:0}ms",
            Advanced = true,
        });

        return input.GateMono(thresholdDb, attackMs * 0.001, holdMs * 0.001, releaseMs * 0.001);
    }
}
