using System;
using System.Threading;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

namespace TLDPsychedelics
{
    /// Cinema-grade realistic psychedelic, dissociative & stimulant visual engine:
    /// - 80x48 UV-warped 6-vortex swirling & melting surface grid (textures visually twist into spiral eddies)
    /// - Recursive Droste / Kaleidoscopic RenderTexture feedback (real textures fold inward into fractals)
    /// - Extreme-dose / N2O Vision Loss & Fractal Breakthrough (real vision fades into 3 mathematical fractal layers)
    /// - Zero black-screen / zero-strobing guarantee (Hidden/BlitCopy + Sprites/Default, ARGB32 LDR, clockwise winding)
    /// - Physical MoveSpeedMult on fpscontroller.FdefMaxSpeed + PostProcessVolume + Stare-Fixation + FOV breathing.
    internal static class PsychedelicVisuals
    {
        private static PsychedelicCameraFx _cameraFx;
        private static Camera _boundCam;
        private static fpscontroller _boundPlayer;
        private static float _baseDefMaxSpeed;
        private static bool _hasBaseSpeed;

        private static GameObject _ppGo;
        private static PostProcessVolume _ppVol;
        private static PostProcessProfile _ppProfile;
        private static ColorGrading _colorGrading;
        private static Bloom _bloom;
        private static ChromaticAberration _chromatic;
        private static LensDistortion _lens;
        private static Vignette _vignette;

        internal static AlteredStateSnapshot RawState;
        internal static AlteredStateSnapshot SmoothState;
        internal static float VisualTime;
        internal static float CurrentFixation;

        private static Quaternion _prevCamRot;
        private static bool _hasPrevCamRot;

        public static float UpdateFixation(fpscontroller player, float dt, bool enabled)
        {
            if (!enabled || player == null || dt <= 0.0001f)
            {
                CurrentFixation = Mathf.MoveTowards(CurrentFixation, 0f, Mathf.Max(0.01f, dt) * 1.5f);
                _hasPrevCamRot = false;
                return CurrentFixation;
            }

            Camera cam = player.Cam != null ? player.Cam : player.mainCam;
            if (cam == null) return CurrentFixation;

            Quaternion rot = cam.transform.rotation;
            if (!_hasPrevCamRot)
            {
                _prevCamRot = rot;
                _hasPrevCamRot = true;
                return CurrentFixation;
            }

            float degPerSec = Quaternion.Angle(_prevCamRot, rot) / dt;
            _prevCamRot = rot;

            if (degPerSec < 14f)
                CurrentFixation = Mathf.MoveTowards(CurrentFixation, 1f, dt / 5.5f);
            else
                CurrentFixation = Mathf.MoveTowards(CurrentFixation, 0f, dt / 1.5f);

            return CurrentFixation;
        }

        public static void UpdateVisuals(fpscontroller player, AlteredStateSnapshot state, float dt)
        {
            RawState = state;
            DampState(state, dt);

            float tempo = SmoothState.IsActive ? Mathf.Clamp(SmoothState.VisualTempoMult, 0.75f, 2.4f) : 1.0f;
            VisualTime += dt * tempo;

            if (player == null)
            {
                WorldSurfaceFractalizer.RestoreAll();
                _boundPlayer = null;
                _hasBaseSpeed = false;
                return;
            }

            // World-locked 3D surface fractals & UV drift on nearby objects within 25m
            WorldSurfaceFractalizer.Update(player, SmoothState, VisualTime, dt);

            // Physical movement speed boost on stimulants / slight couch-lock on heavy indica
            if (_boundPlayer != player)
            {
                _boundPlayer = player;
                _baseDefMaxSpeed = player.FdefMaxSpeed;
                _hasBaseSpeed = _baseDefMaxSpeed > 0.1f;
            }
            if (_hasBaseSpeed)
            {
                float targetMult = (Plugin.StimulantSpeedBoostEnabled.Value && SmoothState.IsActive)
                    ? SmoothState.MoveSpeedMult
                    : 1.0f;
                player.FdefMaxSpeed = _baseDefMaxSpeed * targetMult;
            }

            Camera cam = player.Cam != null ? player.Cam : player.mainCam;
            if (cam == null) return;

            bool active = Plugin.VisualEffectsEnabled.Value && SmoothState.IsActive && Plugin.VisualIntensity.Value > 0.01f;

            if (_boundCam != cam || _cameraFx == null)
            {
                _boundCam = cam;
                _cameraFx = cam.gameObject.GetComponent<PsychedelicCameraFx>() ?? cam.gameObject.AddComponent<PsychedelicCameraFx>();
            }
            _cameraFx.enabled = active;

            UpdatePostProcessing(active, SmoothState, cam.gameObject.layer);

            if (state.IsActive && player.survival != null && dt > 0f && dt < 0.25f)
            {
                if (state.ThirstDrainMult > 1.02f && player.survival.water > 5f)
                    player.survival.water = Mathf.Max(5f, player.survival.water - (state.ThirstDrainMult - 1f) * 0.014f * dt);

                if (state.HungerDrainMult > 1.02f && player.survival.food > 5f)
                    player.survival.food = Mathf.Max(5f, player.survival.food - (state.HungerDrainMult - 1f) * 0.011f * dt);
            }
        }

        private static void DampState(AlteredStateSnapshot target, float dt)
        {
            float k = 1f - Mathf.Exp(-Mathf.Clamp(dt, 0.001f, 0.2f) * 3.2f);
            SmoothState.LsdIntensity = Mathf.Lerp(SmoothState.LsdIntensity, target.LsdIntensity, k);
            SmoothState.LsdWaveIntensity = Mathf.Lerp(SmoothState.LsdWaveIntensity, target.LsdWaveIntensity, k);
            SmoothState.ShroomsIntensity = Mathf.Lerp(SmoothState.ShroomsIntensity, target.ShroomsIntensity, k);
            SmoothState.TotalPsychedelic = Mathf.Lerp(SmoothState.TotalPsychedelic, target.TotalPsychedelic, k);
            SmoothState.ThcIntensity = Mathf.Lerp(SmoothState.ThcIntensity, target.ThcIntensity, k);
            SmoothState.SmokedThcIntensity = Mathf.Lerp(SmoothState.SmokedThcIntensity, target.SmokedThcIntensity, k);
            SmoothState.EdibleIntensity = Mathf.Lerp(SmoothState.EdibleIntensity, target.EdibleIntensity, k);
            SmoothState.StimulantIntensity = Mathf.Lerp(SmoothState.StimulantIntensity, target.StimulantIntensity, k);
            SmoothState.StimOverload = Mathf.Lerp(SmoothState.StimOverload, target.StimOverload, k);
            SmoothState.NitrousIntensity = Mathf.Lerp(SmoothState.NitrousIntensity, target.NitrousIntensity, k);
            SmoothState.Synergy = Mathf.Lerp(SmoothState.Synergy, target.Synergy, k);
            SmoothState.LsdTolerance = target.LsdTolerance;
            SmoothState.Phase = target.Phase;
            SmoothState.ActiveStrain = target.ActiveStrain;
            SmoothState.DominantStimulant = target.DominantStimulant;
            SmoothState.FixationBoost = Mathf.Lerp(SmoothState.FixationBoost, target.FixationBoost, k);
            SmoothState.SynesthesiaPulse = Mathf.Lerp(SmoothState.SynesthesiaPulse, target.SynesthesiaPulse, k);

            SmoothState.SurfaceFlow = Mathf.Lerp(SmoothState.SurfaceFlow, target.SurfaceFlow, k);
            SmoothState.VortexTwist = Mathf.Lerp(SmoothState.VortexTwist, target.VortexTwist, k);
            SmoothState.FractalRecursion = Mathf.Lerp(SmoothState.FractalRecursion, target.FractalRecursion, k);
            SmoothState.VisionLoss = Mathf.Lerp(SmoothState.VisionLoss, target.VisionLoss, k);
            SmoothState.VisualTempoMult = Mathf.Lerp(SmoothState.VisualTempoMult, target.VisualTempoMult, k);
            SmoothState.Breathing = Mathf.Lerp(SmoothState.Breathing, target.Breathing, k);
            SmoothState.Trails = Mathf.Lerp(SmoothState.Trails, target.Trails, k);
            SmoothState.ColorSaturation = Mathf.Lerp(SmoothState.ColorSaturation, target.ColorSaturation, k);
            SmoothState.HueDriftAmp = Mathf.Lerp(SmoothState.HueDriftAmp, target.HueDriftAmp, k);
            SmoothState.WarmthShift = Mathf.Lerp(SmoothState.WarmthShift, target.WarmthShift, k);
            SmoothState.BloomBoost = Mathf.Lerp(SmoothState.BloomBoost, target.BloomBoost, k);
            SmoothState.ChromaticPrism = Mathf.Lerp(SmoothState.ChromaticPrism, target.ChromaticPrism, k);
            SmoothState.GeometryOev = Mathf.Lerp(SmoothState.GeometryOev, target.GeometryOev, k);
            SmoothState.LensWave = Mathf.Lerp(SmoothState.LensWave, target.LensWave, k);
            SmoothState.Vignette = Mathf.Lerp(SmoothState.Vignette, target.Vignette, k);
            SmoothState.FovDelta = Mathf.Lerp(SmoothState.FovDelta, target.FovDelta, k);
            SmoothState.HeadSway = Mathf.Lerp(SmoothState.HeadSway, target.HeadSway, k);
            SmoothState.StimJitter = Mathf.Lerp(SmoothState.StimJitter, target.StimJitter, k);
            SmoothState.NitrousWahWah = Mathf.Lerp(SmoothState.NitrousWahWah, target.NitrousWahWah, k);
            SmoothState.MoveSpeedMult = Mathf.Lerp(SmoothState.MoveSpeedMult, target.MoveSpeedMult, k);
        }

        private static void EnsurePostProcessVolume(int layer)
        {
            if (_ppVol != null && _ppProfile != null) return;

            _ppGo = new GameObject("TLDPsychedelicsPostProcess")
            {
                hideFlags = HideFlags.HideAndDontSave,
                layer = layer
            };
            UnityEngine.Object.DontDestroyOnLoad(_ppGo);

            _ppProfile = ScriptableObject.CreateInstance<PostProcessProfile>();
            _ppProfile.name = "TLDPsychedelicsProfile";

            _colorGrading = _ppProfile.AddSettings<ColorGrading>();
            _colorGrading.enabled.Override(true);
            _colorGrading.saturation.Override(0f);
            _colorGrading.hueShift.Override(0f);
            _colorGrading.temperature.Override(0f);
            _colorGrading.contrast.Override(0f);
            _colorGrading.postExposure.Override(0f);

            _bloom = _ppProfile.AddSettings<Bloom>();
            _bloom.enabled.Override(true);
            _bloom.intensity.Override(0f);
            _bloom.threshold.Override(0.98f);
            _bloom.softKnee.Override(0.78f);
            _bloom.diffusion.Override(6.8f);

            _chromatic = _ppProfile.AddSettings<ChromaticAberration>();
            _chromatic.enabled.Override(true);
            _chromatic.intensity.Override(0f);
            _chromatic.fastMode.Override(false);

            _lens = _ppProfile.AddSettings<LensDistortion>();
            _lens.enabled.Override(true);
            _lens.intensity.Override(0f);
            _lens.scale.Override(1f);

            _vignette = _ppProfile.AddSettings<Vignette>();
            _vignette.enabled.Override(true);
            _vignette.intensity.Override(0f);
            _vignette.smoothness.Override(0.52f);
            _vignette.roundness.Override(0.88f);

            _ppVol = _ppGo.AddComponent<PostProcessVolume>();
            _ppVol.isGlobal = true;
            _ppVol.priority = 95f;
            _ppVol.weight = 0f;
            _ppVol.sharedProfile = _ppProfile;
        }

        private static void UpdatePostProcessing(bool active, AlteredStateSnapshot s, int camLayer)
        {
            if (!active)
            {
                if (_ppVol != null) _ppVol.weight = 0f;
                return;
            }

            int ppLayer = camLayer;
            if (_boundCam != null)
            {
                var ppl = _boundCam.GetComponent<PostProcessLayer>();
                if (ppl != null && ppl.volumeLayer.value != 0)
                {
                    int mask = ppl.volumeLayer.value;
                    for (int bit = 0; bit < 32; bit++)
                    {
                        if ((mask & (1 << bit)) != 0) { ppLayer = bit; break; }
                    }
                }
            }

            EnsurePostProcessVolume(ppLayer);
            if (_ppGo != null && _ppGo.layer != ppLayer) _ppGo.layer = ppLayer;

            float mult = Plugin.VisualIntensity.Value;
            float t = VisualTime;

            _ppVol.weight = 1f;

            // 1. Hyper-sharp vivid ColorGrading (no muddy blur)
            float sat = Mathf.Clamp(s.ColorSaturation * 46f * mult, 0f, 54f);
            float hueWave = Mathf.Sin(t * 0.055f) * 0.65f + Mathf.Sin(t * 0.023f + 1.7f) * 0.35f;
            float maxHue = s.Synergy > 0.35f ? 38f : 26f;
            float hue = Mathf.Clamp(hueWave * s.HueDriftAmp * mult, -maxHue, maxHue);
            float temp = Mathf.Clamp(s.WarmthShift * 0.90f * mult, -20f, 32f);
            float contrast = Mathf.Clamp((s.TotalPsychedelic * 10f + s.Synergy * 6f + s.StimulantIntensity * 13f + s.ThcIntensity * 4f) * mult, 0f, 24f);
            float exposure = Mathf.Clamp((s.TotalPsychedelic * 0.03f + s.StimulantIntensity * 0.03f) * mult, 0f, 0.07f);

            _colorGrading.saturation.Override(sat);
            _colorGrading.hueShift.Override(hue);
            _colorGrading.temperature.Override(temp);
            _colorGrading.contrast.Override(contrast);
            _colorGrading.postExposure.Override(exposure);

            // 2. Clean gentle Bloom (threshold >= 0.96, intensity <= 1.45)
            float bloomInt = Mathf.Clamp(s.BloomBoost * 0.95f * mult, 0f, 1.45f);
            _bloom.intensity.Override(bloomInt);
            _bloom.threshold.Override(Mathf.Lerp(1.08f, 0.96f, Mathf.Clamp01(s.BloomBoost * 0.65f)));

            // 3. Delicate Chromatic Aberration
            float ca = Mathf.Clamp(s.ChromaticPrism * 0.24f * mult, 0f, 0.36f);
            _chromatic.intensity.Override(ca);

            // 4. LensDistortion DISABLED (eliminates drunk/alcohol fish-eye wobble)
            _lens.intensity.Override(0f);
            _lens.scale.Override(1f);

            // 5. Cozy Weed / Cold Stim Tunnel Vignette
            float vig = Mathf.Clamp(s.Vignette * 0.85f * mult, 0f, 0.42f);
            _vignette.intensity.Override(vig);
            if (s.StimOverload > 0.25f)
                _vignette.color.Override(new Color(0.02f, 0.04f, 0.08f, 1f));
            else if (s.ThcIntensity > s.TotalPsychedelic)
                _vignette.color.Override(new Color(0.10f, 0.06f, 0.02f, 1f));
            else
                _vignette.color.Override(new Color(0.05f, 0.02f, 0.11f, 1f));
        }

        [HarmonyPatch(typeof(fpscontroller), nameof(fpscontroller.SetAllCamFov), new Type[0])]
        internal static class FovBreathingPatch
        {
            [HarmonyPostfix]
            private static void Postfix(fpscontroller __instance)
            {
                try
                {
                    if (!Plugin.VisualEffectsEnabled.Value || !SmoothState.IsActive) return;
                    float mult = Plugin.VisualIntensity.Value;
                    float delta = SmoothState.FovDelta * mult;
                    if (Mathf.Abs(delta) < 0.02f) return;

                    float targetFov = Mathf.Clamp(__instance.currentFieldOfView + delta, 44f, 118f);
                    if (__instance.Cam != null) __instance.Cam.fieldOfView = targetFov;
                    if (__instance.farCamera != null) __instance.farCamera.fieldOfView = targetFov;
                    if (__instance.skyCamera != null) __instance.skyCamera.fieldOfView = targetFov;
                    if (__instance.mainCam != null) __instance.mainCam.fieldOfView = targetFov;
                }
                catch { }
            }
        }

        [HarmonyPatch(typeof(napszakvaltakozas), "FixedUpdate")]
        internal static class SkyVibrancyPatch
        {
            [HarmonyPostfix]
            private static void Postfix(napszakvaltakozas __instance)
            {
                try
                {
                    if (!Plugin.VisualEffectsEnabled.Value || !SmoothState.IsActive || __instance == null) return;
                    float mult = Plugin.VisualIntensity.Value;
                    float psy = Mathf.Clamp01(SmoothState.TotalPsychedelic * mult);
                    float thc = Mathf.Clamp01(SmoothState.ThcIntensity * mult);
                    if (psy < 0.03f && thc < 0.03f) return;

                    Color amb = RenderSettings.ambientLight;
                    if (thc > 0.03f)
                    {
                        Color warm = new Color(
                            Mathf.Clamp(amb.r * 1.07f + 0.015f, 0f, 1.35f),
                            Mathf.Clamp(amb.g * 1.02f + 0.008f, 0f, 1.35f),
                            Mathf.Clamp(amb.b * 0.94f, 0f, 1.35f), 1f);
                        amb = Color.Lerp(amb, warm, thc * 0.45f);
                    }
                    if (psy > 0.03f)
                    {
                        float phase = VisualTime * 0.06f;
                        float s = 0.055f * psy;
                        amb = new Color(
                            Mathf.Clamp(amb.r * (1f + s * Mathf.Sin(phase)), 0f, 1.35f),
                            Mathf.Clamp(amb.g * (1f + s * Mathf.Sin(phase + 2.094f)), 0f, 1.35f),
                            Mathf.Clamp(amb.b * (1f + s * Mathf.Sin(phase + 4.188f)), 0f, 1.35f), 1f);
                    }
                    RenderSettings.ambientLight = amb;
                }
                catch { }
            }
        }
    }

    /// Attached to mainscript.s.player.Cam.
    /// Crisp Post-Render Pipeline (NO alcohol/drunk blur):
    /// - Pass 1 (48x32): ~15% subtle living-space breathing (zero heavy screen distortion)
    /// - Pass 2 (_trailRt): Clean, thin, non-muddy motion tracers (zero zoom smear)
    /// - Pass 3 (_finalRt -> dst): Subtle prismatic edges + full-screen 960x540 CEV fractals ONLY when VisionLoss > 0.25!
    internal sealed class PsychedelicCameraFx : MonoBehaviour
    {
        private const int GridX = 48;
        private const int GridY = 32;

        private readonly Vector2[] _uvGrid = new Vector2[(GridX + 1) * (GridY + 1)];
        private readonly Vector2[] _posGrid = new Vector2[(GridX + 1) * (GridY + 1)];

        private Material _opaqueMat; // Hidden/BlitCopy (ZTest Always, Cull Off, ZWrite Off)
        private Material _alphaMat;  // Sprites/Default (Cull Off, ZWrite Off)

        private LiveFractalStreamer _liveFractal;
        private Texture2D _solidTex;
        private bool _loggedShaders;

        private RenderTexture _warpedRt;
        private RenderTexture _trailRt;
        private RenderTexture _trailTmpRt;
        private RenderTexture _finalRt;
        private bool _trailSeeded;

        private void Awake()
        {
            PrecomputePosGrid();
            EnsureResources();
        }

        private void OnDisable()
        {
            _trailSeeded = false;
            WorldSurfaceFractalizer.RestoreAll();
        }

        private void OnDestroy()
        {
            ReleaseRT(ref _warpedRt);
            ReleaseRT(ref _trailRt);
            ReleaseRT(ref _trailTmpRt);
            ReleaseRT(ref _finalRt);
            if (_opaqueMat != null) Destroy(_opaqueMat);
            if (_alphaMat != null) Destroy(_alphaMat);
            if (_liveFractal != null) { _liveFractal.Dispose(); _liveFractal = null; }
            if (_solidTex != null) Destroy(_solidTex);
            WorldSurfaceFractalizer.Shutdown();
        }

        private void PrecomputePosGrid()
        {
            int idx = 0;
            for (int y = 0; y <= GridY; y++)
            {
                float py = y / (float)GridY;
                for (int x = 0; x <= GridX; x++)
                {
                    float px = x / (float)GridX;
                    _posGrid[idx++] = new Vector2(px, py);
                }
            }
        }

        private void EnsureResources()
        {
            if (_opaqueMat == null)
            {
                var sh = Shader.Find("Hidden/BlitCopy") ?? Shader.Find("Sprites/Default");
                if (sh != null)
                    _opaqueMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            }

            if (_alphaMat == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh != null)
                {
                    _alphaMat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                    _alphaMat.SetColor("_Color", Color.white);
                    _alphaMat.SetColor("_RendererColor", Color.white);
                    _alphaMat.SetInt("_ZWrite", 0);
                    _alphaMat.SetInt("_Cull", 0);
                }
            }

            if (_solidTex == null)
            {
                _solidTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                var white = new Color32[] { new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255), new Color32(255, 255, 255, 255) };
                _solidTex.SetPixels32(white);
                _solidTex.Apply();
            }

            if (_liveFractal == null)
                _liveFractal = new LiveFractalStreamer();

            if (!_loggedShaders)
            {
                _loggedShaders = true;
                Plugin.Log.LogInfo($"PsychedelicCameraFx v4.0 (3D surface fractals + crisp CEV): opaque={_opaqueMat?.shader?.name ?? "null"}, alpha={_alphaMat?.shader?.name ?? "null"}");
            }
        }

        private void EnsureRenderTextures(int w, int h)
        {
            if (_warpedRt != null && (_warpedRt.width != w || _warpedRt.height != h))
            {
                ReleaseRT(ref _warpedRt);
                ReleaseRT(ref _trailRt);
                ReleaseRT(ref _trailTmpRt);
                ReleaseRT(ref _finalRt);
                _trailSeeded = false;
            }
            if (_warpedRt == null)
            {
                _warpedRt = CreateRT(w, h, RenderTextureFormat.ARGB32);
                _trailRt = CreateRT(w, h, RenderTextureFormat.ARGB32);
                _trailTmpRt = CreateRT(w, h, RenderTextureFormat.ARGB32);
                _finalRt = CreateRT(w, h, RenderTextureFormat.ARGB32);
                _trailSeeded = false;
            }
        }

        private static RenderTexture CreateRT(int w, int h, RenderTextureFormat fmt)
        {
            var rt = new RenderTexture(w, h, 0, fmt)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                useMipMap = false,
                hideFlags = HideFlags.HideAndDontSave
            };
            rt.Create();
            return rt;
        }

        private static void ReleaseRT(ref RenderTexture rt)
        {
            if (rt != null)
            {
                rt.Release();
                Destroy(rt);
                rt = null;
            }
        }

        private void OnRenderImage(RenderTexture src, RenderTexture dst)
        {
            var s = PsychedelicVisuals.SmoothState;
            float mult = Plugin.VisualIntensity.Value;

            if (!Plugin.VisualEffectsEnabled.Value || !s.IsActive || mult <= 0.01f)
            {
                _trailSeeded = false;
                if (_liveFractal != null) _liveFractal.SetActive(false);
                Graphics.Blit(src, dst);
                return;
            }

            EnsureResources();
            if (_opaqueMat == null)
            {
                Graphics.Blit(src, dst);
                return;
            }

            EnsureRenderTextures(src.width, src.height);

            float t = PsychedelicVisuals.VisualTime;
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0.002f, 0.08f);

            float flow = Plugin.SurfaceFlowEnabled.Value ? Mathf.Clamp(s.SurfaceFlow * mult, 0f, 2.2f) : 0f;
            float breath = Plugin.SurfaceFlowEnabled.Value ? Mathf.Clamp(s.Breathing * mult, 0f, 2.0f) : 0f;
            float trails = Plugin.TrailsEnabled.Value ? Mathf.Clamp(s.Trails * mult, 0f, 1.35f) : 0f;
            float prism = Mathf.Clamp(s.ChromaticPrism * mult, 0f, 1.35f);
            float oev = Plugin.GeometryOevEnabled.Value ? Mathf.Clamp(s.GeometryOev * mult, 0f, 1.65f) : 0f;
            float visionLoss = Plugin.VisionBreakthroughEnabled.Value ? Mathf.Clamp(s.VisionLoss * Mathf.Min(1.25f, mult), 0f, 0.95f) : 0f;
            float jitter = Mathf.Clamp(s.StimJitter * mult, 0f, 1.0f);

            // PASS 1: Subtle ~15% spatial breathing ONLY (NO drunk/alcohol screen blur or swirling!)
            if (breath > 0.02f || flow > 0.02f || jitter > 0.05f || s.NitrousWahWah > 0.05f)
            {
                ComputeSubtleBreathingGrid(t, flow, breath, s.SynesthesiaPulse, s.NitrousWahWah, jitter);
                RenderWarpedGrid(src, _warpedRt);
            }
            else
            {
                Graphics.Blit(src, _warpedRt);
            }

            // PASS 2: Clean, thin, non-muddy motion tracers (_trailRt) — driftScale = 1.0 (zero smear)
            RenderTexture activeFrame = _warpedRt;
            if (trails > 0.02f && _alphaMat != null)
            {
                if (!_trailSeeded)
                {
                    Graphics.Blit(_warpedRt, _trailRt);
                    _trailSeeded = true;
                }

                float keepPer60 = Mathf.Lerp(0.10f, 0.60f, Mathf.Clamp01(trails * 0.78f));
                float keep = Mathf.Pow(keepPer60, dt * 60f);
                float freshAlpha = Mathf.Clamp(1f - keep, 0.18f, 1f);

                RenderTexture.active = _trailTmpRt;
                GL.PushMatrix();
                GL.LoadOrtho();

                DrawQuad(_opaqueMat, _trailRt, Color.white, 1f, 0f, 0f);
                DrawQuad(_alphaMat, _warpedRt, new Color(1f, 1f, 1f, freshAlpha), 1f, 0f, 0f);

                GL.PopMatrix();
                RenderTexture.active = null;

                var tSwap = _trailRt;
                _trailRt = _trailTmpRt;
                _trailTmpRt = tSwap;
                activeFrame = _trailRt;
            }
            else
            {
                _trailSeeded = false;
            }

            // PASS 3: Final _finalRt Composite -> Graphics.Blit(_finalRt, dst)
            // CEV full-screen 960x540 fractals appear ONLY when VisionLoss > 0.25 (blackout / breakthrough)!
            float cevFactor = visionLoss > 0.25f ? Mathf.Clamp01((visionLoss - 0.25f) / 0.65f) : 0f;
            bool hasOverlays = _alphaMat != null && ((prism > 0.16f && trails > 0.08f) || cevFactor > 0.01f);
            if (hasOverlays)
            {
                Graphics.Blit(activeFrame, _finalRt);

                RenderTexture.active = _finalRt;
                GL.PushMatrix();
                GL.LoadOrtho();

                // Thin, crisp prismatic edge echoes on fast motion
                if (prism > 0.16f && trails > 0.08f)
                {
                    float pOff = 0.0018f * Mathf.Clamp01(prism * 0.8f) * Mathf.Clamp01(trails);
                    float pAlpha = Mathf.Clamp(0.030f + prism * 0.036f, 0f, 0.08f);
                    float ang = t * 0.25f;
                    float ox = Mathf.Cos(ang) * pOff;
                    float oy = Mathf.Sin(ang) * pOff;
                    DrawQuad(_alphaMat, activeFrame, new Color(1.0f, 0.42f, 0.32f, pAlpha), 1f, ox, oy);
                    DrawQuad(_alphaMat, activeFrame, new Color(0.32f, 0.80f, 1.0f, pAlpha), 1f, -ox, -oy);
                }

                // Extreme-Dose / N2O CEV Blackout & 960x540 Pure Mathematical Fractals
                if (cevFactor > 0.01f && _liveFractal != null)
                {
                    if (_solidTex != null)
                        DrawQuad(_alphaMat, _solidTex, new Color(0.02f, 0.01f, 0.06f, cevFactor * 0.88f), 1f, 0f, 0f);

                    FractalMode mode = s.ShroomsIntensity > s.LsdIntensity * 0.85f && cevFactor < 0.45f
                        ? FractalMode.ShroomOrganic
                        : FractalMode.BreakthroughHybrid;

                    float shroomMix = Mathf.Clamp01(s.ShroomsIntensity / Mathf.Max(0.25f, s.TotalPsychedelic));
                    float sym = Mathf.Clamp01(0.30f + cevFactor * 0.70f);

                    _liveFractal.UpdateAndUpload(new FractalParams
                    {
                        Time = t,
                        Intensity = Mathf.Clamp(oev * 1.15f, 0.4f, 1.6f),
                        Breakthrough = cevFactor * 0.94f,
                        Symmetry = sym,
                        AudioPulse = s.SynesthesiaPulse,
                        ShroomMix = shroomMix,
                        Mode = mode
                    }, active: true);

                    if (_liveFractal.Texture != null)
                    {
                        DrawQuad(_alphaMat, _liveFractal.Texture, new Color(1f, 1f, 1f, cevFactor * 0.95f), 1f, 0f, 0f);
                    }
                }
                else if (_liveFractal != null)
                {
                    _liveFractal.SetActive(false);
                }

                GL.PopMatrix();
                RenderTexture.active = null;
                Graphics.Blit(_finalRt, dst);
            }
            else
            {
                if (_liveFractal != null) _liveFractal.SetActive(false);
                Graphics.Blit(activeFrame, dst);
            }
        }

        /// Subtle ~15% spatial breathing without alcohol/drunk screen wobble or floating vortices.
        private void ComputeSubtleBreathingGrid(
            float t, float flow, float breath, float synPulse, float nitrousWah, float jitter)
        {
            float flowAmp = 0.0011f * flow;
            float breathAmp = 0.0012f * breath;
            float breathPhase = Mathf.Sin(t * 0.85f);
            float rippleAmp = synPulse * 0.0005f * Mathf.Clamp01(flow + breath * 0.5f);

            float jx = jitter > 0.05f ? Mathf.Sin(t * 43f) * 0.0009f * jitter : 0f;
            float jy = jitter > 0.05f ? Mathf.Cos(t * 51f) * 0.0009f * jitter : 0f;

            int idx = 0;
            for (int y = 0; y <= GridY; y++)
            {
                float v = y / (float)GridY;
                float edgeY = Mathf.Clamp01(Mathf.Sin(v * Mathf.PI) * 3.0f);

                for (int x = 0; x <= GridX; x++)
                {
                    float u = x / (float)GridX;
                    float edgeMask = edgeY * Mathf.Clamp01(Mathf.Sin(u * Mathf.PI) * 3.0f);

                    float du = jx;
                    float dv = jy;

                    if (flow > 0.02f || breath > 0.02f)
                    {
                        float curlX = Mathf.Sin(v * 6.2f + t * 0.55f) * Mathf.Cos(u * 5.4f - t * 0.42f);
                        float curlY = Mathf.Cos(u * 6.4f - t * 0.52f) * Mathf.Sin(v * 5.6f + t * 0.48f);
                        du += curlX * (flowAmp + breathAmp) + (u - 0.5f) * breathPhase * breathAmp;
                        dv += curlY * (flowAmp + breathAmp) + (v - 0.5f) * breathPhase * breathAmp;
                    }

                    if (rippleAmp > 0.00005f)
                    {
                        float synWave = Mathf.Sin((u - v) * 10f - t * 2.5f) * rippleAmp;
                        du += synWave;
                        dv -= synWave;
                    }

                    if (nitrousWah > 0.05f)
                    {
                        float vib = nitrousWah * Mathf.Sin(t * 22f) * 0.004f;
                        du += (u - 0.5f) * vib;
                        dv += (v - 0.5f) * vib;
                    }

                    float nu = Mathf.Clamp(u + du * edgeMask, 0.001f, 0.999f);
                    float nv = Mathf.Clamp(v + dv * edgeMask, 0.001f, 0.999f);
                    _uvGrid[idx++] = new Vector2(nu, nv);
                }
            }
        }

        private void RenderWarpedGrid(RenderTexture src, RenderTexture dst)
        {
            Graphics.Blit(src, dst);

            RenderTexture.active = dst;
            GL.PushMatrix();
            GL.LoadOrtho();

            _opaqueMat.mainTexture = src;
            _opaqueMat.SetPass(0);

            GL.Begin(GL.TRIANGLES);
            GL.Color(Color.white);

            int stride = GridX + 1;
            for (int y = 0; y < GridY; y++)
            {
                int row0 = y * stride;
                int row1 = row0 + stride;
                for (int x = 0; x < GridX; x++)
                {
                    int i00 = row0 + x;
                    int i10 = i00 + 1;
                    int i01 = row1 + x;
                    int i11 = i01 + 1;

                    // Clockwise winding
                    GL.TexCoord2(_uvGrid[i00].x, _uvGrid[i00].y); GL.Vertex3(_posGrid[i00].x, _posGrid[i00].y, 0f);
                    GL.TexCoord2(_uvGrid[i01].x, _uvGrid[i01].y); GL.Vertex3(_posGrid[i01].x, _posGrid[i01].y, 0f);
                    GL.TexCoord2(_uvGrid[i11].x, _uvGrid[i11].y); GL.Vertex3(_posGrid[i11].x, _posGrid[i11].y, 0f);

                    GL.TexCoord2(_uvGrid[i00].x, _uvGrid[i00].y); GL.Vertex3(_posGrid[i00].x, _posGrid[i00].y, 0f);
                    GL.TexCoord2(_uvGrid[i11].x, _uvGrid[i11].y); GL.Vertex3(_posGrid[i11].x, _posGrid[i11].y, 0f);
                    GL.TexCoord2(_uvGrid[i10].x, _uvGrid[i10].y); GL.Vertex3(_posGrid[i10].x, _posGrid[i10].y, 0f);
                }
            }

            GL.End();
            GL.PopMatrix();
            RenderTexture.active = null;
        }

        private static void DrawQuad(Material mat, Texture tex, Color color, float zoom, float offsetX, float offsetY)
        {
            mat.mainTexture = tex;
            mat.SetPass(0);

            float half = 0.5f / Mathf.Max(0.5f, zoom);
            float u0 = 0.5f - half + offsetX;
            float u1 = 0.5f + half + offsetX;
            float v0 = 0.5f - half + offsetY;
            float v1 = 0.5f + half + offsetY;

            // Clockwise winding
            GL.Begin(GL.QUADS);
            GL.Color(color);
            GL.TexCoord2(u0, v0); GL.Vertex3(0f, 0f, 0f);
            GL.TexCoord2(u0, v1); GL.Vertex3(0f, 1f, 0f);
            GL.TexCoord2(u1, v1); GL.Vertex3(1f, 1f, 0f);
            GL.TexCoord2(u1, v0); GL.Vertex3(1f, 0f, 0f);
            GL.End();
        }

        private static void DrawRotatedZoomedQuad(Material mat, Texture tex, Color color, float uvScale, float angleRad)
        {
            mat.mainTexture = tex;
            mat.SetPass(0);

            float c = Mathf.Cos(angleRad) * 0.5f * uvScale;
            float s = Mathf.Sin(angleRad) * 0.5f * uvScale;

            // Clockwise winding
            GL.Begin(GL.QUADS);
            GL.Color(color);
            GL.TexCoord2(0.5f - c + s, 0.5f - s - c); GL.Vertex3(0f, 0f, 0f);
            GL.TexCoord2(0.5f - c - s, 0.5f - s + c); GL.Vertex3(0f, 1f, 0f);
            GL.TexCoord2(0.5f + c - s, 0.5f + s + c); GL.Vertex3(1f, 1f, 0f);
            GL.TexCoord2(0.5f + c + s, 0.5f + s - c); GL.Vertex3(1f, 0f, 0f);
            GL.End();
        }
    }

    /// Double-buffered background-thread real-time fractal renderer (960x540 HD RGBA32 for 1920x1080, 0% CPU when sober).
    internal sealed class LiveFractalStreamer : IDisposable
    {
        public const int Width = 960;
        public const int Height = 540;

        public Texture2D Texture { get; private set; }

        private readonly byte[] _bufA = new byte[Width * Height * 4];
        private readonly byte[] _bufB = new byte[Width * Height * 4];
        private readonly object _sync = new object();
        private readonly Thread _worker;

        private byte[] _frontBuf;
        private byte[] _backBuf;
        private FractalParams _latestParams;
        private volatile bool _active;
        private volatile bool _disposed;
        private volatile bool _hasReadyFrame;

        public LiveFractalStreamer()
        {
            _frontBuf = _bufA;
            _backBuf = _bufB;

            Texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.HideAndDontSave
            };

            _worker = new Thread(WorkerLoop)
            {
                Name = "TLDPsychedelics_LiveFractals",
                IsBackground = true,
                Priority = System.Threading.ThreadPriority.BelowNormal
            };
            _worker.Start();
        }

        public void SetActive(bool active) => _active = active;

        public void UpdateAndUpload(FractalParams p, bool active)
        {
            lock (_sync)
            {
                _latestParams = p;
            }
            _active = active;

            if (_hasReadyFrame && Texture != null)
            {
                lock (_sync)
                {
                    if (_hasReadyFrame)
                    {
                        Texture.LoadRawTextureData(_frontBuf);
                        Texture.Apply(false, false);
                        _hasReadyFrame = false;
                    }
                }
            }
        }

        private void WorkerLoop()
        {
            while (!_disposed)
            {
                if (!_active)
                {
                    Thread.Sleep(60);
                    continue;
                }

                FractalParams p;
                lock (_sync)
                {
                    p = _latestParams;
                }

                try
                {
                    FractalMath.RenderFractalRgba32(_backBuf, Width, Height, p);
                    lock (_sync)
                    {
                        var tmp = _frontBuf;
                        _frontBuf = _backBuf;
                        _backBuf = tmp;
                        _hasReadyFrame = true;
                    }
                }
                catch { }

                Thread.Sleep(32); // ~30 FPS smooth fractal morphing
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _active = false;
            try { _worker.Join(250); } catch { }
            if (Texture != null)
            {
                UnityEngine.Object.Destroy(Texture);
                Texture = null;
            }
        }
    }
}
