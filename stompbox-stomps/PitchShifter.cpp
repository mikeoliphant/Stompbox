// Derived from TONE3000's PitchShift (https://github.com/tone-3000/tone3000-plugin, plugin/src/PitchShift.cpp),
// MIT License, Copyright (c) 2026 TONE3000 (see THIRD-PARTY-NOTICES.txt).

#include <math.h>
#include <algorithm>

#include "PitchShifter.h"

// Tuning, all in ms so every rate behaves the same. The values are the ones the original's bench settled on.

// A drift splice crossfades over FADE_MS when its lag matches well and stretches toward FADE_MAX_MS as the match
// worsens (ncc from FADE_NCC_HI down to FADE_NCC_LO). On a dissonant chord no lag lines every partial up; a short
// fade turns each mismatched partial's phase step into a click, a long one spreads it below the chord. FADE_MIN_MS is
// the shortest fade the geometry plans for: a splice landing at the far end of its range has only that much buffer
// left to fade in.
static constexpr double FADE_MS = 30.0;
static constexpr double FADE_MAX_MS = 120.0;
static constexpr double FADE_MIN_MS = 6.0;
static constexpr double FADE_NCC_HI = 0.95;
static constexpr double FADE_NCC_LO = 0.6;
static constexpr double ONSET_FADE_MS = 2.0;		// Crossfade of an onset re-sync
static constexpr double MAX_CORR_MS = 25.0;			// Correlation window (capped at the buffer)
static constexpr double ONSET_SPAN_MS = 4.0;		// An onset re-sync lands within this of the floor
static constexpr double REFRACTORY_MS = 40.0;		// One re-sync per attack
static constexpr double DETECTOR_HPF_HZ = 600.0;	// Attacks are HF-rich, low fundamentals never ripple it
static constexpr double DETECTOR_SMOOTH_MS = 2.0;
static constexpr int HISTORY_SKIP_CELLS = 5;		// The attack itself is not its own reference
static constexpr double ONSET_OVER_MIN = 7.94;		// 9 dB over the recent floor ...
static constexpr double ONSET_OVER_MAX = 3.98;		// ... and 6 dB over the recent ceiling (a new peak; a beating dyad
													// swings its HF energy by less)

// Lag search granularity: 4 samples at 48 kHz, refined to the sample around the coarse best. Free in quality, 3x
// cheaper than exhaustive.
static constexpr double COARSE_STEP_RATE = 12000.0;

// A drift splice is predictable (the tap approaches the buffer end at a known rate), so its lag search is spread over
// the samples of this lead instead of running as one burst: at a 16-sample host buffer the burst alone (400-800 us at
// 48 kHz) blew the callback budget and clicked.
static constexpr double SEARCH_LEAD_MS = 4.0;

// An upshift tap gains on the write head, so every fade and every search lead spends buffer at the drift rate (three
// samples a sample at +24). Whatever they leave is the range of jumps a splice may choose from, and a splice is only
// clean at a whole number of periods: the range has to be at least a period long for every note to have one. Half the
// buffer is kept for it; where the fades and the lead don't fit beside that (above +8 on the 20 ms buffer, +11 on
// 30 ms) they shrink to make room. Smaller shares keep longer fades but leave notes whose period the range misses
// off-pitch.
static constexpr double UPSHIFT_LAND_SHARE = 0.5;

// A pitch change smaller than this (in ratio; ~1.7 st around unity) keeps a pending search: the landing moves by at
// most the change times the lead, ~20 samples, which the landing range's margins cover.
static constexpr double SEARCH_KEEP_RATIO = 0.1;

// Fade-in and mix blends: every transition passes through a mix, never a jump
static constexpr double BLEND_SECONDS = 0.025;

static constexpr double PI = 3.14159265358979323846;

void PitchShifter::Ring::Init(int minSize)
{
	size = 1;

	while (size < minSize)
		size <<= 1;

	buf.assign((size_t)size * 2, 0.0f);
	mask = (uint32_t)(size - 1);
}

void PitchShifter::Ring::Clear()
{
	std::fill(buf.begin(), buf.end(), 0.0f);
}

float PitchShifter::Ring::Read(double pos) const
{
	int64_t i = (int64_t)floor(pos);
	float t = (float)(pos - (double)i);

	float xm1 = At(i - 1);
	float x0 = At(i);
	float x1 = At(i + 1);
	float x2 = At(i + 2);

	float c = 0.5f * (x1 - xm1);
	float v = x0 - x1;
	float w = c + v;
	float a = w + v + 0.5f * (x2 - x0);
	float b = w + a;

	return ((a * t - b) * t + c) * t + x0;
}

void PitchShifter::LinearSmoother::Init(double sampleRate, double rampSeconds)
{
	rampSamples = std::max(1, (int)floor(sampleRate * rampSeconds));

	SetCurrentAndTarget(target);
}

void PitchShifter::LinearSmoother::SetCurrentAndTarget(float value)
{
	current = target = value;
	stepsLeft = 0;
}

void PitchShifter::LinearSmoother::SetTarget(float value)
{
	if (value == target)
		return;

	target = value;
	stepsLeft = rampSamples;
	step = (target - current) / (float)rampSamples;
}

float PitchShifter::LinearSmoother::GetNext()
{
	if (stepsLeft <= 0)
		return target;

	current += step;

	if (--stepsLeft == 0)
		current = target;

	return current;
}

PitchShifter::PitchShifter()
{
}

PitchShifter::~PitchShifter()
{
}

void PitchShifter::Init(int newSampleRate)
{
	sampleRate = newSampleRate;

	fadeLen = std::max(8, (int)(sampleRate * FADE_MS * 0.001));
	fadeMaxLen = std::max(fadeLen, (int)(sampleRate * FADE_MAX_MS * 0.001));
	fadeMinLen = std::max(8, (int)(sampleRate * FADE_MIN_MS * 0.001));
	onsetFadeLen = std::max(8, (int)(sampleRate * ONSET_FADE_MS * 0.001));
	onsetSpan = (int)(sampleRate * ONSET_SPAN_MS * 0.001);
	refractory = (int)(sampleRate * REFRACTORY_MS * 0.001);
	searchLead = std::max(1, (int)(sampleRate * SEARCH_LEAD_MS * 0.001));
	cellLen = std::max(1, (int)(sampleRate * 0.001));
	coarseStep = std::max(1, (int)lround(sampleRate / COARSE_STEP_RATE));
	hpA = exp(-2.0 * PI * DETECTOR_HPF_HZ / sampleRate);
	smoothA = exp(-1.0 / (sampleRate * DETECTOR_SMOOTH_MS * 0.001));

	// Rings hold the largest window plus the correlation reach behind the farthest candidate and the overshoot of a
	// late search and of a downshift tap running deeper through the longest fade
	int maxCorr = (int)(sampleRate * MAX_CORR_MS * 0.001);
	int reach = GetWindowSamples(Window::Ms60, sampleRate) + maxCorr + fadeMaxLen + 2 * searchLead + 64;

	for (auto& ring : rings)
		ring.Init(reach);

	control.Init(reach);
	ref.assign((size_t)maxCorr, 0.0f);

	wetMix.Init(sampleRate, BLEND_SECONDS);
	mixSmoother.Init(sampleRate, BLEND_SECONDS);
	mixSmoother.SetCurrentAndTarget(mix);

	ApplyWindow();

	Reset();
}

void PitchShifter::Reset()
{
	ResetState();

	// The fade-in follows once the ring is primed (see primeLeft)
	wetMix.SetCurrentAndTarget(0.0f);
}

void PitchShifter::SetSemitones(float newSemitones)
{
	if (newSemitones == semitones)
		return;

	semitones = newSemitones;

	double newRatio = pow(2.0, (double)semitones / 12.0);

	// A pending search was planned for the old drift: its candidates were shifted by the distance the tap covers
	// during the lead. A small same-direction change (a knob sweep, a block at a time) moves the landing by a few
	// samples, inside the margins the landing range keeps, so the plan stands; a sweep never arrives at the buffer
	// end without one. A direction flip or a big jump would land the tap off the buffer, so those start over.
	auto direction = [](double r) { return (r > 1.0) ? 1 : ((r < 1.0) ? -1 : 0); };

	if ((direction(newRatio) != direction(ratio)) || (fabs(newRatio - ratio) > SEARCH_KEEP_RATIO))
		search = Search();

	ratio = newRatio;

	if (sampleRate > 0)
		UpdateFadeRange();
}

void PitchShifter::SetWindow(Window newWindow)
{
	if (newWindow == window)
		return;

	window = newWindow;

	// The rings are sized for the largest window and stay valid; a tap now outside the new range gets an ordinary
	// splice back in (the drift logic sees its delay past the end). Only a pending search, planned for the old
	// range, is dropped.
	if (sampleRate > 0)
		ApplyWindow();

	search = Search();
}

void PitchShifter::SetMix(float newMix)
{
	newMix = std::clamp(newMix, 0.0f, 1.0f);

	if (newMix == mix)
		return;

	mix = newMix;

	mixSmoother.SetTarget(mix);
}

int PitchShifter::GetLatencySamples() const
{
	return (dMin + dMax) / 2;
}

void PitchShifter::ApplyWindow()
{
	dMin = GetMinDelaySamples(sampleRate);
	dMax = GetWindowSamples(window, sampleRate);
	corrLen = std::min(dMax, (int)(sampleRate * MAX_CORR_MS * 0.001));

	UpdateFadeRange();
}

// The longest drift fade and the search lead this ratio and window allow. An upshift tap gains on the write head, so
// one cycle spends buffer on the fade that lands the tap, the next search's lead and the fade after it, all at the
// drift rate (landLo in Process()). The longest fade is held to a sixth of the range, and where the cycle would
// leave less than UPSHIFT_LAND_SHARE of the buffer to land in, the fade and the lead scale down together until it
// does. A downshift tap only runs deeper, which costs ring memory, not range, so it keeps the full span and the full
// lead.
void PitchShifter::UpdateFadeRange()
{
	double drift = fabs(1.0 - ratio);
	double hi = fadeMaxLen;
	double lead = searchLead;
	int floorLen = fadeMinLen;

	if (ratio > 1.0)
	{
		hi = std::max<double>(fadeMinLen, std::min(hi, (double)(dMax - dMin) / (6.0 * drift)));

		double cost = drift * (2.0 * hi + lead + 4.0) + 6.0;
		double budget = dMax * (1.0 - UPSHIFT_LAND_SHARE);

		if (cost > budget)
		{
			double scale = budget / cost;

			hi *= scale;
			lead *= scale;
			floorLen = 8;
		}
	}

	fadeHi = std::max(floorLen, (int)hi);
	fadeLo = std::min(fadeLen, fadeHi);
	searchLeadNow = std::max(1, (int)lead);
}

// Delay floor the tap may approach at the current ratio: an upshift tap gains on the write head during a fade, so
// the floor moves out to keep the interpolator behind the newest sample
int PitchShifter::LowGuard() const
{
	return std::max(dMin, (int)(std::max(0.0, ratio - 1.0) * fadeHi) + 4);
}

// Fade length for a drift splice whose best lag matched with ncc, within room, the samples the destination tap can
// fade before it runs out of buffer
int PitchShifter::FadeFor(double ncc, double room) const
{
	double t = std::clamp((FADE_NCC_HI - ncc) / (FADE_NCC_HI - FADE_NCC_LO), 0.0, 1.0);
	double len = fadeLo + t * (fadeHi - fadeLo);

	return std::max(8, (int)std::min(len, room));
}

void PitchShifter::ResetState()
{
	for (auto& ring : rings)
		ring.Clear();

	control.Clear();

	// Start at the floor
	rA = rB = (double)(written - dMin);
	primeLeft = dMin + 8;
	fading = false;
	search = Search();

	hpZ1 = hpZ2 = 0.0;
	eHf = 0.0;
	minHist.fill(1e9f);
	maxHist.fill(0.0f);
	minAcc = 1e9;
	maxAcc = 0.0;
	lastOnset = -(1 << 30);
}

// Normalised cross-correlation of the reference with the corrLen control samples ending at b
double PitchShifter::NccAt(int64_t b) const
{
	const float* y = control.WindowEndingAt(b, corrLen);
	const float* x = ref.data();

	// Eight independent accumulators: float sums can't be reassociated by the compiler, so this is what lets the loop
	// run as SIMD lanes
	float xy[8] = {};
	float yy[8] = {};
	int i = 0;

	for (; i + 8 <= corrLen; i += 8)
	{
		for (int k = 0; k < 8; k++)
		{
			xy[k] += x[i + k] * y[i + k];
			yy[k] += y[i + k] * y[i + k];
		}
	}

	for (; i < corrLen; i++)
	{
		xy[0] += x[i] * y[i];
		yy[0] += y[i] * y[i];
	}

	double sxy = 0.0;
	double syy = 0.0;

	for (int k = 0; k < 8; k++)
	{
		sxy += xy[k];
		syy += yy[k];
	}

	return sxy / (sqrt(refXX * syy) + 1e-9);
}

// Start scoring candidate delays [lo, hi] against the tap's waveform now, spread over lead samples (0: all at once,
// for the onset re-sync)
void PitchShifter::BeginSearch(int lo, int hi, int lead)
{
	search.active = true;
	search.ready = false;
	search.now0 = written - 1;
	search.a0 = (int64_t)floor(rA);
	search.lo = lo;
	search.hi = std::max(lo, hi);
	search.next = lo;
	search.bestScore = -1e9;
	search.bestDelay = lo;

	const float* x = control.WindowEndingAt(search.a0, corrLen);

	std::copy(x, x + corrLen, ref.begin());

	refXX = 0.0;

	for (int i = 0; i < corrLen; i++)
		refXX += (double)x[i] * x[i];

	int candidates = (search.hi - search.lo) / coarseStep + 1;

	search.perSample = (lead > 0) ? ((candidates + lead - 1) / lead) : candidates;
}

void PitchShifter::Consider(int d)
{
	double curDelay = (double)(search.now0 - search.a0);
	double jump = std::max(1.0, fabs(curDelay - (double)d));
	double ncc = NccAt(search.now0 - d);
	double score = -(1.0 - ncc) / jump;

	if (score > search.bestScore)
	{
		search.bestScore = score;
		search.bestDelay = d;
		search.bestNcc = ncc;
	}
}

// Scores up to count coarse candidates; on the last one refines to the sample around the best and publishes the jump
void PitchShifter::StepSearch(int count)
{
	while ((count-- > 0) && (search.next <= search.hi))
	{
		Consider(search.next);

		search.next += coarseStep;
	}

	if (search.next > search.hi)
	{
		if (coarseStep > 1)
		{
			int best = search.bestDelay;
			int lo = std::max(search.lo, best - coarseStep + 1);
			int hi = std::min(search.hi, best + coarseStep - 1);

			for (int d = lo; d <= hi; d++)
			{
				if (d != best)
					Consider(d);
			}
		}

		search.resultJump = (search.now0 - search.bestDelay) - search.a0;
		search.active = false;
		search.ready = true;
	}
}

// Crossfade to the tap position rA + jump, the one the search just found. A plan kept across a pitch change (see
// SetSemitones()) is checked here: a destination ahead of the write head or off the ring is dropped and the next
// sample plans afresh.
void PitchShifter::StartFade(int64_t jump, int fadeSamples)
{
	search.ready = false;

	double destDelay = (double)(written - 1) - (rA + (double)jump);

	if ((destDelay < 2.0) || (destDelay > (double)rings[0].GetSize() - 8.0))
		return;

	// Keep rA's fraction so the splice is a pure integer lag
	rB = rA + (double)jump;
	fading = true;
	fade = 0.0;
	fadeInc = 1.0 / fadeSamples;
	fadeNcc = std::clamp(search.bestNcc, 0.0, 1.0);
}

// Runs the detector on one control sample; true on a pick attack
bool PitchShifter::DetectOnset(double x)
{
	int64_t now = written - 1;

	// y = x - x[-1] + a * y[-1]
	double hp = x - hpZ1 + hpA * hpZ2;

	hpZ1 = x;
	hpZ2 = hp;

	eHf = smoothA * eHf + (1.0 - smoothA) * hp * hp;

	int64_t cellNow = now / cellLen;

	if (((now % cellLen) == 0) && (now > 0))
	{
		// Commit the finished cell
		size_t prev = (size_t)((cellNow - 1) % HISTORY_CELLS);

		minHist[prev] = (float)minAcc;
		maxHist[prev] = (float)maxAcc;
		minAcc = 1e9;
		maxAcc = 0.0;
	}

	minAcc = std::min(minAcc, eHf);
	maxAcc = std::max(maxAcc, eHf);

	double recentMin = 1e9;
	double recentMax = 0.0;

	for (int back = HISTORY_SKIP_CELLS; back < HISTORY_CELLS; back++)
	{
		size_t cell = (size_t)((cellNow - back + 4 * HISTORY_CELLS) % HISTORY_CELLS);

		recentMin = std::min(recentMin, (double)minHist[cell]);
		recentMax = std::max(recentMax, (double)maxHist[cell]);
	}

	return (eHf > 1e-7) && (eHf > recentMin * ONSET_OVER_MIN) && (eHf > recentMax * ONSET_OVER_MAX);
}

void PitchShifter::Process(int numChannels, int count, float** input, float** output)
{
	numChannels = std::min(numChannels, MAX_CHANNELS);

	if ((sampleRate <= 0) || (numChannels <= 0) || (count <= 0))
		return;

	float channelScale = 1.0f / (float)numChannels;

	// How far the tap's delay moves over a search lead / a fade. The lead is padded by a few samples so a planned
	// search always completes before the tap reaches the trigger.
	double drift = fabs(1.0 - ratio);
	double leadDrift = drift * (searchLeadNow + 4);
	int leadDriftI = (int)ceil(leadDrift);

	// An upshift fade always runs fadeHi (fadeLo meets it there); a downshift one is planned for the shortest and gets
	// whatever room the landing has
	int fadeDrift = (int)ceil(drift * ((ratio > 1.0) ? fadeHi : fadeMinLen));

	for (int i = 0; i < count; i++)
	{
		int64_t now = written++;
		float dry[MAX_CHANNELS];
		float controlValue = 0.0f;

		for (int ch = 0; ch < numChannels; ch++)
		{
			float x = input[ch][i];

			dry[ch] = x;
			rings[ch].Write(now, x);
			controlValue += x;
		}

		controlValue *= channelScale;
		control.Write(now, controlValue);

		double delay = (double)now - rA;
		int guard = LowGuard();
		bool onset = DetectOnset(controlValue);

		// Where a splice may land (delay at splice time). Downshift: anywhere from the floor up to where the shortest
		// fade and the next search's lead still fit before dMax. Upshift: the mirror image above the guard. The onset
		// re-sync targets the front of that range.
		int landLo = (ratio > 1.0) ? std::min(guard + fadeDrift + leadDriftI + 2, dMax) : dMin;
		int landHi = (ratio < 1.0) ? std::max(dMin, dMax - fadeDrift - leadDriftI - 2) : dMax;

		if (!fading)
		{
			if (onset && ((now - lastOnset) > refractory) && (delay > (landLo + onsetSpan)))
			{
				// Onset re-sync: a pick attack brings the tap to the front of the buffer, so attacks arrive with the
				// floor delay wherever the tap was. A small search, run at once.
				lastOnset = now;

				BeginSearch(landLo, std::min(landLo + onsetSpan, dMax), 0);
				StepSearch(search.perSample);
				StartFade(search.resultJump, onsetFadeLen);

				// The attack becomes the reference: a re-trigger needs a fresh dip
				minHist.fill((float)eHf);
				maxHist.fill((float)eHf);
				minAcc = maxAcc = eHf;
			}
			else if (ratio < 1.0)
			{
				// Drift splice, downshift: the tap falls back toward dMax. The search is planned a lead early; a
				// candidate that will have delay dL when the splice comes has delay dL - leadDrift now, so the
				// candidate range is the landing range shifted toward the head. If the plan is late (the ratio or
				// window just changed) the tap simply overshoots dMax by the lead; the rings have the room.
				if (!search.active && !search.ready && (delay >= (dMax - leadDrift)))
				{
					int lo = std::max(4, landLo - leadDriftI);

					BeginSearch(lo, std::max(lo, landHi - leadDriftI), searchLeadNow);
				}

				if (search.ready && (delay >= dMax))
				{
					// The destination keeps drifting deeper while it fades in, so it may fade for as long as it
					// takes to reach the end itself (less the lead the next search needs)
					double dest = delay - (double)search.resultJump;
					double room = ((double)dMax - dest - leadDrift - 2.0) / drift;

					StartFade(search.resultJump, FadeFor(search.bestNcc, room));
				}
			}
			else if (ratio > 1.0)
			{
				// Upshift: the tap gains on the write head toward the guard; the candidates sit deeper than where
				// they will land. The guard already leaves room for the longest fade.
				if (!search.active && !search.ready && (delay <= (guard + leadDrift)))
					BeginSearch(landLo + leadDriftI, landHi + leadDriftI, searchLeadNow);

				if (search.ready && (delay <= guard))
					StartFade(search.resultJump, FadeFor(search.bestNcc, fadeHi));
			}
		}

		if (search.active)
			StepSearch(search.perSample);

		// Read. The fade is a raised cosine; taps that don't correlate add in power rather than amplitude, so the
		// gains are normalised by the taps' correlation (r = 1 leaves the plain complementary fade, r = 0 is the
		// equal-power one), and the level holds through the fade either way.
		float gainA = 1.0f;
		float gainB = 0.0f;

		if (fading)
		{
			gainB = (float)(0.5 - 0.5 * cos(PI * fade));
			gainA = 1.0f - gainB;

			float r = (float)fadeNcc;
			float norm = sqrtf(gainA * gainA + gainB * gainB + 2.0f * gainA * gainB * r);

			gainA /= norm;
			gainB /= norm;

			fade += fadeInc;
		}

		if ((primeLeft > 0) && (--primeLeft == 0))
			wetMix.SetTarget(1.0f);

		// The wet fades in against the untouched input. Mix is the dry/wet blend inside that: the dry it crossfades
		// against is the input held by the floor, because attacks re-sync the tap to the floor. Without it the dry
		// would lead the shift by the tap's drift and comb against it.
		float fadeIn = wetMix.GetNext();
		float mixNow = mixSmoother.GetNext();

		for (int ch = 0; ch < numChannels; ch++)
		{
			float wet = rings[ch].Read(rA);

			if (fading)
				wet = wet * gainA + gainB * rings[ch].Read(rB);

			float dryRef = rings[ch].At(now - dMin);
			float mixOut = dryRef + mixNow * (wet - dryRef);

			output[ch][i] = (1.0f - fadeIn) * dry[ch] + fadeIn * mixOut;
		}

		if (fading && (fade >= 1.0))
		{
			rA = rB;
			fading = false;
		}

		rA += ratio;
		rB += ratio;
	}
}
