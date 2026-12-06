using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// The core of the Phaser and Vibrato (FaustStomp's phaser_mono.dsp and vibrato.dsp): two 2nd-order allpasses
/// whose frequencies a sine LFO sweeps between minHz and maxHz, stage i at ratio^(i+1) times the sweep, with
/// feedback around the chain. The output is fully wet: mixed with the dry signal it's a phaser, alone a vibrato.
/// </summary>
internal static class AllpassSweep
{
    private const int Stages = 2;

    // How wide each allpass's phase turn is.
    private const double NotchWidthHz = 1000;

    // Stage frequencies stop short of Nyquist, where the notches would fold back down.
    private const double MaxTheta = 0.9 * Math.PI;

    public static Signal Build(Signal input, Signal speedHz, Signal minHz, Signal maxHz, Signal ratio, Signal feedback)
    {
        Signal sampleRate = DspGraph.SampleRate;

        Signal radius = DspMath.Exp((-Math.PI * NotchWidthHz) / sampleRate);
        Signal hzToTheta = (2.0 * Math.PI) / sampleRate;

        // In [0, 1], starting at 0.5 and rising.
        Signal lfo = (1.0 - DspMath.Sin(speedHz.Phasor() * (2.0 * Math.PI))) * 0.5;
        Signal sweepHz = minHz + ((maxHz - minHz) * lfo);

        return input.Feedback((x, previous) =>
        {
            Signal y = x + (feedback * previous);
            Signal stageRatio = ratio;

            for (int i = 0; i < Stages; i++)
            {
                Signal theta = DspMath.Min(sweepHz * stageRatio * hzToTheta, MaxTheta);

                y = y.ResonantAllpass2(radius, theta);
                stageRatio = stageRatio * ratio;
            }

            return y;
        });
    }
}
