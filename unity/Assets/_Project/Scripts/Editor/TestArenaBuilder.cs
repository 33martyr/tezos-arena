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

        private static void BuildTestArenaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Bright stylized tropical-sci-fi lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.50f, 0.78f, 0.98f);
            RenderSettings.ambientEquatorColor = new Color(0.36f, 0.44f, 0.56f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.19f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.42f, 0.72f, 0.88f);
            RenderSettings.fogStartDistance = 65f;
            RenderSettings.fogEndDistance = 175f;

            // Sun light
            GameObject sunGo = new GameObject("Directional Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.95f, 0.84f);
            sun.intensity = 1.85f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            // Stylized Palette Materials
            Material matDeck = MakeUrpMat("Mat_ArenaDeck", new Color(0.22f, 0.27f, 0.34f), 0.30f);
            Material matSandstone = MakeUrpMat("Mat_ArenaSandstone", new Color(0.76f, 0.62f, 0.44f), 0.22f);
            Material matWallMetal = MakeUrpMat("Mat_ArenaWallMetal", new Color(0.18f, 0.22f, 0.29f), 0.55f, 0.35f);
            Material matOcean = MakeUrpMat("Mat_OceanTurquoise", new Color(0.06f, 0.58f, 0.68f), 0.80f);
            Material matTrimCyan = MakeUrpMat("Mat_GlowCyan", new Color(0.12f, 0.88f, 0.96f), 0.75f, 0f, new Color(0.08f, 0.65f, 0.82f));
            Material matGlowPurple = MakeUrpMat("Mat_GlowPurple", new Color(0.64f, 0.30f, 0.96f), 0.75f, 0f, new Color(0.45f, 0.16f, 0.85f));
            Material matHazardAmber = MakeUrpMat("Mat_HazardAmber", new Color(0.95f, 0.56f, 0.12f), 0.50f, 0f, new Color(0.55f, 0.28f, 0.04f));

            // Original Hero Materials (Section 3 visual direction)
            Material matFurCopper = MakeUrpMat("Mat_HeroFurCopper", new Color(0.84f, 0.43f, 0.16f), 0.22f);
            Material matFurSand = MakeUrpMat("Mat_HeroFurSand", new Color(0.66f, 0.36f, 0.18f), 0.22f);
            Material matFurCream = MakeUrpMat("Mat_HeroFurCream", new Color(0.95f, 0.88f, 0.74f), 0.20f);
            Material matEyeAmber = MakeUrpMat("Mat_HeroEyeAmber", new Color(0.98f, 0.68f, 0.12f), 0.88f, 0f, new Color(0.45f, 0.28f, 0.02f));
            Material matDarkBrow = MakeUrpMat("Mat_HeroDarkAccent", new Color(0.14f, 0.10f, 0.09f), 0.35f);
            Material matArmorPurple = MakeUrpMat("Mat_HeroArmorPurple", new Color(0.36f, 0.18f, 0.58f), 0.60f, 0.40f);
            Material matWrenchMetal = MakeUrpMat("Mat_HeroWrenchMetal", new Color(0.72f, 0.76f, 0.82f), 0.78f, 0.75f);

            // Boss Training Totem Materials
            Material matBossIron = MakeUrpMat("Mat_BossIron", new Color(0.24f, 0.25f, 0.30f), 0.55f, 0.65f);
            Material matBossBrass = MakeUrpMat("Mat_BossBrass", new Color(0.78f, 0.56f, 0.20f), 0.65f, 0.60f);
            Material matBossCore = MakeUrpMat("Mat_BossCore", new Color(1.0f, 0.46f, 0.10f), 0.85f, 0f, new Color(1.0f, 0.42f, 0.08f));

            // =========================================================================
            // 1. ENVIRONMENT — STYLIZED 3D TEST ARENA
            // =========================================================================
            GameObject env = new GameObject("Environment");

            // Surrounding stylized turquoise ocean plane (visual only)
            AddPart(env.transform, "TurquoiseOcean", PrimitiveType.Cube, new Vector3(0f, -6.5f, 0f), new Vector3(320f, 1f, 320f), matOcean, null, true);

            // Main island courtyard deck (38m x 38m)
            AddPart(env.transform, "ArenaMainDeck", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), new Vector3(38f, 1f, 38f), matDeck, null, false);
            AddPart(env.transform, "ArenaIslandBase", PrimitiveType.Cube, new Vector3(0f, -3.5f, 0f), new Vector3(41f, 5f, 41f), matSandstone, null, true);

            // Center combat inlay ring
            AddPart(env.transform, "CenterInlay", PrimitiveType.Cylinder, new Vector3(0f, 0.01f, 0f), new Vector3(11f, 0.02f, 11f), matSandstone, null, true);
            AddPart(env.transform, "CenterGlowTrim", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), new Vector3(8.5f, 0.02f, 8.5f), matTrimCyan, null, true);
            AddPart(env.transform, "CenterInnerDeck", PrimitiveType.Cylinder, new Vector3(0f, 0.035f, 0f), new Vector3(7.9f, 0.02f, 7.9f), matDeck, null, true);

            // Glowing perimeter rails (north/south/east/west)
            AddPart(env.transform, "RailNorth", PrimitiveType.Cube, new Vector3(0f, 0.14f, 18.8f), new Vector3(38f, 0.28f, 0.35f), matTrimCyan, null, false);
            AddPart(env.transform, "RailSouth", PrimitiveType.Cube, new Vector3(0f, 0.14f, -18.8f), new Vector3(38f, 0.28f, 0.35f), matTrimCyan, null, false);
            AddPart(env.transform, "RailEast", PrimitiveType.Cube, new Vector3(18.8f, 0.14f, 0f), new Vector3(0.35f, 0.28f, 38f), matTrimCyan, null, false);
            AddPart(env.transform, "RailWest", PrimitiveType.Cube, new Vector3(-18.8f, 0.14f, 0f), new Vector3(0.35f, 0.28f, 38f), matTrimCyan, null, false);

            // EAST SIDE: Jump & Double-Jump Platforming Course
            AddPart(env.transform, "JumpStep_1_Low", PrimitiveType.Cube, new Vector3(11f, 0.6f, -6f), new Vector3(4.2f, 1.2f, 4.2f), matSandstone, null, false);
            AddPart(env.transform, "JumpStep_2_Mid", PrimitiveType.Cube, new Vector3(13f, 1.3f, 0f), new Vector3(4.2f, 2.6f, 4.2f), matSandstone, null, false);
            AddPart(env.transform, "JumpStep_3_DoubleJump", PrimitiveType.Cube, new Vector3(11.5f, 2.2f, 6.5f), new Vector3(4.6f, 4.4f, 4.6f), matWallMetal, null, false);
            AddPart(env.transform, "JumpStep_3_Beacon", PrimitiveType.Cube, new Vector3(11.5f, 4.46f, 6.5f), new Vector3(4.2f, 0.12f, 4.2f), matTrimCyan, null, true);

            // WEST SIDE: Sloped Ramp + Elevated Overlook + Camera Collision Archway
            AddPart(env.transform, "SlopeRamp", PrimitiveType.Cube, new Vector3(-11.5f, 1.15f, -5.5f), new Vector3(4.2f, 0.5f, 9.0f), matSandstone, new Vector3(-18f, 0f, 0f), false);
            AddPart(env.transform, "WestOverlook", PrimitiveType.Cube, new Vector3(-11.5f, 1.4f, 2.6f), new Vector3(5.2f, 2.8f, 6.0f), matWallMetal, null, false);
            AddPart(env.transform, "WestOverlookTrim", PrimitiveType.Cube, new Vector3(-11.5f, 2.85f, 2.6f), new Vector3(5.0f, 0.10f, 5.8f), matGlowPurple, null, true);

            // Camera Collision Test Pillars & Wall Cover (tests SphereCast camera pull-in cleanly)
            AddPart(env.transform, "CollisionWall_SW", PrimitiveType.Cube, new Vector3(-6.5f, 2.5f, -13.5f), new Vector3(6.5f, 5.0f, 1.1f), matWallMetal, null, false);
            AddPart(env.transform, "CollisionPillar_SE", PrimitiveType.Cube, new Vector3(7.0f, 3.0f, -12.5f), new Vector3(2.2f, 6.0f, 2.2f), matWallMetal, null, false);

            // =========================================================================
            // 1B. THE RIFT GATE — CENTRAL DIMENSIONAL LEVEL-SELECT PORTAL
            // Preserves the recognizable central dark-metal archway frame while transforming
            // its interior, inner rune strips, lighting, and particles dynamically per world.
            // =========================================================================
            RiftWorldCatalog worldCatalog = CreateOrUpdateRiftWorldCatalog();
            Material matPortalSurface = CreateOrUpdatePortalMaterial();
            Material matRiftParticle = CreateOrUpdateParticleMaterial();

            GameObject riftRoot = new GameObject("RiftGate");
            riftRoot.transform.position = new Vector3(0f, 0f, 6.5f);

            // Recognizable physical frame (same placement & silhouette as original central arch)
            AddPart(riftRoot.transform, "RiftFrame_PillarLeft", PrimitiveType.Cube, new Vector3(-4.5f, 2.6f, 0f), new Vector3(1.4f, 5.2f, 1.4f), matWallMetal, null, false);
            AddPart(riftRoot.transform, "RiftFrame_PillarRight", PrimitiveType.Cube, new Vector3(4.5f, 2.6f, 0f), new Vector3(1.4f, 5.2f, 1.4f), matWallMetal, null, false);
            AddPart(riftRoot.transform, "RiftFrame_TopLintel", PrimitiveType.Cube, new Vector3(0f, 5.2f, 0f), new Vector3(10.6f, 1.0f, 1.5f), matWallMetal, null, false);
            AddPart(riftRoot.transform, "RiftFrame_Threshold", PrimitiveType.Cube, new Vector3(0f, 0.08f, 0f), new Vector3(8.2f, 0.16f, 1.8f), matWallMetal, null, false);

            // Dynamic inner energy rune strips that tint & pulse with the selected world
            GameObject runeTop = AddPart(riftRoot.transform, "RiftRune_Top", PrimitiveType.Cube, new Vector3(0f, 4.65f, 0f), new Vector3(7.6f, 0.22f, 0.42f), matTrimCyan, null, true);
            GameObject runeLeft = AddPart(riftRoot.transform, "RiftRune_Left", PrimitiveType.Cube, new Vector3(-3.78f, 2.38f, 0f), new Vector3(0.20f, 4.45f, 0.42f), matTrimCyan, null, true);
            GameObject runeRight = AddPart(riftRoot.transform, "RiftRune_Right", PrimitiveType.Cube, new Vector3(3.78f, 2.38f, 0f), new Vector3(0.20f, 4.45f, 0.42f), matTrimCyan, null, true);
            GameObject runeFloor = AddPart(riftRoot.transform, "RiftRune_ThresholdGlow", PrimitiveType.Cube, new Vector3(0f, 0.17f, 0f), new Vector3(7.6f, 0.06f, 0.50f), matTrimCyan, null, true);

            // Swirling Dimensional Portal Surface inside the frame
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

            // Dynamic Portal Point Light illuminating the hero & stone deck in the selected world's colors
            GameObject portalLightGo = new GameObject("RiftPortalLight");
            portalLightGo.transform.SetParent(riftRoot.transform, false);
            portalLightGo.transform.localPosition = new Vector3(0f, 2.5f, -1.25f);
            Light portalLight = portalLightGo.AddComponent<Light>();
            portalLight.type = LightType.Point;
            portalLight.range = 20f;
            portalLight.intensity = 6.5f;
            portalLight.color = new Color(0.14f, 0.86f, 0.96f);

            // World-reactive WebGL-budgeted Particle Systems (primary atmosphere + sparks)
            ParticleSystem primaryPs = CreateRiftParticleSystem(riftRoot.transform, "RiftParticles_Primary", matRiftParticle, maxParticles: 64, rate: 28f, size: 0.26f, speed: 1.15f);
            ParticleSystem sparkPs = CreateRiftParticleSystem(riftRoot.transform, "RiftParticles_Sparks", matRiftParticle, maxParticles: 48, rate: 14f, size: 0.11f, speed: 2.2f);

            RiftGateController riftController = riftRoot.AddComponent<RiftGateController>();
            riftController.catalog = worldCatalog;
            riftController.portalCenter = riftRoot.transform;
            riftController.portalSurfaceRenderer = portalRenderer;
            riftController.frameAccentRenderers = new[]
            {
                runeTop.GetComponent<Renderer>(),
                runeLeft.GetComponent<Renderer>(),
                runeRight.GetComponent<Renderer>(),
                runeFloor.GetComponent<Renderer>()
            };
            riftController.portalLight = portalLight;
            riftController.primaryParticles = primaryPs;
            riftController.sparkParticles = sparkPs;

            // Dodge-test gate (low amber energy bar you can dodge through cleanly)
            AddPart(env.transform, "DodgeGate_PostL", PrimitiveType.Cube, new Vector3(-2.6f, 1.1f, -4.0f), new Vector3(0.45f, 2.2f, 0.45f), matWallMetal, null, false);
            AddPart(env.transform, "DodgeGate_PostR", PrimitiveType.Cube, new Vector3(2.6f, 1.1f, -4.0f), new Vector3(0.45f, 2.2f, 0.45f), matWallMetal, null, false);
            AddPart(env.transform, "DodgeGate_Beam", PrimitiveType.Cube, new Vector3(0f, 1.25f, -4.0f), new Vector3(4.8f, 0.22f, 0.22f), matHazardAmber, null, true);

            // =========================================================================
            // 2. CAPTAIN SCRAPBEARD PROTOTYPE BOSS TOTEM (BOSS LOCK-ON TARGET)
            // =========================================================================
            GameObject bossGo = new GameObject("CaptainScrapbeard_TrainingTotem");
            bossGo.transform.position = new Vector3(0f, 0f, 13.0f);
            AddPart(bossGo.transform, "Pedestal", PrimitiveType.Cylinder, new Vector3(0f, 0.4f, 0f), new Vector3(4.4f, 0.4f, 4.4f), matWallMetal, null, false);
            AddPart(bossGo.transform, "MechTorso", PrimitiveType.Cube, new Vector3(0f, 2.5f, 0f), new Vector3(2.8f, 3.0f, 2.0f), matBossIron, null, false);
            AddPart(bossGo.transform, "PirateCrestHat", PrimitiveType.Cube, new Vector3(0f, 4.55f, 0f), new Vector3(3.4f, 0.85f, 1.4f), matBossIron, new Vector3(0f, 0f, 6f), false);
            AddPart(bossGo.transform, "PirateHatTrim", PrimitiveType.Cube, new Vector3(0f, 4.2f, -0.72f), new Vector3(3.2f, 0.20f, 0.14f), matBossBrass, null, true);
            AddPart(bossGo.transform, "CannonArmRight", PrimitiveType.Cylinder, new Vector3(2.0f, 2.55f, -0.6f), new Vector3(0.85f, 1.4f, 0.85f), matBossBrass, new Vector3(90f, 0f, 0f), false);
            AddPart(bossGo.transform, "AnchorArmLeft", PrimitiveType.Cube, new Vector3(-2.0f, 2.2f, -0.3f), new Vector3(0.75f, 2.4f, 0.75f), matBossIron, new Vector3(12f, 0f, 10f), false);

            GameObject bossCore = AddPart(bossGo.transform, "VulnerableEnergyCore", PrimitiveType.Sphere, new Vector3(0f, 2.55f, -1.05f), new Vector3(0.95f, 0.95f, 0.65f), matBossCore, null, true);
            GameObject ringRoot = new GameObject("RotatingHalo");
            ringRoot.transform.SetParent(bossGo.transform, false);
            ringRoot.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            AddPart(ringRoot.transform, "RingNodeA", PrimitiveType.Cube, new Vector3(2.9f, 0f, 0f), new Vector3(0.45f, 0.45f, 0.45f), matTrimCyan, null, true);
            AddPart(ringRoot.transform, "RingNodeB", PrimitiveType.Cube, new Vector3(-2.9f, 0f, 0f), new Vector3(0.45f, 0.45f, 0.45f), matGlowPurple, null, true);
            AddPart(ringRoot.transform, "RingNodeC", PrimitiveType.Cube, new Vector3(0f, 0f, 2.9f), new Vector3(0.45f, 0.45f, 0.45f), matTrimCyan, null, true);
            AddPart(ringRoot.transform, "RingNodeD", PrimitiveType.Cube, new Vector3(0f, 0f, -2.9f), new Vector3(0.45f, 0.45f, 0.45f), matGlowPurple, null, true);

            LockOnTarget lockTarget = bossGo.AddComponent<LockOnTarget>();
            lockTarget.displayName = "CAPTAIN SCRAPBEARD [TRAINING TOTEM]";
            lockTarget.aimOffset = new Vector3(0f, 2.55f, 0f);
            lockTarget.maxLockDistance = 42f;
            lockTarget.isBoss = true;

            BossTotemSpinner spinner = bossGo.AddComponent<BossTotemSpinner>();
            spinner.ringTransform = ringRoot.transform;
            spinner.coreTransform = bossCore.transform;

            // =========================================================================
            // 3. ORIGINAL ALIEN MECHANIC HERO (ARTICULATED STYLIZED RIG)
            // =========================================================================
            GameObject heroGo = new GameObject("TezosArenaHero");
            heroGo.layer = IgnoreRaycastLayer;
            heroGo.transform.position = new Vector3(0f, 0.2f, -10f);

            CharacterController cc = heroGo.AddComponent<CharacterController>();
            cc.height = 1.82f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.91f, 0f);
            cc.slopeLimit = 48f;
            cc.stepOffset = 0.42f;
            cc.skinWidth = 0.04f;

            HeroCharacterMotor motor = heroGo.AddComponent<HeroCharacterMotor>();
            motor.spawnPosition = new Vector3(0f, 0.2f, -10f);

            HeroProceduralAnimator heroAnim = heroGo.AddComponent<HeroProceduralAnimator>();
            heroAnim.motor = motor;

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.layer = IgnoreRaycastLayer;
            visualRoot.transform.SetParent(heroGo.transform, false);
            heroAnim.visualRoot = visualRoot.transform;

            // Articulated Legs
            GameObject leftLeg = new GameObject("LeftLegPivot");
            leftLeg.transform.SetParent(visualRoot.transform, false);
            leftLeg.transform.localPosition = new Vector3(-0.18f, 0.68f, 0f);
            AddPart(leftLeg.transform, "LeftThigh", PrimitiveType.Capsule, new Vector3(0f, -0.28f, 0f), new Vector3(0.22f, 0.30f, 0.22f), matFurCopper, null, true, IgnoreRaycastLayer);
            AddPart(leftLeg.transform, "LeftBoot", PrimitiveType.Cube, new Vector3(0f, -0.58f, 0.06f), new Vector3(0.24f, 0.20f, 0.36f), matArmorPurple, null, true, IgnoreRaycastLayer);
            AddPart(leftLeg.transform, "LeftBootTrim", PrimitiveType.Cube, new Vector3(0f, -0.52f, 0.06f), new Vector3(0.26f, 0.06f, 0.38f), matTrimCyan, null, true, IgnoreRaycastLayer);
            heroAnim.leftLegPivot = leftLeg.transform;

            GameObject rightLeg = new GameObject("RightLegPivot");
            rightLeg.transform.SetParent(visualRoot.transform, false);
            rightLeg.transform.localPosition = new Vector3(0.18f, 0.68f, 0f);
            AddPart(rightLeg.transform, "RightThigh", PrimitiveType.Capsule, new Vector3(0f, -0.28f, 0f), new Vector3(0.22f, 0.30f, 0.22f), matFurCopper, null, true, IgnoreRaycastLayer);
            AddPart(rightLeg.transform, "RightBoot", PrimitiveType.Cube, new Vector3(0f, -0.58f, 0.06f), new Vector3(0.24f, 0.20f, 0.36f), matArmorPurple, null, true, IgnoreRaycastLayer);
            AddPart(rightLeg.transform, "RightBootTrim", PrimitiveType.Cube, new Vector3(0f, -0.52f, 0.06f), new Vector3(0.26f, 0.06f, 0.38f), matTrimCyan, null, true, IgnoreRaycastLayer);
            heroAnim.rightLegPivot = rightLeg.transform;

            // Torso + Asymmetrical Mechanic Armor + Compact Backpack
            GameObject torso = new GameObject("TorsoPivot");
            torso.transform.SetParent(visualRoot.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            heroAnim.torsoPivot = torso.transform;

            AddPart(torso.transform, "PelvisBelt", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.54f, 0.16f, 0.38f), matArmorPurple, null, true, IgnoreRaycastLayer);
            AddPart(torso.transform, "BeltBuckleCyan", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.20f), new Vector3(0.16f, 0.11f, 0.05f), matTrimCyan, null, true, IgnoreRaycastLayer);
            AddPart(torso.transform, "ChestBody", PrimitiveType.Capsule, new Vector3(0f, 0.34f, 0f), new Vector3(0.52f, 0.34f, 0.38f), matFurCopper, null, true, IgnoreRaycastLayer);
            AddPart(torso.transform, "ChestCreamMark", PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0.14f), new Vector3(0.32f, 0.42f, 0.20f), matFurCream, null, true, IgnoreRaycastLayer);
            // Asymmetrical shoulder pauldron + tech chest strap
            AddPart(torso.transform, "AsymPauldronLeft", PrimitiveType.Sphere, new Vector3(-0.34f, 0.56f, 0f), new Vector3(0.30f, 0.24f, 0.32f), matArmorPurple, new Vector3(0f, 0f, 18f), true, IgnoreRaycastLayer);
            AddPart(torso.transform, "AsymPauldronGlow", PrimitiveType.Cube, new Vector3(-0.42f, 0.58f, 0.04f), new Vector3(0.08f, 0.14f, 0.22f), matTrimCyan, null, true, IgnoreRaycastLayer);
            AddPart(torso.transform, "DiagonalHarness", PrimitiveType.Cube, new Vector3(0f, 0.38f, 0.19f), new Vector3(0.56f, 0.10f, 0.06f), matArmorPurple, new Vector3(0f, 0f, -36f), true, IgnoreRaycastLayer);

            // Compact Mechanical Backpack + Thruster Glow
            AddPart(torso.transform, "MechanicBackpack", PrimitiveType.Cube, new Vector3(0f, 0.38f, -0.28f), new Vector3(0.46f, 0.50f, 0.24f), matArmorPurple, null, true, IgnoreRaycastLayer);
            AddPart(torso.transform, "BackpackPurpleCore", PrimitiveType.Cylinder, new Vector3(0f, 0.44f, -0.40f), new Vector3(0.20f, 0.06f, 0.20f), matGlowPurple, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
            GameObject thrusterGlow = AddPart(torso.transform, "BackpackThrusterGlow", PrimitiveType.Cube, new Vector3(0f, 0.16f, -0.34f), new Vector3(0.34f, 0.10f, 0.14f), matTrimCyan, null, true, IgnoreRaycastLayer);
            heroAnim.backpackThrusterGlow = thrusterGlow.transform;

            // Head + Cream Facial Markings + Big Amber Eyes + Eyebrows + Large Split-Tip Ears
            GameObject head = new GameObject("HeadPivot");
            head.transform.SetParent(torso.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            heroAnim.headPivot = head.transform;

            AddPart(head.transform, "HeadSphere", PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), new Vector3(0.56f, 0.52f, 0.54f), matFurCopper, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "CheekCreamL", PrimitiveType.Sphere, new Vector3(-0.18f, 0.18f, 0.18f), new Vector3(0.22f, 0.18f, 0.16f), matFurCream, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "CheekCreamR", PrimitiveType.Sphere, new Vector3(0.18f, 0.18f, 0.18f), new Vector3(0.22f, 0.18f, 0.16f), matFurCream, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "Muzzle", PrimitiveType.Sphere, new Vector3(0f, 0.17f, 0.26f), new Vector3(0.24f, 0.17f, 0.22f), matFurCream, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "Nose", PrimitiveType.Sphere, new Vector3(0f, 0.20f, 0.36f), new Vector3(0.09f, 0.07f, 0.08f), matDarkBrow, null, true, IgnoreRaycastLayer);
            // Big expressive amber eyes + eyebrows
            AddPart(head.transform, "EyeLeft", PrimitiveType.Sphere, new Vector3(-0.13f, 0.29f, 0.23f), new Vector3(0.14f, 0.16f, 0.10f), matEyeAmber, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "EyeRight", PrimitiveType.Sphere, new Vector3(0.13f, 0.29f, 0.23f), new Vector3(0.14f, 0.16f, 0.10f), matEyeAmber, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "PupilLeft", PrimitiveType.Sphere, new Vector3(-0.13f, 0.29f, 0.275f), new Vector3(0.06f, 0.08f, 0.04f), matDarkBrow, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "PupilRight", PrimitiveType.Sphere, new Vector3(0.13f, 0.29f, 0.275f), new Vector3(0.06f, 0.08f, 0.04f), matDarkBrow, null, true, IgnoreRaycastLayer);
            AddPart(head.transform, "BrowLeft", PrimitiveType.Cube, new Vector3(-0.14f, 0.39f, 0.25f), new Vector3(0.15f, 0.045f, 0.05f), matDarkBrow, new Vector3(0f, 0f, -10f), true, IgnoreRaycastLayer);
            AddPart(head.transform, "BrowRight", PrimitiveType.Cube, new Vector3(0.14f, 0.39f, 0.25f), new Vector3(0.15f, 0.045f, 0.05f), matDarkBrow, new Vector3(0f, 0f, 10f), true, IgnoreRaycastLayer);

            // Large Expressive Ears with Distinctive Split Tips
            GameObject earL = new GameObject("LeftEarPivot");
            earL.transform.SetParent(head.transform, false);
            earL.transform.localPosition = new Vector3(-0.22f, 0.42f, -0.02f);
            AddPart(earL.transform, "EarBaseL", PrimitiveType.Cube, new Vector3(-0.04f, 0.20f, 0f), new Vector3(0.16f, 0.36f, 0.09f), matFurCopper, new Vector3(0f, 0f, 10f), true, IgnoreRaycastLayer);
            AddPart(earL.transform, "EarSplitTipL_A", PrimitiveType.Cube, new Vector3(-0.11f, 0.44f, 0f), new Vector3(0.07f, 0.20f, 0.07f), matFurSand, new Vector3(0f, 0f, 24f), true, IgnoreRaycastLayer);
            AddPart(earL.transform, "EarSplitTipL_B", PrimitiveType.Cube, new Vector3(0.01f, 0.43f, 0f), new Vector3(0.07f, 0.18f, 0.07f), matFurCream, new Vector3(0f, 0f, -8f), true, IgnoreRaycastLayer);
            heroAnim.leftEarPivot = earL.transform;

            GameObject earR = new GameObject("RightEarPivot");
            earR.transform.SetParent(head.transform, false);
            earR.transform.localPosition = new Vector3(0.22f, 0.42f, -0.02f);
            AddPart(earR.transform, "EarBaseR", PrimitiveType.Cube, new Vector3(0.04f, 0.20f, 0f), new Vector3(0.16f, 0.36f, 0.09f), matFurCopper, new Vector3(0f, 0f, -10f), true, IgnoreRaycastLayer);
            AddPart(earR.transform, "EarSplitTipR_A", PrimitiveType.Cube, new Vector3(0.11f, 0.44f, 0f), new Vector3(0.07f, 0.20f, 0.07f), matFurSand, new Vector3(0f, 0f, -24f), true, IgnoreRaycastLayer);
            AddPart(earR.transform, "EarSplitTipR_B", PrimitiveType.Cube, new Vector3(-0.01f, 0.43f, 0f), new Vector3(0.07f, 0.18f, 0.07f), matFurCream, new Vector3(0f, 0f, 8f), true, IgnoreRaycastLayer);
            heroAnim.rightEarPivot = earR.transform;

            // Articulated Arms + Oversized Modular Mechanical Wrench
            GameObject armL = new GameObject("LeftArmPivot");
            armL.transform.SetParent(torso.transform, false);
            armL.transform.localPosition = new Vector3(-0.34f, 0.52f, 0f);
            AddPart(armL.transform, "LeftArmLimb", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), new Vector3(0.16f, 0.26f, 0.16f), matFurCopper, null, true, IgnoreRaycastLayer);
            AddPart(armL.transform, "LeftBracer", PrimitiveType.Cube, new Vector3(0f, -0.36f, 0f), new Vector3(0.20f, 0.18f, 0.20f), matArmorPurple, null, true, IgnoreRaycastLayer);
            heroAnim.leftArmPivot = armL.transform;

            GameObject armR = new GameObject("RightArmPivot");
            armR.transform.SetParent(torso.transform, false);
            armR.transform.localPosition = new Vector3(0.34f, 0.52f, 0f);
            AddPart(armR.transform, "RightArmLimb", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), new Vector3(0.16f, 0.26f, 0.16f), matFurCopper, null, true, IgnoreRaycastLayer);
            AddPart(armR.transform, "RightGlove", PrimitiveType.Cube, new Vector3(0f, -0.42f, 0f), new Vector3(0.18f, 0.16f, 0.18f), matArmorPurple, null, true, IgnoreRaycastLayer);
            heroAnim.rightArmPivot = armR.transform;

            GameObject wrench = new GameObject("ModularWrenchPivot");
            wrench.transform.SetParent(armR.transform, false);
            wrench.transform.localPosition = new Vector3(0.04f, -0.44f, 0.10f);
            AddPart(wrench.transform, "WrenchShaft", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.34f), new Vector3(0.09f, 0.42f, 0.09f), matWrenchMetal, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
            AddPart(wrench.transform, "WrenchCoreGlow", PrimitiveType.Cube, new Vector3(0f, 0f, 0.55f), new Vector3(0.14f, 0.12f, 0.14f), matTrimCyan, null, true, IgnoreRaycastLayer);
            AddPart(wrench.transform, "WrenchJawL", PrimitiveType.Cube, new Vector3(-0.14f, 0f, 0.78f), new Vector3(0.09f, 0.12f, 0.30f), matWrenchMetal, new Vector3(0f, 18f, 0f), true, IgnoreRaycastLayer);
            AddPart(wrench.transform, "WrenchJawR", PrimitiveType.Cube, new Vector3(0.14f, 0f, 0.78f), new Vector3(0.09f, 0.12f, 0.30f), matWrenchMetal, new Vector3(0f, -18f, 0f), true, IgnoreRaycastLayer);
            AddPart(wrench.transform, "WrenchHeadBridge", PrimitiveType.Cube, new Vector3(0f, 0f, 0.65f), new Vector3(0.34f, 0.13f, 0.12f), matWrenchMetal, null, true, IgnoreRaycastLayer);
            heroAnim.wrenchPivot = wrench.transform;

            // Distinctive Striped Tail with Mechanical Attachment
            Transform tailParent = torso.transform;
            Transform[] tailSegs = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject seg = new GameObject($"TailSeg_{i}");
                seg.transform.SetParent(tailParent, false);
                seg.transform.localPosition = i == 0 ? new Vector3(0f, 0.08f, -0.22f) : new Vector3(0f, 0.02f, -0.22f);
                Material segMat = (i % 2 == 0) ? matFurCopper : matFurSand;
                AddPart(seg.transform, $"TailMesh_{i}", PrimitiveType.Capsule, new Vector3(0f, 0f, -0.10f), new Vector3(0.14f - i * 0.015f, 0.13f, 0.14f - i * 0.015f), segMat, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
                if (i == 3)
                {
                    // Mechanical tail-tip attachment
                    AddPart(seg.transform, "TailMechClamp", PrimitiveType.Cube, new Vector3(0f, 0f, -0.22f), new Vector3(0.16f, 0.16f, 0.18f), matArmorPurple, null, true, IgnoreRaycastLayer);
                    AddPart(seg.transform, "TailMechTipGlow", PrimitiveType.Sphere, new Vector3(0f, 0f, -0.33f), new Vector3(0.12f, 0.12f, 0.12f), matTrimCyan, null, true, IgnoreRaycastLayer);
                }
                tailSegs[i] = seg.transform;
                tailParent = seg.transform;
            }
            heroAnim.tailSegments = tailSegs;

            // =========================================================================
            // 4. MAIN CAMERA + THIRD-PERSON 4-MODE CAMERA RIG + SYSTEMS
            // =========================================================================
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.28f, 0.62f, 0.88f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 240f;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            ThirdPersonCameraRig camRig = camGo.AddComponent<ThirdPersonCameraRig>();
            camRig.heroMotor = motor;
            camRig.targetCamera = cam;
            camRig.collisionMask = ~(1 << IgnoreRaycastLayer); // Ignore hero's collider

            GameObject systemsGo = new GameObject("GameSystems");
            PerformanceMonitor perf = systemsGo.AddComponent<PerformanceMonitor>();
            TezosInputMonitor input = systemsGo.AddComponent<TezosInputMonitor>();
            TestArenaHud hud = systemsGo.AddComponent<TestArenaHud>();

            motor.inputMonitor = input;
            camRig.inputMonitor = input;
            riftController.inputMonitor = input;
            riftController.heroMotor = motor;

            hud.perfMonitor = perf;
            hud.inputMonitor = input;
            hud.heroMotor = motor;
            hud.heroAnimator = heroAnim;
            hud.cameraRig = camRig;
            hud.riftGate = riftController;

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
                w.biomeTag = "Tropical Battleplex — Alternating Bosses (1A / 1B)";
                w.description = "Turquoise energy ring, floating pirate galleon stands, jump pads, explosive barrels, and alternating Battleplex bosses.";
                w.targetSceneName = "PiratesCove";
                w.defaultBossName = "ARACHNO-CORSAIR";
                w.defaultBossSubtitle = "Abyssal Jumping Spider Queen";
                w.isRandomizedChaosMode = false;
                w.bossVariants = new System.Collections.Generic.List<BossVariantEntry>
                {
                    new BossVariantEntry
                    {
                        variantCode = "1A",
                        bossId = "pirate-spider",
                        displayName = "ARACHNO-CORSAIR",
                        subtitle = "Abyssal Jumping Spider Queen",
                        usesArachnidModel = true
                    },
                    new BossVariantEntry
                    {
                        variantCode = "1B",
                        bossId = "pirate-scrapbeard",
                        displayName = "CAPTAIN SCRAPBEARD",
                        subtitle = "Dread Mechanical Pirate Captain",
                        usesArachnidModel = false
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
                w.biomeTag = "Volcanic Hellfire Dimension";
                w.description = "Churning molten magma chasms, scorched obsidian bridges, rising embers, and relentless hellfire storms.";
                w.targetSceneName = "InfernalRealm";
                w.defaultBossName = "PYRO-FORGE WARDEN";
                w.defaultBossSubtitle = "Molten Obsidian Colossus";
                w.isRandomizedChaosMode = false;
                w.bossVariants = new System.Collections.Generic.List<BossVariantEntry>
                {
                    new BossVariantEntry
                    {
                        variantCode = "2A",
                        bossId = "infernal-warden",
                        displayName = "PYRO-FORGE WARDEN",
                        subtitle = "Hellforged Molten Colossus",
                        usesArachnidModel = false
                    },
                    new BossVariantEntry
                    {
                        variantCode = "2B",
                        bossId = "infernal-hound",
                        displayName = "CINDERFANG BEHEMOTH",
                        subtitle = "Infernal Magma Stalker",
                        usesArachnidModel = true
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
                w.biomeTag = "Cryogenic Glacial Frontier";
                w.description = "Razor-sharp ice spires, howling snowstorms, shattered frozen crystals, and sub-zero ancient reactors.";
                w.targetSceneName = "FrozenWastes";
                w.defaultBossName = "CRYO-LEVIATHAN";
                w.defaultBossSubtitle = "Sub-Zero Glacial Dreadnought";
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
                        displayName = "GLACIAL RAVAGER",
                        subtitle = "Quadrupedal Frost Predator",
                        usesArachnidModel = true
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
                w.targetSceneName = "AlienDimension";
                w.defaultBossName = "ASTRAL VOIDLORD";
                w.defaultBossSubtitle = "Gravity-Warping Rift Sovereign";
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
                        bossId = "alien-witness",
                        displayName = "OCULAR RIFTMIND",
                        subtitle = "Witness Bloom Sovereign",
                        usesArachnidModel = true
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
                w.displayName = "CHAOS RIFT [RANDOM]";
                w.biomeTag = "Randomized Boss + Portal Theme Remix";
                w.description = "Fuses all 4 realms! Randomizes the arena palette, lighting, Boss encounter, and environmental modifiers on entry.";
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
