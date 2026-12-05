#pragma once

// Polyphonic pitch shifter: a correlation-spliced delay line.
//
// Derived from TONE3000's PitchShift (https://github.com/tone-3000/tone3000-plugin, plugin/src/PitchShift.cpp),
// MIT License, Copyright (c) 2026 TONE3000 (see THIRD-PARTY-NOTICES.txt). The research behind its tuning is in that
// repository's plugin/docs/pitch-shift.md.
//
// Engine: the Eventide H949 "de-glitch" idea. One read tap runs through a ring buffer at the pitch ratio, so its delay
// behind the write head drifts between a floor (MIN_DELAY_MS) and the buffer size (the Window). When it reaches the
// end it has to jump back; the jump lands where the buffer's recent waveform best matches the tap's (normalised
// cross-correlation, scored as damage per splice over splices per second so a long jump with a good match beats a
// short perfect one), and the two taps crossfade. On periodic material that is a whole number of periods, so the
// joint is inaudible and the fade is short (30 ms); a chord gets the best compromise lag, and the worse the match the
// longer the fade (up to 120 ms), so the partials that don't line up drift across instead of clicking. Time-domain,
// so bass is no harder than guitar.
//
// Onset re-sync: a pick attack (a jump in the high-passed input's energy over its recent floor and ceiling) splices
// the tap straight to the freshest end of the buffer, so attacks arrive a few ms late regardless of where the tap had
// drifted. The felt latency is therefore set by the attacks, not by the buffer, and the buffer size is a quality
// trade: the lowest note it can hold a full period of, and how often it splices. 20 ms is a guitar setting (an E1
// period is 24 ms); 30 ms is the default and works for bass; 40 / 60 splice less often. The mean latency is
// (floor + buffer) / 2.
//
// The shift is continuous: a pitch change takes effect on the next sample, and a pending lag search survives it
// unless the drift changes direction or jumps by a lot, so a sweep never leaves the tap at the buffer end without a
// plan.
//
// Mix is the shifted signal's share of the output. The dry it blends against is the input held by the floor, so a
// partial mix lands the dry with the re-synced attacks rather than leading the shift by the tap's drift.
//
// Channels: up to MAX_CHANNELS share one control path (the onset detector and the lag search run on their mean) and
// one tap position, so a stereo image never smears; each channel keeps its own ring.
//
// Process() never allocates. All calls are from the audio thread, Init() included.

#include <cstdint>
#include <vector>
#include <array>

class PitchShifter
{
public:
	static constexpr int MAX_CHANNELS = 2;
	static constexpr double MIN_DELAY_MS = 2.0;

	// The delay buffer the read tap drifts across
	enum class Window
	{
		Ms20,
		Ms30,
		Ms40,
		Ms60
	};

	static constexpr std::array<int, 4> WINDOW_MS { 20, 30, 40, 60 };
	static constexpr Window DEFAULT_WINDOW = Window::Ms30;

	PitchShifter();
	~PitchShifter();

	// Sizes the buffers for the largest window at this rate and restarts the engine
	void Init(int sampleRate);

	// Clears the buffers and fades the shift back in once the tap has audio under it
	void Reset();

	// Each setter early-outs when the value is unchanged, so they can be called every block
	void SetSemitones(float semitones);
	void SetWindow(Window window);
	void SetMix(float mix);			// 0: dry (held by the floor), 1: pure shift

	// Shifts numChannels (at most MAX_CHANNELS) channels; input and output may be the same buffers
	void Process(int numChannels, int count, float** input, float** output);

	// The tap's mean delay for the current window
	int GetLatencySamples() const;

	static int GetWindowMs(Window window)
	{
		return WINDOW_MS[(size_t)window];
	}

	static int GetMinDelaySamples(double sampleRate)
	{
		return (int)(sampleRate * MIN_DELAY_MS * 0.001);
	}

	static int GetWindowSamples(Window window, double sampleRate)
	{
		return (int)(sampleRate * GetWindowMs(window) * 0.001);
	}

private:
	// Power-of-two ring indexed by absolute sample number; sample i lives at buf[i & mask]. Mirrored (every sample
	// written twice, size apart) so any window ending at sample i is contiguous memory: the correlation is then a
	// plain dot product the compiler vectorises. Reads are 4-point Hermite so a fractional tap is smooth.
	class Ring
	{
	public:
		void Init(int minSize);
		void Clear();

		void Write(int64_t i, float x)
		{
			uint32_t k = (uint32_t)i & mask;

			buf[k] = x;
			buf[k + (uint32_t)size] = x;
		}

		float At(int64_t i) const
		{
			return buf[(uint32_t)i & mask];
		}

		float Read(double pos) const;

		// The n samples before sample i (excluding it), oldest first
		const float* WindowEndingAt(int64_t i, int n) const
		{
			uint32_t k = (uint32_t)i & mask;

			return buf.data() + ((int)k + size - n);
		}

		size_t GetSize() const
		{
			return (size_t)size;
		}

	private:
		std::vector<float> buf;
		uint32_t mask = 0;
		int size = 0;
	};

	// Linear ramp toward a target over a fixed time; a new target restarts the ramp from where it is
	class LinearSmoother
	{
	public:
		void Init(double sampleRate, double rampSeconds);
		void SetCurrentAndTarget(float value);
		void SetTarget(float value);
		float GetNext();

	private:
		float current = 0;
		float target = 0;
		float step = 0;
		int rampSamples = 1;
		int stepsLeft = 0;
	};

	// Lag search, incremental. The reference is the tap's recent waveform, copied when the search starts; candidates
	// are buffer positions scored as damage per splice (1 - ncc) over the seconds the jump buys, so a long jump with a
	// good match beats a short perfect one (max-ncc alone picks one-period hops and splices constantly on low dyads).
	// The result is a tap jump (new position = tap + jump); a jump found a few ms early stays valid because both
	// segments move together on a sustained note.
	struct Search
	{
		bool active = false;
		bool ready = false;
		int lo = 0;
		int hi = 0;
		int next = 0;
		int perSample = 1;
		double bestScore = -1e9;
		double bestNcc = 0.0;
		int bestDelay = 0;
		int64_t now0 = 0;
		int64_t a0 = 0;
		int64_t resultJump = 0;
	};

	static constexpr int HISTORY_CELLS = 50;	// 1 ms energy cells kept for the onset detector

	void ApplyWindow();
	void UpdateFadeRange();
	int LowGuard() const;
	int FadeFor(double ncc, double room) const;
	void ResetState();
	double NccAt(int64_t b) const;
	void BeginSearch(int lo, int hi, int lead);
	void Consider(int d);
	void StepSearch(int count);
	void StartFade(int64_t jump, int fadeSamples);
	bool DetectOnset(double x);

	double sampleRate = 0.0;
	float semitones = 0.0f;
	Window window = DEFAULT_WINDOW;
	float mix = 1.0f;
	double ratio = 1.0;

	// The shift fades in against the dry once the rings have been primed: after a reset the tap reads a cleared
	// ring for one floor delay, so the fade-in waits for primeLeft samples
	LinearSmoother wetMix;
	LinearSmoother mixSmoother;
	int primeLeft = 0;

	// One ring per channel for the audio, and one for the control signal (the channel mean) the detector and the lag
	// search run on
	std::array<Ring, MAX_CHANNELS> rings;
	Ring control;
	int64_t written = 0;	// Samples written so far; the newest is written - 1

	// Geometry at the current rate / window, in samples. fadeLo..fadeHi is the drift fade's range and searchLeadNow
	// the drift search's lead here (the constants, cut down by the buffer and the ratio, see UpdateFadeRange)
	int dMin = 0;
	int dMax = 0;
	int corrLen = 0;
	int fadeLen = 0;
	int fadeMaxLen = 0;
	int fadeMinLen = 0;
	int fadeLo = 0;
	int fadeHi = 0;
	int onsetFadeLen = 0;
	int onsetSpan = 0;
	int refractory = 0;
	int cellLen = 1;
	int coarseStep = 1;
	int searchLead = 1;
	int searchLeadNow = 1;

	// Read taps (absolute positions) and the crossfade between them. fadeNcc is how well the two correlate, which
	// sets the fade's gain law.
	double rA = 0.0;
	double rB = 0.0;
	bool fading = false;
	double fade = 0.0;
	double fadeInc = 0.0;
	double fadeNcc = 1.0;

	Search search;
	std::vector<float> ref;
	double refXX = 0.0;

	// Onset detector: first-order HPF, 2 ms energy smoother, 1 ms min/max history cells
	double hpA = 0.0;
	double hpZ1 = 0.0;
	double hpZ2 = 0.0;
	double smoothA = 0.0;
	double eHf = 0.0;
	std::array<float, HISTORY_CELLS> minHist {};
	std::array<float, HISTORY_CELLS> maxHist {};
	double minAcc = 1e9;
	double maxAcc = 0.0;
	int64_t lastOnset = 0;
};
