using System.IO;
using System.Reflection;
using UnityEngine;

namespace TLDPsychedelics
{
    /// Procedural 3D meshes, matte/glass/foil materials, and crisp procedural textures for all 12 native items.
    internal static class PsychedelicItemVisuals
    {
        private static readonly Material[] _blotterMats = new Material[3];
        private static readonly Material[] _budMats = new Material[3];

        private static Material _foilMat;
        private static Material _stemMat;
        private static Material _paperMat;
        private static Material _filterMat;
        private static Material _emberOffMat;
        private static Material _emberLitMat;
        private static Material _glassMat;
        private static Material _pipeGlassMat;
        private static Material _waterMat;
        private static Material _downstemMat;
        private static Material _brownieMat;
        private static Material _amberGlassMat;
        private static Material _rubberCapMat;
        private static Material _lsdLiquidMat;
        private static Material _smokeParticleMat;

        // New v3.0 materials
        private static Material _shroomCapMat;
        private static Material _shroomStemMat;
        private static Material _baggieMat;
        private static Material _powderMat;
        private static Material _pillMat;
        private static Material _crystalMethMat;
        private static Material _nitrousMetalMat;
        private static Material _balloonMat;

        private static Shader _standardShader;

        private static Shader StandardShader
        {
            get
            {
                if (_standardShader == null)
                    _standardShader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
                return _standardShader;
            }
        }

        public static Material GetBlotterMaterial(int variant)
        {
            EnsureMaterials();
            return _blotterMats[Mathf.Abs(variant) % _blotterMats.Length];
        }

        public static Material GetStrainBudMaterial(int variant)
        {
            EnsureMaterials();
            return _budMats[Mathf.Abs(variant) % _budMats.Length];
        }

        public static void BuildVisuals(PsychedelicInteractable item)
        {
            if (item == null || item.Def == null) return;
            EnsureMaterials();

            var old = item.transform.Find("VisualRoot");
            if (old != null) Object.Destroy(old.gameObject);

            var root = new GameObject("VisualRoot");
            root.transform.SetParent(item.transform, false);
            item.VisualRoot = root.transform;
            item.StrainRenderers = null;
            item.EmberLight = null;
            item.EmberSmoke = null;

            switch (item.Def.Kind)
            {
                case PsychedelicItemKind.LsdTab:
                    BuildLsdBlotter(root.transform, item);
                    break;
                case PsychedelicItemKind.WeedBud:
                    BuildWeedBud(root.transform, item);
                    break;
                case PsychedelicItemKind.WeedJoint:
                    BuildJoint(root.transform, item);
                    break;
                case PsychedelicItemKind.WeedPipe:
                    BuildGlassPipe(root.transform, item);
                    break;
                case PsychedelicItemKind.WeedEdible:
                    BuildEdibleBrownie(root.transform, item);
                    break;
                case PsychedelicItemKind.WeedBong:
                    BuildGlassBong(root.transform, item);
                    break;
                case PsychedelicItemKind.LsdVial:
                    BuildLsdVial(root.transform, item);
                    break;
                case PsychedelicItemKind.Shrooms:
                    BuildShrooms(root.transform);
                    break;
                case PsychedelicItemKind.Cocaine:
                    BuildCocaineBaggie(root.transform, item);
                    break;
                case PsychedelicItemKind.Amphetamine:
                    BuildAmphetamineBlister(root.transform, item);
                    break;
                case PsychedelicItemKind.MethPipe:
                    BuildMethPipe(root.transform, item);
                    break;
                case PsychedelicItemKind.Nitrous:
                    BuildNitrousCanister(root.transform, item);
                    break;
            }

            item.RefreshDynamicVisuals();
        }

        private static void BuildLsdBlotter(Transform root, PsychedelicInteractable item)
        {
            var tab = CreatePart("BlotterSheet", PrimitiveType.Cube, root,
                Vector3.zero, Vector3.zero, new Vector3(0.042f, 0.0022f, 0.042f), GetBlotterMaterial(item.Variant));
            CreatePart("FoilBacking", PrimitiveType.Cube, root,
                new Vector3(0f, -0.0016f, 0f), new Vector3(0f, 4f, 0f), new Vector3(0.046f, 0.001f, 0.046f), _foilMat);
            item.DynamicAccent = tab;
        }

        private static void BuildWeedBud(Transform root, PsychedelicInteractable item)
        {
            var mat = GetStrainBudMaterial(item.Variant);
            var c0 = CreatePart("CoreLobe", PrimitiveType.Sphere, root,
                new Vector3(0f, 0.004f, 0f), new Vector3(12f, 25f, 8f), new Vector3(0.036f, 0.048f, 0.032f), mat);
            var c1 = CreatePart("LobeA", PrimitiveType.Sphere, root,
                new Vector3(0.012f, -0.006f, 0.008f), new Vector3(-18f, 40f, 14f), new Vector3(0.028f, 0.032f, 0.026f), mat);
            var c2 = CreatePart("LobeB", PrimitiveType.Sphere, root,
                new Vector3(-0.013f, -0.004f, -0.007f), new Vector3(22f, -35f, -10f), new Vector3(0.027f, 0.034f, 0.025f), mat);
            var c3 = CreatePart("LobeC", PrimitiveType.Sphere, root,
                new Vector3(0.004f, 0.018f, -0.004f), new Vector3(8f, 70f, 18f), new Vector3(0.024f, 0.028f, 0.023f), mat);
            var c4 = CreatePart("LobeD", PrimitiveType.Sphere, root,
                new Vector3(-0.008f, 0.012f, 0.010f), new Vector3(-14f, 15f, -20f), new Vector3(0.022f, 0.025f, 0.021f), mat);
            CreatePart("Stem", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.024f, 0f), new Vector3(6f, 0f, -8f), new Vector3(0.0055f, 0.014f, 0.0055f), _stemMat);

            item.StrainRenderers = new[]
            {
                c0.GetComponent<MeshRenderer>(),
                c1.GetComponent<MeshRenderer>(),
                c2.GetComponent<MeshRenderer>(),
                c3.GetComponent<MeshRenderer>(),
                c4.GetComponent<MeshRenderer>()
            };
        }

        private static void BuildJoint(Transform root, PsychedelicInteractable item)
        {
            CreatePart("FilterTip", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0f, -0.042f), new Vector3(90f, 0f, 0f), new Vector3(0.0082f, 0.013f, 0.0082f), _filterMat);
            CreatePart("PaperBodyA", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0f, -0.008f), new Vector3(90f, 0f, 0f), new Vector3(0.0102f, 0.024f, 0.0102f), _paperMat);
            CreatePart("PaperBodyB", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0f, 0.026f), new Vector3(90f, 0f, 0f), new Vector3(0.0122f, 0.018f, 0.0122f), _paperMat);
            var ember = CreatePart("EmberTip", PrimitiveType.Sphere, root,
                new Vector3(0f, 0f, 0.046f), Vector3.zero, new Vector3(0.0122f, 0.0122f, 0.008f), _emberOffMat);
            item.DynamicAccent = ember;

            var lightGo = new GameObject("EmberLight");
            lightGo.transform.SetParent(ember.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1.0f, 0.42f, 0.09f);
            light.range = 0.55f;
            light.intensity = 0f;
            light.enabled = false;
            item.EmberLight = light;

            var smokeGo = new GameObject("EmberSmoke");
            smokeGo.transform.SetParent(ember.transform, false);
            var ps = smokeGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.14f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.014f, 0.032f);
            main.startColor = new Color(0.84f, 0.86f, 0.90f, 0.22f);
            main.gravityModifier = -0.06f;
            main.maxParticles = 24;

            var em = ps.emission;
            em.rateOverTime = 0f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.006f;

            var psr = smokeGo.GetComponent<ParticleSystemRenderer>();
            if (psr != null && _smokeParticleMat != null)
                psr.sharedMaterial = _smokeParticleMat;

            item.EmberSmoke = ps;
        }

        private static void BuildGlassPipe(Transform root, PsychedelicInteractable item)
        {
            CreatePart("Mouthpiece", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0f, -0.056f), new Vector3(90f, 0f, 0f), new Vector3(0.015f, 0.007f, 0.015f), _pipeGlassMat);
            CreatePart("PipeStem", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0f, -0.014f), new Vector3(90f, 0f, 0f), new Vector3(0.019f, 0.036f, 0.019f), _pipeGlassMat);
            CreatePart("PipeBulb", PrimitiveType.Sphere, root,
                new Vector3(0f, -0.002f, 0.034f), Vector3.zero, new Vector3(0.044f, 0.036f, 0.048f), _pipeGlassMat);
            CreatePart("BowlRim", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0.012f, 0.035f), Vector3.zero, new Vector3(0.032f, 0.008f, 0.032f), _glassMat);
            CreatePart("CarbAccent", PrimitiveType.Sphere, root,
                new Vector3(0.020f, 0.002f, 0.034f), Vector3.zero, new Vector3(0.007f, 0.007f, 0.007f), _amberGlassMat);

            var bowlWeed = CreatePart("PackedPipeWeed", PrimitiveType.Sphere, root,
                new Vector3(0f, 0.016f, 0.035f), Vector3.zero, new Vector3(0.022f, 0.013f, 0.022f), GetStrainBudMaterial(item.Variant));
            item.DynamicAccent = bowlWeed;
            item.StrainRenderers = new[] { bowlWeed.GetComponent<MeshRenderer>() };
        }

        private static void BuildEdibleBrownie(Transform root, PsychedelicInteractable item)
        {
            CreatePart("FoilTray", PrimitiveType.Cube, root,
                new Vector3(0f, -0.010f, -0.004f), Vector3.zero, new Vector3(0.076f, 0.008f, 0.076f), _foilMat);
            CreatePart("FoilFlapL", PrimitiveType.Cube, root,
                new Vector3(-0.040f, 0.001f, -0.004f), new Vector3(0f, 0f, 22f), new Vector3(0.005f, 0.022f, 0.074f), _foilMat);
            CreatePart("FoilFlapR", PrimitiveType.Cube, root,
                new Vector3(0.040f, 0.001f, -0.004f), new Vector3(0f, 0f, -22f), new Vector3(0.005f, 0.022f, 0.074f), _foilMat);

            var brownie = CreatePart("BrownieBlock", PrimitiveType.Cube, root,
                new Vector3(0f, 0.004f, 0f), Vector3.zero, new Vector3(0.068f, 0.022f, 0.068f), _brownieMat);
            item.DynamicAccent = brownie;
        }

        private static void BuildGlassBong(Transform root, PsychedelicInteractable item)
        {
            CreatePart("BaseRim", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.135f, 0f), Vector3.zero, new Vector3(0.115f, 0.008f, 0.115f), _glassMat);
            CreatePart("BeakerLower", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.095f, 0f), Vector3.zero, new Vector3(0.105f, 0.042f, 0.105f), _glassMat);
            CreatePart("BeakerUpper", PrimitiveType.Sphere, root,
                new Vector3(0f, -0.055f, 0f), Vector3.zero, new Vector3(0.102f, 0.072f, 0.102f), _glassMat);
            CreatePart("BongWater", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.105f, 0f), Vector3.zero, new Vector3(0.094f, 0.026f, 0.094f), _waterMat);
            CreatePart("NeckTube", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0.048f, 0f), Vector3.zero, new Vector3(0.044f, 0.092f, 0.044f), _glassMat);
            CreatePart("MouthpieceRim", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0.140f, 0f), Vector3.zero, new Vector3(0.054f, 0.007f, 0.054f), _glassMat);
            CreatePart("Downstem", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.055f, 0.052f), new Vector3(48f, 0f, 0f), new Vector3(0.015f, 0.046f, 0.015f), _downstemMat);
            CreatePart("BowlCup", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.018f, 0.088f), new Vector3(20f, 0f, 0f), new Vector3(0.030f, 0.018f, 0.030f), _glassMat);

            var bowlWeed = CreatePart("PackedBowlWeed", PrimitiveType.Sphere, root,
                new Vector3(0f, -0.005f, 0.092f), Vector3.zero, new Vector3(0.025f, 0.016f, 0.025f), GetStrainBudMaterial(item.Variant));
            item.DynamicAccent = bowlWeed;
            item.StrainRenderers = new[] { bowlWeed.GetComponent<MeshRenderer>() };
        }

        private static void BuildLsdVial(Transform root, PsychedelicInteractable item)
        {
            CreatePart("AmberBottle", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.012f, 0f), Vector3.zero, new Vector3(0.036f, 0.028f, 0.036f), _amberGlassMat);
            CreatePart("BottleShoulder", PrimitiveType.Sphere, root,
                new Vector3(0f, 0.014f, 0f), Vector3.zero, new Vector3(0.035f, 0.018f, 0.035f), _amberGlassMat);
            CreatePart("DropperCollar", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0.028f, 0f), Vector3.zero, new Vector3(0.020f, 0.008f, 0.020f), _rubberCapMat);
            CreatePart("DropperBulb", PrimitiveType.Capsule, root,
                new Vector3(0f, 0.042f, 0f), Vector3.zero, new Vector3(0.014f, 0.012f, 0.014f), _rubberCapMat);

            var liq = CreatePart("LiquidLevel", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.012f, 0f), Vector3.zero, new Vector3(0.029f, 0.022f, 0.029f), _lsdLiquidMat);
            item.DynamicAccent = liq;
        }

        private static void BuildShrooms(Transform root)
        {
            // Cluster of 3 dried Psilocybe cubensis mushrooms (golden caps + bluish-pale curved stems)
            BuildSingleMushroom(root, new Vector3(0f, 0f, 0f), new Vector3(4f, 15f, -6f), 1.0f);
            BuildSingleMushroom(root, new Vector3(0.022f, -0.004f, 0.012f), new Vector3(-12f, 60f, 18f), 0.78f);
            BuildSingleMushroom(root, new Vector3(-0.020f, -0.005f, -0.010f), new Vector3(14f, -45f, -20f), 0.72f);
        }

        private static void BuildSingleMushroom(Transform parent, Vector3 pos, Vector3 euler, float scale)
        {
            var g = new GameObject("Mushroom");
            g.transform.SetParent(parent, false);
            g.transform.localPosition = pos;
            g.transform.localEulerAngles = euler;
            g.transform.localScale = Vector3.one * scale;

            CreatePart("StemLower", PrimitiveType.Cylinder, g.transform,
                new Vector3(0f, -0.014f, 0f), new Vector3(6f, 0f, 8f), new Vector3(0.008f, 0.018f, 0.008f), _shroomStemMat);
            CreatePart("StemUpper", PrimitiveType.Cylinder, g.transform,
                new Vector3(-0.002f, 0.008f, 0f), new Vector3(-4f, 0f, -6f), new Vector3(0.0065f, 0.014f, 0.0065f), _shroomStemMat);
            CreatePart("Cap", PrimitiveType.Sphere, g.transform,
                new Vector3(-0.003f, 0.025f, 0f), Vector3.zero, new Vector3(0.036f, 0.019f, 0.036f), _shroomCapMat);
        }

        private static void BuildCocaineBaggie(Transform root, PsychedelicInteractable item)
        {
            // Small translucent folded zip-baggie + crisp white crystalline powder inside
            CreatePart("ZipStrip", PrimitiveType.Cube, root,
                new Vector3(0f, 0.004f, 0.026f), Vector3.zero, new Vector3(0.048f, 0.004f, 0.005f), _baggieMat);
            CreatePart("BaggiePouch", PrimitiveType.Cube, root,
                new Vector3(0f, 0f, 0f), Vector3.zero, new Vector3(0.048f, 0.010f, 0.050f), _baggieMat);
            var powder = CreatePart("CokePowder", PrimitiveType.Cube, root,
                new Vector3(0f, -0.001f, -0.005f), Vector3.zero, new Vector3(0.036f, 0.007f, 0.030f), _powderMat);
            item.DynamicAccent = powder;
        }

        private static void BuildAmphetamineBlister(Transform root, PsychedelicInteractable item)
        {
            // Metallic foil blister tray + 4 scored speed pills
            CreatePart("BlisterFoil", PrimitiveType.Cube, root,
                new Vector3(0f, -0.003f, 0f), Vector3.zero, new Vector3(0.068f, 0.0025f, 0.042f), _foilMat);
            var pillsRoot = new GameObject("Pills");
            pillsRoot.transform.SetParent(root, false);
            for (int i = 0; i < 4; i++)
            {
                float px = -0.021f + i * 0.014f;
                CreatePart("Pill" + i, PrimitiveType.Cylinder, pillsRoot.transform,
                    new Vector3(px, 0.0025f, (i % 2 == 0) ? 0.008f : -0.008f), Vector3.zero,
                    new Vector3(0.011f, 0.0035f, 0.011f), _pillMat);
            }
            item.DynamicAccent = pillsRoot;
        }

        private static void BuildMethPipe(Transform root, PsychedelicInteractable item)
        {
            // Clear borosilicate oil-burner glass pipe + icy crystal shard inside bulb + torch flash light
            CreatePart("Stem", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0f, -0.020f), new Vector3(90f, 0f, 0f), new Vector3(0.011f, 0.046f, 0.011f), _glassMat);
            CreatePart("Bulb", PrimitiveType.Sphere, root,
                new Vector3(0f, 0f, 0.034f), Vector3.zero, new Vector3(0.034f, 0.034f, 0.034f), _glassMat);
            var crystal = CreatePart("CrystalShard", PrimitiveType.Cube, root,
                new Vector3(0f, -0.008f, 0.034f), new Vector3(18f, 34f, 12f), new Vector3(0.018f, 0.010f, 0.018f), _crystalMethMat);
            item.DynamicAccent = crystal;

            var lightGo = new GameObject("TorchLight");
            lightGo.transform.SetParent(crystal.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.35f, 0.72f, 1.0f); // Blue butane torch glow
            light.range = 0.60f;
            light.intensity = 0f;
            light.enabled = false;
            item.EmberLight = light;
        }

        private static void BuildNitrousCanister(Transform root, PsychedelicInteractable item)
        {
            // Sleek metallic cyan/silver N2O steel charger + inflated balloon on neck
            CreatePart("ChargerBody", PrimitiveType.Cylinder, root,
                new Vector3(0f, -0.018f, 0f), Vector3.zero, new Vector3(0.028f, 0.032f, 0.028f), _nitrousMetalMat);
            CreatePart("ChargerShoulder", PrimitiveType.Sphere, root,
                new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(0.028f, 0.022f, 0.028f), _nitrousMetalMat);
            CreatePart("Nozzle", PrimitiveType.Cylinder, root,
                new Vector3(0f, 0.026f, 0f), Vector3.zero, new Vector3(0.010f, 0.008f, 0.010f), _foilMat);
            var balloon = CreatePart("Balloon", PrimitiveType.Sphere, root,
                new Vector3(0f, 0.058f, 0f), Vector3.zero, new Vector3(0.044f, 0.052f, 0.044f), _balloonMat);
            item.DynamicAccent = balloon;
        }

        public static void SetJointEmber(GameObject ember, Light emberLight, ParticleSystem smoke, bool lit, bool puffing)
        {
            if (ember != null)
            {
                var r = ember.GetComponent<MeshRenderer>();
                if (r != null) r.sharedMaterial = lit ? _emberLitMat : _emberOffMat;
            }
            if (emberLight != null)
            {
                emberLight.enabled = lit;
                if (!lit) emberLight.intensity = 0f;
            }
            if (smoke != null)
            {
                var em = smoke.emission;
                em.rateOverTime = lit ? (puffing ? 11f : 4.5f) : 0f;
                if (lit && !smoke.isPlaying) smoke.Play();
                else if (!lit && smoke.isPlaying) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private static GameObject CreatePart(
            string name, PrimitiveType primitive, Transform parent,
            Vector3 localPos, Vector3 localEuler, Vector3 localScale, Material mat)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localEulerAngles = localEuler;
            go.transform.localScale = localScale;
            var r = go.GetComponent<MeshRenderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private static void EnsureMaterials()
        {
            if (_foilMat != null) return;

            var customBlotterTex = LoadEmbeddedTexture("lsd_blotter.jpg");
            for (int i = 0; i < 3; i++)
            {
                _blotterMats[i] = new Material(StandardShader)
                {
                    mainTexture = customBlotterTex != null ? customBlotterTex : GenerateBlotterTexture(256, i)
                };
                _blotterMats[i].SetFloat("_Glossiness", 0.08f);
                _blotterMats[i].SetFloat("_Metallic", 0f);

                _budMats[i] = new Material(StandardShader) { mainTexture = GenerateBudTexture(128, (CannabisStrain)i) };
                _budMats[i].SetFloat("_Glossiness", 0.24f);
                _budMats[i].SetFloat("_Metallic", 0.02f);
            }

            _foilMat = new Material(StandardShader) { color = new Color(0.84f, 0.86f, 0.90f, 1f) };
            _foilMat.SetFloat("_Metallic", 0.88f);
            _foilMat.SetFloat("_Glossiness", 0.72f);

            _stemMat = new Material(StandardShader) { color = new Color(0.32f, 0.36f, 0.18f, 1f) };
            _stemMat.SetFloat("_Glossiness", 0.10f);

            _paperMat = new Material(StandardShader) { mainTexture = GenerateRollingPaperTexture(64) };
            _paperMat.SetFloat("_Glossiness", 0.05f);

            _filterMat = new Material(StandardShader) { color = new Color(0.82f, 0.75f, 0.60f, 1f) };
            _filterMat.SetFloat("_Glossiness", 0.05f);

            _emberOffMat = new Material(StandardShader) { color = new Color(0.24f, 0.22f, 0.20f, 1f) };
            _emberOffMat.SetFloat("_Glossiness", 0.04f);

            _emberLitMat = new Material(StandardShader) { color = new Color(0.95f, 0.32f, 0.06f, 1f) };
            _emberLitMat.EnableKeyword("_EMISSION");
            _emberLitMat.SetColor("_EmissionColor", new Color(2.2f, 0.62f, 0.08f, 1f));

            _glassMat = CreateTranslucentMaterial(new Color(0.76f, 0.92f, 0.96f, 0.34f), 0.92f, 0.12f);
            _pipeGlassMat = CreateTranslucentMaterial(new Color(0.26f, 0.56f, 0.88f, 0.52f), 0.92f, 0.14f);
            _waterMat = CreateTranslucentMaterial(new Color(0.32f, 0.74f, 0.88f, 0.48f), 0.85f, 0.05f);
            _downstemMat = CreateTranslucentMaterial(new Color(0.66f, 0.78f, 0.82f, 0.56f), 0.82f, 0.15f);
            _amberGlassMat = CreateTranslucentMaterial(new Color(0.66f, 0.34f, 0.08f, 0.66f), 0.90f, 0.08f);
            _lsdLiquidMat = CreateTranslucentMaterial(new Color(0.74f, 0.94f, 1.0f, 0.42f), 0.95f, 0.05f);

            _brownieMat = new Material(StandardShader) { mainTexture = GenerateBrownieTexture(96) };
            _brownieMat.SetFloat("_Glossiness", 0.16f);

            _rubberCapMat = new Material(StandardShader) { color = new Color(0.11f, 0.11f, 0.13f, 1f) };
            _rubberCapMat.SetFloat("_Glossiness", 0.22f);

            _shroomCapMat = new Material(StandardShader) { mainTexture = GenerateShroomCapTexture(96) };
            _shroomCapMat.SetFloat("_Glossiness", 0.14f);
            _shroomStemMat = new Material(StandardShader) { color = new Color(0.78f, 0.76f, 0.72f, 1f) };
            _shroomStemMat.SetFloat("_Glossiness", 0.08f);

            _baggieMat = CreateTranslucentMaterial(new Color(0.88f, 0.93f, 0.98f, 0.32f), 0.80f, 0.05f);
            _powderMat = new Material(StandardShader) { color = new Color(0.96f, 0.97f, 0.99f, 1f) };
            _powderMat.SetFloat("_Glossiness", 0.35f);

            _pillMat = new Material(StandardShader) { color = new Color(0.76f, 0.88f, 0.98f, 1f) };
            _pillMat.SetFloat("_Glossiness", 0.42f);

            _crystalMethMat = CreateTranslucentMaterial(new Color(0.80f, 0.94f, 1.0f, 0.72f), 0.96f, 0.10f);

            _nitrousMetalMat = new Material(StandardShader) { color = new Color(0.24f, 0.66f, 0.84f, 1f) };
            _nitrousMetalMat.SetFloat("_Metallic", 0.82f);
            _nitrousMetalMat.SetFloat("_Glossiness", 0.78f);

            _balloonMat = new Material(StandardShader) { color = new Color(0.94f, 0.28f, 0.56f, 1f) };
            _balloonMat.SetFloat("_Glossiness", 0.45f);

            var pSh = Shader.Find("Particles/Alpha Blended") ?? Shader.Find("Sprites/Default");
            if (pSh != null)
                _smokeParticleMat = new Material(pSh) { color = new Color(0.88f, 0.90f, 0.94f, 0.28f) };
        }

        private static Material CreateTranslucentMaterial(Color color, float gloss, float metallic)
        {
            var m = new Material(StandardShader) { color = color };
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.DisableKeyword("_ALPHATEST_ON");
            m.DisableKeyword("_ALPHABLEND_ON");
            m.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            m.renderQueue = 3000;
            m.SetFloat("_Glossiness", gloss);
            m.SetFloat("_Metallic", metallic);
            return m;
        }

        private static Texture2D LoadEmbeddedTexture(string resourceName)
        {
            try
            {
                var asm = Assembly.GetExecutingAssembly();
                using (Stream s = asm.GetManifestResourceStream(resourceName))
                {
                    if (s == null) return null;
                    byte[] data = new byte[s.Length];
                    int read = 0;
                    while (read < data.Length)
                    {
                        int n = s.Read(data, read, data.Length - read);
                        if (n <= 0) break;
                        read += n;
                    }
                    var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true)
                    {
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = FilterMode.Bilinear
                    };
                    if (ImageConversion.LoadImage(tex, data, false))
                        return tex;
                }
            }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"Failed to load embedded texture {resourceName}: {ex.Message}");
            }
            return null;
        }

        private static Texture2D GenerateBlotterTexture(int size, int variant)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[size * size];

            for (int y = 0; y < size; y++)
            {
                float v = (y + 0.5f) / size * 2f - 1f;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = Mathf.Atan2(v, u);
                    Color c;

                    if (variant == 1)
                    {
                        float skyT = Mathf.Clamp01((v + 1f) * 0.5f);
                        c = Color.Lerp(new Color(0.95f, 0.42f, 0.20f), new Color(0.18f, 0.14f, 0.54f), skyT);
                        float mountain = -0.35f + 0.18f * Mathf.Sin(u * 4.2f) + 0.08f * Mathf.Cos(u * 9.5f);
                        if (v < mountain) c = new Color(0.08f, 0.07f, 0.14f);
                        float sunD = Mathf.Sqrt((u - 0.1f) * (u - 0.1f) + (v - 0.35f) * (v - 0.35f));
                        if (sunD < 0.26f)
                            c = Color.Lerp(new Color(1f, 0.92f, 0.38f), new Color(1f, 0.48f, 0.12f), sunD / 0.26f);
                    }
                    else if (variant == 2)
                    {
                        float iris = Mathf.Sqrt(u * u + v * v * 1.45f);
                        float rings = 0.5f + 0.5f * Mathf.Sin(iris * 24f + a * 6f);
                        c = Color.HSVToRGB(Mathf.Repeat(0.54f + rings * 0.28f + r * 0.18f, 1f), 0.82f, 0.72f);
                        if (iris < 0.32f)
                            c = Color.HSVToRGB(Mathf.Repeat(0.75f + Mathf.Abs(Mathf.Sin(a * 16f)) * 0.15f, 1f), 0.88f, 0.90f);
                        if (r < 0.14f)
                            c = new Color(0.05f, 0.04f, 0.10f);
                    }
                    else
                    {
                        float rays = 0.5f + 0.5f * Mathf.Sin(a * 12f + r * 6f);
                        float rings = 0.5f + 0.5f * Mathf.Cos(r * 22f);
                        float hue = Mathf.Repeat(0.68f + r * 0.28f + rays * 0.12f, 1f);
                        float val = r < 0.22f ? 0.96f : (0.36f + 0.44f * rays * (0.6f + 0.4f * rings));
                        c = Color.HSVToRGB(hue, r < 0.24f ? 0.92f : 0.78f, val);
                        if (r < 0.21f)
                            c = Color.Lerp(new Color(1.0f, 0.86f, 0.22f), new Color(1.0f, 0.52f, 0.12f), r / 0.21f);
                    }

                    float edge = Mathf.Max(Mathf.Abs(u), Mathf.Abs(v));
                    if (edge > 0.88f)
                    {
                        bool notch = ((x / 10) + (y / 10)) % 2 == 0;
                        c = notch ? new Color(0.95f, 0.93f, 0.86f) : new Color(0.76f, 0.72f, 0.66f);
                    }

                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D GenerateBudTexture(int size, CannabisStrain strain)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];

            Color darkBase, lightBase, accentColor;
            if (strain == CannabisStrain.Sativa)
            {
                darkBase = new Color(0.20f, 0.42f, 0.12f);
                lightBase = new Color(0.42f, 0.68f, 0.22f);
                accentColor = new Color(0.92f, 0.48f, 0.08f);
            }
            else if (strain == CannabisStrain.Indica)
            {
                darkBase = new Color(0.11f, 0.24f, 0.10f);
                lightBase = new Color(0.24f, 0.42f, 0.18f);
                accentColor = new Color(0.32f, 0.14f, 0.38f);
            }
            else
            {
                darkBase = new Color(0.14f, 0.30f, 0.10f);
                lightBase = new Color(0.32f, 0.54f, 0.18f);
                accentColor = new Color(0.22f, 0.14f, 0.26f);
            }

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n1 = Mathf.PerlinNoise(x * 0.12f + 3.1f, y * 0.12f + 1.7f);
                    float n2 = Mathf.PerlinNoise(x * 0.29f + 11.4f, y * 0.29f + 7.2f);
                    float h = ((x * 73856093) ^ (y * 19349663)) & 0xFF;

                    Color c = Color.Lerp(darkBase, lightBase, n1);
                    if (n2 < 0.28f)
                        c = Color.Lerp(c, accentColor, (0.28f - n2) * 2.5f);
                    if (n2 > 0.73f && h > 160)
                        c = new Color(0.88f, 0.45f, 0.10f);
                    else if (h > 238)
                        c = Color.Lerp(c, new Color(0.93f, 0.97f, 0.90f), 0.74f);

                    px[y * size + x] = c;
                }
            }

            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D GenerateRollingPaperTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.25f, y * 0.25f);
                    float line = (y % 8 == 0) ? 0.94f : 1f;
                    float v = (0.86f + n * 0.08f) * line;
                    px[y * size + x] = new Color(v, v * 0.95f, v * 0.84f, 1f);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D GenerateBrownieTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.18f + 2.3f, y * 0.18f + 5.1f);
                    float crumb = Mathf.PerlinNoise(x * 0.45f, y * 0.45f);
                    Color c = Color.Lerp(new Color(0.16f, 0.09f, 0.05f), new Color(0.28f, 0.16f, 0.09f), n);
                    if (crumb > 0.78f) c = Color.Lerp(c, new Color(0.18f, 0.28f, 0.11f), 0.35f);
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        private static Texture2D GenerateShroomCapTexture(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float n = Mathf.PerlinNoise(x * 0.16f + 4.2f, y * 0.16f + 8.1f);
                    float flecks = Mathf.PerlinNoise(x * 0.55f, y * 0.55f);
                    Color c = Color.Lerp(new Color(0.56f, 0.36f, 0.16f), new Color(0.84f, 0.64f, 0.32f), n);
                    if (flecks > 0.76f) c = Color.Lerp(c, new Color(0.94f, 0.88f, 0.76f), 0.55f);
                    px[y * size + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }
    }
}
