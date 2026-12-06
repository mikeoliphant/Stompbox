using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A feed-forward compressor with a soft knee (StdLib CompressorGain). Replaces the Faust port of FaustStomp's
/// compressor.dsp, fixing it rather than copying it: the detector sees the input rather than the wet-scaled signal,
/// so Blend is a true parallel mix; there's no fixed 100 ms averaging in front of the attack, so Attack acts;
/// the knee is centered on the threshold and exposed (Knee); Release can't reach 0.
/// </summary>
[DspEffectInfo(Name = "Compressor", Description = "Audio level compressor", Category = "Dynamics")]
[DspMeta(StompboxMeta.BackgroundColor, "#0043db")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class Compressor : DspEffect
{
    public override Signal Build(Signal input)
    {
        var thresholdDb = Param("Thresh", defaultValue: -20, min: -40, max: 0, new()
        {
            Description = "Compression threshold in dB",
            Format = "{0:0.0}dB",
        });

        var ratio = Param("Ratio", defaultValue: 2, min: 1, max: 20, new()
        {
            Description = "Compression ratio",
            Format = "{0:0.0}",
        });

        var attackMs = Param("Attack", defaultValue: 2, min: 0.2, max: 50, new()
        {
            Description = "Compression attack time (ms)",
            Format = "{0:0.0}ms",
            Step = 0.1,
        });

        var releaseMs = Param("Release", defaultValue: 20, min: 1, max: 1000, new()
        {
            Description = "Compression release time (ms)",
            Format = "{0:0.0}ms",
            Step = 0.1,
        });

        var blend = Param("Blend", defaultValue: 1, min: 0, max: 1, new()
        {
            Description = "Wet/dry effect blend",
        });

        var kneeDb = Param("Knee", defaultValue: 6, min: 0, max: 20, new()
        {
            Description = "Width (dB) of the soft knee around the threshold",
            Format = "{0:0.0}dB",
            Advanced = true,
        });

        Signal gain = input.CompressorGain(thresholdDb, ratio, kneeDb, attackMs * 0.001, releaseMs * 0.001);

        // Linear, so a power taper makes small amounts visible.
        OutputParam("Comp", 1.0 - gain, 0, 1, new()
        {
            Description = "Current amount of compression",
            Power = 4,
            Meta = { [StompboxMeta.ParameterType] = StompboxParameterType.Power },
        });

        Signal mix = blend.SmoothControl();

        return input * ((1.0 - mix) + (mix * gain));
    }
}
