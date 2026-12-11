using System;
using System.Runtime.CompilerServices;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using TLDRevamp.Multiplayer;
using UnityEngine;

namespace TLDPsychedelics
{
    [BepInPlugin(Guid, ModName, Version)]
    [BepInDependency("tldrevamp.core", BepInDependency.DependencyFlags.SoftDependency)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Guid = "tldpsychedelics.realism";
        public const string ModName = "TLD Psychedelics (LSD & Cannabis Realism)";
        public const string Version = "4.0.1";

        internal static ManualLogSource Log;
        internal static bool RevampPresent;
        internal static bool RevampRegistered;
        internal static readonly PharmacologyState Pharmacology = new PharmacologyState();

        // Configuration
        internal static ConfigEntry<KeyboardShortcut> PanelKey;
        internal static ConfigEntry<bool> VisualEffectsEnabled;
        internal static ConfigEntry<bool> SurfaceFlowEnabled;
        internal static ConfigEntry<bool> FractalRecursionEnabled;
        internal static ConfigEntry<bool> TrailsEnabled;
        internal static ConfigEntry<bool> GeometryOevEnabled;
        internal static ConfigEntry<bool> VisionBreakthroughEnabled;
        internal static ConfigEntry<bool> FixationAmplifyEnabled;
        internal static ConfigEntry<bool> SynesthesiaEnabled;
        internal static ConfigEntry<bool> VocalReactionsEnabled;
        internal static ConfigEntry<bool> StimulantSpeedBoostEnabled;
        internal static ConfigEntry<bool> PhaseToastsEnabled;
        internal static ConfigEntry<float> VisualIntensity;
        internal static ConfigEntry<bool> AudioEffectsEnabled;
        internal static ConfigEntry<float> AudioIntensity;
        internal static ConfigEntry<float> TripTimeScale;
        internal static ConfigEntry<bool> LootEnabled;
        internal static ConfigEntry<float> LootRarityMult;

        private Harmony _harmony;

        private void Awake()
        {
            Log = Logger;
            BindConfig();
            PsychedelicItemRegistry.Init();
            PsychedelicAudio.Init();

            _harmony = new Harmony(Guid);
            PatchSafe(typeof(PsychedelicNativePrefabs.ItemDatabaseRegisterPatch), "ItemDatabaseRegisterPatch");
            PatchSafe(typeof(PsychedelicItemController.NativeUseHeldItemPatch), "NativeUseHeldItemPatch");
            PatchSafe(typeof(PsychedelicLootSpawner.PoiLootSpawnPatch), "PoiLootSpawnPatch");
            PatchSafe(typeof(PsychedelicLootSpawner.BoxLootSpawnPatch), "BoxLootSpawnPatch");
            PatchSafe(typeof(PsychedelicVisuals.FovBreathingPatch), "FovBreathingPatch");
            PatchSafe(typeof(PsychedelicVisuals.SkyVibrancyPatch), "SkyVibrancyPatch");
            PatchSafe(typeof(PsychedelicUI.CursorUnlockPatch), "CursorUnlockPatch");
            PatchSafe(typeof(PsychedelicUI.BlockInputPatch), "BlockInputPatch");
            PatchSafe(typeof(PsychedelicUI.BlockMenuPatch), "BlockMenuPatch");
            PatchSafe(typeof(PsychedelicUI.EscapeClosePatch), "EscapeClosePatch");

            RevampPresent = AccessTools.TypeByName("TLDRevamp.Multiplayer.MpApi") != null;
            if (RevampPresent) TryRegisterRevamp();

            var runnerGo = new GameObject("TLDPsychedelicsRunner")
            {
                hideFlags = HideFlags.HideAndDontSave
            };
            DontDestroyOnLoad(runnerGo);
            runnerGo.AddComponent<PsychedelicRunner>();

            Log.LogInfo($"{ModName} {Version} initialized (RevaMP: {(RevampRegistered ? "linked" : (RevampPresent ? "detected" : "none"))}).");
        }

        private void BindConfig()
        {
            PanelKey = Config.Bind("General", "PanelKey", new KeyboardShortcut(KeyCode.F7), "Key to open/close settings & status panel.");
            VisualEffectsEnabled = Config.Bind("Visuals", "Enabled", true, "Enable realistic LSD, Shrooms, Cannabis, Stimulant & N2O visual effects.");
            SurfaceFlowEnabled = Config.Bind("Visuals", "SurfaceFlow", true, "Enable vortex texture twisting, melting, and breathing.");
            FractalRecursionEnabled = Config.Bind("Visuals", "FractalRecursion", true, "Enable recursive Droste/kaleidoscopic fractal feedback on world textures.");
            TrailsEnabled = Config.Bind("Visuals", "Trails", true, "Enable visual trails / tracers.");
            GeometryOevEnabled = Config.Bind("Visuals", "GeometryOEV", true, "Enable 3-layer mathematical fractals (Julia Set, Log-Polar Tunnel, Voronoi).");
            VisionBreakthroughEnabled = Config.Bind("Visuals", "VisionBreakthrough", true, "At extreme doses or N2O+psychedelic, normal vision fades into pure swirling fractals.");
            FixationAmplifyEnabled = Config.Bind("Visuals", "FixationAmplify", true, "Staring steadily deepens texture twisting & fractal patterns.");
            SynesthesiaEnabled = Config.Bind("Visuals", "AudioSynesthesia", true, "Music/radio/thunder pulses colors, vortices, and fractals.");
            VocalReactionsEnabled = Config.Bind("Audio", "VocalReactions", true, "Play and broadcast 3D gasps/laughs/sniffs heard by sober players nearby.");
            StimulantSpeedBoostEnabled = Config.Bind("Gameplay", "StimulantSpeedBoost", true, "Stimulants increase walk/run speed; heavy indica slightly slows movement.");
            PhaseToastsEnabled = Config.Bind("General", "PhaseToasts", true, "Show subtle atmospheric phase-transition hints.");
            VisualIntensity = Config.Bind("Visuals", "Intensity", 1.0f, new ConfigDescription("Global visual intensity multiplier.", new AcceptableValueRange<float>(0.25f, 2.0f)));

            AudioEffectsEnabled = Config.Bind("Audio", "Enabled", true, "Enable realistic audio DSP (reverb, flanger, N2O wah-wah, heartbeat, high-pass/low-pass).");
            AudioIntensity = Config.Bind("Audio", "Intensity", 1.0f, new ConfigDescription("Global audio distortion intensity.", new AcceptableValueRange<float>(0.0f, 2.0f)));

            TripTimeScale = Config.Bind("Pharmacology", "TripTimeScale", 1.0f, new ConfigDescription("Time scale for trip curves.", new AcceptableValueRange<float>(0.25f, 3.0f)));

            LootEnabled = Config.Bind("Loot", "Enabled", true, "Spawn rare stashes in POIs/buildings.");
            LootRarityMult = Config.Bind("Loot", "RarityMultiplier", 1.0f, new ConfigDescription("Spawn frequency multiplier (1.0x ~18% of buildings).", new AcceptableValueRange<float>(0.2f, 3.0f)));
        }

        private void PatchSafe(Type patchType, string name)
        {
            try
            {
                _harmony.CreateClassProcessor(patchType).Patch();
            }
            catch (Exception ex)
            {
                Log.LogError($"Failed to apply Harmony patch {name}: {ex}");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private void TryRegisterRevamp()
        {
            try
            {
                var mod = MpApi.RegisterMod(Guid, ModName, Version, typeof(Plugin).Assembly);
                PsychedelicMpBridge.Register(mod);
                RevampRegistered = true;
            }
            catch (Exception ex)
            {
                Log.LogWarning("TLD-RevaMP registration skipped: " + ex.Message);
            }
        }
    }

    internal sealed class PsychedelicRunner : MonoBehaviour
    {
        private void Start()
        {
            PsychedelicAudio.EnsureSources(transform);
        }

        private void Update()
        {
            if (Plugin.PanelKey != null && Plugin.PanelKey.Value.IsDown())
                PsychedelicUI.Toggle();

            float dt = Time.deltaTime;
            var player = mainscript.s != null ? mainscript.s.player : null;

            float fixation = PsychedelicVisuals.UpdateFixation(player, dt, Plugin.FixationAmplifyEnabled.Value);
            float audioPulse = PsychedelicAudio.SampleAudioSynesthesia(dt, Plugin.SynesthesiaEnabled.Value);

            var state = Plugin.Pharmacology.Step(dt, Plugin.TripTimeScale.Value, fixation, audioPulse);

            PsychedelicVisuals.UpdateVisuals(player, state, dt);
            PsychedelicAudio.UpdateAudioDsp(player, state, PsychedelicVisuals.VisualTime, dt);
            PsychedelicItemController.UpdateVocalReactions(player, state, dt);
            PsychedelicItemController.CheckPhaseToasts(state);
        }

        private void OnGUI()
        {
            PsychedelicUI.OnGuiDraw();
        }
    }
}
