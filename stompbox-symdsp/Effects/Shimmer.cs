using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A shimmer reverb: the Plate with a pitch-shifted path inside its tank (StdLib's ShimmerPlate), so the tail
/// rises by the interval once per trip around the tank (about 0.73 s), stacking octaves into a bright pad.
/// - Shimmer is the share of the tank's feedback that goes through the shifter: how many octaves build up. At 1
///   all of it does.
/// - Time, Tone and Blend are the Plate's (RT60, damping cutoff, and the Reverb's mix). With Shimmer up, the tail
///   is somewhat shorter than Time (the shifted and unshifted paths are crossfaded linearly).
/// - Interval (advanced) is the shift per trip, in semitones: +12 is the classic shimmer, +7 stacks fifths,
///   -12 sinks into octaves below.
/// - The shifted path has a low cut (so shifting down doesn't pile up rumble) and a high cut (the stacked octaves
///   stay sweet, and shifting up doesn't fold the top of the spectrum back down).
/// The shifter is in the tank rather than around the whole reverb: the feed's gain stays at most 1 at every
/// frequency and shift, so the tail always decays. Around a whole reverb, the comb peaks made the loop gain
/// exceed 1 on tonal input (the first version: swells of +19 dB, runaway at small intervals).
/// </summary>
[DspEffectInfo(Name = "Shimmer", Description = "Reverb with octave-shifted feedback", Category = "Reverb")]
[DspMeta(StompboxMeta.BackgroundColor, "#4a90c2")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class Shimmer : DspEffect
{
    // The Reverb's level fully wet.
    private const double WetLevel = 0.28;

    // The shifter's window: long enough to splice rarely, short enough not to smear the octaves.
    private const double WindowSeconds = 0.05;

    private const double LowCutHz = 150.0;
    private const double HighCutHz = 6000.0;

    public override Signal Build(Signal input)
    {
        var shimmer = Param("Shimmer", defaultValue: 0.5, min: 0, max: 1, new()
        {
            Description = "Amount of pitch-shifted feedback",
            Format = "{0:0.00}",
        });

        var time = Param("Time", defaultValue: 4.0, min: 0.1, max: 10, new()
        {
            Description = "Length of reverb decay",
            Format = "{0:0.0}s",
            Power = 2,
        });

        var blend = Param("Blend", defaultValue: 40, min: 0, max: 100, new()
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

        var interval = Param("Interval", defaultValue: 12, min: -12, max: 12, new()
        {
            Description = "Pitch shift per pass, in semitones",
            Format = "{0:+0;-0;0}",
            Step = 1,
            Advanced = true,
        });

        // 1 kHz to 20 kHz, exponentially, as the Reverb.
        Signal dampingHz = 1000.0 * DspMath.Exp(tone * Math.Log(20.0));

        Signal plate = input.ShimmerPlate(time, dampingHz, shimmer,
            line => line.PitchShift(interval, WindowSeconds).ButterworthHP2(LowCutHz).ButterworthLP2(HighCutHz));

        Signal wet = (blend * 0.01).SmoothControlFromFirst();
        Signal dry = 1.0 - (wet * wet);

        return (dry * input) + ((wet * WetLevel) * plate);
    }
}
