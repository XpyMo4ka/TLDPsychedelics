using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Hooks native TLD held-item usage (fpscontroller.usePickedUpStuff) for all 12 items,
    /// handles ghost-hand-safe consumption, phase/synergy toasts, and 3D spatial reactions heard by sober players.
    internal static class PsychedelicItemController
    {
        private static readonly FieldInfo SmokeChargedField = AccessTools.Field(typeof(fpscontroller), "smokeCharged");
        private static readonly Collider[] _overlapBuf = new Collider[32];
        private static float _lastUseTime;
        private static float _lastBongRipTime = -99f;
        private static int _consecutiveBongRips;

        private static LsdPhase _lastToastedPhase = LsdPhase.Sober;
        private static bool _toastedSynergy;
        private static bool _toastedEdible;
        private static bool _toastedBreakthrough;
        private static bool _toastedSoulBomb;
        private static bool _toastedOverload;
        private static float _lastPhaseToastTime = -99f;

        private static float _nextVocalReactionTimer = 8f;
        private static int _vocalToggle;

        public static PsychedelicInteractable SpawnWorldItem(
            PsychedelicItemDef def,
            Vector3 pos,
            Quaternion rot,
            uint rngSeed,
            int forcedVariant = -1,
            bool freezeKinematic = false,
            bool registerToSave = true)
        {
            var go = PsychedelicNativePrefabs.SpawnNativeItem(def, pos, rot);
            if (go == null) return null;

            var item = go.GetComponent<PsychedelicInteractable>();
            if (item == null) return null;

            item.Def = def;
            item.DefId = def.Id;
            item.Variant = forcedVariant >= 0 ? (forcedVariant % 3) : (int)((rngSeed >> 12) % 3u);

            if (def.Kind == PsychedelicItemKind.WeedBong)
                item.Charges = (rngSeed % 10u) < 3u ? 3 : 0;
            else if (def.Kind == PsychedelicItemKind.WeedPipe)
                item.Charges = (rngSeed % 10u) < 3u ? 2 : 0;
            else if (def.MaxRandomCharges > def.MinRandomCharges)
                item.Charges = def.MinRandomCharges + (int)(rngSeed % (uint)(def.MaxRandomCharges - def.MinRandomCharges + 1));
            else
                item.Charges = def.DefaultCharges;

            item.EnsureInitialized();
            item.RefreshDynamicVisuals();

            if (freezeKinematic)
            {
                var rb = go.GetComponent<Rigidbody>();
                if (rb != null) rb.isKinematic = true;
            }

            if (registerToSave)
            {
                var ts = go.GetComponent<tosaveitemscript>();
                if (ts != null && !ts.started)
                    ts.FStart();
            }

            PsychedelicMpBridge.SaveItemState(item);
            return item;
        }

        [HarmonyPatch(typeof(fpscontroller), nameof(fpscontroller.usePickedUpStuff))]
        internal static class NativeUseHeldItemPatch
        {
            [HarmonyPostfix]
            private static void Postfix(fpscontroller __instance, pickupable pP, bool hand)
            {
                try
                {
                    if (pP == null || PsychedelicUI.IsOpen) return;
                    var item = pP.GetComponent<PsychedelicInteractable>();
                    if (item == null) return;
                    item.EnsureInitialized();
                    if (item.Def == null) return;

                    var cam = __instance.Cam != null ? __instance.Cam : __instance.mainCam;
                    if (cam == null) return;

                    __instance.noLMBUse = true;
                    __instance.BLMB = true;
                    __instance.LMB = BuildActionPrompt(item);

                    bool lmbDown = __instance.input != null ? __instance.input.lmbDown : Input.GetMouseButtonDown(0);
                    bool rmbDown = __instance.input != null ? __instance.input.rmbDown : Input.GetMouseButtonDown(1);
                    bool useDown = __instance.input != null ? __instance.input.useDown : Input.GetKeyDown(KeyCode.E);

                    if (Time.unscaledTime - _lastUseTime < 0.35f) return;

                    if (lmbDown)
                    {
                        _lastUseTime = Time.unscaledTime;
                        HandlePrimaryAction(item, __instance, cam);
                    }
                    else if ((hand && rmbDown) || useDown || Input.GetKeyDown(KeyCode.U))
                    {
                        _lastUseTime = Time.unscaledTime;
                        HandleSecondaryAction(item, __instance, cam);
                    }
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError("NativeUseHeldItemPatch error: " + ex);
                }
            }
        }

        private static string BuildActionPrompt(PsychedelicInteractable item)
        {
            string strain = PsychedelicItemRegistry.StrainLabel(item.Variant);
            switch (item.Def.Kind)
            {
                case PsychedelicItemKind.LsdTab:
                    return item.Charges > 1
                        ? $"Place blotter tab under tongue ({item.Charges} left)"
                        : "Place LSD tab under tongue";
                case PsychedelicItemKind.LsdVial:
                    return $"Drop liquid LSD under tongue ({item.Charges} drops left)";
                case PsychedelicItemKind.WeedJoint:
                    return $"Take a puff [{strain}] ({item.Charges} puffs)";
                case PsychedelicItemKind.WeedPipe:
                    return item.Charges > 0
                        ? $"Smoke pipe [{strain}] ({item.Charges} hits) | [E/RMB] Pack"
                        : "Pipe is empty — [E/RMB] Pack bud";
                case PsychedelicItemKind.WeedBong:
                    return item.Charges > 0
                        ? $"Hit bong [{strain}] ({item.Charges} hits) | [E/RMB] Pack"
                        : "Bong is empty — [E/RMB] Pack bud";
                case PsychedelicItemKind.WeedBud:
                    return $"Bud [{strain}]: [LMB] Pack into bong/pipe | [E/RMB] Roll joint";
                case PsychedelicItemKind.WeedEdible:
                    return item.Charges > 1
                        ? "Bite cannabis brownie (2/2)"
                        : "Finish cannabis brownie (1/2)";
                case PsychedelicItemKind.Shrooms:
                    return $"Eat psilocybin mushrooms — 2g ({item.Charges} doses left)";
                case PsychedelicItemKind.Cocaine:
                    return $"Snort cocaine line ({item.Charges} left)";
                case PsychedelicItemKind.Amphetamine:
                    return $"Take amphetamine tablet ({item.Charges} left)";
                case PsychedelicItemKind.MethPipe:
                    return $"Vaporize crystal ({item.Charges} hits left)";
                case PsychedelicItemKind.Nitrous:
                    return $"Inhale N2O from balloon ({item.Charges} left)";
                default:
                    return item.Def.PrimaryActionLabel;
            }
        }

        private static void HandlePrimaryAction(PsychedelicInteractable item, fpscontroller player, Camera cam)
        {
            var strain = (CannabisStrain)Mathf.Clamp(item.Variant, 0, 2);
            Vector3 fxPos = cam.transform.position;

            switch (item.Def.Kind)
            {
                case PsychedelicItemKind.LsdTab:
                {
                    float effUg = Plugin.Pharmacology.IngestLsd(100f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxBlotter);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxBlotter, fxPos);
                    item.Charges--;
                    PsychedelicUI.ShowToast(effUg < 85f
                        ? $"LSD-25 tab under tongue (~{Mathf.RoundToInt(effUg)} ug — tolerance)"
                        : "LSD-25 tab under tongue (100 ug)... effects coming soon");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.LsdVial:
                {
                    float effUg = Plugin.Pharmacology.IngestLsd(100f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxDropper);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxDropper, fxPos);
                    item.Charges--;
                    PsychedelicUI.ShowToast(effUg < 85f
                        ? $"Liquid LSD drop under tongue (~{Mathf.RoundToInt(effUg)} ug, {item.Charges} left)"
                        : $"Liquid LSD drop (100 ug) under tongue ({item.Charges} left)");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.Shrooms:
                {
                    float effG = Plugin.Pharmacology.IngestShrooms(2.0f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxShroomChew);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxShroomChew, fxPos);
                    item.Charges--;
                    PsychedelicUI.ShowToast(effG < 1.6f
                        ? $"Ate 2g mushrooms (~{effG:0.0}g effective — cross-tolerance)"
                        : "Ate 2g psilocybin mushrooms — organic visuals incoming");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.WeedJoint:
                {
                    Plugin.Pharmacology.InhaleCannabis(0.24f, isBong: false, strain: strain);
                    TriggerExhaleSmoke(player, 0.85f);
                    PsychedelicAudio.PlayLocalFx(item.IsLit ? PsychedelicAudio.FxJointPuff : PsychedelicAudio.FxJointLight);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxJointPuff, fxPos);
                    item.FlashJointEmber(2.4f);
                    item.Charges--;
                    if (item.Charges <= 0)
                        PsychedelicUI.ShowToast($"Joint [{PsychedelicItemRegistry.StrainLabel(item.Variant)}] smoked down to the filter");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.WeedPipe:
                {
                    if (item.Charges <= 0)
                    {
                        PsychedelicUI.ShowToast("Pipe is empty — press [E] or [RMB] with a bud nearby or in inventory");
                        return;
                    }
                    Plugin.Pharmacology.InhaleCannabis(0.38f, isBong: false, strain: strain);
                    TriggerExhaleSmoke(player, 1.05f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxPipeHit);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxPipeHit, fxPos);
                    item.Charges--;
                    item.RefreshDynamicVisuals();
                    PsychedelicMpBridge.SaveItemState(item);
                    PsychedelicUI.ShowToast(item.Charges > 0
                        ? $"Glass pipe hit [{PsychedelicItemRegistry.StrainLabel(item.Variant)}] ({item.Charges} left)"
                        : "Pipe bowl burned through");
                    break;
                }

                case PsychedelicItemKind.WeedBong:
                {
                    if (item.Charges <= 0)
                    {
                        PsychedelicUI.ShowToast("Bowl is empty — press [E] or [RMB] with a bud nearby or in inventory");
                        return;
                    }
                    Plugin.Pharmacology.InhaleCannabis(0.56f, isBong: true, strain: strain);
                    TriggerExhaleSmoke(player, 1.48f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxBongRip);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxBongRip, fxPos);

                    if (Time.unscaledTime - _lastBongRipTime < 9f)
                        _consecutiveBongRips++;
                    else
                        _consecutiveBongRips = 1;
                    _lastBongRipTime = Time.unscaledTime;

                    if (_consecutiveBongRips >= 2)
                    {
                        PsychedelicAudio.PlayDelayedCough(1.85f);
                        _consecutiveBongRips = 0;
                    }

                    item.Charges--;
                    item.RefreshDynamicVisuals();
                    PsychedelicMpBridge.SaveItemState(item);
                    PsychedelicUI.ShowToast(item.Charges > 0
                        ? $"Heavy bong rip [{PsychedelicItemRegistry.StrainLabel(item.Variant)}] ({item.Charges} left)"
                        : "Bong bowl burned through");
                    break;
                }

                case PsychedelicItemKind.WeedEdible:
                {
                    Plugin.Pharmacology.IngestEdible(0.85f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxEdible);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxEdible, fxPos);
                    item.Charges--;
                    PsychedelicUI.ShowToast(item.Charges > 0
                        ? "Ate half a cannabis brownie (11-OH-THC kicks in over ~2 min)"
                        : "Finished the cannabis brownie — deep wave ahead");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.Cocaine:
                {
                    Plugin.Pharmacology.IngestStimulant(0.68f, StimulantKind.Cocaine);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxSnort);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxSnort, fxPos);
                    item.Charges--;
                    PsychedelicUI.ShowToast("Cocaine line — instant surge of sharpness and speed");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.Amphetamine:
                {
                    Plugin.Pharmacology.IngestStimulant(0.75f, StimulantKind.Amphetamine);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxPillSwallow);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxPillSwallow, fxPos);
                    item.Charges--;
                    PsychedelicUI.ShowToast("Amphetamine tablet — steady long-lasting stimulation (~13 min)");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.MethPipe:
                {
                    Plugin.Pharmacology.IngestStimulant(0.95f, StimulantKind.Meth);
                    TriggerExhaleSmoke(player, 1.10f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxMethTorch);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxMethTorch, fxPos);
                    item.FlashMethTorch(1.4f);
                    item.Charges--;
                    PsychedelicUI.ShowToast("Crystal vaporized — electric hyperfocus and high-speed rush");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.Nitrous:
                {
                    Plugin.Pharmacology.InhaleNitrous(1.0f);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxNitrousHiss);
                    PsychedelicMpBridge.BroadcastFx(PsychedelicAudio.FxNitrousHiss, fxPos);
                    item.Charges--;
                    PsychedelicUI.ShowToast("N2O inhale — metallic wah-wah-wah and cosmic breakthrough!");
                    FinishOrUpdateItem(item, player);
                    break;
                }

                case PsychedelicItemKind.WeedBud:
                {
                    var device = FindLookedSmokingDevice(cam);
                    if (device != null)
                    {
                        int cap = device.Def.Kind == PsychedelicItemKind.WeedBong ? 3 : 2;
                        device.Charges = cap;
                        device.Variant = item.Variant;
                        device.RefreshDynamicVisuals();
                        PsychedelicMpBridge.SaveItemState(device);
                        PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxRollOrPack);
                        PsychedelicUI.ShowToast($"Packed bud [{PsychedelicItemRegistry.StrainLabel(item.Variant)}] into {(device.Def.Kind == PsychedelicItemKind.WeedBong ? "bong" : "pipe")} ({cap} hits)");
                        item.Charges = 0;
                        FinishOrUpdateItem(item, player);
                    }
                    else
                    {
                        PsychedelicUI.ShowToast("Aim at a bong/pipe to pack it, or press [E / RMB] to roll a joint");
                    }
                    break;
                }
            }
        }

        private static void HandleSecondaryAction(PsychedelicInteractable item, fpscontroller player, Camera cam)
        {
            if (item.Def.Kind == PsychedelicItemKind.WeedBud)
            {
                var jointDef = PsychedelicItemRegistry.Get("weed_joint");
                if (jointDef == null) return;

                Vector3 spawnPos = cam.transform.position + cam.transform.forward * 0.45f - cam.transform.up * 0.12f;
                int budVariant = item.Variant;
                item.Charges = 0;
                FinishOrUpdateItem(item, player);

                var joint = SpawnWorldItem(jointDef, spawnPos, cam.transform.rotation, (uint)Environment.TickCount, forcedVariant: budVariant);
                if (joint != null)
                {
                    joint.Charges = 5;
                    joint.RefreshDynamicVisuals();
                    PsychedelicMpBridge.SaveItemState(joint);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxRollOrPack);
                    PsychedelicUI.ShowToast($"Rolled a joint [{PsychedelicItemRegistry.StrainLabel(budVariant)}]!");
                }
            }
            else if (item.Def.Kind == PsychedelicItemKind.WeedBong || item.Def.Kind == PsychedelicItemKind.WeedPipe)
            {
                int cap = item.Def.Kind == PsychedelicItemKind.WeedBong ? 3 : 2;
                if (item.Charges >= cap)
                {
                    PsychedelicUI.ShowToast("Bowl is already packed");
                    return;
                }
                if (ConsumeBudFromInventoryOrNearby(player, cam.transform.position, out int budVariant))
                {
                    item.Charges = cap;
                    item.Variant = budVariant;
                    item.RefreshDynamicVisuals();
                    PsychedelicMpBridge.SaveItemState(item);
                    PsychedelicAudio.PlayLocalFx(PsychedelicAudio.FxRollOrPack);
                    PsychedelicUI.ShowToast($"Packed bowl with bud [{PsychedelicItemRegistry.StrainLabel(budVariant)}]!");
                }
                else
                {
                    PsychedelicUI.ShowToast("Need a cannabis bud (in inventory or nearby) to pack the bowl");
                }
            }
        }

        private static PsychedelicInteractable FindLookedSmokingDevice(Camera cam)
        {
            if (Physics.Raycast(cam.transform.position, cam.transform.forward, out var hit, 2.4f, ~0, QueryTriggerInteraction.Ignore))
            {
                var pi = hit.collider.GetComponentInParent<PsychedelicInteractable>();
                if (pi != null && pi.Def != null &&
                    (pi.Def.Kind == PsychedelicItemKind.WeedBong || pi.Def.Kind == PsychedelicItemKind.WeedPipe))
                    return pi;
            }
            return null;
        }

        private static bool ConsumeBudFromInventoryOrNearby(fpscontroller player, Vector3 origin, out int budVariant)
        {
            budVariant = 0;
            if (player != null && player.inventory != null)
            {
                for (int i = 0; i < player.inventory.Count; i++)
                {
                    var inv = player.inventory[i];
                    if (inv == null) continue;
                    var pi = inv.GetComponent<PsychedelicInteractable>();
                    if (pi != null && pi.Def != null && pi.Def.Kind == PsychedelicItemKind.WeedBud)
                    {
                        budVariant = pi.Variant;
                        player.inventory[i] = null;
                        UnityEngine.Object.Destroy(inv.gameObject);
                        return true;
                    }
                }
            }

            int count = Physics.OverlapSphereNonAlloc(origin, 2.2f, _overlapBuf, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (_overlapBuf[i] == null) continue;
                var pi = _overlapBuf[i].GetComponentInParent<PsychedelicInteractable>();
                if (pi != null && pi.Def != null && pi.Def.Kind == PsychedelicItemKind.WeedBud)
                {
                    budVariant = pi.Variant;
                    UnityEngine.Object.Destroy(pi.gameObject);
                    return true;
                }
            }
            return false;
        }

        private static void TriggerExhaleSmoke(fpscontroller player, float charge)
        {
            if (player == null || SmokeChargedField == null) return;
            try
            {
                float cur = (float)SmokeChargedField.GetValue(player);
                SmokeChargedField.SetValue(player, Mathf.Clamp(cur + charge, 0f, 1.8f));
            }
            catch { }
        }

        private static void FinishOrUpdateItem(PsychedelicInteractable item, fpscontroller player)
        {
            if (item.Charges <= 0)
                ConsumeAndDestroyItem(item, player);
            else
            {
                item.RefreshDynamicVisuals();
                PsychedelicMpBridge.SaveItemState(item);
            }
        }

        private static void ConsumeAndDestroyItem(PsychedelicInteractable item, fpscontroller player)
        {
            if (item == null) return;

            var attachables = item.GetComponentsInChildren<attachablescript>(true);
            for (int i = 0; i < attachables.Length; i++)
            {
                if (attachables[i] != null && attachables[i].attached)
                    attachables[i].Detach();
            }

            var pickup = item.Pickup;
            if (player != null && pickup != null)
            {
                if (player.inventory != null)
                {
                    for (int i = 0; i < player.inventory.Count; i++)
                    {
                        if (player.inventory[i] == pickup)
                            player.inventory[i] = null;
                    }
                }

                if (player.pickedUp == pickup)
                    player.Drop(isDestroyed: true);

                if (player.inHandP == pickup)
                {
                    pickup.inRightHand = false;
                    player.inHandP = null;
                }
                if (player.lastinHandP == pickup) player.lastinHandP = null;
                if (player.lastPickedup == pickup) player.lastPickedup = null;

                player.Bpickedup = false;
                player.BnowPickedUp = false;
                player.TpickedUp = null;
                player.throwForce = 0f;
                player.throwForceReachedMax = false;
                player.releasedF = false;
            }

            if (pickup != null)
            {
                pickup.pickedUp = false;
                pickup.inRightHand = false;
            }

            item.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(item.gameObject);
        }

        /// Periodically plays and broadcasts 3D physiological/vocal sounds at the player's position
        /// so sober co-op friends standing nearby literally hear gasps, breathless laughs, sniffs, and fast panting!
        public static void UpdateVocalReactions(fpscontroller player, AlteredStateSnapshot s, float dt)
        {
            if (!Plugin.VocalReactionsEnabled.Value || !s.IsActive || player == null)
            {
                _nextVocalReactionTimer = 8f;
                return;
            }

            bool heavyPsy = s.VisionLoss > 0.22f || s.TotalPsychedelic > 1.05f;
            bool heavyStim = s.StimulantIntensity > 0.65f;
            bool heavyWeed = s.ThcIntensity > 0.85f;
            if (!heavyPsy && !heavyStim && !heavyWeed) return;

            _nextVocalReactionTimer -= dt;
            if (_nextVocalReactionTimer > 0f) return;

            var cam = player.Cam != null ? player.Cam : player.mainCam;
            if (cam == null) return;
            Vector3 pos = cam.transform.position;

            byte fx = 0;
            if (heavyPsy)
            {
                fx = (_vocalToggle++ % 2 == 0) ? PsychedelicAudio.FxTripGasp : PsychedelicAudio.FxTripLaugh;
                _nextVocalReactionTimer = s.VisionLoss > 0.45f ? 9.5f : 14.5f;
            }
            else if (heavyStim)
            {
                fx = (_vocalToggle++ % 2 == 0) ? PsychedelicAudio.FxStimSniff : PsychedelicAudio.FxFastBreath;
                _nextVocalReactionTimer = s.StimOverload > 0.35f ? 8.5f : 13.5f;
            }
            else if (heavyWeed)
            {
                fx = (_vocalToggle++ % 3 == 0) ? PsychedelicAudio.FxCough : PsychedelicAudio.FxTripLaugh;
                _nextVocalReactionTimer = 17.0f;
            }

            if (fx != 0)
            {
                PsychedelicAudio.PlayLocalFx(fx);
                PsychedelicMpBridge.BroadcastFx(fx, pos);
            }
        }

        public static void CheckPhaseToasts(AlteredStateSnapshot s)
        {
            if (!Plugin.PhaseToastsEnabled.Value) return;
            if (!s.IsActive)
            {
                _lastToastedPhase = LsdPhase.Sober;
                _toastedSynergy = false;
                _toastedEdible = false;
                _toastedBreakthrough = false;
                _toastedSoulBomb = false;
                _toastedOverload = false;
                return;
            }

            float now = Time.unscaledTime;
            if (now - _lastPhaseToastTime < 10f) return;

            if (s.VisionLoss > 0.42f && !_toastedBreakthrough)
            {
                _toastedBreakthrough = true;
                _lastPhaseToastTime = now;
                PsychedelicUI.ShowToast("BREAKTHROUGH: reality dissolves into infinite fractals...");
                return;
            }
            if (s.VisionLoss < 0.15f) _toastedBreakthrough = false;

            if (s.LsdIntensity > 0.25f && s.ShroomsIntensity > 0.25f && !_toastedSoulBomb)
            {
                _toastedSoulBomb = true;
                _lastPhaseToastTime = now;
                PsychedelicUI.ShowToast("Soul Bomb (LSD x Shrooms): organic swirls and deep fractals!");
                return;
            }
            if (s.LsdIntensity < 0.1f || s.ShroomsIntensity < 0.1f) _toastedSoulBomb = false;

            if (s.StimOverload > 0.35f && !_toastedOverload)
            {
                _toastedOverload = true;
                _lastPhaseToastTime = now;
                PsychedelicUI.ShowToast("OVERSTIMULATED: racing pulse, tunnel vision, and tremors");
                return;
            }
            if (s.StimOverload < 0.12f) _toastedOverload = false;

            if (s.Phase != _lastToastedPhase)
            {
                _lastToastedPhase = s.Phase;
                if (s.Phase == LsdPhase.ComeUp)
                {
                    _lastPhaseToastTime = now;
                    PsychedelicUI.ShowToast("Come-up wave: colors deepen, surfaces begin to twist...");
                    return;
                }
                if (s.Phase == LsdPhase.Peak)
                {
                    _lastPhaseToastTime = now;
                    PsychedelicUI.ShowToast("LSD-25 Peak: patterns fractallize, motion leaves tracers");
                    return;
                }
                if (s.Phase == LsdPhase.Comedown)
                {
                    _lastPhaseToastTime = now;
                    PsychedelicUI.ShowToast("Gentle comedown — cannabis or N2O can still bring the wave back");
                    return;
                }
            }

            if (!_toastedSynergy && s.Synergy > 0.70f)
            {
                _toastedSynergy = true;
                _lastPhaseToastTime = now;
                PsychedelicUI.ShowToast("Intense substance synergy — reality twists into a vortex!");
                return;
            }
            if (s.Synergy < 0.2f) _toastedSynergy = false;

            if (!_toastedEdible && s.EdibleIntensity > 0.35f)
            {
                _toastedEdible = true;
                _lastPhaseToastTime = now;
                PsychedelicUI.ShowToast("Cannabis brownie peaks: heavy warm relaxation (11-OH-THC)");
            }
            else if (s.EdibleIntensity < 0.1f)
            {
                _toastedEdible = false;
            }
        }
    }
}
