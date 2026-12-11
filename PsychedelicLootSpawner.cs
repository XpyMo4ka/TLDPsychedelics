using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Spawns rare psychedelic stashes & themed kits inside POIs/buildings and inside vanilla crates/boxes (spawnInBoxScript).
    /// All items are native tosaveitemscript prefabs initialized with FStart() and kinematic freeze (for POIs) or mount.Store (for crates),
    /// matching vanilla newRandomStuffSpawnScript and spawnInBoxScript so items never fall through floors and always save/sync via RevaMP.
    internal static class PsychedelicLootSpawner
    {
        private static readonly List<Transform> _preferredSpots = new List<Transform>(32);
        private static readonly List<Transform> _fallbackSpots = new List<Transform>(32);
        private static readonly HashSet<Transform> _seenSpots = new HashSet<Transform>();
        private static readonly List<PsychedelicItemDef> _kitBuf = new List<PsychedelicItemDef>(8);

        private static readonly string[] _badPrefabKeywords =
        {
            "car", "bus", "truck", "bike", "trailer", "wheel", "tire", "felni", "gumi",
            "humanmonster", "nyul", "enemy", "flyer", "cactus", "rock", "tree", "pole",
            "barrel", "hordo", "engine", "motor", "radiator", "door", "ajto", "hood", "bumper", "seat"
        };

        private static readonly string[] _goodPrefabKeywords =
        {
            "food", "drink", "smoke", "cigar", "pipe", "med", "bottle", "can", "misc", "small",
            "item", "box", "crate", "ammo", "weapon", "radio", "clean", "attachable", "gold",
            "watch", "comic", "book", "paper", "cup", "plate", "pot", "pan", "knife", "tool",
            "spray", "inbox", "loot", "junk", "trash", "stuff"
        };

        [HarmonyPatch(typeof(poiScript), nameof(poiScript.ItemSpawn))]
        internal static class PoiLootSpawnPatch
        {
            [HarmonyPostfix]
            private static void Postfix(poiScript __instance)
            {
                try
                {
                    if (!Plugin.LootEnabled.Value || !PsychedelicNativePrefabs.Registered || __instance == null) return;
                    if (!syncScript.IsHostOrSingle()) return;
                    SpawnForPoi(__instance);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError("PsychedelicLootSpawner POI error: " + ex);
                }
            }
        }

        [HarmonyPatch(typeof(spawnInBoxScript), nameof(spawnInBoxScript.Spawn))]
        internal static class BoxLootSpawnPatch
        {
            [HarmonyPrefix]
            private static bool Prefix(spawnInBoxScript __instance)
            {
                try
                {
                    if (!Plugin.LootEnabled.Value || !PsychedelicNativePrefabs.Registered || __instance == null) return true;
                    if (__instance.disableSpawn || __instance.spawned) return true;
                    if (!syncScript.IsHostOrSingle()) return true;

                    if (!PharmacologyState.ShouldSpawnPsychedelicCrate(UnityEngine.Random.value, Plugin.LootRarityMult.Value))
                        return true;

                    SpawnForBox(__instance);
                    return false;
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError("PsychedelicLootSpawner Box error: " + ex);
                    return true;
                }
            }
        }

        private static void SpawnForPoi(poiScript poi)
        {
            int worldSeed = DataFromMenuScript.s != null ? DataFromMenuScript.s.seed : 1984;
            uint poiSeed = PharmacologyState.ComputePoiSeed(worldSeed, poi.poigenid, (int)poi.posID.x, (int)poi.posID.y, (int)poi.posID.z);
            int count = PharmacologyState.DeterminePoiStashCount(poiSeed, Plugin.LootRarityMult.Value);
            if (count <= 0) return;

            var spots = CollectSpots(poi);
            if (spots.Count == 0) return;

            int kitIdx = count >= 2 ? PharmacologyState.PickKitOrSingleMode(poiSeed, 0.45f) : -1;
            if (kitIdx >= 0)
            {
                BuildKitItems(kitIdx, poiSeed, _kitBuf);
                uint hSpot = PharmacologyState.MixHash(poiSeed, 131u);
                Transform anchor = spots[(int)(hSpot % (uint)spots.Count)];

                for (int i = 0; i < _kitBuf.Count; i++)
                {
                    var def = _kitBuf[i];
                    uint hState = PharmacologyState.MixHash(poiSeed, (uint)(809 + i * 29));
                    float angle = (i * 2.39996f) + ((hState & 0xFFu) / 255f) * 0.6f;
                    float radius = i == 0 ? 0f : (0.07f + 0.035f * i);
                    Vector3 basePos = anchor.position + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
                    Vector3 snapped = SnapToSurface(basePos, def.BoxColliderSize.y * 0.5f);
                    float yaw = (hState & 0x3FFu) / 1024f * 360f;
                    PsychedelicItemController.SpawnWorldItem(def, snapped, Quaternion.Euler(0f, yaw, 0f), hState, freezeKinematic: true, registerToSave: true);
                }
                return;
            }

            var all = PsychedelicItemRegistry.All;
            var weights = PsychedelicItemRegistry.LootWeights;

            for (int s = 0; s < count; s++)
            {
                uint hSpot = PharmacologyState.MixHash(poiSeed, (uint)(131 + s * 43));
                uint hItem = PharmacologyState.MixHash(poiSeed, (uint)(401 + s * 79));
                uint hState = PharmacologyState.MixHash(poiSeed, (uint)(809 + s * 17));

                Transform tr = spots[(int)(hSpot % (uint)spots.Count)];
                int idx = PharmacologyState.PickWeightedIndex(hItem, weights);
                if (idx < 0 || idx >= all.Count) continue;

                var def = all[idx];
                Vector3 basePos = tr.position + new Vector3(
                    ((hState & 0xFFu) / 255f - 0.5f) * 0.10f,
                    0f,
                    (((hState >> 8) & 0xFFu) / 255f - 0.5f) * 0.10f);
                Vector3 snapped = SnapToSurface(basePos, def.BoxColliderSize.y * 0.5f);

                float yaw = (hState & 0x3FFu) / 1024f * 360f;
                PsychedelicItemController.SpawnWorldItem(def, snapped, Quaternion.Euler(0f, yaw, 0f), hState, freezeKinematic: true, registerToSave: true);
            }
        }

        private static void SpawnForBox(spawnInBoxScript box)
        {
            if (box.mount != null)
                box.mount.FStart();

            Transform spawnPos = box.spawnPos != null ? box.spawnPos : box.transform;
            uint boxSeed = (uint)UnityEngine.Random.Range(1, int.MaxValue);

            _kitBuf.Clear();
            int kitIdx = PharmacologyState.PickKitOrSingleMode(boxSeed, 0.50f);
            if (kitIdx >= 0)
            {
                BuildKitItems(kitIdx, boxSeed, _kitBuf);
            }
            else
            {
                var all = PsychedelicItemRegistry.All;
                var weights = PsychedelicItemRegistry.LootWeights;
                int idx = PharmacologyState.PickWeightedIndex(PharmacologyState.MixHash(boxSeed, 401u), weights);
                if (idx >= 0 && idx < all.Count)
                {
                    var def = all[idx];
                    int qty = RollCrateQuantity(def.Kind, PharmacologyState.MixHash(boxSeed, 521u));
                    for (int q = 0; q < qty; q++)
                        _kitBuf.Add(def);

                    // If a bong or glass pipe spawns in a crate, toss in 1-2 buds so it's immediately usable
                    if (def.Kind == PsychedelicItemKind.WeedBong || def.Kind == PsychedelicItemKind.WeedPipe)
                    {
                        var bud = PsychedelicItemRegistry.Get("weed_bud");
                        if (bud != null)
                        {
                            int buds = PharmacologyState.DetermineRange(PharmacologyState.MixHash(boxSeed, 613u), 1, 2);
                            for (int b = 0; b < buds; b++) _kitBuf.Add(bud);
                        }
                    }
                }
            }

            if (_kitBuf.Count == 0)
                return;

            float scatterRadius = Mathf.Clamp(spawnPos.localScale.x * 0.14f, 0.04f, 0.22f);
            for (int i = 0; i < _kitBuf.Count; i++)
            {
                var def = _kitBuf[i];
                uint itemSeed = PharmacologyState.MixHash(boxSeed, (uint)(911 + i * 37));
                Vector3 pos = spawnPos.position;
                if (i > 0)
                    pos += UnityEngine.Random.onUnitSphere * scatterRadius;

                var item = PsychedelicItemController.SpawnWorldItem(
                    def,
                    pos,
                    spawnPos.rotation * Quaternion.Euler(0f, (itemSeed & 0x3FFu) / 1024f * 360f, 0f),
                    itemSeed,
                    freezeKinematic: false,
                    registerToSave: true);

                if (item != null && item.Pickup != null)
                {
                    item.Pickup.cantPickupWhileMount = true;
                    if (box.mount != null)
                        box.mount.Store(item.Pickup, _ignoreRigidbody: true);
                }
            }

            box.spawned = true;
        }

        private static void BuildKitItems(int kitIndex, uint seed, List<PsychedelicItemDef> dst)
        {
            dst.Clear();
            switch (kitIndex % 4)
            {
                case 0: // Smoker's Kit ("Набор растамана"): Bong or Pipe + 2-3 Buds + 1-2 Joints (or Brownie)
                {
                    bool useBong = (PharmacologyState.MixHash(seed, 11u) % 100u) < 55u;
                    AddById(dst, useBong ? "weed_bong" : "weed_pipe");
                    int buds = PharmacologyState.DetermineRange(PharmacologyState.MixHash(seed, 12u), 2, 3);
                    for (int i = 0; i < buds; i++) AddById(dst, "weed_bud");
                    bool brownie = (PharmacologyState.MixHash(seed, 13u) % 100u) < 35u;
                    AddById(dst, brownie ? "weed_edible" : "weed_joint");
                    break;
                }
                case 1: // Psychonaut Kit ("Набор психонавта"): LSD Tabs/Vial + Shrooms + N2O
                {
                    bool vial = (PharmacologyState.MixHash(seed, 21u) % 100u) < 25u;
                    if (vial)
                    {
                        AddById(dst, "lsd_vial");
                    }
                    else
                    {
                        int tabs = PharmacologyState.DetermineRange(PharmacologyState.MixHash(seed, 22u), 1, 2);
                        for (int i = 0; i < tabs; i++) AddById(dst, "lsd_tab");
                    }
                    int shrooms = PharmacologyState.DetermineRange(PharmacologyState.MixHash(seed, 23u), 1, 2);
                    for (int i = 0; i < shrooms; i++) AddById(dst, "shrooms");
                    if ((PharmacologyState.MixHash(seed, 24u) % 100u) < 60u)
                        AddById(dst, "nitrous");
                    break;
                }
                case 2: // Highway Stimulant Kit ("Дорожный набор"): Cocaine + Amphetamine (+ rare Crystal Pipe)
                {
                    int coke = PharmacologyState.DetermineRange(PharmacologyState.MixHash(seed, 31u), 1, 2);
                    for (int i = 0; i < coke; i++) AddById(dst, "cocaine");
                    int amp = PharmacologyState.DetermineRange(PharmacologyState.MixHash(seed, 32u), 1, 2);
                    for (int i = 0; i < amp; i++) AddById(dst, "amphetamine");
                    if ((PharmacologyState.MixHash(seed, 33u) % 100u) < 25u)
                        AddById(dst, "meth_pipe");
                    break;
                }
                default: // Road-Trip Mix Stash ("Заначка"): Joint + LSD Tab + Shrooms + N2O/Brownie
                {
                    AddById(dst, "weed_joint");
                    AddById(dst, "lsd_tab");
                    AddById(dst, "shrooms");
                    AddById(dst, (PharmacologyState.MixHash(seed, 41u) % 2u) == 0u ? "nitrous" : "weed_edible");
                    break;
                }
            }
        }

        private static int RollCrateQuantity(PsychedelicItemKind kind, uint hash)
        {
            switch (kind)
            {
                case PsychedelicItemKind.WeedBud:     return PharmacologyState.DetermineRange(hash, 2, 5);
                case PsychedelicItemKind.WeedJoint:   return PharmacologyState.DetermineRange(hash, 2, 4);
                case PsychedelicItemKind.LsdTab:      return PharmacologyState.DetermineRange(hash, 2, 4);
                case PsychedelicItemKind.Shrooms:     return PharmacologyState.DetermineRange(hash, 2, 4);
                case PsychedelicItemKind.Nitrous:     return PharmacologyState.DetermineRange(hash, 2, 4);
                case PsychedelicItemKind.WeedEdible:  return PharmacologyState.DetermineRange(hash, 2, 3);
                case PsychedelicItemKind.Amphetamine: return PharmacologyState.DetermineRange(hash, 2, 3);
                case PsychedelicItemKind.Cocaine:     return PharmacologyState.DetermineRange(hash, 1, 3);
                case PsychedelicItemKind.WeedPipe:    return PharmacologyState.DetermineRange(hash, 1, 2);
                case PsychedelicItemKind.LsdVial:     return PharmacologyState.DetermineRange(hash, 1, 2);
                case PsychedelicItemKind.MethPipe:    return PharmacologyState.DetermineRange(hash, 1, 2);
                case PsychedelicItemKind.WeedBong:    return 1;
                default:                              return 1;
            }
        }

        private static void AddById(List<PsychedelicItemDef> dst, string id)
        {
            var def = PsychedelicItemRegistry.Get(id);
            if (def != null) dst.Add(def);
        }

        private static List<Transform> CollectSpots(poiScript poi)
        {
            _preferredSpots.Clear();
            _fallbackSpots.Clear();
            _seenSpots.Clear();

            var spawners = poi.GetComponentsInChildren<newRandomStuffSpawnScript>(true);
            for (int i = 0; i < spawners.Length; i++)
            {
                var sp = spawners[i];
                if (sp == null || sp.dontSpawn) continue;

                ClassifySpawner(sp, out bool isPreferred, out bool isBad);
                if (isBad && !isPreferred) continue;

                var targetList = isPreferred ? _preferredSpots : _fallbackSpots;
                bool addedPlace = false;

                if (sp.items != null)
                {
                    for (int k = 0; k < sp.items.Length; k++)
                    {
                        var it = sp.items[k];
                        if (it == null || it.places == null) continue;
                        for (int p = 0; p < it.places.Length; p++)
                        {
                            var t = it.places[p] != null ? it.places[p].T : null;
                            if (t != null && _seenSpots.Add(t))
                            {
                                targetList.Add(t);
                                addedPlace = true;
                            }
                        }
                    }
                }

                if (!addedPlace && _seenSpots.Add(sp.transform))
                    targetList.Add(sp.transform);
            }

            if (_preferredSpots.Count > 0) return _preferredSpots;
            if (_fallbackSpots.Count > 0) return _fallbackSpots;

            _fallbackSpots.Add(poi.transform);
            return _fallbackSpots;
        }

        private static void ClassifySpawner(newRandomStuffSpawnScript sp, out bool isPreferred, out bool isBad)
        {
            isPreferred = false;
            isBad = false;

            if (sp.items == null || sp.items.Length == 0) return;

            for (int i = 0; i < sp.items.Length; i++)
            {
                string name = sp.items[i] != null ? sp.items[i].prefab : null;
                if (string.IsNullOrEmpty(name)) continue;

                if (ContainsAnyKeyword(name, _goodPrefabKeywords))
                    isPreferred = true;
                if (ContainsAnyKeyword(name, _badPrefabKeywords))
                    isBad = true;
            }
        }

        private static bool ContainsAnyKeyword(string text, string[] keywords)
        {
            for (int i = 0; i < keywords.Length; i++)
            {
                if (text.IndexOf(keywords[i], StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static Vector3 SnapToSurface(Vector3 basePos, float halfHeight)
        {
            Vector3 rayOrigin = basePos + Vector3.up * 0.35f;
            if (Physics.Raycast(rayOrigin, Vector3.down, out RaycastHit hit, 0.85f, ~0, QueryTriggerInteraction.Ignore))
                return new Vector3(basePos.x, hit.point.y + halfHeight + 0.006f, basePos.z);

            return new Vector3(basePos.x, basePos.y + halfHeight + 0.02f, basePos.z);
        }
    }
}
