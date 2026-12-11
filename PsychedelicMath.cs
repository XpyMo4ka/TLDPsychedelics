using System;
using System.Collections.Generic;

namespace TLDPsychedelics
{
    public enum LsdPhase
    {
        Sober,
        Onset,
        ComeUp,
        Peak,
        Plateau,
        Comedown,
        Afterglow
    }

    public enum CannabisStrain
    {
        Hybrid = 0,
        Sativa = 1,
        Indica = 2
    }

    public enum StimulantKind
    {
        Cocaine = 0,
        Amphetamine = 1,
        Meth = 2
    }

    public struct LsdDose
    {
        public float ElapsedSec;
        public float EffectiveUg;
        public float DurationSec;
    }

    public struct ShroomDose
    {
        public float ElapsedSec;
        public float EffectiveGrams;
        public float DurationSec;
    }

    public struct ThcDose
    {
        public float ElapsedSec;
        public float Potency;
        public float OnsetSec;
        public float DurationSec;
        public CannabisStrain Strain;
    }

    public struct EdibleDose
    {
        public float ElapsedSec;
        public float Potency;
        public float OnsetSec;
        public float DurationSec;
    }

    public struct StimulantDose
    {
        public float ElapsedSec;
        public float Potency;
        public float OnsetSec;
        public float DurationSec;
        public StimulantKind Kind;
    }

    public struct NitrousDose
    {
        public float ElapsedSec;
        public float Potency;
        public float DurationSec;
    }

    /// Snapshot of all real-time sensory, visual, audio, movement, and physiological outputs.
    public struct AlteredStateSnapshot
    {
        // Core substance levels
        public float LsdIntensity;
        public float LsdWaveIntensity;
        public float ShroomsIntensity;
        public float TotalPsychedelic;   // Combined LSD + Psilocybin
        public float ThcIntensity;       // Combined smoked + oral 11-OH-THC
        public float SmokedThcIntensity;
        public float EdibleIntensity;
        public float StimulantIntensity; // Combined Cocaine / Amphetamine / Meth
        public float StimOverload;       // Psychosis / overstimulation at high stim doses (0..1)
        public float NitrousIntensity;   // N2O dissociation (0..1.2)
        public float Synergy;            // Combined nonlinear cross-drug synergy (0..2.0)
        public float LsdTolerance;       // 5-HT2A rapid cross-tolerance (0..1)
        public LsdPhase Phase;
        public CannabisStrain ActiveStrain;
        public StimulantKind DominantStimulant;
        public float FixationBoost;      // 0..1 stare-fixation amplification
        public float SynesthesiaPulse;   // 0..1 audio-reactive spectrum pulse

        // Visual parameters
        public float SurfaceFlow;        // Floor/wall/asphalt texture drifting & melting (0..2.2)
        public float VortexTwist;        // Swirling texture vortices twisting surfaces into spirals (0..1.8)
        public float FractalRecursion;   // Droste/kaleidoscopic recursive feedback on world textures (0..1.5)
        public float VisionLoss;         // Extreme-dose/breakthrough fading of real vision into pure fractals (0..0.96)
        public float VisualTempoMult;    // Visual motion speed multiplier (0.75..2.4)
        public float Breathing;          // Organic surface & spatial breathing (0..2.0)
        public float Trails;             // Visual tracers / afterimages (0..1.35)
        public float ColorSaturation;    // Extra saturation boost (0..1.25)
        public float HueDriftAmp;        // Slow hue shift amplitude in degrees (0..48)
        public float WarmthShift;        // Temperature shift (-18 cold electric stim .. +36 warm weed/shrooms)
        public float BloomBoost;         // Soft luminous halos (0..1.5)
        public float ChromaticPrism;     // RGB prism dispersion (0..1.35)
        public float GeometryOev;        // Multi-layer Julia/LogPolar/Voronoi fractal overlay (0..1.6)
        public float LensWave;           // Lens breathing distortion (0..1.0)
        public float Vignette;           // Cozy weed / stim tunnel vignette (0..0.52)
        public float FovDelta;           // Degrees added to FOV (-6 .. +11)
        public float HeadSway;           // Organic sway (0..1.0)
        public float StimJitter;         // Micro-tremor / electric sharpness (0..1.0)
        public float NitrousWahWah;      // N2O metallic oscillation (0..1.0)

        // Audio DSP parameters
        public float ReverbMix;          // 0..1.0
        public float ChorusDepth;        // 0..1.0
        public float EchoMix;            // 0..0.65
        public float LowPassCutoffHz;    // 5200..22000
        public float HighPassCutoffHz;   // 10..420 (stimulant electric crispness)
        public float AmbientShimmer;     // 0..1.0
        public float HeartbeatIntensity; // 0..1.0

        // Gameplay & survival physiology
        public float MoveSpeedMult;      // 0.84..1.30
        public float ThirstDrainMult;    // 1.0..3.0
        public float HungerDrainMult;    // 0.25..2.4

        public bool IsActive =>
            LsdIntensity > 0.002f ||
            ShroomsIntensity > 0.002f ||
            ThcIntensity > 0.002f ||
            StimulantIntensity > 0.002f ||
            NitrousIntensity > 0.002f;
    }

    /// Pure Unity-free pharmacokinetic, cross-tolerance, and nonlinear synergy simulation math.
    public sealed class PharmacologyState
    {
        public const float StandardLsdDurationSec = 1120f;     // ~18.7 min
        public const float StandardShroomDurationSec = 720f;   // ~12.0 min
        public const float StandardThcDurationSec = 400f;      // ~6.7 min
        public const float StandardEdibleDurationSec = 960f;   // ~16.0 min
        public const float StandardNitrousDurationSec = 55f;   // ~55 sec intense blast

        private readonly List<LsdDose> _lsdDoses = new List<LsdDose>(8);
        private readonly List<ShroomDose> _shroomDoses = new List<ShroomDose>(8);
        private readonly List<ThcDose> _thcDoses = new List<ThcDose>(16);
        private readonly List<EdibleDose> _edibleDoses = new List<EdibleDose>(8);
        private readonly List<StimulantDose> _stimDoses = new List<StimulantDose>(12);
        private readonly List<NitrousDose> _nitrousDoses = new List<NitrousDose>(8);

        public float LsdTolerance { get; private set; } // Shared 5-HT2A cross-tolerance (LSD + Shrooms)
        public float ClockSec { get; private set; }
        public float TotalActiveUg { get; private set; }
        public float TotalActiveShroomGrams { get; private set; }
        public float SativaWeight { get; private set; }
        public float IndicaWeight { get; private set; }

        public int ActiveLsdDoseCount => _lsdDoses.Count;
        public int ActiveShroomDoseCount => _shroomDoses.Count;
        public int ActiveThcDoseCount => _thcDoses.Count;
        public int ActiveEdibleDoseCount => _edibleDoses.Count;
        public int ActiveStimulantDoseCount => _stimDoses.Count;
        public int ActiveNitrousDoseCount => _nitrousDoses.Count;

        public void Reset()
        {
            _lsdDoses.Clear();
            _shroomDoses.Clear();
            _thcDoses.Clear();
            _edibleDoses.Clear();
            _stimDoses.Clear();
            _nitrousDoses.Clear();
            LsdTolerance = 0f;
            TotalActiveUg = 0f;
            TotalActiveShroomGrams = 0f;
            SativaWeight = 0.5f;
            IndicaWeight = 0.5f;
        }

        public float IngestLsd(float ug = 100f)
        {
            if (ug <= 0f) return 0f;
            float tolFactor = 1f / (1f + LsdTolerance * 1.45f);
            float effective = ug * tolFactor;
            _lsdDoses.Add(new LsdDose
            {
                ElapsedSec = 0f,
                EffectiveUg = effective,
                DurationSec = StandardLsdDurationSec * (0.95f + Math.Min(effective, 350f) / 1100f)
            });
            return effective;
        }

        public float IngestShrooms(float grams = 2.0f)
        {
            if (grams <= 0f) return 0f;
            // Shares 5-HT2A cross-tolerance with LSD
            float tolFactor = 1f / (1f + LsdTolerance * 1.35f);
            float effective = grams * tolFactor;
            _shroomDoses.Add(new ShroomDose
            {
                ElapsedSec = 0f,
                EffectiveGrams = effective,
                DurationSec = StandardShroomDurationSec * (0.92f + Math.Min(effective, 7f) / 30f)
            });
            return effective;
        }

        public void InhaleCannabis(float potency, bool isBong, CannabisStrain strain = CannabisStrain.Hybrid)
        {
            if (potency <= 0f) return;
            _thcDoses.Add(new ThcDose
            {
                ElapsedSec = 0f,
                Potency = potency,
                OnsetSec = isBong ? 6f : 12f,
                DurationSec = isBong ? StandardThcDurationSec * 1.15f : StandardThcDurationSec,
                Strain = strain
            });
        }

        public void IngestEdible(float potency = 0.85f)
        {
            if (potency <= 0f) return;
            _edibleDoses.Add(new EdibleDose
            {
                ElapsedSec = 0f,
                Potency = potency,
                OnsetSec = 135f,
                DurationSec = StandardEdibleDurationSec
            });
        }

        public void IngestStimulant(float potency, StimulantKind kind)
        {
            if (potency <= 0f) return;
            float onset;
            float dur;
            switch (kind)
            {
                case StimulantKind.Cocaine:
                    onset = 5f;
                    dur = 240f;
                    break;
                case StimulantKind.Meth:
                    onset = 8f;
                    dur = 1150f;
                    break;
                default: // Amphetamine
                    onset = 35f;
                    dur = 820f;
                    break;
            }
            _stimDoses.Add(new StimulantDose
            {
                ElapsedSec = 0f,
                Potency = potency,
                OnsetSec = onset,
                DurationSec = dur,
                Kind = kind
            });
        }

        public void InhaleNitrous(float potency = 1.0f)
        {
            if (potency <= 0f) return;
            _nitrousDoses.Add(new NitrousDose
            {
                ElapsedSec = 0f,
                Potency = potency,
                DurationSec = StandardNitrousDurationSec
            });
        }

        public AlteredStateSnapshot Step(float dt, float timeScale = 1f, float fixation = 0f, float audioPulse = 0f)
        {
            if (dt < 0f || float.IsNaN(dt) || float.IsInfinity(dt)) dt = 0f;
            float scaledDt = dt * Clamp(timeScale, 0.1f, 5f);
            ClockSec += dt;

            fixation = Clamp(fixation, 0f, 1f);
            audioPulse = Clamp(audioPulse, 0f, 1f);

            // 1. Advance LSD doses
            float rawLsd = 0f;
            float activeUg = 0f;
            float primaryProgress = 0f;
            float maxContribution = 0f;

            for (int i = _lsdDoses.Count - 1; i >= 0; i--)
            {
                var d = _lsdDoses[i];
                d.ElapsedSec += scaledDt;
                if (d.ElapsedSec >= d.DurationSec)
                {
                    _lsdDoses.RemoveAt(i);
                    continue;
                }
                _lsdDoses[i] = d;

                float p = d.ElapsedSec / d.DurationSec;
                float curve = EvaluateLsdCurve(p);
                float doseScale = (float)Math.Pow(d.EffectiveUg / 100f, 0.72) * 0.88f;
                float contrib = curve * doseScale;
                rawLsd += contrib;
                activeUg += d.EffectiveUg * curve;

                if (contrib > maxContribution)
                {
                    maxContribution = contrib;
                    primaryProgress = p;
                }

                if (d.ElapsedSec > 110f && d.ElapsedSec < d.DurationSec * 0.7f)
                {
                    float targetTol = Clamp(d.EffectiveUg / 145f, 0f, 0.95f);
                    if (LsdTolerance < targetTol)
                        LsdTolerance = Math.Min(targetTol, LsdTolerance + scaledDt * 0.0022f);
                }
            }

            // 2. Advance Psilocybin Shroom doses
            float rawShrooms = 0f;
            float activeGrams = 0f;
            for (int i = _shroomDoses.Count - 1; i >= 0; i--)
            {
                var sh = _shroomDoses[i];
                sh.ElapsedSec += scaledDt;
                if (sh.ElapsedSec >= sh.DurationSec)
                {
                    _shroomDoses.RemoveAt(i);
                    continue;
                }
                _shroomDoses[i] = sh;

                float p = sh.ElapsedSec / sh.DurationSec;
                float curve = EvaluateShroomCurve(p);
                // 2.0g = ~0.78 intensity, 3.5g = ~1.20, 5.0g+ = heroic dose
                float doseScale = (float)Math.Pow(sh.EffectiveGrams / 2.0f, 0.74) * 0.78f;
                float contrib = curve * doseScale;
                rawShrooms += contrib;
                activeGrams += sh.EffectiveGrams * curve;

                if (sh.ElapsedSec > 85f && sh.ElapsedSec < sh.DurationSec * 0.7f)
                {
                    float targetTol = Clamp(sh.EffectiveGrams / 3.2f, 0f, 0.90f);
                    if (LsdTolerance < targetTol)
                        LsdTolerance = Math.Min(targetTol, LsdTolerance + scaledDt * 0.0024f);
                }
            }

            if (rawLsd < 0.12f && rawShrooms < 0.12f && LsdTolerance > 0f)
                LsdTolerance = Math.Max(0f, LsdTolerance - scaledDt * 0.00020f);

            TotalActiveUg = activeUg;
            TotalActiveShroomGrams = activeGrams;

            // 3. Advance inhaled THC doses & strain weights
            float rawSmokedThc = 0f;
            float satAccum = 0f;
            float indAccum = 0f;
            float strainTotal = 0f;

            for (int i = _thcDoses.Count - 1; i >= 0; i--)
            {
                var t = _thcDoses[i];
                t.ElapsedSec += scaledDt;
                if (t.ElapsedSec >= t.DurationSec)
                {
                    _thcDoses.RemoveAt(i);
                    continue;
                }
                _thcDoses[i] = t;

                float c = t.Potency * EvaluateThcCurve(t.ElapsedSec, t.OnsetSec, t.DurationSec);
                rawSmokedThc += c;
                strainTotal += c;
                if (t.Strain == CannabisStrain.Sativa) satAccum += c;
                else if (t.Strain == CannabisStrain.Indica) indAccum += c;
                else { satAccum += c * 0.5f; indAccum += c * 0.5f; }
            }

            // 4. Advance oral 11-OH-THC edibles
            float rawEdible = 0f;
            for (int i = _edibleDoses.Count - 1; i >= 0; i--)
            {
                var e = _edibleDoses[i];
                e.ElapsedSec += scaledDt;
                if (e.ElapsedSec >= e.DurationSec)
                {
                    _edibleDoses.RemoveAt(i);
                    continue;
                }
                _edibleDoses[i] = e;

                float c = e.Potency * EvaluateEdibleCurve(e.ElapsedSec, e.OnsetSec, e.DurationSec);
                rawEdible += c;
                strainTotal += c * 0.85f;
                indAccum += c * 0.65f;
                satAccum += c * 0.20f;
            }

            if (strainTotal > 0.001f)
            {
                SativaWeight = Clamp(satAccum / strainTotal, 0f, 1f);
                IndicaWeight = Clamp(indAccum / strainTotal, 0f, 1f);
            }
            else
            {
                SativaWeight = 0.5f;
                IndicaWeight = 0.5f;
            }

            CannabisStrain dominantStrain = CannabisStrain.Hybrid;
            if (SativaWeight - IndicaWeight > 0.18f) dominantStrain = CannabisStrain.Sativa;
            else if (IndicaWeight - SativaWeight > 0.18f) dominantStrain = CannabisStrain.Indica;

            // 5. Advance Stimulants (Cocaine, Amphetamine, Meth)
            float rawStim = 0f;
            float cokeContrib = 0f, ampContrib = 0f, methContrib = 0f;
            for (int i = _stimDoses.Count - 1; i >= 0; i--)
            {
                var st = _stimDoses[i];
                st.ElapsedSec += scaledDt;
                if (st.ElapsedSec >= st.DurationSec)
                {
                    _stimDoses.RemoveAt(i);
                    continue;
                }
                _stimDoses[i] = st;

                float c = st.Potency * EvaluateStimulantCurve(st.ElapsedSec, st.OnsetSec, st.DurationSec);
                rawStim += c;
                if (st.Kind == StimulantKind.Cocaine) cokeContrib += c;
                else if (st.Kind == StimulantKind.Meth) methContrib += c;
                else ampContrib += c;
            }

            StimulantKind domStim = StimulantKind.Cocaine;
            if (methContrib >= cokeContrib && methContrib >= ampContrib && methContrib > 0f) domStim = StimulantKind.Meth;
            else if (ampContrib >= cokeContrib && ampContrib > 0f) domStim = StimulantKind.Amphetamine;

            // 6. Advance Nitrous Oxide (N2O)
            float rawNitrous = 0f;
            for (int i = _nitrousDoses.Count - 1; i >= 0; i--)
            {
                var n = _nitrousDoses[i];
                n.ElapsedSec += scaledDt;
                if (n.ElapsedSec >= n.DurationSec)
                {
                    _nitrousDoses.RemoveAt(i);
                    continue;
                }
                _nitrousDoses[i] = n;
                rawNitrous += n.Potency * EvaluateNitrousCurve(n.ElapsedSec, n.DurationSec);
            }

            float smokedThc = 1.20f * (1f - (float)Math.Exp(-rawSmokedThc * 1.15f));
            float edibleThc = 1.30f * (1f - (float)Math.Exp(-rawEdible * 0.95f));
            float thc = Clamp(1.38f * (1f - (float)Math.Exp(-(rawSmokedThc + rawEdible * 1.15f) * 1.10f)), 0f, 1.38f);

            float lsd = Math.Min(3.10f, rawLsd);
            float shrooms = Math.Min(2.40f, rawShrooms);
            float stim = Clamp(1.60f * (1f - (float)Math.Exp(-rawStim * 0.92f)), 0f, 1.60f);
            float nitrous = Clamp(1.25f * (1f - (float)Math.Exp(-rawNitrous * 1.25f)), 0f, 1.25f);

            // Organic wave oscillators
            float waveMod = 1f
                + 0.14f * (float)Math.Sin(ClockSec * 0.19f)
                + 0.09f * (float)Math.Sin(ClockSec * 0.073f + 1.4f);

            // Cannabis re-ignites LSD/Shrooms comedown
            float comedownReignition = (primaryProgress > 0.58f && lsd > 0.06f && thc > 0.08f)
                ? Clamp(thc * 0.44f * (0.25f + lsd), 0f, 0.58f)
                : 0f;

            float lsdEffective = lsd + comedownReignition;
            float lsdWave = Clamp(lsdEffective * waveMod, 0f, 3.30f);
            float shroomWave = Clamp(shrooms * (1f + 0.16f * (float)Math.Sin(ClockSec * 0.15f + 0.7f)), 0f, 2.55f);

            float totalPsychedelic = lsdEffective + shrooms * 0.92f;
            float totalPsyWave = lsdWave + shroomWave * 0.92f;

            // --- Cross-Drug Synergies ---
            // A) Psychedelic x Cannabis
            float strainSynergyMult = 1f + (SativaWeight - 0.5f) * 0.36f + edibleThc * 0.15f;
            float psychWeedSyn = (totalPsychedelic > 0.03f && thc > 0.03f)
                ? Clamp(((float)Math.Sqrt(totalPsychedelic * thc) * 1.12f + totalPsychedelic * thc * 0.50f) * strainSynergyMult, 0f, 1.65f)
                : 0f;

            // B) Soul Bomb: LSD x Shrooms
            float soulBombSyn = (lsdEffective > 0.05f && shrooms > 0.05f)
                ? Clamp((float)Math.Sqrt(lsdEffective * shrooms) * 1.25f, 0f, 1.40f)
                : 0f;

            // C) Psychedelic x Stimulant (electric hyper-speed fractals + sensory overload)
            float psychStimSyn = (totalPsychedelic > 0.05f && stim > 0.05f)
                ? Clamp((float)Math.Sqrt(totalPsychedelic * stim) * 0.85f, 0f, 1.20f)
                : 0f;

            // D) Psychedelic x Nitrous Oxide -> Instant Cosmic Fractal Breakthrough!
            float nitrousBreakthrough = (totalPsychedelic > 0.25f && nitrous > 0.15f)
                ? Clamp((float)Math.Sqrt(totalPsychedelic * nitrous) * 1.35f, 0f, 1.50f)
                : 0f;

            float totalSynergy = Clamp(psychWeedSyn + soulBombSyn * 0.85f + psychStimSyn * 0.55f + nitrousBreakthrough * 0.95f, 0f, 2.20f);

            // Stimulant overstimulation / psychosis (emerges above ~0.95 stim or meth/coke binge + psych)
            float methBias = domStim == StimulantKind.Meth ? 0.18f : 0f;
            float stimOverload = Clamp((stim + methBias + psychStimSyn * 0.35f - 0.92f) * 1.45f, 0f, 1.0f);

            LsdPhase phase = ClassifyLsdPhase(lsd, primaryProgress);

            return ComputeSnapshot(
                lsdEffective, lsdWave, shrooms, shroomWave, totalPsychedelic, totalPsyWave,
                thc, smokedThc, edibleThc, stim, stimOverload, nitrous,
                psychWeedSyn, soulBombSyn, psychStimSyn, nitrousBreakthrough, totalSynergy,
                LsdTolerance, phase, dominantStrain, SativaWeight, IndicaWeight,
                domStim, fixation, audioPulse, ClockSec);
        }

        public static float EvaluateLsdCurve(float p)
        {
            if (p <= 0f || p >= 1f) return 0f;
            if (p < 0.12f)
                return SmoothStep(0f, 0.12f, p) * 0.09f;
            if (p < 0.35f)
            {
                float t = SmoothStep(0.12f, 0.35f, p);
                float tBack = t * (0.42f + 0.58f * t);
                float comeUpWave = 0.045f * (float)Math.Sin(t * Math.PI * 3.0);
                return Clamp(0.09f + tBack * 0.91f + comeUpWave, 0.04f, 1.0f);
            }
            if (p < 0.62f)
            {
                float t = (p - 0.35f) / 0.27f;
                return 1.0f - 0.12f * t + 0.04f * (float)Math.Sin(t * Math.PI * 2.0);
            }
            if (p < 0.88f)
            {
                float t = SmoothStep(0.62f, 0.88f, p);
                return 0.88f * (1f - t) + 0.12f * (1f - t * 0.65f);
            }
            float tail = SmoothStep(0.88f, 1.0f, p);
            return 0.06f * (1f - tail);
        }

        public static float EvaluateShroomCurve(float p)
        {
            if (p <= 0f || p >= 1f) return 0f;
            if (p < 0.12f)
                return SmoothStep(0f, 0.12f, p) * 0.20f;
            if (p < 0.32f)
            {
                float t = SmoothStep(0.12f, 0.32f, p);
                return 0.20f + 0.80f * t + 0.05f * (float)Math.Sin(t * Math.PI * 2.5);
            }
            if (p < 0.58f)
            {
                float t = (p - 0.32f) / 0.26f;
                return 1.0f - 0.08f * t + 0.07f * (float)Math.Sin(t * Math.PI * 3.0); // Deeper psilocybin waves
            }
            float decay = SmoothStep(0.58f, 1.0f, p);
            return 0.92f * (float)Math.Pow(1f - decay, 1.35);
        }

        public static float EvaluateThcCurve(float elapsedSec, float onsetSec, float durationSec)
        {
            if (elapsedSec <= 0f || elapsedSec >= durationSec) return 0f;
            float rise = 1f - (float)Math.Exp(-elapsedSec / Math.Max(2f, onsetSec * 0.65f));
            float peakEnd = Math.Max(onsetSec * 3.5f, 45f);
            if (elapsedSec <= peakEnd)
                return rise;

            float decayT = (elapsedSec - peakEnd) / Math.Max(1f, durationSec - peakEnd);
            return rise * (float)Math.Pow(1f - Clamp(decayT, 0f, 1f), 1.65);
        }

        public static float EvaluateEdibleCurve(float elapsedSec, float onsetSec, float durationSec)
        {
            if (elapsedSec <= 0f || elapsedSec >= durationSec) return 0f;
            float latency = onsetSec * 0.25f;
            if (elapsedSec < latency)
                return 0.03f * (elapsedSec / Math.Max(1f, latency));

            float peakAt = onsetSec * 1.45f;
            if (elapsedSec < peakAt)
                return 0.03f + 0.97f * SmoothStep(latency, peakAt, elapsedSec);

            float plateauEnd = durationSec * 0.56f;
            if (elapsedSec < plateauEnd)
                return 1.0f - 0.12f * ((elapsedSec - peakAt) / Math.Max(1f, plateauEnd - peakAt));

            float tailT = (elapsedSec - plateauEnd) / Math.Max(1f, durationSec - plateauEnd);
            return 0.88f * (float)Math.Pow(1f - Clamp(tailT, 0f, 1f), 1.45);
        }

        public static float EvaluateStimulantCurve(float elapsedSec, float onsetSec, float durationSec)
        {
            if (elapsedSec <= 0f || elapsedSec >= durationSec) return 0f;
            float rise = onsetSec >= 20f
                ? SmoothStep(0f, onsetSec * 1.35f, elapsedSec)
                : 1f - (float)Math.Exp(-elapsedSec / Math.Max(1.8f, onsetSec * 0.55f));
            float plateauEnd = durationSec * 0.42f;
            if (elapsedSec <= plateauEnd)
                return rise;
            float decayT = (elapsedSec - plateauEnd) / Math.Max(1f, durationSec - plateauEnd);
            return rise * (float)Math.Pow(1f - Clamp(decayT, 0f, 1f), 1.35);
        }

        public static float EvaluateNitrousCurve(float elapsedSec, float durationSec)
        {
            if (elapsedSec <= 0f || elapsedSec >= durationSec) return 0f;
            float rise = 1f - (float)Math.Exp(-elapsedSec / 2.2f);
            if (elapsedSec <= 22f)
                return rise;
            float decayT = (elapsedSec - 22f) / Math.Max(1f, durationSec - 22f);
            return rise * (float)Math.Pow(1f - Clamp(decayT, 0f, 1f), 1.55);
        }

        public static LsdPhase ClassifyLsdPhase(float lsd, float progress)
        {
            if (lsd < 0.015f) return LsdPhase.Sober;
            if (progress < 0.12f) return LsdPhase.Onset;
            if (progress < 0.35f) return LsdPhase.ComeUp;
            if (progress < 0.60f) return LsdPhase.Peak;
            if (progress < 0.70f) return LsdPhase.Plateau;
            if (progress < 0.88f) return LsdPhase.Comedown;
            return LsdPhase.Afterglow;
        }

        /// Delayed 3-tier surface fractal strength aligned with LSD ug tiers:
        /// - Onset / early come-up (< 0.40 drive): strictly 0 (no premature visuals)
        /// - 100-200 ug (~0.95..1.60 drive): light ~20-35% gentle texture fractals
        /// - 200-400 ug (~1.60..2.65 drive): pronounced crisp surface geometry (0.36..1.00)
        /// - 400+ ug / heavy synergies (> 2.65 drive): full chaotic geometry up to 1.50
        public static float ComputeSurfaceFractalStrength(AlteredStateSnapshot s, float visualIntensityMult)
        {
            if (!s.IsActive || visualIntensityMult <= 0.01f) return 0f;

            float drive = s.TotalPsychedelic + s.Synergy * 0.50f + s.VortexTwist * 0.16f + s.FixationBoost * s.TotalPsychedelic * 0.20f;
            if (drive <= 0.40f) return 0f;

            float tier1 = SmoothStep(0.40f, 1.60f, drive) * 0.36f;
            float tier2 = SmoothStep(1.55f, 2.65f, drive) * 0.64f;
            float tier3 = Clamp((drive - 2.60f) * 1.15f, 0f, 0.50f);
            return Clamp((tier1 + tier2 + tier3) * visualIntensityMult, 0f, 1.50f);
        }

        public static AlteredStateSnapshot ComputeSnapshot(
            float lsd, float lsdWave, float shrooms, float shroomWave, float totalPsy, float totalPsyWave,
            float thc, float smokedThc, float edibleThc,
            float stim, float stimOverload, float nitrous,
            float psychWeedSyn, float soulBombSyn, float psychStimSyn, float nitrousBreakthrough, float totalSynergy,
            float tolerance, LsdPhase phase,
            CannabisStrain strain, float sativaWeight, float indicaWeight, StimulantKind domStim,
            float fixation, float audioPulse, float clockSec)
        {
            var s = new AlteredStateSnapshot
            {
                LsdIntensity = lsd,
                LsdWaveIntensity = lsdWave,
                ShroomsIntensity = shrooms,
                TotalPsychedelic = totalPsy,
                ThcIntensity = thc,
                SmokedThcIntensity = smokedThc,
                EdibleIntensity = edibleThc,
                StimulantIntensity = stim,
                StimOverload = stimOverload,
                NitrousIntensity = nitrous,
                Synergy = totalSynergy,
                LsdTolerance = tolerance,
                Phase = phase,
                ActiveStrain = strain,
                DominantStimulant = domStim,
                FixationBoost = fixation,
                SynesthesiaPulse = audioPulse
            };

            float satBias = Clamp((sativaWeight - 0.5f) * 2f, -1f, 1f);
            float indBias = Clamp((indicaWeight - 0.5f) * 2f, -1f, 1f);

            float fixMult = 1f + fixation * 0.45f * Clamp(totalPsyWave + psychWeedSyn * 0.8f, 0f, 1f);
            float synFlowMult = 1f + audioPulse * 0.20f;
            float synColorMult = 1f + audioPulse * 0.16f;
            float synGeoMult = 1f + audioPulse * 0.26f;

            // Visual Tempo: Shrooms/Indica slow & fluid; Stimulants + Nitrous accelerate electric fractals
            s.VisualTempoMult = Clamp(
                1.0f - shrooms * 0.14f - Math.Max(0f, indBias) * 0.12f + stim * 0.65f + psychStimSyn * 0.55f + nitrous * 0.45f,
                0.75f, 2.40f);

            // 1. Visual Warping & Fractals
            // Texture flowing & melting
            float rawFlow = totalPsyWave * 0.90f + psychWeedSyn * 0.72f + soulBombSyn * 0.45f
                          + Math.Max(0f, thc - 0.45f) * 0.16f + nitrous * 0.22f;
            s.SurfaceFlow = Clamp(rawFlow * fixMult * synFlowMult, 0f, 2.20f);

            // Swirling Vortex Twisting (LSD + Shrooms + SoulBomb + Synergy twist world textures into spirals!)
            float rawVortex = Math.Max(0f, totalPsyWave - 0.18f) * 0.78f + psychWeedSyn * 0.58f
                            + soulBombSyn * 0.65f + nitrousBreakthrough * 0.70f + fixation * totalPsyWave * 0.32f;
            s.VortexTwist = Clamp(rawVortex * (1f + audioPulse * 0.18f), 0f, 1.80f);

            // Recursive Droste / Kaleidoscopic Fractal Feedback
            float rawFractal = Math.Max(0f, totalPsyWave - 0.28f) * 0.66f + psychWeedSyn * 0.52f
                             + soulBombSyn * 0.55f + nitrousBreakthrough * 0.85f + Math.Max(0f, edibleThc - 0.85f) * 0.16f;
            s.FractalRecursion = Clamp(rawFractal * fixMult, 0f, 1.50f);

            // Extreme-Dose Vision Loss / Fractal Breakthrough (0..0.96):
            // Below 300ug pure LSD (< 1.78 load), VisionLoss stays 0 so fractals emerge strictly from object textures.
            // At >= 300ug LSD, Soul Bomb, or Psychedelic + N2O, vision fades into full-screen 960x540 mathematical fractals!
            float basePsyLoad = totalPsy * 0.65f + totalPsyWave * 0.35f;
            float doseLoad = basePsyLoad + psychWeedSyn * 0.58f + soulBombSyn * 0.65f + psychStimSyn * 0.30f;
            float extremeBase = Clamp((doseLoad - 1.68f) / 0.48f, 0f, 0.92f);
            // Smooth hypnotic breakthrough waves (vision dims into pure fractals, partially breathes back, pulls deeper)
            float waveBreath = 0.74f + 0.26f * (float)Math.Sin(clockSec * 0.28f);
            float n2oBlast = Clamp(nitrousBreakthrough * 0.92f, 0f, 0.95f);
            s.VisionLoss = Clamp(Math.Max(extremeBase * waveBreath, n2oBlast), 0f, 0.96f);

            // Breathing
            float rawBreath = totalPsyWave * 0.85f + psychWeedSyn * 0.55f + thc * 0.16f + nitrous * 0.25f;
            s.Breathing = Clamp(rawBreath * fixMult, 0f, 2.0f);

            // Tracers
            s.Trails = Clamp(totalPsyWave * 0.68f + psychWeedSyn * 0.54f + psychStimSyn * 0.25f + nitrous * 0.35f + Math.Max(0f, thc - 0.35f) * 0.16f, 0f, 1.35f);

            // Colors
            float satBoost = thc * (0.28f + Math.Max(0f, satBias) * 0.14f);
            s.ColorSaturation = Clamp((totalPsyWave * 0.65f + satBoost + totalSynergy * 0.32f + stim * 0.14f) * synColorMult, 0f, 1.25f);
            s.HueDriftAmp = Clamp(totalPsyWave * 17f + psychWeedSyn * 16f + soulBombSyn * 14f, 0f, 48f);

            // Temperature: warm golden on weed/shrooms, cold razor-sharp cyan-steel on pure stimulants
            float warmSource = thc * 20f * (1f + Math.Max(0f, indBias) * 0.30f + edibleThc * 0.22f) + shrooms * 12f;
            float coldStim = stim * 14f + (domStim == StimulantKind.Meth ? stim * 6f : 0f);
            s.WarmthShift = Clamp(warmSource - coldStim - lsd * 2f, -18f, 36f);

            s.BloomBoost = Clamp((totalPsyWave * 0.58f + thc * 0.30f + totalSynergy * 0.38f + nitrous * 0.35f) * (1f + audioPulse * 0.12f), 0f, 1.50f);
            s.ChromaticPrism = Clamp(totalPsyWave * 0.52f + psychWeedSyn * 0.45f + psychStimSyn * 0.35f + nitrous * 0.45f + stim * 0.15f, 0f, 1.35f);

            // Multi-layer Julia + LogPolar + Voronoi Fractal OEVs (scales aggressively into full-screen breakthrough!)
            float oevRaw = Math.Max(0f, totalPsyWave - 0.15f) * 0.76f
                         + psychWeedSyn * 0.56f
                         + soulBombSyn * 0.60f
                         + s.VisionLoss * 0.85f
                         + Math.Max(0f, edibleThc - 0.75f) * 0.14f;
            s.GeometryOev = Clamp(oevRaw * fixMult * synGeoMult, 0f, 1.60f);

            s.LensWave = Clamp(totalPsyWave * 0.48f + psychWeedSyn * 0.34f + nitrous * 0.45f + thc * 0.09f, 0f, 1.0f);

            // Vignette: cozy weed heaviness OR cold stim tunnel vision
            float vigWeed = thc * 0.24f * (1f + indBias * 0.28f + edibleThc * 0.22f);
            float vigStim = stimOverload * 0.34f + stim * 0.08f;
            s.Vignette = Clamp(vigWeed + vigStim + s.VisionLoss * 0.25f, 0f, 0.52f);

            // FOV: LSD widens + breathes, Weed relaxes/narrows slightly, Stimulants widen razor-sharp (+6..+10 deg)
            float breathSin = (float)Math.Sin(clockSec * 1.05f * s.VisualTempoMult);
            s.FovDelta = Clamp(
                (totalPsyWave * 2.2f - thc * 1.6f + stim * 5.8f + nitrous * 4.5f) + breathSin * (totalPsyWave * 1.4f + psychWeedSyn * 1.1f),
                -6f, 11.5f);

            s.HeadSway = Clamp(totalPsyWave * 0.34f + thc * 0.28f + edibleThc * 0.22f - stim * 0.20f, 0f, 1.0f);
            s.StimJitter = Clamp(stim * 0.35f + stimOverload * 0.65f + psychStimSyn * 0.40f, 0f, 1.0f);
            s.NitrousWahWah = Clamp(nitrous * 0.90f + nitrousBreakthrough * 0.35f, 0f, 1.0f);

            // 2. Audio DSP
            s.ReverbMix = Clamp(totalPsyWave * 0.48f + thc * 0.26f + totalSynergy * 0.35f + s.VisionLoss * 0.45f + nitrous * 0.40f, 0f, 1.0f);
            s.ChorusDepth = Clamp(totalPsyWave * 0.56f + psychWeedSyn * 0.42f + nitrous * 0.55f + thc * 0.06f, 0f, 1.0f);
            s.EchoMix = Clamp(Math.Max(0f, totalPsyWave - 0.16f) * 0.28f + psychWeedSyn * 0.22f + nitrous * 0.48f + psychStimSyn * 0.20f, 0f, 0.65f);

            float lpfStrength = Clamp(thc * (0.64f + indBias * 0.26f) + edibleThc * 0.24f - lsd * 0.18f - stim * 0.55f, 0f, 1f);
            s.LowPassCutoffHz = Clamp(22000f - lpfStrength * 16500f, 5200f, 22000f);

            // Stimulant crisp metallic high-pass (10 Hz default off .. 420 Hz sharp electric edge)
            s.HighPassCutoffHz = Clamp(10f + stim * 190f + stimOverload * 180f + psychStimSyn * 80f, 10f, 420f);

            s.AmbientShimmer = Clamp(Math.Max(0f, totalPsyWave - 0.25f) * 0.60f + s.VisionLoss * 0.55f + nitrous * 0.40f, 0f, 1.0f);
            s.HeartbeatIntensity = Clamp(stim * 0.48f + stimOverload * 0.52f + psychStimSyn * 0.45f + s.VisionLoss * 0.45f, 0f, 1.0f);

            // 3. Gameplay Move Speed & Survival Physiology
            float speedBoost = stim * (domStim == StimulantKind.Meth ? 0.24f : (domStim == StimulantKind.Cocaine ? 0.20f : 0.16f));
            float couchLock = (thc * 0.06f + edibleThc * 0.10f) * (1f + Math.Max(0f, indBias) * 0.4f);
            s.MoveSpeedMult = Clamp(1f + speedBoost - couchLock, 0.84f, 1.30f);

            float bodyMult = 1f + Math.Max(0f, indBias) * 0.25f + edibleThc * 0.20f;
            s.ThirstDrainMult = Clamp(1f + thc * 0.65f * bodyMult + stim * 0.95f + totalPsy * 0.15f, 1f, 3.0f);
            s.HungerDrainMult = Clamp(1f + thc * 0.75f * bodyMult - totalPsy * 0.45f - stim * 0.65f, 0.25f, 2.4f);

            return s;
        }

        // --- Deterministic Rare POI Loot Math ---

        public static uint MixHash(uint seed, uint salt)
        {
            uint h = seed ^ (salt * 0x9E3779B9u);
            h ^= h >> 16;
            h *= 0x85EBCA6Bu;
            h ^= h >> 13;
            h *= 0xC2B2AE35u;
            h ^= h >> 16;
            return h;
        }

        public static uint ComputePoiSeed(int worldSeed, int poiGenId, int x, int y, int z)
        {
            uint h = (uint)worldSeed * 0x27D4EB2Du;
            h = MixHash(h, (uint)poiGenId);
            h = MixHash(h, (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791));
            return MixHash(h, 0x51A7C0DEu);
        }

        public static int DeterminePoiStashCount(uint poiSeed, float rarityMult)
        {
            if (rarityMult <= 0.01f) return 0;
            uint r = MixHash(poiSeed, 0x1337u) % 10000u;
            float roll = r / 10000f;
            float baseChance = Clamp(0.22f * rarityMult, 0f, 0.78f);
            if (roll >= baseChance) return 0;

            float tripleChance = baseChance * 0.12f;
            float doubleChance = baseChance * 0.36f;
            if (roll < tripleChance) return 3;
            return roll < doubleChance ? 2 : 1;
        }

        /// Small chance for a vanilla crate/box (spawnInBoxScript) to contain psychedelics or a themed kit.
        /// At 1.0x rarity: ~6.5% of crates/boxes; scales up to 24% at 3.0x.
        public static bool ShouldSpawnPsychedelicCrate(float roll01, float rarityMult)
        {
            if (rarityMult <= 0.01f) return false;
            float chance = Clamp(0.065f * rarityMult, 0f, 0.24f);
            return roll01 >= 0f && roll01 < chance;
        }

        /// Returns 0..3 for a themed kit ("набор") or -1 for a single-type multi-quantity stash.
        public static int PickKitOrSingleMode(uint hash, float kitChance = 0.45f)
        {
            float roll = (MixHash(hash, 0x77A1u) % 10000u) / 10000f;
            if (roll >= Clamp(kitChance, 0f, 1f)) return -1;
            return (int)(MixHash(hash, 0x99B3u) % 4u);
        }

        public static int DetermineRange(uint hash, int minInclusive, int maxInclusive)
        {
            if (maxInclusive <= minInclusive) return minInclusive;
            return minInclusive + (int)(hash % (uint)(maxInclusive - minInclusive + 1));
        }

        public static int PickWeightedIndex(uint hash, int[] weights)
        {
            if (weights == null || weights.Length == 0) return -1;
            int total = 0;
            for (int i = 0; i < weights.Length; i++)
                if (weights[i] > 0) total += weights[i];
            if (total <= 0) return -1;

            int pick = (int)(hash % (uint)total);
            int acc = 0;
            for (int i = 0; i < weights.Length; i++)
            {
                if (weights[i] <= 0) continue;
                acc += weights[i];
                if (pick < acc) return i;
            }
            return weights.Length - 1;
        }

        public static float Clamp(float v, float min, float max) => v < min ? min : (v > max ? max : v);

        public static float SmoothStep(float edge0, float edge1, float x)
        {
            float t = Clamp((x - edge0) / (edge1 - edge0), 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
