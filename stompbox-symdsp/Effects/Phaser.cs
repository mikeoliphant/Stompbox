using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A two-stage allpass phaser (FaustStomp's phaser_mono.dsp, with the sweep range set from FrqWidth around
/// 550 Hz as the hand-edited Faust stomp did). Fixed rather than copied: feedback stops at 0.95 (1 made the loop
/// ring without bound), the stages stay below Nyquist, and Depth and FBack are smoothed.
/// </summary>
[DspEffectInfo(Name = "Phaser", Description = "Phaser effect", Category = "Modulation")]
[DspMeta(StompboxMeta.BackgroundColor, "#fa4b00")]
public class Phaser : DspEffect
{
    private const double CenterHz = 550;

    public override Signal Build(Signal input)
    {
        var speedHz = Param("Speed", defaultValue: 0.5, min: 0, max: 10, new()
        {
            Description = "Rate of phaser sweep",
        });

        var depth = Param("Depth", defaultValue: 0.5, min: 0, max: 0.5, new()
        {
            Description = "Strength of phaser effect",
        });

        var frequencyWidth = Param("FrqWidth", defaultValue: 0.3, min: 0, max: 1, new()
        {
            Description = "Frequency width of phaser sweep",
            Advanced = true,
        });

        var ratio = Param("Ratio", defaultValue: 1.5, min: 1.1, max: 4, new()
        {
            Description = "Phaser frequency ratio",
            Advanced = true,
        });

        var feedback = Param("FBack", defaultValue: 0.5, min: 0, max: 0.95, new()
        {
            Description = "Amount of phased signal feed back",
            Advanced = true,
        });

        Signal spread = 1.0 + (frequencyWidth * 5.0);

        Signal wet = AllpassSweep.Build(
            input,
            speedHz,
            CenterHz / spread,
            CenterHz * spread,
            ratio,
            feedback.SmoothControl());

        Signal mix = depth.SmoothControl();

        return (input * (1.0 - mix)) + (wet * mix);
    }
}
