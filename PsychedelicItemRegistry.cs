using System;
using System.Collections.Generic;
using UnityEngine;

namespace TLDPsychedelics
{
    internal enum PsychedelicItemKind
    {
        LsdTab,
        WeedBud,
        WeedJoint,
        WeedPipe,
        WeedEdible,
        WeedBong,
        LsdVial,
        Shrooms,
        Cocaine,
        Amphetamine,
        MethPipe,
        Nitrous
    }

    internal sealed class PsychedelicItemDef
    {
        public string Id;
        public PsychedelicItemKind Kind;
        public int ItemDbId;
        public string DisplayName;
        public string PrimaryActionLabel;
        public string SecondaryActionLabel;
        public int LootWeight;
        public Vector3 BoxColliderSize;
        public float Mass;
        public int DefaultCharges;
        public int MinRandomCharges;
        public int MaxRandomCharges;
    }

    internal static class PsychedelicItemRegistry
    {
        /// Safe itemdatabase.items indices far above vanilla (~400), HeadUnit (9100), and TLDHorizon (9500), below TLDLoader (16384+).
        public const int FirstItemDbId = 9800;

        private static readonly List<PsychedelicItemDef> _all = new List<PsychedelicItemDef>(12);
        private static readonly Dictionary<string, PsychedelicItemDef> _byId =
            new Dictionary<string, PsychedelicItemDef>(StringComparer.OrdinalIgnoreCase);
        private static int[] _lootWeights;

        public static IReadOnlyList<PsychedelicItemDef> All => _all;
        public static int[] LootWeights => _lootWeights;
        public static bool Initialized { get; private set; }

        public static void Init()
        {
            if (Initialized) return;
            Initialized = true;
            _all.Clear();
            _byId.Clear();

            Register(new PsychedelicItemDef
            {
                Id = "weed_bud",
                Kind = PsychedelicItemKind.WeedBud,
                ItemDbId = FirstItemDbId + 0,
                DisplayName = "Cannabis Bud",
                PrimaryActionLabel = "Pack into Bong / Pipe",
                SecondaryActionLabel = "Roll a Joint",
                LootWeight = 20,
                BoxColliderSize = new Vector3(0.06f, 0.055f, 0.06f),
                Mass = 0.04f,
                DefaultCharges = 1,
                MinRandomCharges = 1,
                MaxRandomCharges = 1
            });

            Register(new PsychedelicItemDef
            {
                Id = "weed_joint",
                Kind = PsychedelicItemKind.WeedJoint,
                ItemDbId = FirstItemDbId + 1,
                DisplayName = "Cannabis Joint",
                PrimaryActionLabel = "Take a Puff",
                SecondaryActionLabel = "",
                LootWeight = 16,
                BoxColliderSize = new Vector3(0.032f, 0.032f, 0.13f),
                Mass = 0.025f,
                DefaultCharges = 5,
                MinRandomCharges = 4,
                MaxRandomCharges = 6
            });

            Register(new PsychedelicItemDef
            {
                Id = "lsd_tab",
                Kind = PsychedelicItemKind.LsdTab,
                ItemDbId = FirstItemDbId + 2,
                DisplayName = "LSD-25 Blotter Tab (100 ug)",
                PrimaryActionLabel = "Place Under Tongue",
                SecondaryActionLabel = "",
                LootWeight = 14,
                BoxColliderSize = new Vector3(0.048f, 0.012f, 0.048f),
                Mass = 0.015f,
                DefaultCharges = 1,
                MinRandomCharges = 1,
                MaxRandomCharges = 3
            });

            Register(new PsychedelicItemDef
            {
                Id = "weed_pipe",
                Kind = PsychedelicItemKind.WeedPipe,
                ItemDbId = FirstItemDbId + 3,
                DisplayName = "Glass Smoking Pipe",
                PrimaryActionLabel = "Smoke from Pipe",
                SecondaryActionLabel = "Pack Cannabis Bud",
                LootWeight = 8,
                BoxColliderSize = new Vector3(0.06f, 0.055f, 0.14f),
                Mass = 0.18f,
                DefaultCharges = 0,
                MinRandomCharges = 0,
                MaxRandomCharges = 0
            });

            Register(new PsychedelicItemDef
            {
                Id = "weed_edible",
                Kind = PsychedelicItemKind.WeedEdible,
                ItemDbId = FirstItemDbId + 4,
                DisplayName = "Cannabis Brownie (Edible)",
                PrimaryActionLabel = "Take a Bite",
                SecondaryActionLabel = "",
                LootWeight = 7,
                BoxColliderSize = new Vector3(0.09f, 0.04f, 0.09f),
                Mass = 0.11f,
                DefaultCharges = 2,
                MinRandomCharges = 2,
                MaxRandomCharges = 2
            });

            Register(new PsychedelicItemDef
            {
                Id = "weed_bong",
                Kind = PsychedelicItemKind.WeedBong,
                ItemDbId = FirstItemDbId + 5,
                DisplayName = "Glass Bong",
                PrimaryActionLabel = "Take a Bong Rip",
                SecondaryActionLabel = "Pack Cannabis Bud",
                LootWeight = 5,
                BoxColliderSize = new Vector3(0.13f, 0.30f, 0.13f),
                Mass = 0.55f,
                DefaultCharges = 0,
                MinRandomCharges = 0,
                MaxRandomCharges = 0
            });

            Register(new PsychedelicItemDef
            {
                Id = "lsd_vial",
                Kind = PsychedelicItemKind.LsdVial,
                ItemDbId = FirstItemDbId + 6,
                DisplayName = "Liquid LSD Vial (Dropper)",
                PrimaryActionLabel = "Drop Under Tongue (100 ug)",
                SecondaryActionLabel = "",
                LootWeight = 3,
                BoxColliderSize = new Vector3(0.048f, 0.105f, 0.048f),
                Mass = 0.09f,
                DefaultCharges = 5,
                MinRandomCharges = 4,
                MaxRandomCharges = 6
            });

            Register(new PsychedelicItemDef
            {
                Id = "shrooms",
                Kind = PsychedelicItemKind.Shrooms,
                ItemDbId = FirstItemDbId + 7,
                DisplayName = "Psilocybin Mushrooms",
                PrimaryActionLabel = "Eat Mushrooms (2g)",
                SecondaryActionLabel = "",
                LootWeight = 10,
                BoxColliderSize = new Vector3(0.09f, 0.08f, 0.09f),
                Mass = 0.05f,
                DefaultCharges = 2,
                MinRandomCharges = 2,
                MaxRandomCharges = 3
            });

            Register(new PsychedelicItemDef
            {
                Id = "cocaine",
                Kind = PsychedelicItemKind.Cocaine,
                ItemDbId = FirstItemDbId + 8,
                DisplayName = "Cocaine (Pouch)",
                PrimaryActionLabel = "Take a Line",
                SecondaryActionLabel = "",
                LootWeight = 6,
                BoxColliderSize = new Vector3(0.055f, 0.018f, 0.065f),
                Mass = 0.02f,
                DefaultCharges = 3,
                MinRandomCharges = 3,
                MaxRandomCharges = 4
            });

            Register(new PsychedelicItemDef
            {
                Id = "amphetamine",
                Kind = PsychedelicItemKind.Amphetamine,
                ItemDbId = FirstItemDbId + 9,
                DisplayName = "Amphetamine / Speed (Tablets)",
                PrimaryActionLabel = "Take Tablet",
                SecondaryActionLabel = "",
                LootWeight = 5,
                BoxColliderSize = new Vector3(0.075f, 0.02f, 0.05f),
                Mass = 0.03f,
                DefaultCharges = 3,
                MinRandomCharges = 2,
                MaxRandomCharges = 4
            });

            Register(new PsychedelicItemDef
            {
                Id = "meth_pipe",
                Kind = PsychedelicItemKind.MethPipe,
                ItemDbId = FirstItemDbId + 10,
                DisplayName = "Crystal Pipe",
                PrimaryActionLabel = "Vaporize Crystal",
                SecondaryActionLabel = "",
                LootWeight = 2,
                BoxColliderSize = new Vector3(0.05f, 0.05f, 0.14f),
                Mass = 0.14f,
                DefaultCharges = 3,
                MinRandomCharges = 3,
                MaxRandomCharges = 4
            });

            Register(new PsychedelicItemDef
            {
                Id = "nitrous",
                Kind = PsychedelicItemKind.Nitrous,
                ItemDbId = FirstItemDbId + 11,
                DisplayName = "Nitrous Oxide (N2O Canister)",
                PrimaryActionLabel = "Inhale Balloon",
                SecondaryActionLabel = "",
                LootWeight = 4,
                BoxColliderSize = new Vector3(0.05f, 0.12f, 0.05f),
                Mass = 0.12f,
                DefaultCharges = 3,
                MinRandomCharges = 2,
                MaxRandomCharges = 3
            });

            _lootWeights = new int[_all.Count];
            for (int i = 0; i < _all.Count; i++)
                _lootWeights[i] = _all[i].LootWeight;
        }

        private static void Register(PsychedelicItemDef def)
        {
            _all.Add(def);
            _byId[def.Id] = def;
        }

        public static PsychedelicItemDef Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _byId.TryGetValue(id, out var d) ? d : null;
        }

        public static string StrainLabel(int variant)
        {
            switch ((CannabisStrain)(Mathf.Clamp(variant, 0, 2)))
            {
                case CannabisStrain.Sativa: return "Sativa";
                case CannabisStrain.Indica: return "Indica";
                default: return "Hybrid";
            }
        }
    }
}
