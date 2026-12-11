using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Spawns rare stashes (LSD blotters, cannabis buds, joints, glass bongs) inside POIs/buildings/garages.
    /// Runs only on host/singleplayer; items are native tosaveitemscript prefabs so saves & RevaMP sync are automatic.
    internal static class PsychedelicLootSpawner
    {
        private static readonly List<Transform> _spotBuf = new List<Transform>(32);

        [HarmonyPatch(typeof(poiScript), nameof(poiScript.ItemSpawn))]
        internal static class PoiLootSpawnPatch
        {
            [HarmonyPostfix]
            private static void Postfix(poiScript __instance)
            {
                try
                {
                    if (!Plugin.LootEnabled.Value || !PsychedelicNativePrefabs.Registered || __instance == null) return;
                    if (!syncScript.IsHostOrSingle() || !PsychedelicMpBridge.IsHost) return;
                    SpawnForPoi(__instance);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError("PsychedelicLootSpawner error: " + ex);
                }
            }
        }

        private static void SpawnForPoi(poiScript poi)
        {
            int worldSeed = DataFromMenuScript.s != null ? DataFromMenuScript.s.seed : 1984;
            uint poiSeed = PharmacologyState.ComputePoiSeed(worldSeed, poi.poigenid, (int)poi.posID.x, (int)poi.posID.y, (int)poi.posID.z);
            int count = PharmacologyState.DeterminePoiStashCount(poiSeed, Plugin.LootRarityMult.Value);
            if (count <= 0) return;

            _spotBuf.Clear();
            var spawners = poi.GetComponentsInChildren<newRandomStuffSpawnScript>(true);
            for (int i = 0; i < spawners.Length; i++)
            {
                var sp = spawners[i];
                if (sp == null || sp.dontSpawn) continue;
                if (sp.items != null && sp.items.Length > 0 && sp.items[0].places != null && sp.items[0].places.Length > 0)
                {
                    for (int p = 0; p < sp.items[0].places.Length; p++)
                    {
                        var t = sp.items[0].places[p].T;
                        if (t != null) _spotBuf.Add(t);
                    }
                }
                else
                {
                    _spotBuf.Add(sp.transform);
                }
            }

            if (_spotBuf.Count == 0)
                _spotBuf.Add(poi.transform);

            var all = PsychedelicItemRegistry.All;
            var weights = PsychedelicItemRegistry.LootWeights;

            for (int s = 0; s < count; s++)
            {
                uint hSpot = PharmacologyState.MixHash(poiSeed, (uint)(131 + s * 43));
                uint hItem = PharmacologyState.MixHash(poiSeed, (uint)(401 + s * 79));
                uint hState = PharmacologyState.MixHash(poiSeed, (uint)(809 + s * 17));

                Transform tr = _spotBuf[(int)(hSpot % (uint)_spotBuf.Count)];
                Vector3 pos = tr.position + new Vector3(
                    ((hState & 0xFFu) / 255f - 0.5f) * 0.24f,
                    0.16f,
                    (((hState >> 8) & 0xFFu) / 255f - 0.5f) * 0.24f);

                if (Physics.CheckSphere(pos, 0.05f, ~0, QueryTriggerInteraction.Ignore))
                    pos.y += 0.18f;

                int idx = PharmacologyState.PickWeightedIndex(hItem, weights);
                if (idx < 0 || idx >= all.Count) continue;

                float yaw = (hState & 0x3FFu) / 1024f * 360f;
                PsychedelicItemController.SpawnWorldItem(all[idx], pos, Quaternion.Euler(0f, yaw, 0f), hState);
            }
        }
    }
}
