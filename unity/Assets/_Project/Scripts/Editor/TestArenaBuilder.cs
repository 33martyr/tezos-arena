using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using TezosArena.Camera;
using TezosArena.Core;
using TezosArena.Input;
using TezosArena.Player;
using TezosArena.RiftGate;
using TezosArena.UI;

namespace TezosArena.Editor
{
    /// <summary>
    /// Generates Milestone 2's stylized 3D TestArena.unity, articulated original alien mechanic hero,
    /// Captain Scrapbeard Prototype Boss Totem, 4-mode ThirdPersonCameraRig, and exports a verified Brotli WebGL build.
    /// </summary>
    public static class TestArenaBuilder
    {
        private const string TestArenaScenePath = "Assets/_Project/Scenes/TestArena.unity";
        private const string SmokeScenePath = "Assets/_Project/Scenes/SmokeTest.unity";
        private const string MaterialsDir = "Assets/_Project/Art/Materials";
        private const string TexturesDir = "Assets/_Project/Art/Textures";
        private const string WorldsDir = "Assets/_Project/ScriptableObjects/Worlds";
        private const string WebGLBuildDir = "Builds/WebGL";
        private const int IgnoreRaycastLayer = 2;

        [MenuItem("TezosArena/Milestone 2/Create TestArena Scene")]
        public static void CreateTestArenaSceneOnly()
        {
            AnimationRigFactory.ResetSessionCache();
            ConfigureWebGLPlayerSettings();
            BuildTestArenaScene();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TezosArena] Milestone 2 TestArena.unity generated.");
        }

        [MenuItem("TezosArena/Milestone 2/Build Milestone 2 WebGL")]
        public static void BuildMilestone2WebGL()
        {
            CreateTestArenaSceneOnly();
            ExportWebGL();
        }

        public static void ConfigureWebGLPlayerSettings()
        {
            PlayerSettings.companyName = "TezosArena";
            PlayerSettings.productName = "TEZOS ARENA";
            PlayerSettings.bundleVersion = "0.2.0-m2";
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            EditorSettings.serializationMode = SerializationMode.ForceText;

            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.WebGL, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.WebGL, new[] { GraphicsDeviceType.OpenGLES3 });

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.template = "PROJECT:TezosArena";
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.showDiagnostics = false;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;

            PropertyInfo wasm2023 = typeof(PlayerSettings.WebGL).GetProperty("wasm2023", BindingFlags.Public | BindingFlags.Static);
            if (wasm2023 != null && wasm2023.CanWrite)
            {
                wasm2023.SetValue(null, true);
            }

            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.WebGL, ManagedStrippingLevel.Minimal);

            if (GraphicsSettings.defaultRenderPipeline == null)
            {
                UniversalRenderPipelineAsset rp =
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset") ??
                    AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
                if (rp != null) GraphicsSettings.defaultRenderPipeline = rp;
            }
        }

        public static Material MakeUrpMat(string name, Color color, float smoothness = 0.35f, float metallic = 0f, Color? emission = null)
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/{name}.mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit shader not found.");

            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = shader;
            }

            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (emission.HasValue)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", emission.Value);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static GameObject AddPart(
            Transform parent,
            string name,
            PrimitiveType primitive,
            Vector3 localPos,
            Vector3 localScale,
            Material mat,
            Vector3? localEuler = null,
            bool removeCollider = true,
            int layer = 0)
        {
            GameObject go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.layer = layer;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            if (localEuler.HasValue) go.transform.localRotation = Quaternion.Euler(localEuler.Value);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (removeCollider)
            {
                Collider c = go.GetComponent<Collider>();
                if (c != null) UnityEngine.Object.DestroyImmediate(c);
            }
            return go;
        }

        private static GameObject CreateSanctuaryEnergyBeam(Transform parent, string name, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 diff = b - a;
            float dist = diff.magnitude;
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = name;
            beam.transform.SetParent(parent, false);
            beam.transform.position = (a + b) * 0.5f;
            if (dist > 0.001f) beam.transform.rotation = Quaternion.LookRotation(diff.normalized, Vector3.up);
            beam.transform.localScale = new Vector3(thickness, thickness, dist);
            UnityEngine.Object.DestroyImmediate(beam.GetComponent<Collider>());
            Renderer r = beam.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return beam;
        }

        private static void BuildSanctuarySkyVessel(
            Transform parent,
            string name,
            Vector3 worldPos,
            Vector3 lookTarget,
            float scale,
            float phaseOffset,
            Material matHull,
            Material matWood,
            Material matBrass,
            Material matLamp,
            Material matThruster)
        {
            GameObject ship = new GameObject(name);
            ship.transform.SetParent(parent, false);
            ship.transform.position = worldPos;
            Vector3 flatLook = new Vector3(lookTarget.x, worldPos.y, lookTarget.z) - worldPos;
            if (flatLook.sqrMagnitude > 0.01f)
            {
                ship.transform.rotation = Quaternion.LookRotation(flatLook.normalized, Vector3.up);
            }
            ship.transform.localScale = Vector3.one * scale;

            // Sleek Raider Sky-Frigate / Galleon silhouette (prow, armored hull, timber upper deck, bridge cabin, outrigger wings, twin plasma thrusters)
            AddPart(ship.transform, "MainHull",       PrimitiveType.Cube,     new Vector3(0f, -1.5f, 0f),     new Vector3(7.6f, 2.6f, 19.5f), matHull, null, true);
            AddPart(ship.transform, "BowProw",        PrimitiveType.Cube,     new Vector3(0f, -1.1f, 10.6f),  new Vector3(4.6f, 1.8f, 4.2f),  matBrass, new Vector3(-12f, 0f, 0f), true);
            AddPart(ship.transform, "TimberMainDeck", PrimitiveType.Cube,     new Vector3(0f, -0.05f, 0.2f),  new Vector3(7.0f, 0.42f, 18.2f),matWood, null, true);
            AddPart(ship.transform, "CommandBridge",  PrimitiveType.Cube,     new Vector3(0f, 1.85f, -3.8f),  new Vector3(5.6f, 2.6f, 6.8f),  matHull, null, true);
            AddPart(ship.transform, "BridgeVisor",    PrimitiveType.Cube,     new Vector3(0f, 2.15f, -0.32f), new Vector3(4.8f, 0.72f, 0.28f),matLamp, null, true);
            AddPart(ship.transform, "BridgeCanopy",   PrimitiveType.Cube,     new Vector3(0f, 3.35f, -3.6f),  new Vector3(6.4f, 0.55f, 7.6f), matBrass, null, true);
            AddPart(ship.transform, "OutriggerWingL", PrimitiveType.Cube,     new Vector3(-5.8f, -1.2f, -1.5f),new Vector3(4.4f, 0.48f, 8.4f),matHull, new Vector3(0f, 8f, -10f), true);
            AddPart(ship.transform, "OutriggerWingR", PrimitiveType.Cube,     new Vector3( 5.8f, -1.2f, -1.5f),new Vector3(4.4f, 0.48f, 8.4f),matHull, new Vector3(0f, -8f, 10f), true);
            AddPart(ship.transform, "SolarMast",      PrimitiveType.Cylinder, new Vector3(0f, 5.8f, -2.5f),   new Vector3(0.42f, 2.5f, 0.42f),matBrass, null, true);
            AddPart(ship.transform, "MastBeacon",     PrimitiveType.Sphere,   new Vector3(0f, 8.4f, -2.5f),   new Vector3(0.95f, 0.95f, 0.95f),matThruster, null, true);

            for (int l = -1; l <= 1; l++)
            {
                AddPart(ship.transform, $"PortLamp_{l}", PrimitiveType.Sphere, new Vector3(-3.85f, -0.9f, l * 5.2f), new Vector3(0.55f, 0.55f, 0.55f), matLamp, null, true);
                AddPart(ship.transform, $"StarLamp_{l}", PrimitiveType.Sphere, new Vector3( 3.85f, -0.9f, l * 5.2f), new Vector3(0.55f, 0.55f, 0.55f), matLamp, null, true);
            }

            Transform[] flames = new Transform[2];
            float[] tx = { -4.6f, 4.6f };
            for (int t = 0; t < 2; t++)
            {
                AddPart(ship.transform, $"EngineNacelle_{t}", PrimitiveType.Cylinder, new Vector3(tx[t], -2.6f, -1.5f), new Vector3(2.2f, 1.15f, 2.2f), matHull, null, true);
                GameObject flame = AddPart(ship.transform, $"EnginePlume_{t}", PrimitiveType.Cylinder, new Vector3(tx[t], -5.4f, -1.5f), new Vector3(1.55f, 2.4f, 1.55f), matThruster, null, true);
                flames[t] = flame.transform;
            }

            FloatingSpectatorBarge floater = ship.AddComponent<FloatingSpectatorBarge>();
            floater.thrusterFlames = flames;
            floater.phaseOffset = phaseOffset;
        }

        private static void Build3DDisplayRifle(Transform parent, string name, Vector3 localPos, Vector3 localEuler, Material matBody, Material matBrass, Material matElementGlow)
        {
            GameObject gun = new GameObject(name);
            gun.transform.SetParent(parent, false);
            gun.transform.localPosition = localPos;
            gun.transform.localRotation = Quaternion.Euler(localEuler);

            AddPart(gun.transform, "Receiver",   PrimitiveType.Cube,     Vector3.zero,                     new Vector3(0.18f, 0.24f, 0.78f), matBody, null, true);
            AddPart(gun.transform, "Stock",      PrimitiveType.Cube,     new Vector3(0f, -0.06f, -0.48f),  new Vector3(0.14f, 0.20f, 0.34f), matBrass, null, true);
            AddPart(gun.transform, "TopBarrel",  PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0.58f),    new Vector3(0.09f, 0.34f, 0.09f), matBody, new Vector3(90f, 0f, 0f), true);
            AddPart(gun.transform, "UnderCoil",  PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0.50f),   new Vector3(0.11f, 0.28f, 0.11f), matElementGlow, new Vector3(90f, 0f, 0f), true);
            AddPart(gun.transform, "PowerCell",  PrimitiveType.Sphere,   new Vector3(0f, 0.16f, 0.05f),    new Vector3(0.16f, 0.14f, 0.28f), matElementGlow, null, true);
        }

        private static void BuildTestArenaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var worldReactiveRenderers = new System.Collections.Generic.List<Renderer>();

            // =========================================================================
            // 0. PREMIUM SKY-CITADEL LIGHTING, PROCEDURAL SKYBOX & URP ACES/BLOOM
            // =========================================================================
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.32f, 0.48f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.24f, 0.32f, 0.48f);
            RenderSettings.ambientGroundColor = new Color(0.11f, 0.12f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.10f, 0.28f, 0.46f);
            RenderSettings.fogStartDistance = 95f;
            RenderSettings.fogEndDistance = 320f;

            GameObject sunGo = new GameObject("CitadelDirectionalSun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.91f, 0.76f);
            sun.intensity = 1.92f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(40f, -32f, 0f);

            // Stylized Normal-Mapped PBR Materials + Rich HDR Bloom Accents
            Material matDeckSteel = MakeUrpMat("Mat_ArenaDeck", new Color(0.24f, 0.29f, 0.39f), 0.50f, 0.36f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matDeckSteel, "HexDeck", new Vector2(22f, 22f));

            Material matSlateArmor = MakeUrpMat("Mat_ArenaWallMetal", new Color(0.16f, 0.20f, 0.29f), 0.60f, 0.54f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matSlateArmor, "SciFiPanel", new Vector2(6f, 6f));

            Material matSandstone = MakeUrpMat("Mat_ArenaSandstone", new Color(0.68f, 0.55f, 0.40f), 0.34f, 0.10f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matSandstone, "SciFiPanel", new Vector2(8f, 8f));

            Material matDeckTimber = MakeUrpMat("Mat_SanctuaryPromenadeWood", new Color(0.48f, 0.32f, 0.19f), 0.34f, 0.08f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matDeckTimber, "WoodPlanks", new Vector2(14f, 14f));

            Material matOcean = PremiumVisualsFactory.CreateOrUpdateOceanMaterial(
                "Mat_SanctuaryOcean",
                new Color(0.02f, 0.13f, 0.27f),
                new Color(0.05f, 0.52f, 0.72f),
                new Color(0.36f, 0.95f, 1.00f));

            Material matTrimCyan    = MakeUrpMat("Mat_GlowCyan",       new Color(0.14f, 0.94f, 1.00f), 0.88f, 0f, new Color(0.20f, 1.85f, 2.35f));
            Material matGlowPurple  = MakeUrpMat("Mat_GlowPurple",     new Color(0.70f, 0.28f, 1.00f), 0.88f, 0f, new Color(1.40f, 0.44f, 2.25f));
            Material matHazardAmber = MakeUrpMat("Mat_HazardAmber",    new Color(1.00f, 0.66f, 0.14f), 0.75f, 0f, new Color(1.85f, 0.95f, 0.16f));
            Material matWarmLamp    = MakeUrpMat("Mat_SanctuaryLamp",  new Color(1.00f, 0.90f, 0.64f), 0.90f, 0f, new Color(2.35f, 1.80f, 0.82f));
            Material matWorldRune   = MakeUrpMat("Mat_SanctuaryWorldRune", new Color(0.18f, 0.94f, 1.00f), 0.90f, 0f, new Color(0.24f, 1.95f, 2.40f));

            Material matBossIron  = MakeUrpMat("Mat_BossIron",  new Color(0.22f, 0.24f, 0.32f), 0.60f, 0.70f);
            Material matBossBrass = MakeUrpMat("Mat_BossBrass", new Color(0.84f, 0.60f, 0.22f), 0.70f, 0.74f);
            Material matBarrelRed = MakeUrpMat("Mat_HubExplosiveBarrelRed", new Color(0.88f, 0.15f, 0.11f), 0.50f, 0.22f, new Color(0.35f, 0.04f, 0.02f));

            Material matHydroOrb   = MakeUrpMat("Mat_ShopHydroOrb",   new Color(0.08f, 0.58f, 1.00f), 0.90f, 0f, new Color(0.15f, 1.45f, 3.20f));
            Material matFireOrb    = MakeUrpMat("Mat_ShopFireOrb",    new Color(1.00f, 0.38f, 0.06f), 0.90f, 0f, new Color(3.20f, 1.05f, 0.12f));
            Material matIceOrb     = MakeUrpMat("Mat_ShopIceOrb",     new Color(0.55f, 0.96f, 1.00f), 0.92f, 0f, new Color(0.85f, 2.55f, 3.20f));
            Material matElectroOrb = MakeUrpMat("Mat_ShopElectroOrb", new Color(1.00f, 0.84f, 0.16f), 0.90f, 0f, new Color(3.10f, 2.25f, 0.22f));

            RiftWorldCatalog worldCatalog = CreateOrUpdateRiftWorldCatalog();
            Material matPortalSurface = CreateOrUpdatePortalMaterial();
            Material matRiftParticle = CreateOrUpdateParticleMaterial();

            // =========================================================================
            // 1. FLOATING 108m SKY-CITADEL COMMAND DECK & CONCENTRIC PLAZA INLAYS
            // =========================================================================
            GameObject env = new GameObject("GrandSanctuaryCitadel");

            // Expansive animated turquoise ocean far beneath the floating Sky-Citadel
            AddPart(env.transform, "TurquoiseOcean", PrimitiveType.Plane, new Vector3(0f, -14.5f, 0f), new Vector3(86f, 1f, 86f), matOcean, null, true);

            // Sculpted 108m-diameter circular Citadel Command Deck (exact MeshCollider!) + stepped floating under-hull
            GameObject mainDeck = AddPart(env.transform, "CitadelMainDeck", PrimitiveType.Cylinder, new Vector3(0f, -1.0f, 0f), new Vector3(108f, 1.0f, 108f), matDeckSteel, null, true);
            mainDeck.AddComponent<MeshCollider>();
            AddPart(env.transform, "CitadelUnderHull_Upper", PrimitiveType.Cylinder, new Vector3(0f, -4.6f, 0f), new Vector3(92f, 2.8f, 92f), matSlateArmor, null, true);
            AddPart(env.transform, "CitadelUnderHull_Lower", PrimitiveType.Cylinder, new Vector3(0f, -8.8f, 0f), new Vector3(64f, 2.4f, 64f), matBossIron, null, true);
            AddPart(env.transform, "CitadelUnderReactorRing", PrimitiveType.Cylinder, new Vector3(0f, -6.2f, 0f), new Vector3(78f, 0.28f, 78f), matTrimCyan, null, true);

            // Concentric architectural plaza medallions & recessed glowing HDR rings
            AddPart(env.transform, "PlazaOuterRingGlow", PrimitiveType.Cylinder, new Vector3(0f, 0.014f, 0f), new Vector3(86f, 0.014f, 86f), matTrimCyan, null, true);
            AddPart(env.transform, "PlazaOuterRingMask", PrimitiveType.Cylinder, new Vector3(0f, 0.020f, 0f), new Vector3(84.6f, 0.014f, 84.6f), matDeckSteel, null, true);
            AddPart(env.transform, "PlazaMidTimberRing", PrimitiveType.Cylinder, new Vector3(0f, 0.026f, 0f), new Vector3(56f, 0.014f, 56f), matDeckTimber, null, true);
            GameObject midWorldRing = AddPart(env.transform, "PlazaMidWorldGlow", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0f), new Vector3(46f, 0.014f, 46f), matWorldRune, null, true);
            worldReactiveRenderers.Add(midWorldRing.GetComponent<Renderer>());
            AddPart(env.transform, "PlazaInnerCourt", PrimitiveType.Cylinder, new Vector3(0f, 0.038f, 0f), new Vector3(44.6f, 0.014f, 44.6f), matDeckSteel, null, true);

            // South Arrival Starburst Compass Medallion beneath Hero Spawn (0, 0.25, -18.5)
            Vector3 heroSpawnPos = new Vector3(0f, 0.25f, -18.5f);
            AddPart(env.transform, "SpawnCompassBrassOuter", PrimitiveType.Cylinder, new Vector3(0f, 0.044f, -18.5f), new Vector3(13.2f, 0.02f, 13.2f), matBossBrass, null, true);
            AddPart(env.transform, "SpawnCompassGlowRing",   PrimitiveType.Cylinder, new Vector3(0f, 0.050f, -18.5f), new Vector3(11.6f, 0.02f, 11.6f), matTrimCyan, null, true);
            AddPart(env.transform, "SpawnCompassCoreSlate",  PrimitiveType.Cylinder, new Vector3(0f, 0.056f, -18.5f), new Vector3(10.6f, 0.02f, 10.6f), matSlateArmor, null, true);
            for (int sp = 0; sp < 4; sp++)
            {
                AddPart(env.transform, $"SpawnCompassSpoke_{sp}", PrimitiveType.Cube, new Vector3(0f, 0.064f, -18.5f), new Vector3(0.42f, 0.02f, 12.8f), matBossBrass, new Vector3(0f, sp * 45f, 0f), true);
            }

            // Grand Ceremonial Rift Promenade leading unobstructed from Spawn Medallion (-12.5) to Rift Gate Altar (+12.5)!
            AddPart(env.transform, "GrandPromenadeRunner", PrimitiveType.Cube, new Vector3(0f, 0.052f, -2.5f), new Vector3(8.6f, 0.04f, 21f), matDeckTimber, null, true);
            AddPart(env.transform, "PromenadeBrassTrimL",  PrimitiveType.Cube, new Vector3(-4.55f, 0.065f, -2.5f), new Vector3(0.45f, 0.06f, 21.4f), matBossBrass, null, true);
            AddPart(env.transform, "PromenadeBrassTrimR",  PrimitiveType.Cube, new Vector3( 4.55f, 0.065f, -2.5f), new Vector3(0.45f, 0.06f, 21.4f), matBossBrass, null, true);
            GameObject promRuneL = AddPart(env.transform, "PromenadeWorldConduitL", PrimitiveType.Cube, new Vector3(-4.05f, 0.072f, -2.5f), new Vector3(0.34f, 0.05f, 21.2f), matWorldRune, null, true);
            GameObject promRuneR = AddPart(env.transform, "PromenadeWorldConduitR", PrimitiveType.Cube, new Vector3( 4.05f, 0.072f, -2.5f), new Vector3(0.34f, 0.05f, 21.2f), matWorldRune, null, true);
            worldReactiveRenderers.Add(promRuneL.GetComponent<Renderer>());
            worldReactiveRenderers.Add(promRuneR.GetComponent<Renderer>());

            // 6 Sculpted Winged Promenade Light-Arches framing the ceremonial approach (world-reactive crystal lanterns!)
            float[] archZs = { -10.5f, -3.5f, 3.5f };
            for (int side = -1; side <= 1; side += 2)
            {
                for (int r = 0; r < archZs.Length; r++)
                {
                    GameObject archPylon = new GameObject($"PromenadeWingPylon_{side}_{r}");
                    archPylon.transform.SetParent(env.transform, false);
                    archPylon.transform.position = new Vector3(side * 7.4f, 0f, archZs[r]);

                    AddPart(archPylon.transform, "BasePedestal", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(1.9f, 0.35f, 1.9f), matBossBrass, null, false);
                    AddPart(archPylon.transform, "MainColumn",   PrimitiveType.Cube,     new Vector3(0f, 3.2f, 0f),  new Vector3(1.15f, 5.4f, 1.15f), matSlateArmor, null, false);
                    AddPart(archPylon.transform, "InwardWing",   PrimitiveType.Cube,     new Vector3(-side * 0.85f, 5.65f, 0f), new Vector3(2.2f, 0.55f, 0.85f), matBossBrass, new Vector3(0f, 0f, -side * 18f), true);
                    GameObject lantern = AddPart(archPylon.transform, "WorldCrystalLantern", PrimitiveType.Sphere, new Vector3(-side * 1.45f, 4.95f, 0f), new Vector3(0.68f, 0.95f, 0.68f), matWorldRune, null, true);
                    worldReactiveRenderers.Add(lantern.GetComponent<Renderer>());
                }
            }

            // =========================================================================
            // 1B. 16 PERIMETER CITADEL BASTIONS, PLASMA BALUSTRADES & 4 MONUMENTAL 28m SPIRE TOWERS
            // =========================================================================
            const int perimSides = 16;
            const float perimRadius = 51.6f;
            Vector3[] bastionPts = new Vector3[perimSides];
            for (int i = 0; i < perimSides; i++)
            {
                float ang = (i * 360f / perimSides + 11.25f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(ang) * perimRadius, 0f, Mathf.Cos(ang) * perimRadius);
                bastionPts[i] = pos;

                AddPart(env.transform, $"PerimeterBastion_{i}", PrimitiveType.Cylinder, pos + Vector3.up * 1.85f, new Vector3(2.1f, 1.85f, 2.1f), matSlateArmor, null, false);
                AddPart(env.transform, $"BastionBrassCollar_{i}", PrimitiveType.Cylinder, pos + Vector3.up * 3.65f, new Vector3(2.35f, 0.22f, 2.35f), matBossBrass, null, true);
                AddPart(env.transform, $"BastionBeaconOrb_{i}", PrimitiveType.Sphere, pos + Vector3.up * 4.35f, new Vector3(1.05f, 1.05f, 1.05f), i % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);
            }

            for (int i = 0; i < perimSides; i++)
            {
                Vector3 a = bastionPts[i];
                Vector3 b = bastionPts[(i + 1) % perimSides];
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = b - a;
                float segLen = dir.magnitude;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);

                // Clean safety barrier collider + sleek dual-rail plasma balustrade so the ocean & skyships remain fully visible!
                GameObject railCol = new GameObject($"CitadelBalustradeCollider_{i}");
                railCol.transform.SetParent(env.transform, false);
                railCol.transform.SetPositionAndRotation(mid + Vector3.up * 2.5f, rot);
                BoxCollider bc = railCol.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.75f, 5.0f, segLen);

                AddPart(env.transform, $"CurbPlinth_{i}", PrimitiveType.Cube, mid + Vector3.up * 0.32f, new Vector3(1.1f, 0.64f, segLen), matSlateArmor, rot.eulerAngles, true);
                Material railMat = (i % 2 == 0) ? matTrimCyan : matGlowPurple;
                CreateSanctuaryEnergyBeam(env.transform, $"BalustradeRailLow_{i}",  a + Vector3.up * 1.15f, b + Vector3.up * 1.15f, 0.16f, railMat);
                CreateSanctuaryEnergyBeam(env.transform, $"BalustradeRailHigh_{i}", a + Vector3.up * 2.25f, b + Vector3.up * 2.25f, 0.18f, railMat);
            }

            // 4 Monumental 28m Citadel Spire Towers with spinning floating crystal beacons!
            float[] spireAnglesDeg = { 42f, 138f, 222f, 318f };
            for (int c = 0; c < spireAnglesDeg.Length; c++)
            {
                float rad = spireAnglesDeg[c] * Mathf.Deg2Rad;
                Vector3 spPos = new Vector3(Mathf.Sin(rad) * 48.5f, 0f, Mathf.Cos(rad) * 48.5f);
                GameObject tower = new GameObject($"CitadelGrandSpire_{c}");
                tower.transform.SetParent(env.transform, false);
                tower.transform.position = spPos;
                tower.transform.LookAt(new Vector3(0f, 0f, 0f));

                AddPart(tower.transform, "BastionBase",    PrimitiveType.Cylinder, new Vector3(0f, 2.4f, 0f),  new Vector3(7.2f, 2.4f, 7.2f), matSlateArmor, null, false);
                AddPart(tower.transform, "BrassBaseTrim",  PrimitiveType.Cylinder, new Vector3(0f, 4.9f, 0f),  new Vector3(7.6f, 0.35f, 7.6f), matBossBrass, null, true);
                AddPart(tower.transform, "MidTowerShaft",  PrimitiveType.Cube,     new Vector3(0f, 13.0f, 0f), new Vector3(4.2f, 16.0f, 4.2f), matSlateArmor, new Vector3(0f, 45f, 0f), false);
                AddPart(tower.transform, "VerticalGlowF",  PrimitiveType.Cube,     new Vector3(0f, 13.0f, 2.2f), new Vector3(0.45f, 14.5f, 0.35f), c % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);
                AddPart(tower.transform, "CrownPlatform",  PrimitiveType.Cylinder, new Vector3(0f, 21.4f, 0f), new Vector3(6.2f, 0.55f, 6.2f), matBossBrass, null, true);

                GameObject spireCore = AddPart(tower.transform, "BeaconCore", PrimitiveType.Sphere, new Vector3(0f, 24.6f, 0f), new Vector3(2.4f, 3.2f, 2.4f), c % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);
                GameObject spireOrbit = new GameObject("BeaconOrbitRing");
                spireOrbit.transform.SetParent(tower.transform, false);
                spireOrbit.transform.localPosition = new Vector3(0f, 24.6f, 0f);
                for (int k = 0; k < 4; k++)
                {
                    float ka = k * 90f * Mathf.Deg2Rad;
                    AddPart(spireOrbit.transform, $"Fin_{k}", PrimitiveType.Cube, new Vector3(Mathf.Cos(ka) * 2.8f, 0f, Mathf.Sin(ka) * 2.8f), new Vector3(0.45f, 1.8f, 0.45f), matBossBrass, null, true);
                }
                BossTotemSpinner towerSpin = tower.AddComponent<BossTotemSpinner>();
                towerSpin.ringTransform = spireOrbit.transform;
                towerSpin.coreTransform = spireCore.transform;

                AddPart(tower.transform, "SkyEnergyNeedle", PrimitiveType.Cylinder, new Vector3(0f, 31.0f, 0f), new Vector3(0.36f, 5.2f, 0.36f), c % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);
            }

            // =========================================================================
            // 2. THE RIFT GATE SANCTUARY ALTAR — CENTRAL DIMENSIONAL LEVEL-SELECT PORTAL
            // Preserves the iconic central dark-metal archway frame while crowning it with
            // twin Astral Conduit Obelisks, world-reactive dais runes & a spinning Astrolabe!
            // =========================================================================
            GameObject altarDais = new GameObject("RiftGateSanctuaryDais");
            altarDais.transform.SetParent(env.transform, false);
            altarDais.transform.position = new Vector3(0f, 0f, 12.5f);

            GameObject daisStep1 = AddPart(altarDais.transform, "AltarStepOuter", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 0f), new Vector3(21.5f, 0.04f, 21.5f), matSlateArmor, null, true);
            daisStep1.AddComponent<MeshCollider>();
            GameObject altarGlow1 = AddPart(altarDais.transform, "AltarWorldRingOuter", PrimitiveType.Cylinder, new Vector3(0f, 0.085f, 0f), new Vector3(19.6f, 0.02f, 19.6f), matWorldRune, null, true);
            worldReactiveRenderers.Add(altarGlow1.GetComponent<Renderer>());

            GameObject daisStep2 = AddPart(altarDais.transform, "AltarStepInner", PrimitiveType.Cylinder, new Vector3(0f, 0.075f, 0f), new Vector3(18.6f, 0.075f, 18.6f), matDeckSteel, null, true);
            daisStep2.AddComponent<MeshCollider>();
            GameObject altarGlow2 = AddPart(altarDais.transform, "AltarWorldRingInner", PrimitiveType.Cylinder, new Vector3(0f, 0.155f, 0f), new Vector3(13.8f, 0.015f, 13.8f), matWorldRune, null, true);
            worldReactiveRenderers.Add(altarGlow2.GetComponent<Renderer>());
            AddPart(altarDais.transform, "AltarInnerCoreMask", PrimitiveType.Cylinder, new Vector3(0f, 0.162f, 0f), new Vector3(12.8f, 0.012f, 12.8f), matSlateArmor, null, true);

            GameObject riftRoot = new GameObject("RiftGate");
            riftRoot.transform.position = new Vector3(0f, 0.16f, 12.5f);

            // Recognizable central portal frame upgraded with sculpted brass collars & buttress ribs
            AddPart(riftRoot.transform, "RiftFrame_PillarLeft",  PrimitiveType.Cube, new Vector3(-4.5f, 2.6f, 0f), new Vector3(1.45f, 5.2f, 1.45f), matSlateArmor, null, false);
            AddPart(riftRoot.transform, "RiftFrame_PillarRight", PrimitiveType.Cube, new Vector3( 4.5f, 2.6f, 0f), new Vector3(1.45f, 5.2f, 1.45f), matSlateArmor, null, false);
            AddPart(riftRoot.transform, "RiftFrame_BrassBaseL",  PrimitiveType.Cube, new Vector3(-4.5f, 0.42f, 0f), new Vector3(1.85f, 0.65f, 1.85f), matBossBrass, null, true);
            AddPart(riftRoot.transform, "RiftFrame_BrassBaseR",  PrimitiveType.Cube, new Vector3( 4.5f, 0.42f, 0f), new Vector3(1.85f, 0.65f, 1.85f), matBossBrass, null, true);
            AddPart(riftRoot.transform, "RiftFrame_BrassCapL",   PrimitiveType.Cube, new Vector3(-4.5f, 4.85f, 0f), new Vector3(1.78f, 0.38f, 1.78f), matBossBrass, null, true);
            AddPart(riftRoot.transform, "RiftFrame_BrassCapR",   PrimitiveType.Cube, new Vector3( 4.5f, 4.85f, 0f), new Vector3(1.78f, 0.38f, 1.78f), matBossBrass, null, true);
            AddPart(riftRoot.transform, "RiftFrame_TopLintel",   PrimitiveType.Cube, new Vector3(0f, 5.25f, 0f),   new Vector3(11.0f, 1.05f, 1.6f), matSlateArmor, null, false);
            AddPart(riftRoot.transform, "RiftFrame_CrownCrest",  PrimitiveType.Cube, new Vector3(0f, 5.95f, 0f),   new Vector3(5.6f, 0.65f, 1.85f), matBossBrass, null, true);
            AddPart(riftRoot.transform, "RiftFrame_Threshold",   PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f),   new Vector3(8.4f, 0.16f, 1.85f), matSlateArmor, null, false);

            GameObject crownGem = AddPart(riftRoot.transform, "RiftFrame_KeystoneGem", PrimitiveType.Sphere, new Vector3(0f, 5.95f, -0.88f), new Vector3(0.95f, 1.15f, 0.55f), matWorldRune, null, true);
            worldReactiveRenderers.Add(crownGem.GetComponent<Renderer>());

            // Spinning Celestial Astrolabe Crown Halo rising above the Rift Gate lintel
            GameObject astrolabeRoot = new GameObject("RiftAstrolabeCrown");
            astrolabeRoot.transform.SetParent(riftRoot.transform, false);
            astrolabeRoot.transform.localPosition = new Vector3(0f, 7.35f, 0.1f);
            GameObject astroCore = AddPart(astrolabeRoot.transform, "AstrolabeStarCore", PrimitiveType.Sphere, Vector3.zero, new Vector3(0.92f, 0.92f, 0.92f), matWorldRune, null, true);
            worldReactiveRenderers.Add(astroCore.GetComponent<Renderer>());
            GameObject astroRing = new GameObject("AstrolabeSpinRing");
            astroRing.transform.SetParent(astrolabeRoot.transform, false);
            for (int a = 0; a < 8; a++)
            {
                float ang = a * 45f * Mathf.Deg2Rad;
                AddPart(astroRing.transform, $"AstroNode_{a}", PrimitiveType.Cube, new Vector3(Mathf.Cos(ang) * 1.95f, Mathf.Sin(ang) * 1.95f, 0f), new Vector3(0.34f, 0.34f, 0.34f), a % 2 == 0 ? matBossBrass : matWorldRune, new Vector3(0f, 0f, a * 45f), true);
            }
            BossTotemSpinner astroSpinner = astrolabeRoot.AddComponent<BossTotemSpinner>();
            astroSpinner.ringTransform = astroRing.transform;
            astroSpinner.coreTransform = astroCore.transform;

            // Twin Flanking Astral Conduit Obelisks feeding diagonal energy beams straight into the Rift Gate crown!
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 obPos = new Vector3(side * 7.8f, 0f, -0.4f);
                AddPart(riftRoot.transform, $"FlankObeliskBase_{side}",  PrimitiveType.Cylinder, obPos + new Vector3(0f, 0.55f, 0f), new Vector3(2.4f, 0.55f, 2.4f), matBossBrass, null, false);
                AddPart(riftRoot.transform, $"FlankObeliskShaft_{side}", PrimitiveType.Cube,     obPos + new Vector3(0f, 3.85f, 0f), new Vector3(1.45f, 5.8f, 1.45f), matSlateArmor, new Vector3(0f, 0f, -side * 7f), false);
                GameObject obGem = AddPart(riftRoot.transform, $"FlankObeliskCrystal_{side}", PrimitiveType.Sphere, obPos + new Vector3(-side * 0.4f, 7.2f, 0f), new Vector3(1.1f, 1.45f, 1.1f), matWorldRune, null, true);
                worldReactiveRenderers.Add(obGem.GetComponent<Renderer>());

                GameObject feedBeam = CreateSanctuaryEnergyBeam(
                    riftRoot.transform,
                    $"RiftConduitFeedBeam_{side}",
                    riftRoot.transform.TransformPoint(obPos + new Vector3(-side * 0.4f, 7.2f, 0f)),
                    riftRoot.transform.TransformPoint(new Vector3(side * 2.2f, 5.95f, 0f)),
                    0.18f,
                    matWorldRune);
                worldReactiveRenderers.Add(feedBeam.GetComponent<Renderer>());
            }

            // Dynamic inner portal frame energy rune strips
            GameObject runeTop   = AddPart(riftRoot.transform, "RiftRune_Top",           PrimitiveType.Cube, new Vector3(0f, 4.65f, 0f),    new Vector3(7.6f, 0.22f, 0.42f), matWorldRune, null, true);
            GameObject runeLeft  = AddPart(riftRoot.transform, "RiftRune_Left",          PrimitiveType.Cube, new Vector3(-3.78f, 2.38f, 0f),new Vector3(0.20f, 4.45f, 0.42f),matWorldRune, null, true);
            GameObject runeRight = AddPart(riftRoot.transform, "RiftRune_Right",         PrimitiveType.Cube, new Vector3( 3.78f, 2.38f, 0f),new Vector3(0.20f, 4.45f, 0.42f),matWorldRune, null, true);
            GameObject runeFloor = AddPart(riftRoot.transform, "RiftRune_ThresholdGlow", PrimitiveType.Cube, new Vector3(0f, 0.17f, 0f),    new Vector3(7.6f, 0.06f, 0.50f), matWorldRune, null, true);
            worldReactiveRenderers.Add(runeTop.GetComponent<Renderer>());
            worldReactiveRenderers.Add(runeLeft.GetComponent<Renderer>());
            worldReactiveRenderers.Add(runeRight.GetComponent<Renderer>());
            worldReactiveRenderers.Add(runeFloor.GetComponent<Renderer>());

            // Double-Sided Swirling Dimensional Portal Surface (Minecraft-style physical walk-inside threshold!)
            GameObject portalQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            portalQuad.name = "RiftPortalSurface";
            portalQuad.layer = IgnoreRaycastLayer;
            portalQuad.transform.SetParent(riftRoot.transform, false);
            portalQuad.transform.localPosition = new Vector3(0f, 2.40f, 0f);
            portalQuad.transform.localScale = new Vector3(7.65f, 4.55f, 1f);
            UnityEngine.Object.DestroyImmediate(portalQuad.GetComponent<Collider>());
            Renderer portalRenderer = portalQuad.GetComponent<Renderer>();
            portalRenderer.sharedMaterial = matPortalSurface;
            portalRenderer.shadowCastingMode = ShadowCastingMode.Off;
            portalRenderer.receiveShadows = false;

            GameObject portalQuadBack = GameObject.CreatePrimitive(PrimitiveType.Quad);
            portalQuadBack.name = "RiftPortalSurface_Back";
            portalQuadBack.layer = IgnoreRaycastLayer;
            portalQuadBack.transform.SetParent(riftRoot.transform, false);
            portalQuadBack.transform.localPosition = new Vector3(0f, 2.40f, 0.02f);
            portalQuadBack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            portalQuadBack.transform.localScale = new Vector3(7.65f, 4.55f, 1f);
            UnityEngine.Object.DestroyImmediate(portalQuadBack.GetComponent<Collider>());
            Renderer portalBackRenderer = portalQuadBack.GetComponent<Renderer>();
            portalBackRenderer.sharedMaterial = matPortalSurface;
            portalBackRenderer.shadowCastingMode = ShadowCastingMode.Off;
            portalBackRenderer.receiveShadows = false;

            GameObject portalLightGo = new GameObject("RiftPortalLight");
            portalLightGo.transform.SetParent(riftRoot.transform, false);
            portalLightGo.transform.localPosition = new Vector3(0f, 2.6f, -1.6f);
            Light portalLight = portalLightGo.AddComponent<Light>();
            portalLight.type = LightType.Point;
            portalLight.range = 24f;
            portalLight.intensity = 7.5f;
            portalLight.color = new Color(0.14f, 0.86f, 0.96f);

            ParticleSystem primaryPs = CreateRiftParticleSystem(riftRoot.transform, "RiftParticles_Primary", matRiftParticle, maxParticles: 72, rate: 30f, size: 0.28f, speed: 1.2f);
            ParticleSystem sparkPs   = CreateRiftParticleSystem(riftRoot.transform, "RiftParticles_Sparks",  matRiftParticle, maxParticles: 52, rate: 16f, size: 0.12f, speed: 2.3f);

            RiftGateController riftController = riftRoot.AddComponent<RiftGateController>();
            riftController.catalog = worldCatalog;
            riftController.portalCenter = riftRoot.transform;
            riftController.portalSurfaceRenderer = portalRenderer;
            riftController.portalBackSurfaceRenderer = portalBackRenderer;
            riftController.frameAccentRenderers = worldReactiveRenderers.ToArray();
            riftController.portalLight = portalLight;
            riftController.primaryParticles = primaryPs;
            riftController.sparkParticles = sparkPs;
            riftController.presenceRadius = 22f;
            riftController.interactRadius = 12f;

            // =========================================================================
            // 3. WEST WING — COVERED ELEMENTAL ARMORY PAVILION & 3D WEAPON RACKS
            // =========================================================================
            GameObject armoryPavilion = new GameObject("ElementalWeaponArmoryPavilion");
            armoryPavilion.transform.SetParent(env.transform, false);
            armoryPavilion.transform.position = new Vector3(-18.5f, 0f, -3.5f);
            armoryPavilion.transform.rotation = Quaternion.Euler(0f, 34f, 0f);

            GameObject armoryFloor = AddPart(armoryPavilion.transform, "PavilionBaseDeck", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(12.2f, 0.08f, 12.2f), matSlateArmor, null, true);
            armoryFloor.AddComponent<MeshCollider>();
            AddPart(armoryPavilion.transform, "PavilionAmberRing",  PrimitiveType.Cylinder, new Vector3(0f, 0.17f, 0f), new Vector3(11.4f, 0.02f, 11.4f), matHazardAmber, null, true);
            AddPart(armoryPavilion.transform, "PavilionInnerSlate", PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(10.8f, 0.02f, 10.8f), matDeckSteel, null, true);

            // 4 Angled Support Columns + Winged Brass & Steel Armory Canopy
            Vector3[] colOffsets = { new Vector3(-4.2f, 2.3f, -2.6f), new Vector3(4.2f, 2.3f, -2.6f), new Vector3(-4.4f, 2.3f, 2.2f), new Vector3(4.4f, 2.3f, 2.2f) };
            for (int i = 0; i < colOffsets.Length; i++)
            {
                AddPart(armoryPavilion.transform, $"PavilionColumn_{i}", PrimitiveType.Cube, colOffsets[i], new Vector3(0.65f, 4.6f, 0.65f), matSlateArmor, null, false);
                AddPart(armoryPavilion.transform, $"ColumnBrassCap_{i}", PrimitiveType.Cube, colOffsets[i] + Vector3.up * 2.15f, new Vector3(0.92f, 0.28f, 0.92f), matBossBrass, null, true);
            }
            AddPart(armoryPavilion.transform, "ArmoryMainRoof",    PrimitiveType.Cube, new Vector3(0f, 4.75f, -0.2f), new Vector3(10.2f, 0.48f, 6.4f), matSlateArmor, null, true);
            AddPart(armoryPavilion.transform, "ArmoryRoofBrass",   PrimitiveType.Cube, new Vector3(0f, 5.12f, 0.1f),  new Vector3(10.8f, 0.26f, 6.8f), matBossBrass, null, true);
            AddPart(armoryPavilion.transform, "ArmorySignFascia",  PrimitiveType.Cube, new Vector3(0f, 4.55f, 3.05f), new Vector3(7.6f, 0.42f, 0.24f), matHazardAmber, null, true);

            // Central Shard Anvil Forge Counter & Spinning 4-Elemental Holo-Reactor
            GameObject armoryKiosk = new GameObject("ElementalWeaponArmoryKiosk");
            armoryKiosk.transform.SetParent(armoryPavilion.transform, false);
            armoryKiosk.transform.localPosition = new Vector3(0f, 0.16f, 0.5f);

            AddPart(armoryKiosk.transform, "ForgeAnvilCounter", PrimitiveType.Cube, new Vector3(0f, 0.68f, 0f), new Vector3(3.8f, 1.25f, 1.55f), matBossIron, null, false);
            AddPart(armoryKiosk.transform, "ForgeCounterTrim",  PrimitiveType.Cube, new Vector3(0f, 1.34f, 0f), new Vector3(4.0f, 0.14f, 1.70f), matBossBrass, null, true);
            GameObject holoCore = AddPart(armoryKiosk.transform, "HoloWeaponCore", PrimitiveType.Cube, new Vector3(0f, 2.35f, 0f), new Vector3(1.45f, 0.36f, 0.30f), matGlowPurple, new Vector3(0f, 0f, 12f), true);
            GameObject holoOrbit = new GameObject("HoloElementalOrbit");
            holoOrbit.transform.SetParent(armoryKiosk.transform, false);
            holoOrbit.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            AddPart(holoOrbit.transform, "Orb_Water",   PrimitiveType.Sphere, new Vector3( 1.35f, 0f, 0f), Vector3.one * 0.40f, matHydroOrb, null, true);
            AddPart(holoOrbit.transform, "Orb_Fire",    PrimitiveType.Sphere, new Vector3(-1.35f, 0f, 0f), Vector3.one * 0.40f, matFireOrb,  null, true);
            AddPart(holoOrbit.transform, "Orb_Ice",     PrimitiveType.Sphere, new Vector3(0f, 0f,  1.35f), Vector3.one * 0.40f, matIceOrb,   null, true);
            AddPart(holoOrbit.transform, "Orb_Electro", PrimitiveType.Sphere, new Vector3(0f, 0f, -1.35f), Vector3.one * 0.40f, matElectroOrb, null, true);

            BossTotemSpinner kioskSpinner = armoryKiosk.AddComponent<BossTotemSpinner>();
            kioskSpinner.ringTransform = holoOrbit.transform;
            kioskSpinner.coreTransform = holoCore.transform;

            // Back-Wall 3D Elemental Weapon Display Racks showcasing 6 glowing elemental rifles!
            AddPart(armoryPavilion.transform, "WeaponRackWallL", PrimitiveType.Cube, new Vector3(-2.6f, 2.1f, -2.5f), new Vector3(3.4f, 3.2f, 0.38f), matBossIron, null, false);
            AddPart(armoryPavilion.transform, "WeaponRackWallR", PrimitiveType.Cube, new Vector3( 2.6f, 2.1f, -2.5f), new Vector3(3.4f, 3.2f, 0.38f), matBossIron, null, false);
            Build3DDisplayRifle(armoryPavilion.transform, "RackRifle_Kinetic", new Vector3(-2.6f, 2.95f, -2.18f), new Vector3(0f, 90f, -8f), matSlateArmor, matBossBrass, matTrimCyan);
            Build3DDisplayRifle(armoryPavilion.transform, "RackRifle_Hydro",   new Vector3(-2.6f, 2.10f, -2.18f), new Vector3(0f, 90f, -8f), matSlateArmor, matBossBrass, matHydroOrb);
            Build3DDisplayRifle(armoryPavilion.transform, "RackRifle_Solar",   new Vector3(-2.6f, 1.25f, -2.18f), new Vector3(0f, 90f, -8f), matSlateArmor, matBossBrass, matFireOrb);
            Build3DDisplayRifle(armoryPavilion.transform, "RackRifle_Cryo",    new Vector3( 2.6f, 2.95f, -2.18f), new Vector3(0f, -90f, 8f), matSlateArmor, matBossBrass, matIceOrb);
            Build3DDisplayRifle(armoryPavilion.transform, "RackRifle_Volt",    new Vector3( 2.6f, 2.10f, -2.18f), new Vector3(0f, -90f, 8f), matSlateArmor, matBossBrass, matElectroOrb);
            Build3DDisplayRifle(armoryPavilion.transform, "RackRifle_Void",    new Vector3( 2.6f, 1.25f, -2.18f), new Vector3(0f, -90f, 8f), matSlateArmor, matBossBrass, matGlowPurple);

            GameObject forgeLightGo = new GameObject("ArmoryForgeLight");
            forgeLightGo.transform.SetParent(armoryPavilion.transform, false);
            forgeLightGo.transform.localPosition = new Vector3(0f, 3.4f, 1.2f);
            Light forgeLight = forgeLightGo.AddComponent<Light>();
            forgeLight.type = LightType.Point;
            forgeLight.range = 16f;
            forgeLight.intensity = 6.0f;
            forgeLight.color = new Color(1.0f, 0.74f, 0.32f);

            // =========================================================================
            // 4. SOUTH-EAST SQUAD DECK — TACTICAL HOLO-BRIEFING TABLE + LIVE 3D RANGERS VEX & KORA
            // =========================================================================
            GameObject briefingDeck = new GameObject("CoopSquadBriefingTable");
            briefingDeck.transform.SetParent(env.transform, false);
            Vector3 briefingPos = new Vector3(12.4f, 0f, -10.8f);
            briefingDeck.transform.position = briefingPos;

            AddPart(briefingDeck.transform, "HoloTableBase",  PrimitiveType.Cylinder, new Vector3(0f, 0.48f, 0f), new Vector3(3.4f, 0.48f, 3.4f), matSlateArmor, null, false);
            AddPart(briefingDeck.transform, "HoloTableRim",   PrimitiveType.Cylinder, new Vector3(0f, 0.98f, 0f), new Vector3(3.8f, 0.08f, 3.8f), matBossBrass, null, true);
            AddPart(briefingDeck.transform, "HoloEmitterLens",PrimitiveType.Cylinder, new Vector3(0f, 1.06f, 0f), new Vector3(3.1f, 0.03f, 3.1f), matTrimCyan, null, true);

            GameObject holoGlobe = AddPart(briefingDeck.transform, "HoloRealmGlobe", PrimitiveType.Sphere, new Vector3(0f, 2.05f, 0f), new Vector3(1.15f, 1.15f, 1.15f), matTrimCyan, null, true);
            GameObject holoRings = new GameObject("HoloPlanetaryRings");
            holoRings.transform.SetParent(briefingDeck.transform, false);
            holoRings.transform.localPosition = new Vector3(0f, 2.05f, 0f);
            for (int n = 0; n < 6; n++)
            {
                float na = n * 60f * Mathf.Deg2Rad;
                AddPart(holoRings.transform, $"OrbitMarker_{n}", PrimitiveType.Sphere, new Vector3(Mathf.Cos(na) * 1.45f, Mathf.Sin(na * 2f) * 0.22f, Mathf.Sin(na) * 1.45f), Vector3.one * 0.22f, n % 2 == 0 ? matGlowPurple : matHazardAmber, null, true);
            }
            BossTotemSpinner tableSpinner = briefingDeck.AddComponent<BossTotemSpinner>();
            tableSpinner.ringTransform = holoRings.transform;
            tableSpinner.coreTransform = holoGlobe.transform;

            GameObject holoTableLightGo = new GameObject("BriefingHoloLight");
            holoTableLightGo.transform.SetParent(briefingDeck.transform, false);
            holoTableLightGo.transform.localPosition = new Vector3(0f, 2.4f, 0f);
            Light holoTableLight = holoTableLightGo.AddComponent<Light>();
            holoTableLight.type = LightType.Point;
            holoTableLight.range = 11f;
            holoTableLight.intensity = 4.8f;
            holoTableLight.color = new Color(0.20f, 0.88f, 1.0f);

            // Real 25-bone rigged & animated Co-Op Rangers VEX & KORA standing by the Tactical Holo-Table!
            PremiumVisualsFactory.BuildLobbySquadNpc(env.transform, "VEX",  briefingPos + new Vector3( 2.35f, 0.02f, -1.35f), briefingPos, new Color(0.10f, 0.78f, 0.96f));
            PremiumVisualsFactory.BuildLobbySquadNpc(env.transform, "KORA", briefingPos + new Vector3( 2.15f, 0.02f,  1.65f), briefingPos, new Color(0.95f, 0.34f, 0.22f));

            // =========================================================================
            // 5. EAST WING — LIVE-FIRE COMBAT RANGE, 3D ANIMATED HOLO-BOSS & BARREL TARGETS
            // =========================================================================
            GameObject combatRange = new GameObject("LiveFireCombatRange");
            combatRange.transform.SetParent(env.transform, false);
            combatRange.transform.position = new Vector3(21.5f, 0f, 3.0f);
            combatRange.transform.rotation = Quaternion.Euler(0f, 56f, 0f);

            AddPart(combatRange.transform, "RangeFiringLine",  PrimitiveType.Cube, new Vector3(0f, 0.05f, -5.5f), new Vector3(11.5f, 0.04f, 0.35f), matHazardAmber, null, true);
            AddPart(combatRange.transform, "RangeLaneStripL",  PrimitiveType.Cube, new Vector3(-5.4f, 0.05f, 1.2f), new Vector3(0.24f, 0.04f, 13.5f), matTrimCyan, null, true);
            AddPart(combatRange.transform, "RangeLaneStripR",  PrimitiveType.Cube, new Vector3( 5.4f, 0.05f, 1.2f), new Vector3(0.24f, 0.04f, 13.5f), matTrimCyan, null, true);
            AddPart(combatRange.transform, "BlastShieldLeft",  PrimitiveType.Cube, new Vector3(-6.2f, 1.15f, -1.5f), new Vector3(0.85f, 2.3f, 8.5f), matSlateArmor, null, false);
            AddPart(combatRange.transform, "BlastShieldRight", PrimitiveType.Cube, new Vector3( 6.2f, 1.15f, -1.5f), new Vector3(0.85f, 2.3f, 8.5f), matSlateArmor, null, false);
            AddPart(combatRange.transform, "RangeBackstopWall",PrimitiveType.Cube, new Vector3(0f, 2.4f, 8.8f),     new Vector3(12.8f, 4.8f, 1.1f), matSlateArmor, null, false);
            AddPart(combatRange.transform, "BackstopGlowTrim", PrimitiveType.Cube, new Vector3(0f, 4.88f, 8.8f),    new Vector3(12.4f, 0.16f, 0.45f), matTrimCyan, null, true);

            // Holo-Emitter Dais + Real Rigged 3D Animated Holo-Dreadnought Sparring Target!
            GameObject holoPad = AddPart(combatRange.transform, "HoloEmitterBase", PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 5.2f), new Vector3(6.2f, 0.09f, 6.2f), matSlateArmor, null, true);
            holoPad.AddComponent<MeshCollider>();
            AddPart(combatRange.transform, "HoloEmitterRing", PrimitiveType.Cylinder, new Vector3(0f, 0.19f, 5.2f), new Vector3(5.5f, 0.02f, 5.5f), matTrimCyan, null, true);

            Vector3 holoBossWorldPos = combatRange.transform.TransformPoint(new Vector3(0f, 0.19f, 5.2f));
            Vector3 rangeFiringOrigin = combatRange.transform.TransformPoint(new Vector3(0f, 0.19f, -6.0f));
            LockOnTarget lockTarget = PremiumVisualsFactory.BuildLobbyHoloBossTarget(env.transform, holoBossWorldPos, rangeFiringOrigin);

            GameObject rangeLightGo = new GameObject("CombatRangeHoloLight");
            rangeLightGo.transform.SetParent(combatRange.transform, false);
            rangeLightGo.transform.localPosition = new Vector3(0f, 4.8f, 2.8f);
            Light rangeLight = rangeLightGo.AddComponent<Light>();
            rangeLight.type = LightType.Point;
            rangeLight.range = 16f;
            rangeLight.intensity = 7.0f;
            rangeLight.color = new Color(0.22f, 0.90f, 1.0f);

            // 6 Respawning Shootable Red Explosive Hazard Barrels arrayed neatly inside the Combat Range!
            Vector3[] localBarrelOffsets =
            {
                new Vector3(-3.6f, 0f, -1.2f),
                new Vector3(-4.6f, 0f,  0.4f),
                new Vector3( 3.6f, 0f, -1.2f),
                new Vector3( 4.6f, 0f,  0.4f),
                new Vector3(-3.8f, 0f,  4.4f),
                new Vector3( 3.8f, 0f,  4.4f)
            };
            ExplosiveBarrelTarget[] hubBarrels = new ExplosiveBarrelTarget[localBarrelOffsets.Length];
            for (int b = 0; b < localBarrelOffsets.Length; b++)
            {
                GameObject bRoot = new GameObject($"HubExplosiveBarrel_{b}");
                bRoot.transform.SetParent(combatRange.transform, false);
                bRoot.transform.localPosition = localBarrelOffsets[b];
                AddPart(bRoot.transform, "BarrelBody", PrimitiveType.Cylinder, new Vector3(0f, 0.82f, 0f), new Vector3(1.08f, 0.82f, 1.08f), matBarrelRed, null, false);
                AddPart(bRoot.transform, "BarrelBrassTop", PrimitiveType.Cylinder, new Vector3(0f, 1.56f, 0f), new Vector3(1.12f, 0.07f, 1.12f), matBossBrass, null, true);
                AddPart(bRoot.transform, "BarrelHazardBand", PrimitiveType.Cylinder, new Vector3(0f, 0.82f, 0f), new Vector3(1.14f, 0.15f, 1.14f), matHazardAmber, null, true);
                ExplosiveBarrelTarget bt = bRoot.AddComponent<ExplosiveBarrelTarget>();
                bt.respawnTime = 6.5f;
                hubBarrels[b] = bt;
            }

            // =========================================================================
            // 6. SYMMETRICAL UPPER SKY-TERRACES, BOARDING RAMPS, JUMP PADS & SKY-FLEET
            // =========================================================================
            for (int side = -1; side <= 1; side += 2)
            {
                string tag = side < 0 ? "West" : "East";
                Vector3 terraceCenter = new Vector3(side * 36.0f, 0f, 8.5f);
                AddPart(env.transform, $"{tag}SkyTerraceDeck",  PrimitiveType.Cube, terraceCenter + new Vector3(0f, 1.85f, 0f), new Vector3(10.5f, 3.7f, 15.5f), matSlateArmor, null, false);
                AddPart(env.transform, $"{tag}SkyTerraceInlay", PrimitiveType.Cube, terraceCenter + new Vector3(0f, 3.73f, 0f), new Vector3(9.6f, 0.06f, 14.6f), matDeckTimber, null, true);
                AddPart(env.transform, $"{tag}SkyTerraceGlow",  PrimitiveType.Cube, terraceCenter + new Vector3(-side * 5.05f, 3.86f, 0f), new Vector3(0.28f, 0.22f, 15.2f), side < 0 ? matGlowPurple : matTrimCyan, null, true);
                AddPart(env.transform, $"{tag}SkyTerraceRamp",  PrimitiveType.Cube, new Vector3(side * 35.5f, 1.80f, -4.6f), new Vector3(5.8f, 0.55f, 11.4f), matDeckTimber, new Vector3(-19.5f, 0f, 0f), false);
            }

            // Docked South Raider Flagship + 4 Orbiting Sanctuary Patrol Sky-Frigates + 6 Floating Crystal Archipelagos!
            BuildSanctuarySkyVessel(env.transform, "DockedRaiderFlagship", new Vector3(-16f, 3.2f, -63f), new Vector3(0f, 3.2f, 0f), 1.18f, 0.2f, matSlateArmor, matDeckTimber, matBossBrass, matWarmLamp, matTrimCyan);
            BuildSanctuarySkyVessel(env.transform, "SanctuaryFrigate_NW",  new Vector3(-72f, 18f, 36f),   new Vector3(0f, 18f, 12f), 1.05f, 1.3f, matSlateArmor, matDeckTimber, matBossBrass, matWarmLamp, matTrimCyan);
            BuildSanctuarySkyVessel(env.transform, "SanctuaryFrigate_NE",  new Vector3( 74f, 21f, 38f),   new Vector3(0f, 21f, 12f), 1.08f, 2.5f, matSlateArmor, matDeckTimber, matBossBrass, matWarmLamp, matGlowPurple);
            BuildSanctuarySkyVessel(env.transform, "SanctuaryFrigate_SW",  new Vector3(-76f, 15f, -26f),  new Vector3(0f, 15f, -6f), 0.96f, 3.7f, matSlateArmor, matDeckTimber, matBossBrass, matWarmLamp, matTrimCyan);
            BuildSanctuarySkyVessel(env.transform, "SanctuaryFrigate_NEFar",new Vector3(44f, 26f, 84f),   new Vector3(0f, 26f, 12f), 1.12f, 4.9f, matSlateArmor, matDeckTimber, matBossBrass, matWarmLamp, matTrimCyan);

            Vector3[] archipelagoCoords =
            {
                new Vector3(-108f, 4f,  96f),
                new Vector3( 112f, 6f,  98f),
                new Vector3(   0f, 9f, 146f),
                new Vector3(-124f, 2f, -38f),
                new Vector3( 122f, 3f, -44f),
                new Vector3(  52f, 1f, -112f)
            };
            for (int i = 0; i < archipelagoCoords.Length; i++)
            {
                Vector3 ip = archipelagoCoords[i];
                AddPart(env.transform, $"FloatingArchipelago_{i}",   PrimitiveType.Cube,     ip,                       new Vector3(30f + i * 3f, 18f + (i % 3) * 5f, 26f), matSandstone, new Vector3(0f, i * 31f, 0f), true);
                AddPart(env.transform, $"ArchipelagoUnderKeel_{i}", PrimitiveType.Cylinder, ip + Vector3.down * 12f,  new Vector3(16f, 9f, 16f), matSlateArmor, null, true);
                AddPart(env.transform, $"ArchipelagoMonolith_{i}",  PrimitiveType.Cylinder, ip + Vector3.up * 20f,    new Vector3(3.6f, 12f, 3.6f), matSlateArmor, null, true);
                AddPart(env.transform, $"ArchipelagoCrystal_{i}",   PrimitiveType.Sphere,   ip + Vector3.up * 34f,    new Vector3(3.8f, 5.2f, 3.8f), i % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);
            }

            // Soft Floating Sanctuary Golden-Cyan Ambient Dust Particles across the Plaza
            ParticleSystem sanctuaryDust = CreateRiftParticleSystem(env.transform, "SanctuaryAmbientParticles", matRiftParticle, maxParticles: 90, rate: 26f, size: 0.22f, speed: 0.55f);
            sanctuaryDust.transform.position = new Vector3(0f, 4.5f, 0f);
            var dustShape = sanctuaryDust.shape;
            dustShape.scale = new Vector3(78f, 9f, 78f);
            var dustMain = sanctuaryDust.main;
            dustMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.32f, 0.94f, 1.00f, 0.65f), new Color(1.00f, 0.84f, 0.36f, 0.70f));

            // =========================================================================
            // 7. REAL UPGRADED BLENDER 3D ORIGINAL HERO + 4 HIGH-IMPULSE JUMP PADS
            // =========================================================================
            GameObject heroGo = PremiumVisualsFactory.BuildUpgraded3DHero(
                heroSpawnPos,
                out HeroCharacterMotor motor,
                out HeroProceduralAnimator heroAnim);

            Vector3[] lobbyPadPositions =
            {
                new Vector3(-14.5f, 0.05f, -15.5f),
                new Vector3( 14.5f, 0.05f, -15.5f),
                new Vector3(-27.5f, 0.05f,  -8.5f),
                new Vector3( 27.5f, 0.05f,  -8.5f)
            };
            for (int p = 0; p < lobbyPadPositions.Length; p++)
            {
                GameObject padRoot = new GameObject($"SanctuaryJumpPad_{p}");
                padRoot.transform.SetParent(env.transform, false);
                padRoot.transform.position = lobbyPadPositions[p];
                AddPart(padRoot.transform, "PadArmorBase", PrimitiveType.Cylinder, Vector3.zero, new Vector3(3.4f, 0.12f, 3.4f), matSlateArmor, null, true);
                AddPart(padRoot.transform, "PadBrassRim",  PrimitiveType.Cylinder, new Vector3(0f, 0.06f, 0f), new Vector3(3.1f, 0.08f, 3.1f), matBossBrass, null, true);
                GameObject padGlow = AddPart(padRoot.transform, "PadGlowCore", PrimitiveType.Cylinder, new Vector3(0f, 0.11f, 0f), new Vector3(2.5f, 0.06f, 2.5f), p % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);

                ArenaJumpPad jp = padRoot.AddComponent<ArenaJumpPad>();
                jp.heroMotor = motor;
                jp.glowRing = padGlow.transform;
                jp.launchVelocity = 19.5f;
            }

            // =========================================================================
            // 8. MAIN CAMERA + URP BLOOM / ACES + PROCEDURAL SKYBOX + SYSTEMS
            // =========================================================================
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 64f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 420f;
            PremiumVisualsFactory.EnsurePostProcessingAndSky(
                cam,
                zenith: new Color(0.04f, 0.07f, 0.20f),
                horizon: new Color(0.10f, 0.44f, 0.66f),
                cloud: new Color(0.28f, 0.86f, 1.00f),
                sun: new Color(1.00f, 0.82f, 0.42f));

            ThirdPersonCameraRig camRig = camGo.AddComponent<ThirdPersonCameraRig>();
            camRig.heroMotor = motor;
            camRig.targetCamera = cam;
            camRig.collisionMask = ~(1 << IgnoreRaycastLayer);

            Material matHubPlayerBolt = MakeUrpMat("Mat_HubPlayerPlasmaBolt", new Color(0.18f, 0.96f, 1.0f), 0.90f, 0f, new Color(0.35f, 2.50f, 3.00f));
            Material matHubNovaRocket = MakeUrpMat("Mat_HubNovaRocket",       new Color(0.85f, 0.30f, 1.0f), 0.90f, 0f, new Color(2.20f, 0.55f, 2.90f));
            Material matHubBlastVfx   = MakeUrpMat("Mat_HubPlasmaBlast",      new Color(1.0f, 0.68f, 0.16f), 0.88f, 0f, new Color(2.60f, 1.35f, 0.25f));

            GameObject systemsGo = new GameObject("GameSystems");
            PerformanceMonitor perf = systemsGo.AddComponent<PerformanceMonitor>();
            TezosInputMonitor input = systemsGo.AddComponent<TezosInputMonitor>();
            SiegeCombatController hubCombat = systemsGo.AddComponent<SiegeCombatController>();
            TestArenaHud hud = systemsGo.AddComponent<TestArenaHud>();

            motor.inputMonitor = input;
            camRig.inputMonitor = input;
            riftController.inputMonitor = input;
            riftController.heroMotor = motor;

            hubCombat.isHubSandboxMode = true;
            hubCombat.inputMonitor = input;
            hubCombat.heroMotor = motor;
            hubCombat.heroAnimator = heroAnim;
            hubCombat.mainCamera = cam;
            hubCombat.hubPracticeTarget = lockTarget;
            hubCombat.playerBoltMat = matHubPlayerBolt;
            hubCombat.novaRocketMat = matHubNovaRocket;
            hubCombat.blastVfxMat = matHubBlastVfx;
            hubCombat.barrels = hubBarrels;

            hud.perfMonitor = perf;
            hud.inputMonitor = input;
            hud.heroMotor = motor;
            hud.heroAnimator = heroAnim;
            hud.cameraRig = camRig;
            hud.riftGate = riftController;
            hud.combat = hubCombat;
            hud.armoryKioskTransform = armoryKiosk.transform;
            hud.combatRangeTransform = lockTarget != null ? lockTarget.transform : combatRange.transform;
            hud.squadBriefingTransform = briefingDeck.transform;
            hud.sceneBannerTitle = "SANCTUARY SKY-CITADEL";

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(TestArenaScenePath) ?? "Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, TestArenaScenePath);

            // Make TestArena.unity the active boot scene (keep SmokeTest.unity in project)
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TestArenaScenePath, true),
                new EditorBuildSettingsScene(SmokeScenePath, false)
            };
        }

        private static RiftWorldDefinition CreateOrUpdateWorldAsset(string fileName, Action<RiftWorldDefinition> configure)
        {
            Directory.CreateDirectory(WorldsDir);
            string path = $"{WorldsDir}/{fileName}.asset";
            RiftWorldDefinition asset = AssetDatabase.LoadAssetAtPath<RiftWorldDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<RiftWorldDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }
            configure(asset);
            EditorUtility.SetDirty(asset);
            return asset;
        }

        public static RiftWorldCatalog CreateOrUpdateRiftWorldCatalog()
        {
            RiftWorldDefinition pirates = CreateOrUpdateWorldAsset("World_01_PiratesCove", w =>
            {
                w.worldId = "pirates-cove";
                w.displayName = "PIRATE'S COVE";
                w.biomeTag = "Grand Pirate Siege Coliseum — Alternating Bosses (1A / 1B)";
                w.description = "Expansive 104m sky-armada siege coliseum, elevated ramps, jump pads, explosive barrels, and alternating 3D Bosses.";
                w.targetSceneName = "PiratesCove";
                w.defaultBossName = "CAPTAIN SCRAPBEARD";
                w.defaultBossSubtitle = "Dread Steampunk Pirate Captain";
                w.isRandomizedChaosMode = false;
                w.bossVariants = new System.Collections.Generic.List<BossVariantEntry>
                {
                    new BossVariantEntry
                    {
                        variantCode = "1A",
                        bossId = "pirate-scrapbeard",
                        displayName = "CAPTAIN SCRAPBEARD",
                        subtitle = "Dread Steampunk Pirate Captain",
                        usesArachnidModel = false
                    },
                    new BossVariantEntry
                    {
                        variantCode = "1B",
                        bossId = "pirate-spider",
                        displayName = "ARACHNO-CORSAIR",
                        subtitle = "Abyssal Jumping Spider Queen",
                        usesArachnidModel = true
                    }
                };
                w.coreColor = new Color(0.02f, 0.28f, 0.42f, 1f);
                w.midColor = new Color(0.05f, 0.78f, 0.88f, 1f);
                w.edgeColor = new Color(0.22f, 0.96f, 1.00f, 1f);
                w.sparkColor = new Color(1.00f, 0.76f, 0.20f, 1f);
                w.lightColor = new Color(0.14f, 0.88f, 0.96f, 1f);
                w.lightIntensity = 7.0f;
                w.patternStyle = RiftPatternStyle.OceanVortex;
                w.swirlSpeed = 1.45f;
                w.turbulence = 1.15f;
                w.waveScale = 4.2f;
                w.distortionStrength = 0.26f;
                w.primaryParticleColor = new Color(0.36f, 0.94f, 1.00f, 0.78f);
                w.sparkParticleColor = new Color(1.00f, 0.82f, 0.28f, 0.95f);
                w.primaryEmissionRate = 28f;
                w.sparkEmissionRate = 16f;
                w.primarySpeed = 1.15f;
                w.primaryGravity = -0.06f;
                w.primarySize = 0.30f;
            });

            RiftWorldDefinition infernal = CreateOrUpdateWorldAsset("World_02_InfernalRealm", w =>
            {
                w.worldId = "infernal-realm";
                w.displayName = "INFERNAL REALM";
                w.biomeTag = "Volcanic Hellfire Dimension — Alternating Bosses (2A / 2B)";
                w.description = "Churning molten magma chasms, scorched obsidian bridges, rising embers, and alternating volcanic demon hound bosses.";
                w.targetSceneName = "PiratesCove";
                w.defaultBossName = "CINDERFANG BEHEMOTH";
                w.defaultBossSubtitle = "Infernal Magma Hound";
                w.isRandomizedChaosMode = false;
                w.bossVariants = new System.Collections.Generic.List<BossVariantEntry>
                {
                    new BossVariantEntry
                    {
                        variantCode = "2A",
                        bossId = "infernal-hound",
                        displayName = "CINDERFANG BEHEMOTH",
                        subtitle = "Infernal Magma Hound",
                        usesArachnidModel = false
                    },
                    new BossVariantEntry
                    {
                        variantCode = "2B",
                        bossId = "infernal-emberhound",
                        displayName = "EMBER HELLHOUND",
                        subtitle = "Horned Obsidian Demon Hound",
                        usesArachnidModel = false
                    }
                };
                w.coreColor = new Color(0.24f, 0.02f, 0.02f, 1f);
                w.midColor = new Color(0.92f, 0.16f, 0.02f, 1f);
                w.edgeColor = new Color(1.00f, 0.52f, 0.06f, 1f);
                w.sparkColor = new Color(1.00f, 0.86f, 0.34f, 1f);
                w.lightColor = new Color(1.00f, 0.36f, 0.06f, 1f);
                w.lightIntensity = 8.5f;
                w.patternStyle = RiftPatternStyle.InfernalHellfire;
                w.swirlSpeed = 2.05f;
                w.turbulence = 2.20f;
                w.waveScale = 5.2f;
                w.distortionStrength = 0.42f;
                w.primaryParticleColor = new Color(1.00f, 0.38f, 0.06f, 0.85f);
                w.sparkParticleColor = new Color(1.00f, 0.88f, 0.32f, 1.00f);
                w.primaryEmissionRate = 36f;
                w.sparkEmissionRate = 24f;
                w.primarySpeed = 1.85f;
                w.primaryGravity = -0.35f;
                w.primarySize = 0.28f;
            });

            RiftWorldDefinition frozen = CreateOrUpdateWorldAsset("World_03_FrozenWastes", w =>
            {
                w.worldId = "frozen-wastes";
                w.displayName = "FROZEN WASTES";
                w.biomeTag = "Cryogenic Glacial Frontier — Alternating Bosses (3A / 3B)";
                w.description = "Razor-sharp ice spires, howling snowstorms, shattered frozen crystals, and alternating sub-zero apex bosses.";
                w.targetSceneName = "PiratesCove";
                w.defaultBossName = "CRYO-LEVIATHAN";
                w.defaultBossSubtitle = "Sub-Zero Glacial Elemental";
                w.isRandomizedChaosMode = false;
                w.bossVariants = new System.Collections.Generic.List<BossVariantEntry>
                {
                    new BossVariantEntry
                    {
                        variantCode = "3A",
                        bossId = "frozen-elemental",
                        displayName = "CRYO-LEVIATHAN",
                        subtitle = "Sub-Zero Glacial Elemental",
                        usesArachnidModel = false
                    },
                    new BossVariantEntry
                    {
                        variantCode = "3B",
                        bossId = "frozen-predator",
                        displayName = "GLACIER STALKER",
                        subtitle = "Four-Legged Apex Frost Predator",
                        usesArachnidModel = false
                    }
                };
                w.coreColor = new Color(0.06f, 0.22f, 0.42f, 1f);
                w.midColor = new Color(0.36f, 0.78f, 0.98f, 1f);
                w.edgeColor = new Color(0.88f, 0.97f, 1.00f, 1f);
                w.sparkColor = new Color(0.75f, 0.96f, 1.00f, 1f);
                w.lightColor = new Color(0.56f, 0.88f, 1.00f, 1f);
                w.lightIntensity = 7.2f;
                w.patternStyle = RiftPatternStyle.FrozenCrystals;
                w.swirlSpeed = 1.05f;
                w.turbulence = 0.90f;
                w.waveScale = 5.6f;
                w.distortionStrength = 0.18f;
                w.primaryParticleColor = new Color(0.86f, 0.96f, 1.00f, 0.82f);
                w.sparkParticleColor = new Color(0.68f, 0.94f, 1.00f, 0.95f);
                w.primaryEmissionRate = 34f;
                w.sparkEmissionRate = 18f;
                w.primarySpeed = 0.95f;
                w.primaryGravity = 0.10f;
                w.primarySize = 0.24f;
            });

            RiftWorldDefinition alien = CreateOrUpdateWorldAsset("World_04_AlienDimension", w =>
            {
                w.worldId = "alien-dimension";
                w.displayName = "ALIEN DIMENSION";
                w.biomeTag = "Fractured Astral Anomaly";
                w.description = "Warped gravity reefs, bioluminescent monoliths, eerie neon plasma, and reality-bending space rifts.";
                w.targetSceneName = "PiratesCove";
                w.defaultBossName = "ASTRAL VOIDLORD";
                w.defaultBossSubtitle = "Winged Void Guardian";
                w.isRandomizedChaosMode = false;
                w.bossVariants = new System.Collections.Generic.List<BossVariantEntry>
                {
                    new BossVariantEntry
                    {
                        variantCode = "4A",
                        bossId = "alien-guardian",
                        displayName = "ASTRAL VOIDLORD",
                        subtitle = "Winged Void Guardian",
                        usesArachnidModel = false
                    },
                    new BossVariantEntry
                    {
                        variantCode = "4B",
                        bossId = "alien-monster",
                        displayName = "XENO-STALKER",
                        subtitle = "Bioluminescent Alien Overlord",
                        usesArachnidModel = false
                    }
                };
                w.coreColor = new Color(0.12f, 0.03f, 0.24f, 1f);
                w.midColor = new Color(0.62f, 0.18f, 0.96f, 1f);
                w.edgeColor = new Color(0.22f, 1.00f, 0.56f, 1f);
                w.sparkColor = new Color(0.45f, 1.00f, 0.62f, 1f);
                w.lightColor = new Color(0.58f, 0.30f, 1.00f, 1f);
                w.lightIntensity = 7.8f;
                w.patternStyle = RiftPatternStyle.AlienDistortion;
                w.swirlSpeed = 1.75f;
                w.turbulence = 1.95f;
                w.waveScale = 4.8f;
                w.distortionStrength = 0.45f;
                w.primaryParticleColor = new Color(0.68f, 0.26f, 1.00f, 0.82f);
                w.sparkParticleColor = new Color(0.24f, 1.00f, 0.58f, 1.00f);
                w.primaryEmissionRate = 32f;
                w.sparkEmissionRate = 22f;
                w.primarySpeed = 1.35f;
                w.primaryGravity = -0.14f;
                w.primarySize = 0.28f;
            });

            RiftWorldDefinition chaos = CreateOrUpdateWorldAsset("World_05_ChaosRift", w =>
            {
                w.worldId = "chaos-rift";
                w.displayName = "CHAOS RIFT [HARDCORE RANDOM]";
                w.biomeTag = "Hardcore 14-Boss Raid Pool (Implemented + Unreleased Titans)";
                w.description = "Hardcore Remix (+55% HP / +35% DMG / 1.75x XP)! Randomizes Realm, Modifiers & all 14 Bosses (8 Core + 6 Unreleased Titans)!";
                w.targetSceneName = "PiratesCove";
                w.defaultBossName = "RANDOMIZED BOSS";
                w.defaultBossSubtitle = "Chaos Dimension Remix";
                w.isRandomizedChaosMode = true;
                w.coreColor = new Color(0.16f, 0.04f, 0.26f, 1f);
                w.midColor = new Color(0.92f, 0.22f, 0.88f, 1f);
                w.edgeColor = new Color(0.98f, 0.44f, 1.00f, 1f);
                w.sparkColor = new Color(0.24f, 0.98f, 1.00f, 1f);
                w.lightColor = new Color(0.86f, 0.28f, 1.00f, 1f);
                w.lightIntensity = 8.6f;
                w.patternStyle = RiftPatternStyle.ChaosPrismatic;
                w.swirlSpeed = 2.15f;
                w.turbulence = 2.05f;
                w.waveScale = 5.0f;
                w.distortionStrength = 0.44f;
                w.primaryParticleColor = new Color(0.95f, 0.36f, 1.00f, 0.85f);
                w.sparkParticleColor = new Color(0.24f, 0.96f, 1.00f, 1.00f);
                w.primaryEmissionRate = 38f;
                w.sparkEmissionRate = 26f;
                w.primarySpeed = 1.65f;
                w.primaryGravity = -0.18f;
                w.primarySize = 0.28f;
            });

            string catPath = $"{WorldsDir}/RiftWorldCatalog.asset";
            RiftWorldCatalog catalog = AssetDatabase.LoadAssetAtPath<RiftWorldCatalog>(catPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<RiftWorldCatalog>();
                AssetDatabase.CreateAsset(catalog, catPath);
            }
            catalog.worlds.Clear();
            catalog.worlds.Add(pirates);
            catalog.worlds.Add(infernal);
            catalog.worlds.Add(frozen);
            catalog.worlds.Add(alien);
            catalog.worlds.Add(chaos);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        public static Material CreateOrUpdatePortalMaterial()
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/Mat_RiftPortalSurface.mat";
            Shader portalShader = Shader.Find("TezosArena/RiftGatePortal");
            if (portalShader == null)
            {
                throw new InvalidOperationException("Shader 'TezosArena/RiftGatePortal' not found.");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(portalShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = portalShader;
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D CreateOrUpdateSoftParticleTexture()
        {
            Directory.CreateDirectory(TexturesDir);
            string path = $"{TexturesDir}/Tex_SoftParticle.png";
            if (!File.Exists(path))
            {
                const int size = 64;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float half = (size - 1) * 0.5f;
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float d = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                        float alpha = d * d * (3f - 2f * d);
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                imp.alphaIsTransparency = true;
                imp.mipmapEnabled = false;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Material CreateOrUpdateParticleMaterial()
        {
            Directory.CreateDirectory(MaterialsDir);
            string path = $"{MaterialsDir}/Mat_RiftParticle.mat";
            Shader psShader = Shader.Find("TezosArena/RiftSoftParticle")
                ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (psShader == null)
            {
                throw new InvalidOperationException("RiftSoftParticle shader not found.");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(psShader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.shader = psShader;
            }

            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Softness", 2.2f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        public static ParticleSystem CreateRiftParticleSystem(
            Transform parent,
            string name,
            Material particleMat,
            int maxParticles,
            float rate,
            float size,
            float speed)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 2.38f, -0.15f);

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.6f, speed * 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.maxParticles = maxParticles;
            main.simulationSpace = ParticleSystemSimulationSpace.World;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = rate;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7.2f, 4.1f, 0.7f);

            var colOverLife = ps.colorOverLifetime;
            colOverLife.enabled = true;
            Gradient g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.95f, 0.22f), new GradientAlphaKey(0f, 1f) });
            colOverLife.color = g;

            ParticleSystemRenderer psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = particleMat;
            psr.renderMode = ParticleSystemRenderMode.Billboard;
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;

            return ps;
        }

        private static void ExportWebGL()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            }

            if (Directory.Exists(WebGLBuildDir))
            {
                Directory.Delete(WebGLBuildDir, true);
            }
            Directory.CreateDirectory(WebGLBuildDir);

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { TestArenaScenePath },
                locationPathName = WebGLBuildDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[TezosArena] Milestone 2 WebGL build FAILED: {summary.result} ({summary.totalErrors} error(s))");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[TezosArena] Milestone 2 WebGL build SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s -> {Path.GetFullPath(WebGLBuildDir)} (total size: {summary.totalSize / (1024f * 1024f):F2} MiB)");
        }
    }
}
