using SymDsp;
using SymDsp.StdLib;

namespace StompboxSymDsp.Effects;

/// <summary>
/// A 2-way Linkwitz-Riley (LR4, 24 dB/oct) crossover, from FaustStomp's crossover.dsp (fi.crossover2LR4). A
/// building block, not a plugin: NAMMultiBand uses it directly. Outputs: low, then high.
/// </summary>
[DspEffectInfo(Name = "Crossover", Description = "2-way Linkwitz-Riley crossover")]
public class Crossover : DspMultiOutputEffect
{
    public override Signal[] Build(Signal input)
    {
        // Not smoothed, as in the Faust version: the coefficients are computed once per block.
        var freq = Param("Freq", defaultValue: 300, min: 10, max: 20000, new()
        {
            Description = "Crossover frequency",
            Format = "{0:0}hz",
        });

        var (low, high) = input.Crossover2LR4(freq);

        return [low, high];
    }
}
