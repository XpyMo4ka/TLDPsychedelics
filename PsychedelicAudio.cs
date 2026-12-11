using System;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Procedural SFX, sober-audible 3D vocal/physiological reactions, smooth AudioListener DSP chain
    /// (Reverb, Chorus, Echo + Nitrous 5.5Hz wah-wah, LowPass, Stimulant HighPass), heartbeat & paranoia beds,
    /// and zero-alloc FFT spectrum sampler for audio-reactive synesthesia.
    internal static class PsychedelicAudio
    {
        public const byte FxBlotter = 1;
        public const byte FxJointLight = 2;
        public const byte FxJointPuff = 3;
        public const byte FxBongRip = 4;
        public const byte FxRollOrPack = 5;
        public const byte FxPipeHit = 6;
        public const byte FxDropper = 7;
        public const byte FxEdible = 8;
        public const byte FxCough = 9;
        public const byte FxSnort = 10;
        public const byte FxPillSwallow = 11;
        public const byte FxMethTorch = 12;
        public const byte FxShroomChew = 13;
        public const byte FxNitrousHiss = 14;
        public const byte FxTripGasp = 15;
        public const byte FxTripLaugh = 16;
        public const byte FxStimSniff = 17;
        public const byte FxFastBreath = 18;

        private static AudioClip _clipBlotter;
        private static AudioClip _clipJointLight;
        private static AudioClip _clipJointPuff;
        private static AudioClip _clipBongRip;
        private static AudioClip _clipRoll;
        private static AudioClip _clipPipeHit;
        private static AudioClip _clipDropper;
        private static AudioClip _clipEdible;
        private static AudioClip _clipCough;
        private static AudioClip _clipSnort;
        private static AudioClip _clipPill;
        private static AudioClip _clipMethTorch;
        private static AudioClip _clipShroomChew;
        private static AudioClip _clipNitrousHiss;
        private static AudioClip _clipTripGasp;
        private static AudioClip _clipTripLaugh;
        private static AudioClip _clipStimSniff;
        private static AudioClip _clipFastBreath;
        private static AudioClip _clipShimmerLoop;
        private static AudioClip _clipHeartbeatLoop;
        private static AudioClip _clipParanoiaLoop;

        private static AudioSource _localSfxSource;
        private static AudioSource _shimmerSource;
        private static AudioSource _heartbeatSource;
        private static AudioSource _paranoiaSource;

        private static GameObject _boundListenerGo;
        private static AudioReverbFilter _reverb;
        private static AudioChorusFilter _chorus;
        private static AudioEchoFilter _echo;
        private static AudioLowPassFilter _lowPass;
        private static AudioHighPassFilter _highPass;

        private static bool _clipsBuilt;
        private static float _delayedCoughTimer = -1f;

        private static float _smoothRev;
        private static float _smoothChorus;
        private static float _smoothEcho;
        private static float _smoothCutoff = 22000f;
        private static float _smoothHighPass = 10f;

        private static readonly float[] _specBuf = new float[64];
        private static float _smoothAudioPulse;

        public static void Init()
        {
            if (_clipsBuilt) return;
            _clipsBuilt = true;
            _clipBlotter = BuildBlotterClip();
            _clipJointLight = BuildJointClip(withLighter: true);
            _clipJointPuff = BuildJointClip(withLighter: false);
            _clipBongRip = BuildBongRipClip();
            _clipRoll = BuildPaperRollClip();
            _clipPipeHit = BuildPipeHitClip();
            _clipDropper = BuildDropperClip();
            _clipEdible = BuildEdibleClip();
            _clipCough = BuildCoughClip();
            _clipSnort = BuildSnortClip(soft: false);
            _clipPill = BuildPillClip();
            _clipMethTorch = BuildMethTorchClip();
            _clipShroomChew = BuildShroomChewClip();
            _clipNitrousHiss = BuildNitrousHissClip();
            _clipTripGasp = BuildTripGaspClip();
            _clipTripLaugh = BuildTripLaughClip();
            _clipStimSniff = BuildSnortClip(soft: true);
            _clipFastBreath = BuildFastBreathClip();
            _clipShimmerLoop = BuildCrystallineShimmerLoop();
            _clipHeartbeatLoop = BuildHeartbeatLoop();
            _clipParanoiaLoop = BuildParanoiaLoop();
        }

        public static void EnsureSources(Transform host)
        {
            Init();
            if (host == null) return;
            if (_localSfxSource == null)
            {
                _localSfxSource = host.gameObject.AddComponent<AudioSource>();
                _localSfxSource.spatialBlend = 0f;
                _localSfxSource.playOnAwake = false;
            }
            if (_shimmerSource == null)
            {
                _shimmerSource = host.gameObject.AddComponent<AudioSource>();
                _shimmerSource.spatialBlend = 0f;
                _shimmerSource.loop = true;
                _shimmerSource.clip = _clipShimmerLoop;
                _shimmerSource.volume = 0f;
                _shimmerSource.playOnAwake = false;
            }
            if (_heartbeatSource == null)
            {
                _heartbeatSource = host.gameObject.AddComponent<AudioSource>();
                _heartbeatSource.spatialBlend = 0f;
                _heartbeatSource.loop = true;
                _heartbeatSource.clip = _clipHeartbeatLoop;
                _heartbeatSource.volume = 0f;
                _heartbeatSource.playOnAwake = false;
            }
            if (_paranoiaSource == null)
            {
                _paranoiaSource = host.gameObject.AddComponent<AudioSource>();
                _paranoiaSource.spatialBlend = 0f;
                _paranoiaSource.loop = true;
                _paranoiaSource.clip = _clipParanoiaLoop;
                _paranoiaSource.volume = 0f;
                _paranoiaSource.playOnAwake = false;
            }
        }

        public static void PlayLocalFx(byte kind)
        {
            Init();
            if (_localSfxSource == null) return;
            var clip = GetClip(kind);
            if (clip != null)
                _localSfxSource.PlayOneShot(clip, 0.80f);
        }

        public static void PlayWorldFx(byte kind, Vector3 pos)
        {
            Init();
            var clip = GetClip(kind);
            if (clip != null)
                AudioSource.PlayClipAtPoint(clip, pos, 0.72f);
        }

        public static void PlayDelayedCough(float delaySec)
        {
            _delayedCoughTimer = delaySec;
        }

        private static AudioClip GetClip(byte kind)
        {
            switch (kind)
            {
                case FxBlotter: return _clipBlotter;
                case FxJointLight: return _clipJointLight;
                case FxJointPuff: return _clipJointPuff;
                case FxBongRip: return _clipBongRip;
                case FxRollOrPack: return _clipRoll;
                case FxPipeHit: return _clipPipeHit;
                case FxDropper: return _clipDropper;
                case FxEdible: return _clipEdible;
                case FxCough: return _clipCough;
                case FxSnort: return _clipSnort;
                case FxPillSwallow: return _clipPill;
                case FxMethTorch: return _clipMethTorch;
                case FxShroomChew: return _clipShroomChew;
                case FxNitrousHiss: return _clipNitrousHiss;
                case FxTripGasp: return _clipTripGasp;
                case FxTripLaugh: return _clipTripLaugh;
                case FxStimSniff: return _clipStimSniff;
                case FxFastBreath: return _clipFastBreath;
                default: return null;
            }
        }

        public static float SampleAudioSynesthesia(float dt, bool enabled)
        {
            if (!enabled || dt <= 0f)
            {
                _smoothAudioPulse = Mathf.MoveTowards(_smoothAudioPulse, 0f, Mathf.Max(0.01f, dt) * 2f);
                return _smoothAudioPulse;
            }

            try
            {
                AudioListener.GetSpectrumData(_specBuf, 0, FFTWindow.BlackmanHarris);
                float energy = 0f;
                for (int i = 1; i <= 14; i++)
                    energy += _specBuf[i];

                float norm = Mathf.Clamp01(Mathf.Sqrt(energy * 4.5f));
                float speed = norm > _smoothAudioPulse ? 8.5f : 3.2f;
                _smoothAudioPulse = Mathf.Lerp(_smoothAudioPulse, norm, 1f - Mathf.Exp(-dt * speed));
            }
            catch
            {
                _smoothAudioPulse = 0f;
            }

            return _smoothAudioPulse;
        }

        public static void UpdateAudioDsp(fpscontroller player, AlteredStateSnapshot state, float time, float dt)
        {
            if (_delayedCoughTimer > 0f)
            {
                _delayedCoughTimer -= dt;
                if (_delayedCoughTimer <= 0f)
                {
                    _delayedCoughTimer = -1f;
                    PlayLocalFx(FxCough);
                    if (player != null)
                    {
                        var cam = player.Cam != null ? player.Cam : player.mainCam;
                        if (cam != null) PsychedelicMpBridge.BroadcastFx(FxCough, cam.transform.position);
                    }
                }
            }

            if (player == null) return;
            GameObject listenerGo = player.TAudioListener != null
                ? player.TAudioListener.gameObject
                : (player.Cam != null ? player.Cam.gameObject : null);
            if (listenerGo == null) return;

            bool enableDsp = Plugin.AudioEffectsEnabled.Value && state.IsActive;
            float mult = Plugin.AudioIntensity.Value;

            if (!enableDsp || mult <= 0.01f)
            {
                float dk = 1f - Mathf.Exp(-Mathf.Clamp(dt, 0.001f, 0.2f) * 4f);
                _smoothRev = Mathf.Lerp(_smoothRev, 0f, dk);
                _smoothChorus = Mathf.Lerp(_smoothChorus, 0f, dk);
                _smoothEcho = Mathf.Lerp(_smoothEcho, 0f, dk);
                _smoothCutoff = Mathf.Lerp(_smoothCutoff, 22000f, dk);
                _smoothHighPass = Mathf.Lerp(_smoothHighPass, 10f, dk);
                if (_smoothRev < 0.01f && _smoothChorus < 0.01f && _smoothEcho < 0.01f)
                    DisableFilters();

                FadeOutSource(_shimmerSource, dt * 0.4f);
                FadeOutSource(_heartbeatSource, dt * 0.5f);
                FadeOutSource(_paranoiaSource, dt * 0.5f);
                return;
            }

            if (_boundListenerGo != listenerGo)
            {
                _boundListenerGo = listenerGo;
                _reverb = listenerGo.GetComponent<AudioReverbFilter>() ?? listenerGo.AddComponent<AudioReverbFilter>();
                _chorus = listenerGo.GetComponent<AudioChorusFilter>() ?? listenerGo.AddComponent<AudioChorusFilter>();
                _echo = listenerGo.GetComponent<AudioEchoFilter>() ?? listenerGo.AddComponent<AudioEchoFilter>();
                _lowPass = listenerGo.GetComponent<AudioLowPassFilter>() ?? listenerGo.AddComponent<AudioLowPassFilter>();
                _highPass = listenerGo.GetComponent<AudioHighPassFilter>() ?? listenerGo.AddComponent<AudioHighPassFilter>();
            }

            float k = 1f - Mathf.Exp(-Mathf.Clamp(dt, 0.001f, 0.2f) * 3.8f);
            _smoothRev = Mathf.Lerp(_smoothRev, Mathf.Clamp01(state.ReverbMix * mult), k);
            _smoothChorus = Mathf.Lerp(_smoothChorus, Mathf.Clamp01(state.ChorusDepth * mult), k);
            _smoothEcho = Mathf.Lerp(_smoothEcho, Mathf.Clamp01(state.EchoMix * mult), k);
            _smoothCutoff = Mathf.Lerp(_smoothCutoff, Mathf.Lerp(22000f, state.LowPassCutoffHz, Mathf.Clamp01(mult)), k);
            _smoothHighPass = Mathf.Lerp(_smoothHighPass, Mathf.Lerp(10f, state.HighPassCutoffHz, Mathf.Clamp01(mult)), k);

            float wah = Mathf.Clamp01(state.NitrousWahWah * mult);
            float wahOsc = 0.5f + 0.5f * Mathf.Sin(time * 34.5f); // ~5.5 Hz iconic N2O wah-wah-wah

            // 1. Spatial Reverb
            _reverb.enabled = _smoothRev > 0.03f;
            if (_reverb.enabled)
            {
                _reverb.reverbPreset = AudioReverbPreset.User;
                _reverb.dryLevel = 0f;
                _reverb.room = Mathf.Lerp(-2600f, -450f, _smoothRev);
                _reverb.roomHF = Mathf.Lerp(-1200f, state.ThcIntensity > state.TotalPsychedelic ? -1400f : -150f, _smoothRev);
                _reverb.decayTime = Mathf.Lerp(0.8f, 3.8f, _smoothRev);
                _reverb.decayHFRatio = state.TotalPsychedelic > 0.25f ? 0.94f : 0.55f;
                _reverb.reflectionsLevel = Mathf.Lerp(-2200f, -350f, _smoothRev);
                _reverb.reverbLevel = Mathf.Lerp(-1800f, 180f, _smoothRev);
                _reverb.diffusion = 92f;
                _reverb.density = 88f;
            }

            // 2. Chorus / Flanger (+ Nitrous metallic sweep)
            float chEff = Mathf.Clamp01(_smoothChorus + wah * 0.35f);
            _chorus.enabled = chEff > 0.04f;
            if (_chorus.enabled)
            {
                _chorus.dryMix = Mathf.Lerp(1.0f, 0.68f, chEff);
                _chorus.wetMix1 = chEff * 0.44f;
                _chorus.wetMix2 = chEff * 0.36f;
                _chorus.wetMix3 = chEff * 0.24f;
                _chorus.delay = 26f + Mathf.Sin(time * 0.27f) * 10f + wah * wahOsc * 14f;
                _chorus.rate = 0.28f + chEff * 0.45f + wah * 3.8f;
                _chorus.depth = Mathf.Clamp(0.05f + chEff * 0.30f, 0.02f, 0.45f);
            }

            // 3. Echo Trails (+ metallic short N2O wah-wah flutter)
            float ecEff = Mathf.Clamp01(_smoothEcho + wah * 0.35f);
            _echo.enabled = ecEff > 0.04f;
            if (_echo.enabled)
            {
                _echo.delay = wah > 0.15f
                    ? Mathf.Lerp(220f, 54f + wahOsc * 18f, Mathf.Clamp01(wah * 1.3f))
                    : 240f + Mathf.Sin(time * 0.14f) * 45f;
                _echo.decayRatio = wah > 0.15f ? Mathf.Lerp(0.35f, 0.64f, wah) : Mathf.Lerp(0.12f, 0.46f, ecEff);
                _echo.dryMix = 1.0f;
                _echo.wetMix = Mathf.Clamp(ecEff * 0.50f + wah * 0.20f, 0f, 0.72f);
            }

            // 4. Low-Pass Filter (Cannabis warm bass + Nitrous wah modulation)
            float targetCut = _smoothCutoff;
            if (wah > 0.10f)
                targetCut = Mathf.Min(targetCut, Mathf.Lerp(22000f, 1600f + wahOsc * 7200f, wah));
            _lowPass.enabled = targetCut < 20800f;
            if (_lowPass.enabled)
            {
                _lowPass.cutoffFrequency = Mathf.Clamp(targetCut, 1200f, 22000f);
                _lowPass.lowpassResonanceQ = 1.0f + state.Synergy * 0.28f + wah * 1.4f;
            }

            // 5. High-Pass Filter (Stimulant electric crispness)
            _highPass.enabled = _smoothHighPass > 28f;
            if (_highPass.enabled)
            {
                _highPass.cutoffFrequency = Mathf.Clamp(_smoothHighPass, 10f, 450f);
                _highPass.highpassResonanceQ = 1.0f + state.StimOverload * 0.5f;
            }

            // 6. Subtle Crystalline Harmonic Shimmer Bed (LSD / Shrooms / Breakthrough)
            UpdateLoopSource(_shimmerSource, Mathf.Clamp01(state.AmbientShimmer * mult) * 0.068f,
                0.96f + Mathf.Sin(time * 0.11f) * 0.04f, dt);

            // 7. Organic Heartbeat Loop (High Stimulants / Intense Synergy / Breakthrough)
            float hbTarget = Mathf.Clamp01(state.HeartbeatIntensity * mult) * 0.19f;
            float hbPitch = 0.95f + Mathf.Clamp01(state.HeartbeatIntensity) * 0.65f;
            UpdateLoopSource(_heartbeatSource, hbTarget, hbPitch, dt);

            // 8. Soft Paranoid Static/Whisper Bed (Only when StimOverload > 0.35)
            float paraTarget = state.StimOverload > 0.35f ? Mathf.Clamp01((state.StimOverload - 0.35f) * 1.5f * mult) * 0.075f : 0f;
            UpdateLoopSource(_paranoiaSource, paraTarget, 1.0f + Mathf.Sin(time * 0.7f) * 0.06f, dt);
        }

        private static void UpdateLoopSource(AudioSource src, float targetVol, float pitch, float dt)
        {
            if (src == null) return;
            if (targetVol > 0.002f)
            {
                if (!src.isPlaying) src.Play();
                src.volume = Mathf.MoveTowards(src.volume, targetVol, dt * 0.18f);
                src.pitch = pitch;
            }
            else if (src.isPlaying)
            {
                src.volume = Mathf.MoveTowards(src.volume, 0f, dt * 0.25f);
                if (src.volume <= 0.001f) src.Stop();
            }
        }

        private static void FadeOutSource(AudioSource src, float step)
        {
            if (src != null && src.isPlaying)
            {
                src.volume = Mathf.MoveTowards(src.volume, 0f, step);
                if (src.volume <= 0.001f) src.Stop();
            }
        }

        public static void DisableFilters()
        {
            if (_reverb != null) _reverb.enabled = false;
            if (_chorus != null) _chorus.enabled = false;
            if (_echo != null) _echo.enabled = false;
            if (_lowPass != null) _lowPass.enabled = false;
            if (_highPass != null) _highPass.enabled = false;
        }

        // --- Procedural Audio Synthesis (44.1 kHz Mono) ---

        private static AudioClip BuildBlotterClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.42f);
            float[] data = new float[len];
            var rng = new System.Random(1943);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float env = Mathf.Sin(Mathf.Clamp01(t / 0.18f) * Mathf.PI) * 0.35f;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.25f;
                float rustle = (n - lp) * env;
                float chime = Mathf.Sin(2f * Mathf.PI * 528f * t) * Mathf.Exp(-t * 9f) * 0.04f;
                data[i] = Mathf.Clamp(rustle + chime, -1f, 1f);
            }
            return MakeClip("PsychBlotter", data, sr);
        }

        private static AudioClip BuildJointClip(bool withLighter)
        {
            const int sr = 44100;
            float dur = withLighter ? 1.85f : 1.45f;
            int len = (int)(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(withLighter ? 4201 : 4202);
            float lp1 = 0f, lp2 = 0f;
            float startInhale = withLighter ? 0.34f : 0.04f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float sample = 0f;

                if (withLighter && t < 0.26f)
                {
                    float click = (t < 0.035f) ? Mathf.Exp(-t * 95f) * (n * 0.65f + Mathf.Sin(t * 9500f) * 0.3f) : 0f;
                    float flame = (t > 0.03f) ? Mathf.Exp(-(t - 0.03f) * 7f) * n * 0.14f : 0f;
                    sample += click + flame;
                }

                if (t >= startInhale && t < startInhale + 0.80f)
                {
                    float u = (t - startInhale) / 0.80f;
                    float env = Mathf.Sin(u * Mathf.PI);
                    lp1 += (n - lp1) * 0.16f;
                    float draw = lp1 * env * 0.42f;
                    float crackle = (rng.NextDouble() > 0.992) ? (float)(rng.NextDouble() * 0.55) * env : 0f;
                    sample += draw + crackle;
                }

                float exStart = startInhale + 0.82f;
                if (t >= exStart)
                {
                    float u = Mathf.Clamp01((t - exStart) / 0.55f);
                    float env = Mathf.Sin(u * Mathf.PI);
                    lp2 += (n - lp2) * 0.08f;
                    sample += lp2 * env * 0.38f;
                }

                data[i] = Mathf.Clamp(sample, -1f, 1f);
            }
            return MakeClip(withLighter ? "PsychJointLight" : "PsychJointPuff", data, sr);
        }

        private static AudioClip BuildPipeHitClip()
        {
            const int sr = 44100;
            const float dur = 1.55f;
            int len = (int)(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(6311);
            float lp = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float s = 0f;

                if (t < 0.045f)
                    s += Mathf.Exp(-t * 90f) * (n * 0.55f + Mathf.Sin(t * 9200f) * 0.25f);

                if (t >= 0.10f && t < 0.92f)
                {
                    float u = (t - 0.10f) / 0.82f;
                    float env = Mathf.Sin(u * Mathf.PI);
                    lp += (n - lp) * 0.22f;
                    float draw = (n - lp * 0.4f) * env * 0.32f;
                    float whistle = Mathf.Sin(2f * Mathf.PI * 1450f * t) * env * 0.03f;
                    float crackle = (rng.NextDouble() > 0.988) ? (float)(rng.NextDouble() * 0.65) * env : 0f;
                    s += draw + whistle + crackle;
                }

                if (t >= 0.95f)
                {
                    float u = Mathf.Clamp01((t - 0.95f) / 0.55f);
                    float env = Mathf.Sin(u * Mathf.PI);
                    lp += (n - lp) * 0.08f;
                    s += lp * env * 0.42f;
                }

                data[i] = Mathf.Clamp(s, -1f, 1f);
            }
            return MakeClip("PsychPipeHit", data, sr);
        }

        private static AudioClip BuildBongRipClip()
        {
            const int sr = 44100;
            const float dur = 2.25f;
            int len = (int)(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(7109);

            const int bubbleCount = 28;
            float[] bStart = new float[bubbleCount];
            float[] bFreq0 = new float[bubbleCount];
            float[] bFreq1 = new float[bubbleCount];
            float[] bDur = new float[bubbleCount];
            for (int b = 0; b < bubbleCount; b++)
            {
                bStart[b] = 0.18f + (b / (float)bubbleCount) * 1.15f + (float)(rng.NextDouble() * 0.045);
                bFreq0[b] = 175f + (float)(rng.NextDouble() * 140f);
                bFreq1[b] = bFreq0[b] * (1.85f + (float)(rng.NextDouble() * 0.75f));
                bDur[b] = 0.032f + (float)(rng.NextDouble() * 0.035f);
            }

            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float s = 0f;

                if (t < 0.045f)
                    s += Mathf.Exp(-t * 85f) * (n * 0.5f + Mathf.Sin(t * 8800f) * 0.25f);

                if (t >= 0.14f && t <= 1.48f)
                {
                    float env = Mathf.Sin(Mathf.Clamp01((t - 0.14f) / 1.34f) * Mathf.PI);
                    lp += (n - lp) * 0.10f;
                    s += lp * env * 0.26f;

                    for (int b = 0; b < bubbleCount; b++)
                    {
                        float dt = t - bStart[b];
                        if (dt >= 0f && dt < bDur[b])
                        {
                            float p = dt / bDur[b];
                            float f = Mathf.Lerp(bFreq0[b], bFreq1[b], p * p);
                            float bEnv = Mathf.Sin(p * Mathf.PI) * Mathf.Exp(-p * 1.6f);
                            s += Mathf.Sin(2f * Mathf.PI * f * dt) * bEnv * 0.28f;
                        }
                    }
                }

                if (t >= 1.45f)
                {
                    float u = Mathf.Clamp01((t - 1.45f) / 0.78f);
                    float env = Mathf.Sin(u * Mathf.PI);
                    lp += (n - lp) * 0.07f;
                    s += lp * env * 0.52f;
                }

                data[i] = Mathf.Clamp(s, -1f, 1f);
            }
            return MakeClip("PsychBongRip", data, sr);
        }

        private static AudioClip BuildDropperClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.45f);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float dropEnv = t < 0.09f ? Mathf.Exp(-t * 48f) : 0f;
                float f = 620f + t * 4800f;
                float plink = Mathf.Sin(2f * Mathf.PI * f * t) * dropEnv * 0.42f;
                float halo = Mathf.Sin(2f * Mathf.PI * 880f * t) * Mathf.Exp(-t * 11f) * 0.05f;
                data[i] = Mathf.Clamp(plink + halo, -1f, 1f);
            }
            return MakeClip("PsychDropper", data, sr);
        }

        private static AudioClip BuildEdibleClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.85f);
            float[] data = new float[len];
            var rng = new System.Random(8842);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.28f;
                float foil = t < 0.30f ? (n - lp) * Mathf.Sin(t / 0.30f * Mathf.PI) * 0.35f : 0f;
                float bite1 = (t >= 0.28f && t < 0.52f) ? lp * Mathf.Sin((t - 0.28f) / 0.24f * Mathf.PI) * 0.32f : 0f;
                float bite2 = (t >= 0.55f && t < 0.80f) ? lp * Mathf.Sin((t - 0.55f) / 0.25f * Mathf.PI) * 0.28f : 0f;
                data[i] = Mathf.Clamp(foil + bite1 + bite2, -1f, 1f);
            }
            return MakeClip("PsychEdible", data, sr);
        }

        private static AudioClip BuildCoughClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.72f);
            float[] data = new float[len];
            var rng = new System.Random(3031);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.16f;
                float burst1 = (t < 0.22f) ? Mathf.Exp(-t * 16f) * (lp * 0.65f + Mathf.Sin(2f * Mathf.PI * 165f * t) * 0.18f) : 0f;
                float burst2 = (t >= 0.30f && t < 0.58f) ? Mathf.Exp(-(t - 0.30f) * 14f) * (lp * 0.55f + Mathf.Sin(2f * Mathf.PI * 145f * t) * 0.15f) : 0f;
                data[i] = Mathf.Clamp((burst1 + burst2) * 0.75f, -1f, 1f);
            }
            return MakeClip("PsychCough", data, sr);
        }

        private static AudioClip BuildSnortClip(bool soft)
        {
            const int sr = 44100;
            int len = (int)(sr * (soft ? 0.38f : 0.48f));
            float[] data = new float[len];
            var rng = new System.Random(soft ? 9112 : 9111);
            float lp = 0f;
            float gain = soft ? 0.48f : 0.78f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float p = t / (soft ? 0.38f : 0.48f);
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.32f;
                float env = Mathf.Sin(p * Mathf.PI) * (0.7f + 0.3f * Mathf.Sin(p * 18f));
                float nasal = (n - lp * 0.5f) * env * gain;
                data[i] = Mathf.Clamp(nasal, -1f, 1f);
            }
            return MakeClip(soft ? "PsychStimSniff" : "PsychSnort", data, sr);
        }

        private static AudioClip BuildPillClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.35f);
            float[] data = new float[len];
            var rng = new System.Random(2214);
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                float pop = t < 0.04f ? Mathf.Exp(-t * 95f) * (n * 0.5f + Mathf.Sin(2f * Mathf.PI * 1800f * t) * 0.4f) : 0f;
                float gulp = (t >= 0.14f && t < 0.30f) ? Mathf.Sin((t - 0.14f) / 0.16f * Mathf.PI) * Mathf.Sin(2f * Mathf.PI * 180f * t) * 0.25f : 0f;
                data[i] = Mathf.Clamp(pop + gulp, -1f, 1f);
            }
            return MakeClip("PsychPill", data, sr);
        }

        private static AudioClip BuildMethTorchClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 1.65f);
            float[] data = new float[len];
            var rng = new System.Random(6677);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.25f;
                float click = t < 0.03f ? Mathf.Exp(-t * 110f) * n * 0.7f : 0f;
                // Jet torch hiss + glass sizzle
                float jet = (t >= 0.03f && t < 0.95f) ? (n - lp * 0.3f) * Mathf.Sin((t - 0.03f) / 0.92f * Mathf.PI) * 0.36f : 0f;
                float sizzle = (t >= 0.25f && t < 0.95f && rng.NextDouble() > 0.985) ? (float)(rng.NextDouble() * 0.5) : 0f;
                float exhale = (t >= 0.98f) ? lp * Mathf.Sin((t - 0.98f) / 0.67f * Mathf.PI) * 0.44f : 0f;
                data[i] = Mathf.Clamp(click + jet + sizzle + exhale, -1f, 1f);
            }
            return MakeClip("PsychMethTorch", data, sr);
        }

        private static AudioClip BuildShroomChewClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.92f);
            float[] data = new float[len];
            var rng = new System.Random(3344);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.30f;
                // Three crisp dry organic crunches
                float c1 = (t < 0.24f) ? (n - lp * 0.4f) * Mathf.Sin(t / 0.24f * Mathf.PI) * 0.34f : 0f;
                float c2 = (t >= 0.30f && t < 0.56f) ? (n - lp * 0.4f) * Mathf.Sin((t - 0.30f) / 0.26f * Mathf.PI) * 0.38f : 0f;
                float c3 = (t >= 0.62f && t < 0.88f) ? (n - lp * 0.4f) * Mathf.Sin((t - 0.62f) / 0.26f * Mathf.PI) * 0.30f : 0f;
                data[i] = Mathf.Clamp(c1 + c2 + c3, -1f, 1f);
            }
            return MakeClip("PsychShroomChew", data, sr);
        }

        private static AudioClip BuildNitrousHissClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 1.45f);
            float[] data = new float[len];
            var rng = new System.Random(2020);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.20f;
                // Sharp pressurized steel charger hiss (0..0.48s) -> deep balloon inhale + metallic ring (0.48..1.45s)
                float hiss = t < 0.48f ? (n - lp * 0.6f) * Mathf.Exp(-t * 3.8f) * 0.65f : 0f;
                float ring = t < 0.55f ? Mathf.Sin(2f * Mathf.PI * 3100f * t) * Mathf.Exp(-t * 9f) * 0.14f : 0f;
                float inhale = t >= 0.42f ? lp * Mathf.Sin(Mathf.Clamp01((t - 0.42f) / 1.03f) * Mathf.PI) * 0.45f : 0f;
                data[i] = Mathf.Clamp(hiss + ring + inhale, -1f, 1f);
            }
            return MakeClip("PsychNitrousHiss", data, sr);
        }

        /// Audible by nearby sober players: awestruck breathy gasp + trembling sigh during extreme breakthroughs.
        private static AudioClip BuildTripGaspClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 1.40f);
            float[] data = new float[len];
            var rng = new System.Random(7701);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.12f;
                float gasp = t < 0.36f ? lp * Mathf.Sin(t / 0.36f * Mathf.PI) * 0.55f : 0f;
                float voice = t < 0.36f ? Mathf.Sin(2f * Mathf.PI * (240f + t * 180f) * t) * Mathf.Sin(t / 0.36f * Mathf.PI) * 0.10f : 0f;
                float sigh = t >= 0.45f ? lp * Mathf.Sin((t - 0.45f) / 0.95f * Mathf.PI) * (0.42f + 0.12f * Mathf.Sin(t * 16f)) : 0f;
                data[i] = Mathf.Clamp(gasp + voice + sigh, -1f, 1f);
            }
            return MakeClip("PsychTripGasp", data, sr);
        }

        /// Audible by nearby sober players: quiet stunned breathless chuckle.
        private static AudioClip BuildTripLaughClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 1.10f);
            float[] data = new float[len];
            var rng = new System.Random(7702);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.14f;
                float burst = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 5.2f)), 2.2f) * Mathf.Exp(-t * 1.4f);
                float tone = Mathf.Sin(2f * Mathf.PI * (195f - t * 35f) * t) * 0.12f;
                data[i] = Mathf.Clamp((lp * 0.45f + tone) * burst, -1f, 1f);
            }
            return MakeClip("PsychTripLaugh", data, sr);
        }

        /// Audible by nearby sober players: rapid tense stimulant breathing.
        private static AudioClip BuildFastBreathClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 1.25f);
            float[] data = new float[len];
            var rng = new System.Random(7703);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.18f;
                float env = Mathf.Pow(Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2.4f)), 1.5f);
                data[i] = Mathf.Clamp(lp * env * 0.45f, -1f, 1f);
            }
            return MakeClip("PsychFastBreath", data, sr);
        }

        private static AudioClip BuildPaperRollClip()
        {
            const int sr = 44100;
            int len = (int)(sr * 0.65f);
            float[] data = new float[len];
            var rng = new System.Random(5512);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.22f;
                float env = Mathf.Sin(t / 0.65f * Mathf.PI) * (0.6f + 0.4f * Mathf.Sin(t * 28f));
                data[i] = Mathf.Clamp((n - lp) * env * 0.45f, -1f, 1f);
            }
            return MakeClip("PsychPaperRoll", data, sr);
        }

        private static AudioClip BuildCrystallineShimmerLoop()
        {
            const int sr = 44100;
            const float dur = 6.0f;
            int len = (int)(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float w = 0.38f * Mathf.Sin(2f * Mathf.PI * 110f * t)
                        + 0.24f * Mathf.Sin(2f * Mathf.PI * 165f * t)
                        + 0.18f * Mathf.Sin(2f * Mathf.PI * 220.5f * t)
                        + 0.12f * Mathf.Sin(2f * Mathf.PI * 330f * t)
                        + 0.08f * Mathf.Sin(2f * Mathf.PI * 440.333333f * t);
                data[i] = w * 0.45f;
            }
            return MakeClip("PsychShimmerLoop", data, sr);
        }

        /// Deep realistic double-thump heartbeat loop (1.0s cycle, pitched up dynamically by HeartbeatIntensity).
        private static AudioClip BuildHeartbeatLoop()
        {
            const int sr = 44100;
            const float dur = 1.0f;
            int len = (int)(sr * dur);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float lub = t < 0.16f ? Mathf.Exp(-t * 26f) * Mathf.Sin(2f * Mathf.PI * (52f + t * 80f) * t) * 0.85f : 0f;
                float dt2 = t - 0.24f;
                float dub = (dt2 >= 0f && dt2 < 0.14f) ? Mathf.Exp(-dt2 * 30f) * Mathf.Sin(2f * Mathf.PI * (64f + dt2 * 90f) * dt2) * 0.65f : 0f;
                data[i] = Mathf.Clamp(lub + dub, -1f, 1f);
            }
            return MakeClip("PsychHeartbeatLoop", data, sr);
        }

        /// Soft eerie high-frequency whisper/static loop for StimOverload.
        private static AudioClip BuildParanoiaLoop()
        {
            const int sr = 44100;
            const float dur = 4.0f;
            int len = (int)(sr * dur);
            float[] data = new float[len];
            var rng = new System.Random(9909);
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = i / (float)sr;
                float n = (float)(rng.NextDouble() * 2.0 - 1.0);
                lp += (n - lp) * 0.28f;
                float mod = 0.55f + 0.45f * Mathf.Sin(2f * Mathf.PI * 0.75f * t) * Mathf.Cos(2f * Mathf.PI * 1.25f * t);
                data[i] = Mathf.Clamp((n - lp) * mod * 0.35f, -1f, 1f);
            }
            return MakeClip("PsychParanoiaLoop", data, sr);
        }

        private static AudioClip MakeClip(string name, float[] samples, int sr)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, sr, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
