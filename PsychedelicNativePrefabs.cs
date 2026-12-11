using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Registers LSD blotter, cannabis bud, rolled joint, and glass bong as 100% native TLD itemdatabase prefabs
    /// (tosaveitemscript + pickupable + attachablescript + layerScript + Rigidbody + massScript).
    internal static class PsychedelicNativePrefabs
    {
        private static GameObject _holder;
        public static bool Registered { get; private set; }

        [HarmonyPatch(typeof(itemdatabase), "Awake")]
        internal static class ItemDatabaseRegisterPatch
        {
            [HarmonyPostfix]
            private static void Postfix(itemdatabase __instance)
            {
                try
                {
                    RegisterAll(__instance);
                }
                catch (Exception ex)
                {
                    Plugin.Log.LogError("PsychedelicNativePrefabs registration failed: " + ex);
                }
            }
        }

        private static void RegisterAll(itemdatabase db)
        {
            if (db == null || db.items == null) return;
            PsychedelicItemRegistry.Init();

            GameObject template = TryGetTemplate(db, itemdatabase.i.attachable01)
                ?? TryGetTemplate(db, itemdatabase.i.attachable02)
                ?? TryGetTemplate(db, itemdatabase.i.gold);

            if (template == null)
            {
                Plugin.Log.LogError("PsychedelicNativePrefabs: could not locate vanilla template prefab.");
                return;
            }

            var all = PsychedelicItemRegistry.All;
            int maxId = PsychedelicItemRegistry.FirstItemDbId + all.Count - 1;
            if (db.items.Length <= maxId)
                Array.Resize(ref db.items, maxId + 1);

            if (_holder == null)
            {
                _holder = new GameObject("TLDPsychedelicsPrefabs") { hideFlags = HideFlags.HideAndDontSave };
                _holder.SetActive(false);
                UnityEngine.Object.DontDestroyOnLoad(_holder);
            }

            int colLayer = template.layer;
            var tplP = template.GetComponent<pickupable>();
            if (tplP != null && tplP.cols != null && tplP.cols.Count > 0 && tplP.cols[0] != null)
                colLayer = tplP.cols[0].gameObject.layer;

            for (int i = 0; i < all.Count; i++)
            {
                var def = all[i];
                var prefab = BuildNativePrefab(template, def, colLayer);
                if (prefab != null)
                    db.items[def.ItemDbId] = prefab;
            }

            Registered = true;
            Plugin.Log.LogInfo($"PsychedelicNativePrefabs: registered {all.Count} native TLD prefabs (IDs {PsychedelicItemRegistry.FirstItemDbId}..{maxId}).");
        }

        private static GameObject TryGetTemplate(itemdatabase db, itemdatabase.i itemEnum)
        {
            int idx = (int)itemEnum;
            return idx >= 0 && idx < db.items.Length ? db.items[idx] : null;
        }

        private static GameObject BuildNativePrefab(GameObject template, PsychedelicItemDef def, int colLayer)
        {
            var prefab = UnityEngine.Object.Instantiate(template, _holder.transform);
            prefab.name = "psych_" + def.Id;

            for (int c = prefab.transform.childCount - 1; c >= 0; c--)
                UnityEngine.Object.DestroyImmediate(prefab.transform.GetChild(c).gameObject);

            StripComponent<MeshFilter>(prefab);
            StripComponent<MeshRenderer>(prefab);
            StripComponent<Collider>(prefab);
            StripComponent<layerScript>(prefab);
            StripComponent<usablescript>(prefab);
            StripComponent<radioscript>(prefab);
            StripComponent<meterscript>(prefab);
            StripComponent<colorscript>(prefab);
            StripComponent<partconditionscript>(prefab);
            StripComponent<randomTypeSelector>(prefab);
            StripComponent<randomScaleScript>(prefab);
            StripComponent<mirrorscript>(prefab);
            StripComponent<breakablescript>(prefab);
            StripComponent<ginlampscript>(prefab);
            StripComponent<paintingScript>(prefab);

            var colGo = new GameObject("Collider") { layer = colLayer };
            colGo.transform.SetParent(prefab.transform, false);
            var box = colGo.AddComponent<BoxCollider>();
            box.size = def.BoxColliderSize;
            var ls = colGo.AddComponent<layerScript>();
            ls.col = box;
            ls.defLayer = colLayer;

            var rb = prefab.GetComponent<Rigidbody>() ?? prefab.AddComponent<Rigidbody>();
            rb.mass = def.Mass;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var ms = prefab.GetComponent<massScript>();
            if (ms != null)
            {
                try { AccessTools.FieldRefAccess<massScript, float>("mass")(ms) = def.Mass; } catch { }
            }

            var p = prefab.GetComponent<pickupable>();
            if (p != null)
            {
                p.cols = new List<layerScript> { ls };
                p.cols2 = new List<layerScript>();
                p.RB = rb;
                p.mass = ms;
                p.canInventory = true;
                p.canHoldRightHand = true;
                p.cantPickup = false;
                p.cantPickupWhileSitting = false;
                p.noRot = false;
                p.usable = null;
                p.radio = null;
                p.meter = null;
                p.condition = null;
                p.weapon = null;
                p.ammo = null;
                p.tavcso = null;
                p.headlight = null;
                p.tank = null;
                p.edible = null;
                p.wear = null;
            }

            var at = prefab.GetComponent<attachablescript>() ?? prefab.AddComponent<attachablescript>();
            at.onlyToSlot = false;
            at.ignoreSlots = true;
            at.parentAtAttach = true;
            at.isPart = false;
            at.tipus = new string[0];
            at.maintipus = new string[0];
            at.offsetback = 0f;
            at.T = prefab.transform;
            at.RB = rb;
            at.rbStore = new mainscript.RBStore(rb);
            at.enableIfMounted = new GameObject[0];
            at.enableIfDismounted = new GameObject[0];
            at.disableIfMounted = new GameObject[0];
            at.disableIfDismounted = new GameObject[0];

            var ts = prefab.GetComponent<tosaveitemscript>();
            if (ts != null)
            {
                ts.id = def.ItemDbId;
                ts.useThisForDistance = prefab.transform;
                ts.useThisForPos = prefab.transform;
                ts.RB = rb;
                ts.P = p;
                ts.attachable = at;
                at.tosave = ts;
                if (p != null) p.tosave = ts;

                ts.partconditions = new List<partconditionscript>();
                ts.tanks = new List<tankscript>();
                ts.tankcapscripts = new List<tankcapscript>();
                ts.partslotscripts = new List<partslotscript>();
                ts.usables = new List<usablescript>();
                ts.colors = new List<colorscript>();
                ts.randoms = new List<randomTypeSelector>();
                ts.door_rots = new List<door_rot>();
                ts.randomScales = new List<randomScaleScript>();
                ts.physLocks = new List<mountStuff>();
                ts.mirrorsStart = new List<mirrorscript>();
                ts.radio = null;
                ts.meter = null;
                ts.car = null;
                ts.engine = null;
                ts.breakable = null;
                ts.ginlamp = null;
                ts.painting = null;
                ts.wear = null;
                ts.food = null;
                ts.weapon = null;
                ts.ammo = null;
                ts.nyul = null;
                ts.ragdollPos = null;
                ts.npc = null;
                ts.searchtags = new List<string> { "psychedelics", def.Id, def.DisplayName.ToLowerInvariant() };
            }

            var pi = prefab.AddComponent<PsychedelicInteractable>();
            pi.DefId = def.Id;
            pi.Charges = def.DefaultCharges;
            return prefab;
        }

        private static void StripComponent<T>(GameObject go) where T : Component
        {
            var comps = go.GetComponents<T>();
            for (int i = 0; i < comps.Length; i++)
                if (comps[i] != null) UnityEngine.Object.DestroyImmediate(comps[i]);
        }

        public static GameObject SpawnNativeItem(PsychedelicItemDef def, Vector3 pos, Quaternion rot)
        {
            if (def == null || itemdatabase.s == null || itemdatabase.s.items == null) return null;
            if (def.ItemDbId < 0 || def.ItemDbId >= itemdatabase.s.items.Length) return null;
            var prefab = itemdatabase.s.items[def.ItemDbId];
            if (prefab == null) return null;
            return UnityEngine.Object.Instantiate(prefab, pos, rot);
        }
    }
}
