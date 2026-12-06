using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// Faust's ve.crybaby (Julius Smith's wah model), shared by Wah and AutoWah: a resonant two-pole filter with a
/// zero at DC, its frequency, Q and gain set by the pedal position (0 heel down, 1 toe down). The coefficients
/// are smoothed, as in Faust; here the smoothing takes 21 ms at any sample rate (Faust's fixed 0.999 pole is that
/// long only at 48 kHz).
/// </summary>
internal static class CryBaby
{
    private static readonly double Ln2 = Math.Log(2.0);

    public static Signal Build(Signal input, Signal pedal)
    {
        // Q 8 down to 2, frequency 450 Hz up to about 2.2 kHz, gain 0.1 up to 0.4.
        Signal q = DspMath.Exp(((2.0 * (1.0 - pedal)) + 1.0) * Ln2);
        Signal frequencyHz = 450.0 * DspMath.Exp(pedal * (2.3 * Ln2));
        Signal gain = 0.1 * DspMath.Exp(pedal * (2.0 * Ln2));

        Signal radius = 1.0 - ((frequencyHz / q) * (Math.PI / DspGraph.SampleRate));
        Signal theta = frequencyHz * (2.0 * Math.PI / DspGraph.SampleRate);

        Signal a1 = -2.0 * radius * DspMath.Cos(theta);
        Signal a2 = radius * radius;

        // 0.999 at 48 kHz.
        Signal pole = 1.0 - (48.0 / DspGraph.SampleRate);

        Signal smoothedGain = gain.Smooth(pole);

        return (input * smoothedGain).Biquad(1.0, -1.0, 0.0, a1.Smooth(pole), a2.Smooth(pole));
    }
}
