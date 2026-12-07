using SymDsp;
using StompboxSymDsp.Effects;

// Writes the C++ header for each effect into stompbox-stomps/SymDsp, as <Effect>Dsp.h with class <Effect>Dsp,
// and SymDsp's support header (SymDspInfo.h, the descriptor types) that they include. Stompbox wraps each effect
// in SymDspStomp<>, which reads the parameters and names from the header.
//
//   dotnet run --project stompbox-symdsp [-p:SymDspPath=<SymDsp repository>] [-- <output folder>]

string repoRoot = FindRepoRoot();
string outputDir = args.Length > 0 ? args[0] : Path.Combine(repoRoot, "stompbox-stomps", "SymDsp");

Directory.CreateDirectory(outputDir);

Write(Path.Combine(outputDir, DspCompiler.CppSupportHeaderName), DspCompiler.CppSupportHeader());

Generate<HighLowFilter>(outputDir);
Generate<PeakingFilter>(outputDir);
Generate<NoiseGate>(outputDir);
Generate<MultiGate>(outputDir);
Generate<Crossover>(outputDir);
Generate<Compressor>(outputDir);
Generate<Phaser>(outputDir);
Generate<Vibrato>(outputDir);
Generate<Flanger>(outputDir);
Generate<Chorus>(outputDir);
Generate<Delay>(outputDir);
Generate<Wah>(outputDir);
Generate<AutoWah>(outputDir);
Generate<Reverb>(outputDir);
Generate<Plate>(outputDir);
Generate<Shimmer>(outputDir);
Generate<Screamer>(outputDir);

void Generate<TEffect>(string dir) where TEffect : DspEffectBase, new()
{
    string className = typeof(TEffect).Name + "Dsp";

    // Each effect is in Effects/<class name>.cs; the header names it (relative, so it's the same on any machine).
    string source = $"stompbox-symdsp/Effects/{typeof(TEffect).Name}.cs";

    if (!File.Exists(Path.Combine(repoRoot, source)))
        throw new InvalidOperationException($"{typeof(TEffect).Name} isn't in {source}: keep each effect in a file named after it.");

    Write(Path.Combine(dir, className + ".h"), DspCompiler.CompileCpp<TEffect>(className, DspPrecision.Double, source));
}

void Write(string path, string code)
{
    // The repository's files are CRLF; normalize so the output is the same on every platform.
    code = code.Replace("\r\n", "\n").Replace("\n", "\r\n");

    // Leave unchanged files alone, so their timestamps don't trigger rebuilds.
    if (File.Exists(path) && File.ReadAllText(path) == code)
    {
        Console.WriteLine($"{path}: unchanged");

        return;
    }

    File.WriteAllText(path, code);

    Console.WriteLine($"{path}: written");
}

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
    {
        if (Directory.Exists(Path.Combine(dir.FullName, "stompbox-stomps")))
            return dir.FullName;
    }

    throw new InvalidOperationException("Can't find the Stompbox repository (no stompbox-stomps folder above the program).");
}
