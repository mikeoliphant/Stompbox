using SymDsp;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A wah for a foot pedal (FaustStomp's wah.dsp: ve.crybaby, see <see cref="CryBaby"/>). The same as Faust apart
/// from the coefficient smoothing, which now takes the same time at any sample rate.
/// </summary>
[DspEffectInfo(Name = "Wah", Description = "Wah designed for use with a foot pedal", Category = "Modulation")]
[DspMeta(StompboxMeta.BackgroundColor, "#111111")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class Wah : DspEffect
{
    public override Signal Build(Signal input)
    {
        var pedal = Param("Wah", defaultValue: 0.5, min: 0, max: 1, new()
        {
            Description = "Effect strength",
        });

        return CryBaby.Build(input, pedal);
    }
}
