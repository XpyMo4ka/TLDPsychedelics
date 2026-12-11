using System;
using HarmonyLib;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Minimal diegetic toast feedback + clean F7 settings/status panel.
    internal static class PsychedelicUI
    {
        public static bool IsOpen { get; private set; }

        private static Rect _winRect = new Rect(40f, 30f, 445f, 675f);
        private static string _toastText = "";
        private static float _toastUntil;
        private static bool _showTestSpawn;
        private static int _spawnStrain; // 0=Hybrid, 1=Sativa, 2=Indica

        private static GUIStyle _winStyle;
        private static GUIStyle _headerStyle;
        private static GUIStyle _labelStyle;
        private static GUIStyle _toastStyle;
        private static Texture2D _bgTex;
        private static Texture2D _toastBgTex;

        public static void ShowToast(string message, float duration = 3.8f)
        {
            if (string.IsNullOrEmpty(message)) return;
            _toastText = message;
            _toastUntil = Time.unscaledTime + duration;
        }

        public static void Toggle()
        {
            IsOpen = !IsOpen;
            if (mainscript.s != null)
                mainscript.s.SetCursorVisible(IsOpen);
        }

        public static void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (mainscript.s != null)
                mainscript.s.SetCursorVisible(false);
        }

        public static void OnGuiDraw()
        {
            EnsureStyles();

            if (!string.IsNullOrEmpty(_toastText) && Time.unscaledTime < _toastUntil)
            {
                float rem = _toastUntil - Time.unscaledTime;
                float alpha = rem < 0.7f ? Mathf.Clamp01(rem / 0.7f) : 1f;
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                float w = Mathf.Min(Screen.width - 60f, Mathf.Max(290f, _toastText.Length * 8.2f + 36f));
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height - 96f, w, 34f);
                GUI.Box(r, _toastText, _toastStyle);
                GUI.color = prev;
            }

            if (!IsOpen) return;
            _winRect = GUI.Window(98420, _winRect, DrawWindow, "TLD Psychedelics v4.0 (3D Surface Fractals)", _winStyle);
            _winRect.x = Mathf.Clamp(_winRect.x, 8f, Mathf.Max(8f, Screen.width - _winRect.width - 8f));
            _winRect.y = Mathf.Clamp(_winRect.y, 8f, Mathf.Max(8f, Screen.height - _winRect.height - 8f));
        }

        private static void DrawWindow(int id)
        {
            var s = PsychedelicVisuals.RawState;
            GUILayout.Space(6f);

            GUILayout.Label("Current State:", _headerStyle);
            GUILayout.Label($"  LSD: {PhaseLabel(s.Phase)} {s.LsdIntensity * 100f:0}% (~{Plugin.Pharmacology.TotalActiveUg:0} ug) | Shrooms: {s.ShroomsIntensity * 100f:0}% (~{Plugin.Pharmacology.TotalActiveShroomGrams:0.0} g)", _labelStyle);
            GUILayout.Label($"  THC: {s.SmokedThcIntensity * 100f:0}% [{s.ActiveStrain}] | Edible: {s.EdibleIntensity * 100f:0}% | N2O: {s.NitrousIntensity * 100f:0}%", _labelStyle);
            GUILayout.Label($"  Stimulants: {s.StimulantIntensity * 100f:0}% ({s.DominantStimulant}) | Overload: {s.StimOverload * 100f:0}%", _labelStyle);
            GUILayout.Label($"  Synergy: {s.Synergy * 100f:0}% | CEV Breakthrough: {s.VisionLoss * 100f:0}% | 3D Surfaces (25m): {WorldSurfaceFractalizer.ActiveMaterialCount}", _labelStyle);
            GUILayout.Label($"  Move Speed: {s.MoveSpeedMult * 100f:0}% | Fixation: +{s.FixationBoost * 45f:0}% | Synesthesia: {s.SynesthesiaPulse * 100f:0}%", _labelStyle);

            GUILayout.Space(6f);
            GUILayout.Label("Visual Effects:", _headerStyle);
            Plugin.VisualEffectsEnabled.Value = GUILayout.Toggle(Plugin.VisualEffectsEnabled.Value, " Enable visuals");
            Plugin.SurfaceFlowEnabled.Value = GUILayout.Toggle(Plugin.SurfaceFlowEnabled.Value, " 3D fractals & relief on world surface textures (25m) + gentle breathing");
            Plugin.TrailsEnabled.Value = GUILayout.Toggle(Plugin.TrailsEnabled.Value, " Clean subtle tracers (Trails)");
            Plugin.VisionBreakthroughEnabled.Value = GUILayout.Toggle(Plugin.VisionBreakthroughEnabled.Value, " Fullscreen 960x540 CEV fractals on breakthrough (300+ ug / N2O)");
            Plugin.FixationAmplifyEnabled.Value = GUILayout.Toggle(Plugin.FixationAmplifyEnabled.Value, " Gaze fixation amplification");
            Plugin.SynesthesiaEnabled.Value = GUILayout.Toggle(Plugin.SynesthesiaEnabled.Value, " Audio synesthesia from music & thunder");

            GUILayout.Label($"  Visual intensity: {Plugin.VisualIntensity.Value:0.00}x", _labelStyle);
            Plugin.VisualIntensity.Value = GUILayout.HorizontalSlider(Plugin.VisualIntensity.Value, 0.25f, 2.0f);

            GUILayout.Space(4f);
            GUILayout.Label("Audio, Gameplay & Time:", _headerStyle);
            Plugin.AudioEffectsEnabled.Value = GUILayout.Toggle(Plugin.AudioEffectsEnabled.Value, " Audio DSP (reverb, flanger, N2O wah-wah, heartbeat)");
            Plugin.VocalReactionsEnabled.Value = GUILayout.Toggle(Plugin.VocalReactionsEnabled.Value, " 3D vocal reactions (sighs/laughs/sniffs audible to sober peers)");
            Plugin.StimulantSpeedBoostEnabled.Value = GUILayout.Toggle(Plugin.StimulantSpeedBoostEnabled.Value, " Stimulant speed boost");
            Plugin.PhaseToastsEnabled.Value = GUILayout.Toggle(Plugin.PhaseToastsEnabled.Value, " Atmospheric phase transition hints");

            GUILayout.Label($"  Audio DSP intensity: {Plugin.AudioIntensity.Value:0.00}x  |  Trip time scale: {Plugin.TripTimeScale.Value:0.00}x", _labelStyle);
            GUILayout.BeginHorizontal();
            Plugin.AudioIntensity.Value = GUILayout.HorizontalSlider(Plugin.AudioIntensity.Value, 0.0f, 2.0f);
            Plugin.TripTimeScale.Value = GUILayout.HorizontalSlider(Plugin.TripTimeScale.Value, 0.25f, 3.0f);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            Plugin.LootEnabled.Value = GUILayout.Toggle(Plugin.LootEnabled.Value, $" Spawn stashes in buildings ({Mathf.Clamp(22f * Plugin.LootRarityMult.Value, 0f, 78f):0}%) & crates ({Mathf.Clamp(6.5f * Plugin.LootRarityMult.Value, 0f, 24f):0.0}%) [{Plugin.LootRarityMult.Value:0.00}x]");
            Plugin.LootRarityMult.Value = GUILayout.HorizontalSlider(Plugin.LootRarityMult.Value, 0.2f, 3.0f);

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sober Up (Reset)", GUILayout.Height(25f)))
            {
                Plugin.Pharmacology.Reset();
                PsychedelicAudio.DisableFilters();
                WorldSurfaceFractalizer.RestoreAll();
                ShowToast("Effects reset");
            }
            if (GUILayout.Button(_showTestSpawn ? "Hide Test Spawn" : "Test Spawn (12 items)", GUILayout.Height(25f)))
                _showTestSpawn = !_showTestSpawn;
            GUILayout.EndHorizontal();

            if (_showTestSpawn)
            {
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Strain: {PsychedelicItemRegistry.StrainLabel(_spawnStrain)}", _labelStyle, GUILayout.Width(105f));
                if (GUILayout.Button("Hybrid")) _spawnStrain = 0;
                if (GUILayout.Button("Sativa")) _spawnStrain = 1;
                if (GUILayout.Button("Indica")) _spawnStrain = 2;
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("LSD Tab")) SpawnInFront("lsd_tab", 0);
                if (GUILayout.Button("LSD Vial")) SpawnInFront("lsd_vial", 0);
                if (GUILayout.Button("Shrooms")) SpawnInFront("shrooms", 0);
                if (GUILayout.Button("N2O")) SpawnInFront("nitrous", 0);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Weed Bud")) SpawnInFront("weed_bud", _spawnStrain);
                if (GUILayout.Button("Joint")) SpawnInFront("weed_joint", _spawnStrain);
                if (GUILayout.Button("Pipe")) SpawnInFront("weed_pipe", _spawnStrain);
                if (GUILayout.Button("Bong")) SpawnInFront("weed_bong", _spawnStrain);
                GUILayout.EndHorizontal();

                GUILayout.BeginHorizontal();
                if (GUILayout.Button("Edible")) SpawnInFront("weed_edible", 0);
                if (GUILayout.Button("Cocaine")) SpawnInFront("cocaine", 0);
                if (GUILayout.Button("Speed")) SpawnInFront("amphetamine", 0);
                if (GUILayout.Button("Crystal")) SpawnInFront("meth_pipe", 0);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6f);
            if (GUILayout.Button("Close [F7 / Esc]", GUILayout.Height(24f)))
                Close();

            GUI.DragWindow(new Rect(0f, 0f, 10000f, 24f));
        }

        private static void SpawnInFront(string id, int variant)
        {
            if (mainscript.s == null || mainscript.s.player == null) return;
            var cam = mainscript.s.player.Cam != null ? mainscript.s.player.Cam : mainscript.s.player.mainCam;
            if (cam == null) return;
            var def = PsychedelicItemRegistry.Get(id);
            if (def == null) return;

            Vector3 pos = cam.transform.position + cam.transform.forward * 0.75f + Vector3.up * 0.05f;
            var spawned = PsychedelicItemController.SpawnWorldItem(def, pos, Quaternion.identity, (uint)Environment.TickCount, variant);
            if (spawned != null)
                ShowToast($"Spawned: {def.DisplayName}");
        }

        private static string PhaseLabel(LsdPhase phase)
        {
            switch (phase)
            {
                case LsdPhase.Onset: return "Onset";
                case LsdPhase.ComeUp: return "Come-Up";
                case LsdPhase.Peak: return "Peak";
                case LsdPhase.Plateau: return "Plateau";
                case LsdPhase.Comedown: return "Comedown";
                case LsdPhase.Afterglow: return "Afterglow";
                default: return "Sober";
            }
        }

        private static void EnsureStyles()
        {
            if (_winStyle != null) return;

            _bgTex = MakeSolidTex(new Color(0.08f, 0.08f, 0.11f, 0.93f));
            _toastBgTex = MakeSolidTex(new Color(0.06f, 0.06f, 0.09f, 0.84f));

            _winStyle = new GUIStyle(GUI.skin.window);
            _winStyle.normal.background = _bgTex;
            _winStyle.onNormal.background = _bgTex;
            _winStyle.normal.textColor = new Color(0.92f, 0.88f, 1.0f);
            _winStyle.fontStyle = FontStyle.Bold;

            _headerStyle = new GUIStyle(GUI.skin.label)
            {
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.76f, 0.92f, 0.74f) }
            };

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                normal = { textColor = new Color(0.90f, 0.90f, 0.92f) }
            };

            _toastStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                normal = { background = _toastBgTex, textColor = new Color(0.96f, 0.94f, 0.88f) }
            };
        }

        private static Texture2D MakeSolidTex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        [HarmonyPatch(typeof(mainscript), nameof(mainscript.SetCursorVisible))]
        internal static class CursorUnlockPatch
        {
            [HarmonyPrefix]
            private static void Prefix(ref bool _state)
            {
                if (IsOpen) _state = true;
            }
        }

        [HarmonyPatch(typeof(mainscript), nameof(mainscript.SomeInputSelected))]
        internal static class BlockInputPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ref bool __result)
            {
                if (IsOpen) __result = true;
            }
        }

        [HarmonyPatch(typeof(mainscript), nameof(mainscript.SomeMenuOpen))]
        internal static class BlockMenuPatch
        {
            [HarmonyPostfix]
            private static void Postfix(ref bool __result)
            {
                if (IsOpen) __result = true;
            }
        }

        [HarmonyPatch(typeof(mainscript), nameof(mainscript.PressedEscape))]
        internal static class EscapeClosePatch
        {
            [HarmonyPrefix]
            private static bool Prefix(bool _mainMenu)
            {
                if (_mainMenu || !IsOpen) return true;
                Close();
                return false;
            }
        }
    }
}
