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

        private static void BuildTestArenaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Dramatic premium coastal-citadel lighting + Procedural Skybox + URP ACES/Bloom Post-Processing
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.38f, 0.56f, 0.78f);
            RenderSettings.ambientEquatorColor = new Color(0.28f, 0.36f, 0.50f);
            RenderSettings.ambientGroundColor = new Color(0.14f, 0.14f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.14f, 0.36f, 0.52f);
            RenderSettings.fogStartDistance = 85f;
            RenderSettings.fogEndDistance = 290f;

            // Warm golden key sun light
            GameObject sunGo = new GameObject("Directional Sun");
            Light sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.93f, 0.80f);
            sun.intensity = 2.0f;
            sun.shadows = LightShadows.Soft;
            sunGo.transform.rotation = Quaternion.Euler(42f, -34f, 0f);

            // Premium Textured Stylized PBR Materials (No flat untextured cubes!)
            Material matDeck = MakeUrpMat("Mat_ArenaDeck", new Color(0.28f, 0.33f, 0.42f), 0.44f, 0.28f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matDeck, "HexDeck", new Vector2(18f, 18f));
            Material matSandstone = MakeUrpMat("Mat_ArenaSandstone", new Color(0.76f, 0.62f, 0.44f), 0.28f, 0.05f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matSandstone, "SciFiPanel", new Vector2(6f, 6f));
            Material matWallMetal = MakeUrpMat("Mat_ArenaWallMetal", new Color(0.18f, 0.22f, 0.31f), 0.58f, 0.48f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matWallMetal, "SciFiPanel", new Vector2(4f, 4f));
            Material matOcean = PremiumVisualsFactory.CreateOrUpdateOceanMaterial("Mat_SanctuaryOcean", new Color(0.02f, 0.14f, 0.28f), new Color(0.05f, 0.54f, 0.72f), new Color(0.35f, 0.95f, 1.00f));
            Material matTrimCyan = MakeUrpMat("Mat_GlowCyan", new Color(0.12f, 0.92f, 1.00f), 0.85f, 0f, new Color(0.16f, 1.75f, 2.20f));
            Material matGlowPurple = MakeUrpMat("Mat_GlowPurple", new Color(0.68f, 0.28f, 1.00f), 0.85f, 0f, new Color(1.30f, 0.40f, 2.15f));
            Material matHazardAmber = MakeUrpMat("Mat_HazardAmber", new Color(0.98f, 0.62f, 0.14f), 0.65f, 0f, new Color(1.65f, 0.85f, 0.12f));

            // Boss Training Totem Materials
            Material matBossIron = MakeUrpMat("Mat_BossIron", new Color(0.24f, 0.25f, 0.30f), 0.55f, 0.65f);
            Material matBossBrass = MakeUrpMat("Mat_BossBrass", new Color(0.78f, 0.56f, 0.20f), 0.65f, 0.60f);
            Material matBossCore = MakeUrpMat("Mat_BossCore", new Color(1.0f, 0.46f, 0.10f), 0.85f, 0f, new Color(2.1f, 0.90f, 0.16f));

            // =========================================================================
            // 1. GRAND 88m x 88m SANCTUARY CITADEL HUB & ANIMATED OCEAN HORIZON
            // =========================================================================
            GameObject env = new GameObject("Environment");

            // Expansive animated shimmering turquoise ocean stretching to the horizon
            AddPart(env.transform, "TurquoiseOcean", PrimitiveType.Plane, new Vector3(0f, -8.5f, 0f), new Vector3(70f, 1f, 70f), matOcean, null, true);

            // Grand 88m x 88m main sanctuary fortress courtyard (over 5x larger than old 38m deck!)
            AddPart(env.transform, "ArenaMainDeck", PrimitiveType.Cube, new Vector3(0f, -0.5f, 0f), new Vector3(88f, 1f, 88f), matDeck, null, false);
            AddPart(env.transform, "ArenaIslandBase", PrimitiveType.Cube, new Vector3(0f, -5.0f, 0f), new Vector3(94f, 8f, 94f), matSandstone, null, true);

            // Grand central Rift Plaza inlay + glowing concentric conduits
            AddPart(env.transform, "CenterInlay", PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 4f), new Vector3(24f, 0.02f, 24f), matSandstone, null, true);
            AddPart(env.transform, "CenterGlowTrim", PrimitiveType.Cylinder, new Vector3(0f, 0.028f, 4f), new Vector3(19f, 0.02f, 19f), matTrimCyan, null, true);
            AddPart(env.transform, "CenterInnerDeck", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 4f), new Vector3(17.8f, 0.02f, 17.8f), matDeck, null, true);
            // Grand glowing ceremonial runway leading straight from Hero Spawn to the Rift Gate!
            AddPart(env.transform, "RunwayStripL", PrimitiveType.Cube, new Vector3(-3.8f, 0.05f, -10f), new Vector3(0.32f, 0.05f, 34f), matTrimCyan, null, true);
            AddPart(env.transform, "RunwayStripR", PrimitiveType.Cube, new Vector3(3.8f, 0.05f, -10f), new Vector3(0.32f, 0.05f, 34f), matTrimCyan, null, true);

            // Glowing perimeter battlements & beacon towers on all 4 corners
            AddPart(env.transform, "RailNorth", PrimitiveType.Cube, new Vector3(0f, 0.35f, 43.6f), new Vector3(88f, 0.7f, 0.8f), matWallMetal, null, false);
            AddPart(env.transform, "RailSouth", PrimitiveType.Cube, new Vector3(0f, 0.35f, -43.6f), new Vector3(88f, 0.7f, 0.8f), matWallMetal, null, false);
            AddPart(env.transform, "RailEast", PrimitiveType.Cube, new Vector3(43.6f, 0.35f, 0f), new Vector3(0.8f, 0.7f, 88f), matWallMetal, null, false);
            AddPart(env.transform, "RailWest", PrimitiveType.Cube, new Vector3(-43.6f, 0.35f, 0f), new Vector3(0.8f, 0.7f, 88f), matWallMetal, null, false);
            AddPart(env.transform, "RailNorthGlow", PrimitiveType.Cube, new Vector3(0f, 0.76f, 43.6f), new Vector3(86f, 0.14f, 0.35f), matTrimCyan, null, true);
            AddPart(env.transform, "RailSouthGlow", PrimitiveType.Cube, new Vector3(0f, 0.76f, -43.6f), new Vector3(86f, 0.14f, 0.35f), matTrimCyan, null, true);
            AddPart(env.transform, "RailEastGlow", PrimitiveType.Cube, new Vector3(43.6f, 0.76f, 0f), new Vector3(0.35f, 0.14f, 86f), matGlowPurple, null, true);
            AddPart(env.transform, "RailWestGlow", PrimitiveType.Cube, new Vector3(-43.6f, 0.76f, 0f), new Vector3(0.35f, 0.14f, 86f), matGlowPurple, null, true);

            Vector3[] cornerBeacons = { new Vector3(-42f, 0f, 42f), new Vector3(42f, 0f, 42f), new Vector3(-42f, 0f, -42f), new Vector3(42f, 0f, -42f) };
            for (int c = 0; c < cornerBeacons.Length; c++)
            {
                AddPart(env.transform, $"CitadelSpire_{c}", PrimitiveType.Cube, cornerBeacons[c] + Vector3.up * 7.5f, new Vector3(3.6f, 15f, 3.6f), matWallMetal, null, false);
                AddPart(env.transform, $"CitadelBeacon_{c}", PrimitiveType.Sphere, cornerBeacons[c] + Vector3.up * 15.8f, new Vector3(2.2f, 2.2f, 2.2f), c % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);
            }

            // Ceremonial Colonnade Pillars framing the grand approach to the Rift Gate
            for (int p = -1; p <= 1; p += 2)
            {
                for (int r = 0; r < 3; r++)
                {
                    float z = -12f + r * 8.5f;
                    AddPart(env.transform, $"Colonnade_{p}_{r}", PrimitiveType.Cube, new Vector3(p * 11.5f, 3.4f, z), new Vector3(1.8f, 6.8f, 1.8f), matWallMetal, null, false);
                    AddPart(env.transform, $"ColonnadeCap_{p}_{r}", PrimitiveType.Cube, new Vector3(p * 11.5f, 6.9f, z), new Vector3(2.0f, 0.25f, 2.0f), matTrimCyan, null, true);
                }
            }

            // Distant scenic tropical-sci-fi cliff islands & floating obelisks on the horizon for rich depth!
            Vector3[] horizonIslands = { new Vector3(-92f, -3f, 88f), new Vector3(98f, -2f, 92f), new Vector3(-115f, -4f, -45f), new Vector3(112f, -3f, -55f), new Vector3(0f, -1f, 138f) };
            for (int i = 0; i < horizonIslands.Length; i++)
            {
                AddPart(env.transform, $"DistantCliff_{i}", PrimitiveType.Cube, horizonIslands[i] + Vector3.up * 10f, new Vector3(28f + i * 4f, 24f + i * 3f, 24f), matSandstone, new Vector3(0f, i * 28f, 0f), true);
                AddPart(env.transform, $"DistantSpire_{i}", PrimitiveType.Cylinder, horizonIslands[i] + Vector3.up * 28f, new Vector3(3.5f, 12f, 3.5f), matWallMetal, null, true);
                AddPart(env.transform, $"DistantOrb_{i}", PrimitiveType.Sphere, horizonIslands[i] + Vector3.up * 41f, new Vector3(3.4f, 3.4f, 3.4f), i % 2 == 0 ? matTrimCyan : matGlowPurple, null, true);
            }

            // EAST SIDE: Expanded Parkour & Double-Jump Citadel Course
            AddPart(env.transform, "JumpStep_1_Low", PrimitiveType.Cube, new Vector3(22f, 0.7f, -12f), new Vector3(6.0f, 1.4f, 6.0f), matSandstone, null, false);
            AddPart(env.transform, "JumpStep_2_Mid", PrimitiveType.Cube, new Vector3(26f, 1.6f, -1f), new Vector3(6.2f, 3.2f, 6.2f), matSandstone, null, false);
            AddPart(env.transform, "JumpStep_3_High", PrimitiveType.Cube, new Vector3(23f, 2.6f, 11f), new Vector3(7.5f, 5.2f, 7.5f), matWallMetal, null, false);
            AddPart(env.transform, "JumpStep_3_Beacon", PrimitiveType.Cube, new Vector3(23f, 5.26f, 11f), new Vector3(7.0f, 0.14f, 7.0f), matTrimCyan, null, true);

            // WEST SIDE: Grand Sloped Citadel Ramp + Elevated Observation Mezzanine
            AddPart(env.transform, "SlopeRamp", PrimitiveType.Cube, new Vector3(-23f, 1.8f, -10f), new Vector3(6.5f, 0.6f, 14.0f), matSandstone, new Vector3(-16f, 0f, 0f), false);
            AddPart(env.transform, "WestOverlook", PrimitiveType.Cube, new Vector3(-23f, 2.0f, 4.0f), new Vector3(8.5f, 4.0f, 11.0f), matWallMetal, null, false);
            AddPart(env.transform, "WestOverlookTrim", PrimitiveType.Cube, new Vector3(-23f, 4.06f, 4.0f), new Vector3(8.2f, 0.14f, 10.6f), matGlowPurple, null, true);

            // Camera Collision Test Archway & Cover Pillars
            AddPart(env.transform, "CollisionWall_SW", PrimitiveType.Cube, new Vector3(-13f, 2.8f, -24f), new Vector3(9.5f, 5.6f, 1.4f), matWallMetal, null, false);
            AddPart(env.transform, "CollisionPillar_SE", PrimitiveType.Cube, new Vector3(13f, 3.4f, -22f), new Vector3(2.8f, 6.8f, 2.8f), matWallMetal, null, false);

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
            riftController.portalBackSurfaceRenderer = portalBackRenderer;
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
            AddPart(bossGo.transform, "MechLegLeft",  PrimitiveType.Cube, new Vector3(-0.78f, 0.52f, 0f), new Vector3(0.85f, 1.04f, 0.95f), matWallMetal, null, false);
            AddPart(bossGo.transform, "MechLegRight", PrimitiveType.Cube, new Vector3( 0.78f, 0.52f, 0f), new Vector3(0.85f, 1.04f, 0.95f), matWallMetal, null, false);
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

            // Shootable Red Explosive Hazard Barrels in the Sanctuary Hub Training Yard so the gun has instant live targets!
            Material matBarrelRed = MakeUrpMat("Mat_HubExplosiveBarrelRed", new Color(0.86f, 0.14f, 0.10f), 0.52f, 0.22f, new Color(0.35f, 0.04f, 0.02f));
            Vector3[] hubBarrelPositions =
            {
                new Vector3(-7.5f, 0f, -2.5f),
                new Vector3(-8.8f, 0f, -1.6f),
                new Vector3( 7.5f, 0f, -2.5f),
                new Vector3( 8.8f, 0f, -1.6f),
                new Vector3(-6.2f, 0f, 12.2f),
                new Vector3( 6.2f, 0f, 12.2f)
            };
            ExplosiveBarrelTarget[] hubBarrels = new ExplosiveBarrelTarget[hubBarrelPositions.Length];
            for (int b = 0; b < hubBarrelPositions.Length; b++)
            {
                GameObject bRoot = new GameObject($"HubExplosiveBarrel_{b}");
                bRoot.transform.SetParent(env.transform, false);
                bRoot.transform.position = hubBarrelPositions[b];
                AddPart(bRoot.transform, "BarrelBody", PrimitiveType.Cylinder, new Vector3(0f, 0.82f, 0f), new Vector3(1.1f, 0.82f, 1.1f), matBarrelRed, null, false);
                AddPart(bRoot.transform, "BarrelHazardBand", PrimitiveType.Cylinder, new Vector3(0f, 0.82f, 0f), new Vector3(1.14f, 0.16f, 1.14f), matHazardAmber, null, true);
                ExplosiveBarrelTarget bt = bRoot.AddComponent<ExplosiveBarrelTarget>();
                bt.respawnTime = 6.5f;
                hubBarrels[b] = bt;
            }

            // =========================================================================
            // 2B. PHYSICAL 3D ELEMENTAL WEAPON ARMORY & COUNTER-BOSS SHOP KIOSK
            // =========================================================================
            Material matHydroOrb = MakeUrpMat("Mat_ShopHydroOrb", new Color(0.08f, 0.58f, 1.0f), 0.90f, 0f, new Color(0.15f, 1.45f, 3.20f));
            Material matFireOrb  = MakeUrpMat("Mat_ShopFireOrb",  new Color(1.0f, 0.38f, 0.06f), 0.90f, 0f, new Color(3.20f, 1.05f, 0.12f));
            Material matIceOrb   = MakeUrpMat("Mat_ShopIceOrb",   new Color(0.55f, 0.96f, 1.0f), 0.92f, 0f, new Color(0.85f, 2.55f, 3.20f));
            Material matElectroOrb = MakeUrpMat("Mat_ShopElectroOrb", new Color(1.0f, 0.84f, 0.16f), 0.90f, 0f, new Color(3.10f, 2.25f, 0.22f));

            GameObject armoryKiosk = new GameObject("ElementalWeaponArmoryKiosk");
            armoryKiosk.transform.SetParent(env.transform, false);
            armoryKiosk.transform.position = new Vector3(-6.8f, 0f, -6.5f);
            armoryKiosk.transform.rotation = Quaternion.Euler(0f, 38f, 0f);

            AddPart(armoryKiosk.transform, "KioskBasePad", PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0f), new Vector3(4.6f, 0.08f, 4.6f), matWallMetal, null, false);
            AddPart(armoryKiosk.transform, "KioskGlowRing", PrimitiveType.Cylinder, new Vector3(0f, 0.17f, 0f), new Vector3(4.2f, 0.03f, 4.2f), matHazardAmber, null, true);
            AddPart(armoryKiosk.transform, "KioskCounter", PrimitiveType.Cube, new Vector3(0f, 0.75f, 0f), new Vector3(2.8f, 1.2f, 1.4f), matBossIron, null, false);
            AddPart(armoryKiosk.transform, "KioskPillarL", PrimitiveType.Cube, new Vector3(-1.35f, 1.85f, -0.45f), new Vector3(0.32f, 3.4f, 0.32f), matWallMetal, null, true);
            AddPart(armoryKiosk.transform, "KioskPillarR", PrimitiveType.Cube, new Vector3( 1.35f, 1.85f, -0.45f), new Vector3(0.32f, 3.4f, 0.32f), matWallMetal, null, true);
            AddPart(armoryKiosk.transform, "KioskCanopy",  PrimitiveType.Cube, new Vector3(0f, 3.55f, -0.15f), new Vector3(3.4f, 0.36f, 1.6f), matBossBrass, null, true);

            GameObject holoCore = AddPart(armoryKiosk.transform, "HoloWeaponCore", PrimitiveType.Cube, new Vector3(0f, 2.15f, 0f), new Vector3(1.25f, 0.34f, 0.28f), matGlowPurple, new Vector3(0f, 0f, 14f), true);
            GameObject holoOrbit = new GameObject("HoloElementalOrbit");
            holoOrbit.transform.SetParent(armoryKiosk.transform, false);
            holoOrbit.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            AddPart(holoOrbit.transform, "Orb_Water",   PrimitiveType.Sphere, new Vector3( 1.15f, 0f, 0f), Vector3.one * 0.36f, matHydroOrb, null, true);
            AddPart(holoOrbit.transform, "Orb_Fire",    PrimitiveType.Sphere, new Vector3(-1.15f, 0f, 0f), Vector3.one * 0.36f, matFireOrb,  null, true);
            AddPart(holoOrbit.transform, "Orb_Ice",     PrimitiveType.Sphere, new Vector3(0f, 0f,  1.15f), Vector3.one * 0.36f, matIceOrb,   null, true);
            AddPart(holoOrbit.transform, "Orb_Electro", PrimitiveType.Sphere, new Vector3(0f, 0f, -1.15f), Vector3.one * 0.36f, matElectroOrb, null, true);

            BossTotemSpinner kioskSpinner = armoryKiosk.AddComponent<BossTotemSpinner>();
            kioskSpinner.ringTransform = holoOrbit.transform;
            kioskSpinner.coreTransform = holoCore.transform;

            // =========================================================================
            // 3. REAL UPGRADED BLENDER 3D ORIGINAL HERO (SKINNED ALIEN-FOX MECHANIC)
            // =========================================================================
            GameObject heroGo = PremiumVisualsFactory.BuildUpgraded3DHero(
                new Vector3(0f, 0.2f, -10.5f),
                out HeroCharacterMotor motor,
                out HeroProceduralAnimator heroAnim);

            // =========================================================================
            // 4. MAIN CAMERA + URP BLOOM / ACES + PROCEDURAL SKYBOX + SYSTEMS
            // =========================================================================
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 64f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 380f;
            PremiumVisualsFactory.EnsurePostProcessingAndSky(
                cam,
                zenith: new Color(0.05f, 0.08f, 0.22f),
                horizon: new Color(0.12f, 0.48f, 0.68f),
                cloud: new Color(0.28f, 0.84f, 0.98f),
                sun: new Color(1.0f, 0.82f, 0.42f));

            ThirdPersonCameraRig camRig = camGo.AddComponent<ThirdPersonCameraRig>();
            camRig.heroMotor = motor;
            camRig.targetCamera = cam;
            camRig.collisionMask = ~(1 << IgnoreRaycastLayer); // Ignore hero's collider

            Material matHubPlayerBolt = MakeUrpMat("Mat_HubPlayerPlasmaBolt", new Color(0.18f, 0.96f, 1.0f), 0.90f, 0f, new Color(0.35f, 2.50f, 3.00f));
            Material matHubNovaRocket = MakeUrpMat("Mat_HubNovaRocket", new Color(0.85f, 0.30f, 1.0f), 0.90f, 0f, new Color(2.20f, 0.55f, 2.90f));
            Material matHubBlastVfx   = MakeUrpMat("Mat_HubPlasmaBlast", new Color(1.0f, 0.68f, 0.16f), 0.88f, 0f, new Color(2.60f, 1.35f, 0.25f));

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
                w.displayName = "CHAOS RIFT [CO-OP RANDOM]";
                w.biomeTag = "3-Player Co-Op Squad Raid + Randomized Boss & Realm";
                w.description = "Fuses all 4 realms! Randomizes Sky, Ocean, Modifiers & any of the 8 animated 3D Bosses — play Solo or with a 3P Co-Op Squad!";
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
