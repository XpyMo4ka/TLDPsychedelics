using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.Rendering;

namespace TLDPsychedelics
{
    /// Embeds live tileable mathematical fractals + 3D normal-map relief directly onto nearby 3D world surfaces
    /// (terrain/ground, roads, buildings, interiors, and cars within 25m):
    /// - Standard-shader surfaces use _DETAIL_MULX2 (_DetailAlbedoMap + _DetailNormalMap, temporarily clearing _DetailMask / _UVSec and restoring cleanly).
    /// - Custom-shader terrain (VertexColor1) and custom-shader car paint (Custom/reflectionShader) receive a world-locked Standard Fade fractal overlay via Graphics.DrawMesh.
    internal static class WorldSurfaceFractalizer
    {
        public const int TileSize = 256;
        public const float ScanRadiusMeters = 25f;
        private const int MaxFallbackRenderers = 64;

        private sealed class TrackedMatState
        {
            public bool HadDetailKeyword;
            public Texture OrigDetailAlbedo;
            public Texture OrigDetailNormal;
            public float OrigDetailNormalScale;
            public Vector2 OrigDetailScale;
            public Vector2 OrigDetailOffset;
            public Vector2 OrigMainOffset;
            public bool CanDriftMainUv;
            public bool HasDetailMask;
            public Texture OrigDetailMask;
            public bool HasUvSec;
            public float OrigUvSec;
            public float LastSeenTime;
        }

        private struct FallbackEntry
        {
            public float LastSeen;
            public uint SubmeshMask;
        }

        private static readonly Dictionary<Material, TrackedMatState> _tracked = new Dictionary<Material, TrackedMatState>(64);
        private static readonly Dictionary<MeshRenderer, FallbackEntry> _fallbackRenderers = new Dictionary<MeshRenderer, FallbackEntry>(64);
        private static readonly List<Material> _removeBuf = new List<Material>(32);
        private static readonly List<MeshRenderer> _removeFallbackBuf = new List<MeshRenderer>(16);
        private static readonly List<MeshRenderer> _mrBuf = new List<MeshRenderer>(32);
        private static readonly List<MeshRenderer> _carMrBuf = new List<MeshRenderer>(64);
        private static readonly HashSet<int> _seenCars = new HashSet<int>();
        private static readonly HashSet<int> _seenParts = new HashSet<int>();
        private static readonly HashSet<int> _seenRenderers = new HashSet<int>();
        private static readonly Collider[] _colBuf = new Collider[1024];

        private static Texture2D _detailAlbedoTex;
        private static Texture2D _detailNormalTex;
        private static Texture2D _overlayAlbedoTex;
        private static Material _terrainOverlayMat;
        private static Material _objectOverlayMat;
        private static MaterialPropertyBlock _terrainMpb;

        private static readonly byte[] _albedoA = new byte[TileSize * TileSize * 4];
        private static readonly byte[] _albedoB = new byte[TileSize * TileSize * 4];
        private static readonly byte[] _normalA = new byte[TileSize * TileSize * 4];
        private static readonly byte[] _normalB = new byte[TileSize * TileSize * 4];
        private static readonly byte[] _overlayA = new byte[TileSize * TileSize * 4];
        private static readonly byte[] _overlayB = new byte[TileSize * TileSize * 4];
        private static readonly float[] _heightScratch = new float[TileSize * TileSize];

        private static byte[] _frontAlbedo = _albedoA;
        private static byte[] _backAlbedo = _albedoB;
        private static byte[] _frontNormal = _normalA;
        private static byte[] _backNormal = _normalB;
        private static byte[] _frontOverlay = _overlayA;
        private static byte[] _backOverlay = _overlayB;

        private static readonly object _sync = new object();
        private static Thread _worker;
        private static volatile bool _workerRunning;
        private static volatile bool _disposed;
        private static volatile bool _hasReadyFrame;
        private static volatile bool _hasUploadedFirstFrame;
        private static bool _loggedOverlayShader;

        private static float _reqTime;
        private static float _reqStrength;
        private static float _reqShroomMix;
        private static float _reqAudioPulse;

        private static float _lastScanTime = -99f;
        private static float _scrollTime;

        public static int ActiveMaterialCount => _tracked.Count + _fallbackRenderers.Count;

        public static void Update(fpscontroller player, AlteredStateSnapshot s, float visualTime, float dt)
        {
            if (player == null)
            {
                RestoreAll();
                _workerRunning = false;
                return;
            }

            float mult = Plugin.VisualIntensity.Value;
            // Delayed deadzone + nonlinear S-curve: zero during onset/early come-up, pronounced at late come-up & peak.
            float rawStrength = PharmacologyState.ComputeSurfaceFractalStrength(s, mult);

            bool active = Plugin.VisualEffectsEnabled.Value
                       && Plugin.SurfaceFlowEnabled.Value
                       && s.IsActive
                       && rawStrength > 0.015f;

            if (!active)
            {
                _workerRunning = false;
                if (_tracked.Count > 0 || _fallbackRenderers.Count > 0) RestoreAll();
                return;
            }

            Camera cam = player.Cam != null ? player.Cam : player.mainCam;
            if (cam == null) return;

            EnsureResources();

            float shroomMix = s.TotalPsychedelic > 0.02f
                ? Mathf.Clamp01(s.ShroomsIntensity / Mathf.Max(0.25f, s.TotalPsychedelic))
                : 0f;

            float tempo = Mathf.Clamp(s.VisualTempoMult, 0.75f, 2.4f);
            float scrollRate = Mathf.Clamp(0.45f + rawStrength * 0.55f, 0.45f, 1.45f) * tempo;
            _scrollTime += Mathf.Clamp(dt, 0f, 0.1f) * scrollRate;

            lock (_sync)
            {
                _reqTime = _scrollTime;
                _reqStrength = rawStrength;
                _reqShroomMix = shroomMix;
                _reqAudioPulse = s.SynesthesiaPulse;
            }
            _workerRunning = true;

            if (_hasReadyFrame && _detailAlbedoTex != null && _detailNormalTex != null && _overlayAlbedoTex != null)
            {
                lock (_sync)
                {
                    if (_hasReadyFrame)
                    {
                        _detailAlbedoTex.LoadRawTextureData(_frontAlbedo);
                        _detailAlbedoTex.Apply(false, false);
                        _detailNormalTex.LoadRawTextureData(_frontNormal);
                        _detailNormalTex.Apply(false, false);
                        _overlayAlbedoTex.LoadRawTextureData(_frontOverlay);
                        _overlayAlbedoTex.Apply(false, false);
                        _hasReadyFrame = false;
                        _hasUploadedFirstFrame = true;
                    }
                }
            }

            if (!_hasUploadedFirstFrame)
                return;

            float now = Time.unscaledTime;
            if (now - _lastScanTime >= 0.35f)
            {
                _lastScanTime = now;
                ScanNearbyMaterials(cam.transform.position, now);
            }

            float tileBreath = 1f + 0.08f * Mathf.Sin(_scrollTime * 0.24f);
            float detailTiling = 2.4f * tileBreath;
            Vector2 detailScale = new Vector2(detailTiling, detailTiling);
            Vector2 detailOffset = new Vector2(
                Mathf.Repeat(Mathf.Sin(_scrollTime * 0.14f) * 0.28f + _scrollTime * 0.015f, 1f),
                Mathf.Repeat(Mathf.Cos(_scrollTime * 0.11f) * 0.28f + _scrollTime * 0.012f, 1f));
            float normalScale = Mathf.Clamp(rawStrength * 1.35f, 0f, 1.95f);

            ApplyToTrackedMaterials(now, _scrollTime, rawStrength, s.SurfaceFlow * mult, detailScale, detailOffset, normalScale);
            UpdateSharedOverlayMaterials(detailScale, detailOffset, normalScale);

            Vector3 camPos = cam.transform.position;
            DrawTerrainFractals(camPos, tileBreath, detailOffset);
            DrawFallbackObjectFractals(now, camPos);
        }

        private static void EnsureResources()
        {
            if (_detailAlbedoTex == null)
            {
                _detailAlbedoTex = new Texture2D(TileSize, TileSize, TextureFormat.RGBA32, false, linear: false)
                {
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                FillNeutralDetail(_detailAlbedoTex, 128, 128, 128, 255);
            }

            if (_detailNormalTex == null)
            {
                _detailNormalTex = new Texture2D(TileSize, TileSize, TextureFormat.RGBA32, false, linear: true)
                {
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                FillNeutralDetail(_detailNormalTex, 128, 128, 255, 255);
            }

            if (_overlayAlbedoTex == null)
            {
                _overlayAlbedoTex = new Texture2D(TileSize, TileSize, TextureFormat.RGBA32, false, linear: false)
                {
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear,
                    hideFlags = HideFlags.HideAndDontSave
                };
                FillNeutralDetail(_overlayAlbedoTex, 128, 128, 128, 0);
            }

            if (_terrainMpb == null)
                _terrainMpb = new MaterialPropertyBlock();

            if (_terrainOverlayMat == null)
                _terrainOverlayMat = CreateFadeOverlayMaterial(_overlayAlbedoTex, _detailNormalTex, glossiness: 0.02f);

            if (_objectOverlayMat == null)
                _objectOverlayMat = CreateFadeOverlayMaterial(_overlayAlbedoTex, _detailNormalTex, glossiness: 0.35f);

            if (_worker == null)
            {
                _disposed = false;
                _worker = new Thread(WorkerLoop)
                {
                    Name = "TLDPsychedelics_SurfaceFractals",
                    IsBackground = true,
                    Priority = System.Threading.ThreadPriority.BelowNormal
                };
                _worker.Start();
            }
        }

        private static void FillNeutralDetail(Texture2D tex, byte r, byte g, byte b, byte a)
        {
            var buf = new Color32[TileSize * TileSize];
            var col = new Color32(r, g, b, a);
            for (int i = 0; i < buf.Length; i++) buf[i] = col;
            tex.SetPixels32(buf);
            tex.Apply(false, false);
        }

        private static Material CreateFadeOverlayMaterial(Texture2D albedoTex, Texture2D normalTex, float glossiness)
        {
            // Never use Shader.Find("Standard") + runtime _ALPHABLEND_ON here: Unity strips Standard's Fade keyword
            // variant in standalone builds when no scene material uses it, causing c.a=1.0 opaque green slabs!
            Shader sh = Shader.Find("Legacy Shaders/Transparent/Bumped Diffuse")
                     ?? Shader.Find("Legacy Shaders/Transparent/Diffuse")
                     ?? Shader.Find("Unlit/Transparent")
                     ?? Shader.Find("Sprites/Default");
            if (sh == null) return null;

            if (!_loggedOverlayShader)
            {
                _loggedOverlayShader = true;
                Plugin.Log?.LogInfo("WorldSurfaceFractalizer overlay shader: " + sh.name);
            }

            var mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            mat.renderQueue = 2990;

            if (mat.HasProperty("_Color")) mat.SetColor("_Color", Color.white);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", albedoTex);
            if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", normalTex);
            return mat;
        }

        private static void WorkerLoop()
        {
            while (!_disposed)
            {
                if (!_workerRunning)
                {
                    Thread.Sleep(70);
                    continue;
                }

                float t, str, shroom, audio;
                lock (_sync)
                {
                    t = _reqTime;
                    str = _reqStrength;
                    shroom = _reqShroomMix;
                    audio = _reqAudioPulse;
                }

                try
                {
                    FractalMath.RenderTileableDetailRgba32(
                        _backAlbedo, _backNormal, TileSize,
                        t, str, shroom, audio,
                        maxThreads: 0, heightScratch: _heightScratch, overlayRgbaOut: _backOverlay);

                    lock (_sync)
                    {
                        var ta = _frontAlbedo; _frontAlbedo = _backAlbedo; _backAlbedo = ta;
                        var tn = _frontNormal; _frontNormal = _backNormal; _backNormal = tn;
                        var to = _frontOverlay; _frontOverlay = _backOverlay; _backOverlay = to;
                        _hasReadyFrame = true;
                    }
                }
                catch { }

                Thread.Sleep(40); // ~25 FPS smooth living surface fractals
            }
        }

        private static void ScanNearbyMaterials(Vector3 origin, float now)
        {
            _seenCars.Clear();
            _seenParts.Clear();
            _seenRenderers.Clear();

            int count = Physics.OverlapSphereNonAlloc(origin, ScanRadiusMeters, _colBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                var col = _colBuf[i];
                if (col == null) continue;

                _mrBuf.Clear();
                col.GetComponentsInChildren(false, _mrBuf);
                if (_mrBuf.Count == 0)
                {
                    var parentMr = col.GetComponentInParent<MeshRenderer>();
                    if (parentMr != null) _mrBuf.Add(parentMr);
                }

                // TLD car/part colliders often sit on sibling/child collider objects while MeshRenderers live under partconditionscript or carscript.
                var pcs = col.GetComponentInParent<partconditionscript>();
                if (pcs != null && _seenParts.Add(pcs.GetInstanceID()) && pcs.renderers != null)
                {
                    for (int p = 0; p < pcs.renderers.Count; p++)
                    {
                        if (pcs.renderers[p] is MeshRenderer pmr)
                            _mrBuf.Add(pmr);
                    }
                }

                var car = col.GetComponentInParent<carscript>();
                if (car != null && _seenCars.Add(car.GetInstanceID()))
                {
                    // Append all active MeshRenderers of the nearby car (body, doors, hood, roof, dashboard, wheels)
                    _carMrBuf.Clear();
                    car.GetComponentsInChildren(false, _carMrBuf);
                    for (int c = 0; c < _carMrBuf.Count; c++)
                        _mrBuf.Add(_carMrBuf[c]);
                }

                for (int r = 0; r < _mrBuf.Count; r++)
                {
                    var mr = _mrBuf[r];
                    if (mr == null || !mr.enabled) continue;
                    if (!_seenRenderers.Add(mr.GetInstanceID())) continue;
                    if (mr.GetComponent<mirrorscript>() != null) continue;
                    if (mr.GetComponent<newTerrainTileScript>() != null) continue;
                    if (mr.GetComponentInParent<PsychedelicInteractable>() != null) continue;

                    var mats = mr.sharedMaterials;
                    if (mats == null || mats.Length == 0) continue;

                    uint fallbackMask = 0u;
                    for (int m = 0; m < mats.Length && m < 32; m++)
                    {
                        var mat = mats[m];
                        if (!IsOpaqueSurfaceMaterial(mat)) continue;
                        if (mat.HasProperty("_DetailAlbedoMap"))
                        {
                            TrackMaterial(mat, now);
                        }
                        else
                        {
                            fallbackMask |= (1u << m);
                        }
                    }

                    // Custom opaque shader submeshes (e.g. Custom/reflectionShader on car body/barrels without _DetailAlbedoMap)
                    if (fallbackMask != 0u)
                    {
                        var entry = new FallbackEntry { LastSeen = now, SubmeshMask = fallbackMask };
                        if (_fallbackRenderers.ContainsKey(mr))
                            _fallbackRenderers[mr] = entry;
                        else if (_fallbackRenderers.Count < MaxFallbackRenderers)
                            _fallbackRenderers[mr] = entry;
                    }
                }
            }
        }

        private static bool IsOpaqueSurfaceMaterial(Material mat)
        {
            if (mat == null) return false;
            if (mat.renderQueue >= 2900) return false;
            if (string.Equals(mat.GetTag("RenderType", false), "Transparent", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        private static void TrackMaterial(Material mat, float now)
        {
            if (mat == null) return;
            if (_tracked.TryGetValue(mat, out var existing))
            {
                existing.LastSeenTime = now;
                return;
            }

            if (!IsOpaqueSurfaceMaterial(mat)) return;
            if (!mat.HasProperty("_DetailAlbedoMap")) return;

            bool hasMain = mat.HasProperty("_MainTex") && mat.mainTexture != null;
            bool canDriftMain = hasMain && mat.mainTexture.wrapMode == TextureWrapMode.Repeat;
            bool hasDetailMask = mat.HasProperty("_DetailMask");
            bool hasUvSec = mat.HasProperty("_UVSec");

            var st = new TrackedMatState
            {
                HadDetailKeyword = mat.IsKeywordEnabled("_DETAIL_MULX2"),
                OrigDetailAlbedo = mat.GetTexture("_DetailAlbedoMap"),
                OrigDetailNormal = mat.HasProperty("_DetailNormalMap") ? mat.GetTexture("_DetailNormalMap") : null,
                OrigDetailNormalScale = mat.HasProperty("_DetailNormalMapScale") ? mat.GetFloat("_DetailNormalMapScale") : 1f,
                OrigDetailScale = mat.GetTextureScale("_DetailAlbedoMap"),
                OrigDetailOffset = mat.GetTextureOffset("_DetailAlbedoMap"),
                OrigMainOffset = hasMain ? mat.GetTextureOffset("_MainTex") : Vector2.zero,
                CanDriftMainUv = canDriftMain,
                HasDetailMask = hasDetailMask,
                OrigDetailMask = hasDetailMask ? mat.GetTexture("_DetailMask") : null,
                HasUvSec = hasUvSec,
                OrigUvSec = hasUvSec ? mat.GetFloat("_UVSec") : 0f,
                LastSeenTime = now
            };
            _tracked[mat] = st;
        }

        private static void ApplyToTrackedMaterials(
            float now, float t, float strength, float flow,
            Vector2 detailScale, Vector2 detailOffset, float normalScale)
        {
            _removeBuf.Clear();

            float strFactor = Mathf.Clamp01(strength * 1.15f);
            float mainDriftAmp = Mathf.Clamp(flow * 0.009f * strFactor, 0f, 0.016f);
            Vector2 mainDrift = new Vector2(
                Mathf.Sin(t * 0.25f) * mainDriftAmp,
                Mathf.Cos(t * 0.21f) * mainDriftAmp);

            foreach (var kv in _tracked)
            {
                var mat = kv.Key;
                var st = kv.Value;
                if (mat == null)
                {
                    _removeBuf.Add(mat);
                    continue;
                }

                if (now - st.LastSeenTime > 1.8f)
                {
                    RestoreMaterial(mat, st);
                    _removeBuf.Add(mat);
                    continue;
                }

                mat.EnableKeyword("_DETAIL_MULX2");
                mat.SetTexture("_DetailAlbedoMap", _detailAlbedoTex);
                mat.SetTextureScale("_DetailAlbedoMap", detailScale);
                mat.SetTextureOffset("_DetailAlbedoMap", detailOffset);

                if (st.HasDetailMask)
                    mat.SetTexture("_DetailMask", null);
                if (st.HasUvSec)
                    mat.SetFloat("_UVSec", 0f);

                if (mat.HasProperty("_DetailNormalMap"))
                {
                    mat.SetTexture("_DetailNormalMap", _detailNormalTex);
                    mat.SetFloat("_DetailNormalMapScale", normalScale);
                }

                if (st.CanDriftMainUv && mainDriftAmp > 0.0005f)
                {
                    mat.SetTextureOffset("_MainTex", st.OrigMainOffset + mainDrift);
                }
            }

            for (int i = 0; i < _removeBuf.Count; i++)
                _tracked.Remove(_removeBuf[i]);
        }

        private static void UpdateSharedOverlayMaterials(Vector2 detailScale, Vector2 detailOffset, float normalScale)
        {
            if (_terrainOverlayMat != null)
            {
                if (_terrainOverlayMat.HasProperty("_MainTex"))
                {
                    _terrainOverlayMat.SetTexture("_MainTex", _overlayAlbedoTex);
                    _terrainOverlayMat.SetTextureScale("_MainTex", detailScale);
                    _terrainOverlayMat.SetTextureOffset("_MainTex", detailOffset);
                }
                if (_terrainOverlayMat.HasProperty("_BumpMap"))
                {
                    _terrainOverlayMat.SetTexture("_BumpMap", _detailNormalTex);
                    _terrainOverlayMat.SetTextureScale("_BumpMap", detailScale);
                    _terrainOverlayMat.SetTextureOffset("_BumpMap", detailOffset);
                }
                if (_terrainOverlayMat.HasProperty("_BumpScale"))
                    _terrainOverlayMat.SetFloat("_BumpScale", normalScale);
            }

            if (_objectOverlayMat != null)
            {
                if (_objectOverlayMat.HasProperty("_MainTex"))
                {
                    _objectOverlayMat.SetTexture("_MainTex", _overlayAlbedoTex);
                    _objectOverlayMat.SetTextureScale("_MainTex", detailScale);
                    _objectOverlayMat.SetTextureOffset("_MainTex", detailOffset);
                }
                if (_objectOverlayMat.HasProperty("_BumpMap"))
                {
                    _objectOverlayMat.SetTexture("_BumpMap", _detailNormalTex);
                    _objectOverlayMat.SetTextureScale("_BumpMap", detailScale);
                    _objectOverlayMat.SetTextureOffset("_BumpMap", detailOffset);
                }
                if (_objectOverlayMat.HasProperty("_BumpScale"))
                    _objectOverlayMat.SetFloat("_BumpScale", normalScale);
            }
        }

        private static void DrawTerrainFractals(Vector3 camPos, float tileBreath, Vector2 detailOffset)
        {
            if (_terrainOverlayMat == null || _overlayAlbedoTex == null || _terrainMpb == null) return;
            var mh = menuhandler.s;
            if (mh == null || mh.currentMainMap == null || mh.currentMainMap.terrainGen == null) return;

            float maxSqrDist = (ScanRadiusMeters + 12f) * (ScanRadiusMeters + 12f);
            var gens = mh.currentMainMap.terrainGen;

            for (int g = 0; g < gens.Count; g++)
            {
                var tg = gens[g];
                if (tg == null || tg.isDistantTerrain || tg.terrains == null || tg.terrains.Count == 0)
                    continue;

                float tileMeters = tg.tileSize > 1f ? tg.tileSize : 64f;
                // Match house/object ~1.25m world repeat size without an artificial low clamp so ground and buildings flow at identical world speed.
                float tiling = Mathf.Clamp((tileMeters / 1.25f) * tileBreath, 4f, 512f);
                var stVec = new Vector4(tiling, tiling, detailOffset.x, detailOffset.y);
                _terrainMpb.SetVector("_MainTex_ST", stVec);
                _terrainMpb.SetVector("_BumpMap_ST", stVec);

                foreach (var kv in tg.terrains)
                {
                    var tile = kv.Value;
                    if (tile == null || tile.mr == null || !tile.mr.enabled || tile.mf == null)
                        continue;

                    Mesh mesh = tile.mf.sharedMesh;
                    if (mesh == null) continue;

                    if (tile.mr.bounds.SqrDistance(camPos) > maxSqrDist)
                        continue;

                    Matrix4x4 lifted = Matrix4x4.Translate(new Vector3(0f, 0.03f, 0f)) * tile.mr.transform.localToWorldMatrix;
                    Graphics.DrawMesh(mesh, lifted, _terrainOverlayMat, tile.gameObject.layer, null, 0, _terrainMpb, ShadowCastingMode.Off, false);
                }
            }
        }

        private static void DrawFallbackObjectFractals(float now, Vector3 camPos)
        {
            if (_fallbackRenderers.Count == 0 || _objectOverlayMat == null || _overlayAlbedoTex == null)
                return;

            _removeFallbackBuf.Clear();
            foreach (var kv in _fallbackRenderers)
            {
                var mr = kv.Key;
                var entry = kv.Value;
                if (mr == null || !mr.enabled || (now - entry.LastSeen > 1.8f))
                {
                    _removeFallbackBuf.Add(mr);
                    continue;
                }

                var mf = mr.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null)
                {
                    _removeFallbackBuf.Add(mr);
                    continue;
                }

                Vector3 toCam = camPos - mr.bounds.center;
                float magSq = toCam.sqrMagnitude;
                Vector3 bias = magSq > 0.0001f ? (toCam / Mathf.Sqrt(magSq)) * 0.005f : Vector3.zero;
                Matrix4x4 biasedMatrix = Matrix4x4.Translate(bias) * mr.transform.localToWorldMatrix;
                Mesh mesh = mf.sharedMesh;
                int subCount = Mathf.Min(mesh.subMeshCount, 12);
                for (int sm = 0; sm < subCount; sm++)
                {
                    if ((entry.SubmeshMask & (1u << sm)) != 0u)
                        Graphics.DrawMesh(mesh, biasedMatrix, _objectOverlayMat, mr.gameObject.layer, null, sm, null, ShadowCastingMode.Off, false);
                }
            }

            for (int i = 0; i < _removeFallbackBuf.Count; i++)
                _fallbackRenderers.Remove(_removeFallbackBuf[i]);
        }

        public static void RestoreAll()
        {
            _workerRunning = false;
            _hasReadyFrame = false;
            _hasUploadedFirstFrame = false;
            _fallbackRenderers.Clear();
            if (_tracked.Count == 0) return;

            foreach (var kv in _tracked)
            {
                if (kv.Key != null)
                    RestoreMaterial(kv.Key, kv.Value);
            }
            _tracked.Clear();
        }

        private static void RestoreMaterial(Material mat, TrackedMatState st)
        {
            try
            {
                if (st.HadDetailKeyword) mat.EnableKeyword("_DETAIL_MULX2");
                else mat.DisableKeyword("_DETAIL_MULX2");

                mat.SetTexture("_DetailAlbedoMap", st.OrigDetailAlbedo);
                mat.SetTextureScale("_DetailAlbedoMap", st.OrigDetailScale);
                mat.SetTextureOffset("_DetailAlbedoMap", st.OrigDetailOffset);

                if (st.HasDetailMask)
                    mat.SetTexture("_DetailMask", st.OrigDetailMask);
                if (st.HasUvSec)
                    mat.SetFloat("_UVSec", st.OrigUvSec);

                if (mat.HasProperty("_DetailNormalMap"))
                {
                    mat.SetTexture("_DetailNormalMap", st.OrigDetailNormal);
                    mat.SetFloat("_DetailNormalMapScale", st.OrigDetailNormalScale);
                }

                if (st.CanDriftMainUv)
                    mat.SetTextureOffset("_MainTex", st.OrigMainOffset);
            }
            catch { }
        }

        public static void Shutdown()
        {
            RestoreAll();
            _disposed = true;
            try { _worker?.Join(250); } catch { }
            _worker = null;
            if (_detailAlbedoTex != null) { UnityEngine.Object.Destroy(_detailAlbedoTex); _detailAlbedoTex = null; }
            if (_detailNormalTex != null) { UnityEngine.Object.Destroy(_detailNormalTex); _detailNormalTex = null; }
            if (_overlayAlbedoTex != null) { UnityEngine.Object.Destroy(_overlayAlbedoTex); _overlayAlbedoTex = null; }
            if (_terrainOverlayMat != null) { UnityEngine.Object.Destroy(_terrainOverlayMat); _terrainOverlayMat = null; }
            if (_objectOverlayMat != null) { UnityEngine.Object.Destroy(_objectOverlayMat); _objectOverlayMat = null; }
        }
    }
}
