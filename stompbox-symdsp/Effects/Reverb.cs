using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A room reverb: StdLib's Freeverb (Jezar's comb and allpass network), redesigned from FaustStomp's
/// freeverb.dsp so each knob does what its name says (the user's choice, 2026-12-06):
/// - Time is the tail's length, in seconds to fall 60 dB. It replaces Faust's Decay, which was really the combs'
///   damping (the low end decayed the same at any setting, and 0 cut the tail off entirely). The new name keeps
///   old presets' Decay values (0..10 damping) from loading as seconds; they get the default Time instead.
/// - Size is the room's size: it stretches the delay lines (0.6x to 1.4x Freeverb's tunings), changing the
///   spacing of the reflections. Faust's Size was the comb feedback, so a second decay control.
/// - Tone (new) is the damping: the cutoff of the combs' lowpass, 1 to 20 kHz, so highs die faster than
///   lows, the same at any rate. The defaults (Time 1.3 s, Tone 0.53 = 4.9 kHz) match Faust's default sound:
///   its damping 0.5 at 44.1 kHz and its tail's length (measured: the same energy in every time window).
/// - Blend keeps Faust's mix (the user's choice, 2026-12-06, after trying an equal-power crossfade): dry
///   1 - Blend², wet Blend × the reverb at Faust's level (11 dB under the input on noise at its defaults).
///   Fixed: Blend 100 is fully wet (Faust's wet path carried 1.5% of the dry), and the reverb's level no longer
///   changes with Size, Time or Tone.
/// - All controls are smoothed; the loops' lengths are exact (Faust's ~ added a sample to each).
/// </summary>
[DspEffectInfo(Name = "Reverb", Description = "Simple room reverb", Category = "Reverb")]
[DspMeta(StompboxMeta.BackgroundColor, "#006b99")]
[DspMeta(StompboxMeta.ForegroundColor, "#ffffff")]
public class Reverb : DspEffect
{
    private const double MinRoomScale = 0.6;
    private const double MaxRoomScale = 1.4;

    // The reverb's level fully wet: Faust's at its defaults, -11.1 dB on noise (Freeverb() itself is at 0 dB).
    private const double WetLevel = 0.28;

    public override Signal Build(Signal input)
    {
        var size = Param("Size", defaultValue: 0.5, min: 0, max: 1, new()
        {
            Description = "Room size",
            Format = "{0:0.00}",
        });

        var time = Param("Time", defaultValue: 1.3, min: 0.1, max: 10, new()
        {
            Description = "Length of reverb decay",
            Format = "{0:0.0}s",
            Power = 2,
        });

        var blend = Param("Blend", defaultValue: 50, min: 0, max: 100, new()
        {
            Description = "Dry/wet effect blend",
            Format = "{0:0}",
            Step = 1,
        });

        var tone = Param("Tone", defaultValue: 0.53, min: 0, max: 1, new()
        {
            Description = "Brightness of the reverb tail",
            Format = "{0:0.00}",
        });

        Signal roomScale = MinRoomScale + ((MaxRoomScale - MinRoomScale) * size);

        // 1 kHz to 20 kHz, exponentially.
        Signal dampingHz = 1000.0 * DspMath.Exp(tone * Math.Log(20.0));

        Signal reverb = input.Freeverb(roomScale, time, dampingHz, MaxRoomScale);

        Signal wet = (blend * 0.01).SmoothControlFromFirst();
        Signal dry = 1.0 - (wet * wet);

        return (dry * input) + ((wet * WetLevel) * reverb);
    }
}
