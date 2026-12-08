using System.Collections.Generic;
using System.IO;
using UnityEditor;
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
    /// Generates the playable Pirate Battleplex Arena (PiratesCove.unity) featuring:
    /// - Octagonal sci-fi pirate coliseum deck with concentric energy rings
    /// - Crossed perimeter laser barriers (themed to match the portal's realm colors!)
    /// - 4 hovering pirate spectator barges with glowing thruster jets, floodlights & cannons
    /// - 4 glowing functional Jump Pads + tactical explosive barrels & cover blocks
    /// - Animated Captain Scrapbeard Boss presence (with LockOnTarget & Chaos Rift theme/name override)
    /// - Recognizable South Return Rift Gate to travel cleanly back to the Hub
    /// Exports BOTH TestArena.unity (Hub) and PiratesCove.unity (Pirate Arena) into Brotli WebGL.
    /// </summary>
    public static class PirateArenaBuilder
    {
        private const string TestArenaScenePath = "Assets/_Project/Scenes/TestArena.unity";
        private const string PirateArenaScenePath = "Assets/_Project/Scenes/PiratesCove.unity";
        private const string SmokeScenePath = "Assets/_Project/Scenes/SmokeTest.unity";
        private const string WebGLBuildDir = "Builds/WebGL";
        private const int IgnoreRaycastLayer = 2;

        [MenuItem("TezosArena/Pirate Arena/Create Hub + Pirate Arena Scenes")]
        public static void CreateAllArenaScenes()
        {
            TestArenaBuilder.CreateTestArenaSceneOnly();
            BuildPirateArenaScene();
            RegisterAllScenesInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TezosArena] Generated Hub (TestArena.unity) and Pirate Battleplex Arena (PiratesCove.unity).");
        }

        [MenuItem("TezosArena/Pirate Arena/Build Hub + Pirate Arena WebGL")]
        public static void BuildHubAndPirateArenaWebGL()
        {
            CreateAllArenaScenes();
            ExportDualSceneWebGL();
        }

        private static void RegisterAllScenesInBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(TestArenaScenePath, true),
                new EditorBuildSettingsScene(PirateArenaScenePath, true),
                new EditorBuildSettingsScene(SmokeScenePath, false)
            };
        }

        private static void BuildPirateArenaScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Dramatic sci-fi battleplex stadium atmosphere (makes lasers, thrusters, spotlights & portal pop!)
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.22f, 0.28f, 0.50f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.24f, 0.36f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.10f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.08f, 0.12f, 0.24f);
            RenderSettings.fogStartDistance = 42f;
            RenderSettings.fogEndDistance = 135f;

            // Main arena overhead key light
            GameObject keyLightGo = new GameObject("ArenaKeyLight");
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.86f, 0.94f, 1.0f);
            keyLight.intensity = 1.45f;
            keyLight.shadows = LightShadows.Soft;
            keyLightGo.transform.rotation = Quaternion.Euler(54f, -28f, 0f);

            // Materials
            Material matDeckSteel = TestArenaBuilder.MakeUrpMat("Mat_PirateArenaDeck", new Color(0.24f, 0.26f, 0.33f), 0.42f, 0.35f);
            Material matDeckWood = TestArenaBuilder.MakeUrpMat("Mat_PirateWoodPlanks", new Color(0.46f, 0.30f, 0.17f), 0.24f);
            Material matHullDark = TestArenaBuilder.MakeUrpMat("Mat_PirateHullDark", new Color(0.15f, 0.17f, 0.23f), 0.52f, 0.48f);
            Material matOceanDeep = TestArenaBuilder.MakeUrpMat("Mat_PirateAbyssOcean", new Color(0.03f, 0.24f, 0.34f), 0.82f);
            Material matPrimaryGlow = TestArenaBuilder.MakeUrpMat("Mat_ArenaPrimaryEnergy", new Color(0.14f, 0.90f, 0.98f), 0.80f, 0f, new Color(0.10f, 0.72f, 0.90f));
            Material matLaserAccent = TestArenaBuilder.MakeUrpMat("Mat_ArenaLaserAccent", new Color(1.00f, 0.56f, 0.14f), 0.80f, 0f, new Color(1.00f, 0.48f, 0.08f));
            Material matBarrelRed = TestArenaBuilder.MakeUrpMat("Mat_PirateExplosiveBarrel", new Color(0.82f, 0.16f, 0.12f), 0.38f);
            Material matBossIron = TestArenaBuilder.MakeUrpMat("Mat_BossIron", new Color(0.24f, 0.25f, 0.30f), 0.55f, 0.65f);
            Material matBossBrass = TestArenaBuilder.MakeUrpMat("Mat_BossBrass", new Color(0.78f, 0.56f, 0.20f), 0.65f, 0.60f);
            Material matBossCore = TestArenaBuilder.MakeUrpMat("Mat_BossCore", new Color(1.0f, 0.46f, 0.10f), 0.85f, 0f, new Color(1.0f, 0.42f, 0.08f));
            Material matFloodLight = TestArenaBuilder.MakeUrpMat("Mat_StadiumFloodLamp", new Color(1.0f, 0.84f, 0.56f), 0.85f, 0f, new Color(1.0f, 0.72f, 0.34f));

            // Original Hero Materials (reusing identical locked palette!)
            Material matFurCopper = TestArenaBuilder.MakeUrpMat("Mat_HeroFurCopper", new Color(0.84f, 0.43f, 0.16f), 0.22f);
            Material matFurSand = TestArenaBuilder.MakeUrpMat("Mat_HeroFurSand", new Color(0.66f, 0.36f, 0.18f), 0.22f);
            Material matFurCream = TestArenaBuilder.MakeUrpMat("Mat_HeroFurCream", new Color(0.95f, 0.88f, 0.74f), 0.20f);
            Material matEyeAmber = TestArenaBuilder.MakeUrpMat("Mat_HeroEyeAmber", new Color(0.98f, 0.68f, 0.12f), 0.88f, 0f, new Color(0.45f, 0.28f, 0.02f));
            Material matDarkBrow = TestArenaBuilder.MakeUrpMat("Mat_HeroDarkAccent", new Color(0.14f, 0.10f, 0.09f), 0.35f);
            Material matArmorPurple = TestArenaBuilder.MakeUrpMat("Mat_HeroArmorPurple", new Color(0.36f, 0.18f, 0.58f), 0.60f, 0.40f);
            Material matWrenchMetal = TestArenaBuilder.MakeUrpMat("Mat_HeroWrenchMetal", new Color(0.72f, 0.76f, 0.82f), 0.78f, 0.75f);
            Material matTrimCyan = TestArenaBuilder.MakeUrpMat("Mat_GlowCyan", new Color(0.12f, 0.88f, 0.96f), 0.75f, 0f, new Color(0.08f, 0.65f, 0.82f));
            Material matGlowPurple = TestArenaBuilder.MakeUrpMat("Mat_GlowPurple", new Color(0.64f, 0.30f, 0.96f), 0.75f, 0f, new Color(0.45f, 0.16f, 0.85f));

            RiftWorldCatalog worldCatalog = TestArenaBuilder.CreateOrUpdateRiftWorldCatalog();
            Material matPortalSurface = TestArenaBuilder.CreateOrUpdatePortalMaterial();
            Material matRiftParticle = TestArenaBuilder.CreateOrUpdateParticleMaterial();

            List<Renderer> primaryEnergyRenderers = new List<Renderer>();
            List<Renderer> secondaryAccentRenderers = new List<Renderer>();
            List<Light> stadiumLights = new List<Light>();

            // =========================================================================
            // 1. PIRATE BATTLEPLEX COLISEUM FLOOR & OCEAN ABYSS
            // =========================================================================
            GameObject env = new GameObject("PirateBattleplexEnvironment");

            // Deep glowing turquoise ocean abyss far beneath the floating arena
            TestArenaBuilder.AddPart(env.transform, "AbyssOcean", PrimitiveType.Cube, new Vector3(0f, -14f, 0f), new Vector3(360f, 1f, 360f), matOceanDeep, null, true);

            // Large circular battleplex stage (radius 23m -> diameter 46m)
            // Use MeshCollider (never default Cylinder CapsuleCollider, which inflates into a sphere on non-uniform scale!)
            GameObject mainDeck = TestArenaBuilder.AddPart(env.transform, "BattleplexMainCylinder", PrimitiveType.Cylinder, new Vector3(0f, -1.0f, 0f), new Vector3(46f, 1.0f, 46f), matDeckSteel, null, true);
            mainDeck.AddComponent<MeshCollider>();
            TestArenaBuilder.AddPart(env.transform, "BattleplexUnderHull", PrimitiveType.Cylinder, new Vector3(0f, -4.0f, 0f), new Vector3(38f, 3.0f, 38f), matHullDark, null, true);

            // Weathered pirate timber combat ring inlay + glowing concentric energy rings
            TestArenaBuilder.AddPart(env.transform, "InnerTimberRing", PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0f), new Vector3(26f, 0.015f, 26f), matDeckWood, null, true);
            GameObject ringOuter = TestArenaBuilder.AddPart(env.transform, "EnergyRing_Outer", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), new Vector3(36f, 0.015f, 36f), matPrimaryGlow, null, true);
            TestArenaBuilder.AddPart(env.transform, "EnergyRing_OuterMask", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0f), new Vector3(35.1f, 0.015f, 35.1f), matDeckSteel, null, true);
            GameObject ringCenter = TestArenaBuilder.AddPart(env.transform, "EnergyRing_Center", PrimitiveType.Cylinder, new Vector3(0f, 0.038f, 0f), new Vector3(13.5f, 0.015f, 13.5f), matPrimaryGlow, null, true);
            TestArenaBuilder.AddPart(env.transform, "EnergyRing_CenterMask", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, 0f), new Vector3(12.6f, 0.015f, 12.6f), matDeckSteel, null, true);
            primaryEnergyRenderers.Add(ringOuter.GetComponent<Renderer>());
            primaryEnergyRenderers.Add(ringCenter.GetComponent<Renderer>());

            // =========================================================================
            // 2. OCTAGONAL PERIMETER LASER BARRIER & PYLONS (Signature Battleplex Look!)
            // =========================================================================
            const int sides = 8;
            const float ringRadius = 21.8f;
            Vector3[] pylonPositions = new Vector3[sides];

            for (int i = 0; i < sides; i++)
            {
                float ang = (i * 360f / sides + 22.5f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(ang) * ringRadius, 0f, Mathf.Cos(ang) * ringRadius);
                pylonPositions[i] = pos;

                TestArenaBuilder.AddPart(env.transform, $"LaserPylon_{i}", PrimitiveType.Cylinder, pos + Vector3.up * 2.1f, new Vector3(0.95f, 2.1f, 0.95f), matHullDark, null, false);
                GameObject cap = TestArenaBuilder.AddPart(env.transform, $"LaserPylonCap_{i}", PrimitiveType.Sphere, pos + Vector3.up * 4.3f, new Vector3(0.75f, 0.75f, 0.75f), matLaserAccent, null, true);
                secondaryAccentRenderers.Add(cap.GetComponent<Renderer>());
            }

            for (int i = 0; i < sides; i++)
            {
                Vector3 a = pylonPositions[i];
                Vector3 b = pylonPositions[(i + 1) % sides];
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = b - a;
                float segLen = dir.magnitude;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up);

                // Invisible containment wall along the perimeter (leave slight gap handled cleanly by Return Rift Gate)
                GameObject barrierCol = new GameObject($"PerimeterBarrierCollider_{i}");
                barrierCol.transform.SetParent(env.transform, false);
                barrierCol.transform.SetPositionAndRotation(mid + Vector3.up * 3.0f, rot);
                BoxCollider bc = barrierCol.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.5f, 6.0f, segLen);

                // Two horizontal laser rails + crossed diagonal energy beams (matching battleplex stadium energy!)
                GameObject beamLow = CreateLaserBeam(env.transform, $"LaserRailLow_{i}", a + Vector3.up * 1.15f, b + Vector3.up * 1.15f, 0.14f, matLaserAccent);
                GameObject beamHigh = CreateLaserBeam(env.transform, $"LaserRailHigh_{i}", a + Vector3.up * 2.85f, b + Vector3.up * 2.85f, 0.14f, matLaserAccent);
                GameObject beamCrossA = CreateLaserBeam(env.transform, $"LaserCrossA_{i}", a + Vector3.up * 0.5f, b + Vector3.up * 3.3f, 0.09f, matLaserAccent);
                GameObject beamCrossB = CreateLaserBeam(env.transform, $"LaserCrossB_{i}", a + Vector3.up * 3.3f, b + Vector3.up * 0.5f, 0.09f, matLaserAccent);

                secondaryAccentRenderers.Add(beamLow.GetComponent<Renderer>());
                secondaryAccentRenderers.Add(beamHigh.GetComponent<Renderer>());
                secondaryAccentRenderers.Add(beamCrossA.GetComponent<Renderer>());
                secondaryAccentRenderers.Add(beamCrossB.GetComponent<Renderer>());
            }

            // =========================================================================
            // 3. FLOATING PIRATE SPECTATOR BARGES WITH THRUSTERS & FLOODLIGHTS
            // =========================================================================
            Vector3[] bargeCoords =
            {
                new Vector3(-24f, 11.5f, 26f),
                new Vector3(24f, 12.2f, 26f),
                new Vector3(34f, 9.8f, 4f),
                new Vector3(-34f, 10.4f, 4f),
                new Vector3(0f, 15.5f, 34f),
            };
            for (int i = 0; i < bargeCoords.Length; i++)
            {
                BuildFloatingPirateBarge(
                    env.transform,
                    $"FloatingPirateBarge_{i}",
                    bargeCoords[i],
                    i * 1.35f,
                    matHullDark,
                    matDeckWood,
                    matBossBrass,
                    matFloodLight,
                    matPrimaryGlow,
                    primaryEnergyRenderers,
                    stadiumLights);
            }

            // =========================================================================
            // 4. EXPLOSIVE PIRATE BARRELS & TACTICAL COVER PLATFORMS
            // =========================================================================
            Vector3[] barrelClusters =
            {
                new Vector3(-9.5f, 0f, -2f),
                new Vector3(9.5f, 0f, -2f),
                new Vector3(-11f, 0f, 8.5f),
                new Vector3(11f, 0f, 8.5f),
            };
            for (int i = 0; i < barrelClusters.Length; i++)
            {
                Vector3 c = barrelClusters[i];
                TestArenaBuilder.AddPart(env.transform, $"ExplosiveBarrel_{i}_A", PrimitiveType.Cylinder, c + new Vector3(0f, 0.72f, 0f), new Vector3(0.95f, 0.72f, 0.95f), matBarrelRed, null, false);
                TestArenaBuilder.AddPart(env.transform, $"ExplosiveBarrel_{i}_BandA", PrimitiveType.Cylinder, c + new Vector3(0f, 0.72f, 0f), new Vector3(1.0f, 0.12f, 1.0f), matBossBrass, null, true);
                TestArenaBuilder.AddPart(env.transform, $"ExplosiveBarrel_{i}_B", PrimitiveType.Cylinder, c + new Vector3(1.1f, 0.72f, 0.55f), new Vector3(0.92f, 0.72f, 0.92f), matBarrelRed, null, false);
            }

            // Tactical side platforms & ramps for vertical arena play
            TestArenaBuilder.AddPart(env.transform, "SidePlatform_West", PrimitiveType.Cube, new Vector3(-14.5f, 1.1f, 0f), new Vector3(4.5f, 2.2f, 7.5f), matHullDark, null, false);
            GameObject wpTrim = TestArenaBuilder.AddPart(env.transform, "SidePlatform_WestTrim", PrimitiveType.Cube, new Vector3(-14.5f, 2.24f, 0f), new Vector3(4.3f, 0.08f, 7.3f), matPrimaryGlow, null, true);
            TestArenaBuilder.AddPart(env.transform, "SidePlatform_East", PrimitiveType.Cube, new Vector3(14.5f, 1.1f, 0f), new Vector3(4.5f, 2.2f, 7.5f), matHullDark, null, false);
            GameObject epTrim = TestArenaBuilder.AddPart(env.transform, "SidePlatform_EastTrim", PrimitiveType.Cube, new Vector3(14.5f, 2.24f, 0f), new Vector3(4.3f, 0.08f, 7.3f), matPrimaryGlow, null, true);
            primaryEnergyRenderers.Add(wpTrim.GetComponent<Renderer>());
            primaryEnergyRenderers.Add(epTrim.GetComponent<Renderer>());

            // =========================================================================
            // 5. HERO RIG (EXACT LOCKED SILHOUETTE & CONTROLLER)
            // =========================================================================
            GameObject heroGo = BuildArenaHero(
                new Vector3(0f, 0.25f, -11.5f),
                matFurCopper, matFurSand, matFurCream, matEyeAmber,
                matDarkBrow, matArmorPurple, matWrenchMetal, matTrimCyan, matGlowPurple,
                out HeroCharacterMotor motor,
                out HeroProceduralAnimator heroAnim);

            // =========================================================================
            // 6. 4 FUNCTIONAL GLOWING ARENA JUMP PADS
            // =========================================================================
            Vector3[] padPositions =
            {
                new Vector3(-8.5f, 0.05f, -8.5f),
                new Vector3(8.5f, 0.05f, -8.5f),
                new Vector3(-11.5f, 0.05f, 5.5f),
                new Vector3(11.5f, 0.05f, 5.5f),
            };
            for (int i = 0; i < padPositions.Length; i++)
            {
                GameObject padRoot = new GameObject($"ArenaJumpPad_{i}");
                padRoot.transform.SetParent(env.transform, false);
                padRoot.transform.position = padPositions[i];
                TestArenaBuilder.AddPart(padRoot.transform, "PadBase", PrimitiveType.Cylinder, Vector3.zero, new Vector3(3.1f, 0.12f, 3.1f), matHullDark, null, true);
                GameObject padGlow = TestArenaBuilder.AddPart(padRoot.transform, "PadGlowDisc", PrimitiveType.Cylinder, new Vector3(0f, 0.09f, 0f), new Vector3(2.4f, 0.08f, 2.4f), matPrimaryGlow, null, true);
                primaryEnergyRenderers.Add(padGlow.GetComponent<Renderer>());

                ArenaJumpPad jp = padRoot.AddComponent<ArenaJumpPad>();
                jp.heroMotor = motor;
                jp.glowRing = padGlow.transform;
                jp.launchVelocity = 17.5f;
            }

            // =========================================================================
            // 7. ALTERNATING WORLD 1 BOSSES:
            //    1A: ARACHNO-CORSAIR (Real 3D Jumping_Spider_Monster PBR Model!)
            //    1B: CAPTAIN SCRAPBEARD (Dread Mechanical Pirate Captain)
            // =========================================================================
            GameObject spiderBossGo = BuildJumpingSpiderBoss(
                new Vector3(0f, 0.35f, 11.5f),
                heroGo.transform,
                matBossIron,
                matPrimaryGlow,
                matLaserAccent,
                primaryEnergyRenderers,
                secondaryAccentRenderers,
                out LockOnTarget spiderLockTarget);

            GameObject scrapbeardBossGo = BuildCaptainScrapbeardBoss(
                new Vector3(0f, 0f, 11.5f),
                heroGo.transform,
                matBossIron,
                matBossBrass,
                matBossCore,
                matPrimaryGlow,
                matLaserAccent,
                primaryEnergyRenderers,
                secondaryAccentRenderers,
                out LockOnTarget scrapbeardLockTarget);

            // Default active in editor preview: 1A Jumping Spider Boss (ArenaThemeApplier alternates 1A <-> 1B at runtime!)
            scrapbeardBossGo.SetActive(false);

            // =========================================================================
            // 8. SOUTH RETURN RIFT GATE (SAME ICONIC FRAME -> TRAVEL BACK TO HUB!)
            // =========================================================================
            GameObject returnRift = new GameObject("ReturnRiftGate");
            returnRift.transform.position = new Vector3(0f, 0f, -18.5f);
            returnRift.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            TestArenaBuilder.AddPart(returnRift.transform, "RiftFrame_PillarLeft", PrimitiveType.Cube, new Vector3(-3.4f, 2.3f, 0f), new Vector3(1.1f, 4.6f, 1.1f), matHullDark, null, false);
            TestArenaBuilder.AddPart(returnRift.transform, "RiftFrame_PillarRight", PrimitiveType.Cube, new Vector3(3.4f, 2.3f, 0f), new Vector3(1.1f, 4.6f, 1.1f), matHullDark, null, false);
            TestArenaBuilder.AddPart(returnRift.transform, "RiftFrame_TopLintel", PrimitiveType.Cube, new Vector3(0f, 4.6f, 0f), new Vector3(8.2f, 0.85f, 1.2f), matHullDark, null, false);

            GameObject rRuneTop = TestArenaBuilder.AddPart(returnRift.transform, "RiftRune_Top", PrimitiveType.Cube, new Vector3(0f, 4.12f, 0f), new Vector3(5.8f, 0.18f, 0.35f), matPrimaryGlow, null, true);
            GameObject rRuneL = TestArenaBuilder.AddPart(returnRift.transform, "RiftRune_Left", PrimitiveType.Cube, new Vector3(-2.82f, 2.1f, 0f), new Vector3(0.18f, 3.9f, 0.35f), matPrimaryGlow, null, true);
            GameObject rRuneR = TestArenaBuilder.AddPart(returnRift.transform, "RiftRune_Right", PrimitiveType.Cube, new Vector3(2.82f, 2.1f, 0f), new Vector3(0.18f, 3.9f, 0.35f), matPrimaryGlow, null, true);

            GameObject rQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rQuad.name = "ReturnRiftPortalSurface";
            rQuad.layer = IgnoreRaycastLayer;
            rQuad.transform.SetParent(returnRift.transform, false);
            rQuad.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            rQuad.transform.localScale = new Vector3(5.8f, 3.95f, 1f);
            Object.DestroyImmediate(rQuad.GetComponent<Collider>());
            Renderer rPortalRenderer = rQuad.GetComponent<Renderer>();
            rPortalRenderer.sharedMaterial = matPortalSurface;
            rPortalRenderer.shadowCastingMode = ShadowCastingMode.Off;

            GameObject rLightGo = new GameObject("ReturnRiftLight");
            rLightGo.transform.SetParent(returnRift.transform, false);
            rLightGo.transform.localPosition = new Vector3(0f, 2.2f, -1.1f);
            Light rLight = rLightGo.AddComponent<Light>();
            rLight.type = LightType.Point;
            rLight.range = 14f;
            rLight.intensity = 6f;

            ParticleSystem rPrimaryPs = TestArenaBuilder.CreateRiftParticleSystem(returnRift.transform, "ReturnRift_PrimaryPs", matRiftParticle, 40, 20f, 0.24f, 1.0f);
            ParticleSystem rSparkPs = TestArenaBuilder.CreateRiftParticleSystem(returnRift.transform, "ReturnRift_SparkPs", matRiftParticle, 32, 12f, 0.11f, 1.9f);

            RiftGateController returnGateCtrl = returnRift.AddComponent<RiftGateController>();
            returnGateCtrl.catalog = worldCatalog;
            returnGateCtrl.portalCenter = returnRift.transform;
            returnGateCtrl.portalSurfaceRenderer = rPortalRenderer;
            returnGateCtrl.frameAccentRenderers = new[] { rRuneTop.GetComponent<Renderer>(), rRuneL.GetComponent<Renderer>(), rRuneR.GetComponent<Renderer>() };
            returnGateCtrl.portalLight = rLight;
            returnGateCtrl.primaryParticles = rPrimaryPs;
            returnGateCtrl.sparkParticles = rSparkPs;
            returnGateCtrl.isReturnToHubGate = true;
            returnGateCtrl.hubSceneName = "TestArena";
            returnGateCtrl.presenceRadius = 9f;
            returnGateCtrl.interactRadius = 5.2f;

            // Ambient Arena Particles (matches the portal's realm theme via ArenaThemeApplier!)
            ParticleSystem ambientPs = TestArenaBuilder.CreateRiftParticleSystem(env.transform, "ArenaAmbientAtmosphere", matRiftParticle, 60, 18f, 0.22f, 0.9f);
            ambientPs.transform.position = new Vector3(0f, 4.5f, 0f);
            var ambShape = ambientPs.shape;
            ambShape.scale = new Vector3(36f, 8f, 36f);

            // =========================================================================
            // 9. CAMERA, SYSTEMS, THEME APPLIER & ARENA HUD
            // =========================================================================
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.08f, 0.11f, 0.24f);
            cam.fieldOfView = 62f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 260f;
            camGo.AddComponent<UniversalAdditionalCameraData>();

            ThirdPersonCameraRig camRig = camGo.AddComponent<ThirdPersonCameraRig>();
            camRig.heroMotor = motor;
            camRig.targetCamera = cam;
            camRig.collisionMask = ~(1 << IgnoreRaycastLayer);

            GameObject sysGo = new GameObject("ArenaSystems");
            PerformanceMonitor perf = sysGo.AddComponent<PerformanceMonitor>();
            TezosInputMonitor input = sysGo.AddComponent<TezosInputMonitor>();
            TestArenaHud hud = sysGo.AddComponent<TestArenaHud>();
            ArenaThemeApplier themeApplier = sysGo.AddComponent<ArenaThemeApplier>();

            motor.inputMonitor = input;
            camRig.inputMonitor = input;
            returnGateCtrl.inputMonitor = input;
            returnGateCtrl.heroMotor = motor;

            hud.perfMonitor = perf;
            hud.inputMonitor = input;
            hud.heroMotor = motor;
            hud.heroAnimator = heroAnim;
            hud.cameraRig = camRig;
            hud.riftGate = returnGateCtrl;
            hud.isBossArenaScene = true;
            hud.sceneBannerTitle = "PIRATE'S COVE — BATTLEPLEX";

            themeApplier.mainCamera = cam;
            themeApplier.heroMotor = motor;
            themeApplier.primaryEnergyRenderers = primaryEnergyRenderers.ToArray();
            themeApplier.secondaryAccentRenderers = secondaryAccentRenderers.ToArray();
            themeApplier.stadiumLights = stadiumLights.ToArray();
            themeApplier.ambientParticles = ambientPs;
            themeApplier.bossVariantARoot = spiderBossGo;
            themeApplier.bossVariantALockTarget = spiderLockTarget;
            themeApplier.bossVariantBRoot = scrapbeardBossGo;
            themeApplier.bossVariantBLockTarget = scrapbeardLockTarget;
            themeApplier.bossLockTarget = spiderLockTarget;

            Directory.CreateDirectory(Path.GetDirectoryName(PirateArenaScenePath) ?? "Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, PirateArenaScenePath);
        }

        private static GameObject CreateLaserBeam(Transform parent, string name, Vector3 a, Vector3 b, float thickness, Material mat)
        {
            Vector3 diff = b - a;
            float dist = diff.magnitude;
            GameObject beam = GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name = name;
            beam.transform.SetParent(parent, false);
            beam.transform.position = (a + b) * 0.5f;
            beam.transform.rotation = Quaternion.LookRotation(diff.normalized, Vector3.up);
            beam.transform.localScale = new Vector3(thickness, thickness, dist);
            Object.DestroyImmediate(beam.GetComponent<Collider>());
            Renderer r = beam.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return beam;
        }

        private static void BuildFloatingPirateBarge(
            Transform parent,
            string name,
            Vector3 worldPos,
            float phaseOffset,
            Material matHull,
            Material matWood,
            Material matBrass,
            Material matLamp,
            Material matThruster,
            List<Renderer> primaryEnergyRenderers,
            List<Light> stadiumLights)
        {
            GameObject barge = new GameObject(name);
            barge.transform.SetParent(parent, false);
            barge.transform.position = worldPos;
            Vector3 lookTarget = new Vector3(0f, worldPos.y, 0f);
            barge.transform.LookAt(lookTarget);

            // Multi-tier mechanical pirate grandstand hull
            TestArenaBuilder.AddPart(barge.transform, "LowerHull", PrimitiveType.Cube, new Vector3(0f, -1.6f, 0f), new Vector3(13.5f, 2.2f, 6.2f), matHull, null, true);
            TestArenaBuilder.AddPart(barge.transform, "DeckPlanks", PrimitiveType.Cube, new Vector3(0f, -0.35f, 0.2f), new Vector3(13.0f, 0.4f, 5.8f), matWood, null, true);
            TestArenaBuilder.AddPart(barge.transform, "UpperTierStand", PrimitiveType.Cube, new Vector3(0f, 2.4f, -0.8f), new Vector3(12.2f, 2.8f, 4.6f), matHull, null, true);
            TestArenaBuilder.AddPart(barge.transform, "RoofCanopy", PrimitiveType.Cube, new Vector3(0f, 4.4f, -0.5f), new Vector3(13.4f, 0.6f, 5.6f), matHull, null, true);
            TestArenaBuilder.AddPart(barge.transform, "BrassFrontRail", PrimitiveType.Cube, new Vector3(0f, 0.4f, 2.9f), new Vector3(12.8f, 0.35f, 0.25f), matBrass, null, true);

            // Pirate broadside cannons mounted on the hull facing the arena
            TestArenaBuilder.AddPart(barge.transform, "CannonLeft", PrimitiveType.Cylinder, new Vector3(-4.2f, -1.2f, 3.4f), new Vector3(0.7f, 1.2f, 0.7f), matBrass, new Vector3(102f, 0f, 0f), true);
            TestArenaBuilder.AddPart(barge.transform, "CannonRight", PrimitiveType.Cylinder, new Vector3(4.2f, -1.2f, 3.4f), new Vector3(0.7f, 1.2f, 0.7f), matBrass, new Vector3(102f, 0f, 0f), true);

            // Row of bright stadium floodlight bulbs along the upper canopy
            for (int l = -2; l <= 2; l++)
            {
                TestArenaBuilder.AddPart(barge.transform, $"FloodLamp_{l}", PrimitiveType.Sphere, new Vector3(l * 2.3f, 4.0f, 2.35f), new Vector3(0.75f, 0.75f, 0.45f), matLamp, null, true);
            }

            // Twin hovering thruster nozzles + glowing plasma exhaust jets underneath!
            Transform[] flames = new Transform[2];
            float[] tx = { -3.8f, 3.8f };
            for (int t = 0; t < 2; t++)
            {
                TestArenaBuilder.AddPart(barge.transform, $"ThrusterPod_{t}", PrimitiveType.Cylinder, new Vector3(tx[t], -3.1f, 0f), new Vector3(2.2f, 0.9f, 2.2f), matHull, null, true);
                GameObject flame = TestArenaBuilder.AddPart(barge.transform, $"ThrusterJet_{t}", PrimitiveType.Cylinder, new Vector3(tx[t], -5.8f, 0f), new Vector3(1.55f, 2.4f, 1.55f), matThruster, null, true);
                primaryEnergyRenderers.Add(flame.GetComponent<Renderer>());
                flames[t] = flame.transform;
            }

            // Arena spotlight light source pointing inward
            GameObject lightGo = new GameObject("BargeSpotLight");
            lightGo.transform.SetParent(barge.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.6f, 2.8f);
            lightGo.transform.LookAt(Vector3.zero);
            Light spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Point;
            spot.range = 44f;
            spot.intensity = 10f;
            spot.color = new Color(0.20f, 0.85f, 1.0f);
            stadiumLights.Add(spot);

            FloatingSpectatorBarge floater = barge.AddComponent<FloatingSpectatorBarge>();
            floater.thrusterFlames = flames;
            floater.phaseOffset = phaseOffset;
        }

        private const string SpiderFbxPath = "Assets/_Project/Art/Models/Bosses/JumpingSpider/JumpingSpiderBoss.fbx";
        private const string SpiderTexDir = "Assets/_Project/Art/Models/Bosses/JumpingSpider/Textures";

        private static Texture2D ConfigureSpiderTexture(string fileName, bool isNormal, bool isSrgb)
        {
            string path = $"{SpiderTexDir}/{fileName}";
            TextureImporter imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp != null)
            {
                bool dirty = false;
                TextureImporterType desiredType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (imp.textureType != desiredType) { imp.textureType = desiredType; dirty = true; }
                if (!isNormal && imp.sRGBTexture != isSrgb) { imp.sRGBTexture = isSrgb; dirty = true; }
                if (imp.maxTextureSize != 1024) { imp.maxTextureSize = 1024; dirty = true; }
                if (imp.textureCompression != TextureImporterCompression.Compressed) { imp.textureCompression = TextureImporterCompression.Compressed; dirty = true; }
                if (!imp.crunchedCompression) { imp.crunchedCompression = true; dirty = true; }
                if (imp.compressionQuality != 75) { imp.compressionQuality = 75; dirty = true; }
                if (dirty) imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material CreateOrUpdateJumpingSpiderMaterial()
        {
            AssetDatabase.Refresh();
            Texture2D texBase = ConfigureSpiderTexture("Tex_JumpingSpider_BaseColor.png", isNormal: false, isSrgb: true);
            Texture2D texNormal = ConfigureSpiderTexture("Tex_JumpingSpider_Normal.png", isNormal: true, isSrgb: false);
            Texture2D texMetalSmooth = ConfigureSpiderTexture("Tex_JumpingSpider_MetallicSmoothness.png", isNormal: false, isSrgb: false);
            Texture2D texAo = ConfigureSpiderTexture("Tex_JumpingSpider_AO.png", isNormal: false, isSrgb: false);
            Texture2D texEmissive = ConfigureSpiderTexture("Tex_JumpingSpider_Emissive.png", isNormal: false, isSrgb: true);

            string matPath = "Assets/_Project/Art/Materials/Mat_JumpingSpiderBoss.mat";
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(litShader);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.shader = litShader;
            }

            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", texBase);
            if (texNormal != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", texNormal);
                mat.SetFloat("_BumpScale", 1.15f);
            }
            if (texMetalSmooth != null)
            {
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetTexture("_MetallicGlossMap", texMetalSmooth);
                mat.SetFloat("_Smoothness", 0.92f);
            }
            if (texAo != null)
            {
                mat.SetTexture("_OcclusionMap", texAo);
                mat.SetFloat("_OcclusionStrength", 0.85f);
            }
            if (texEmissive != null)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetTexture("_EmissionMap", texEmissive);
                mat.SetColor("_EmissionColor", new Color(2.2f, 1.35f, 0.55f, 1f));
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildJumpingSpiderBoss(
            Vector3 worldPos,
            Transform heroTransform,
            Material matIron,
            Material matPrimaryGlow,
            Material matAccent,
            List<Renderer> primaryRenderers,
            List<Renderer> accentRenderers,
            out LockOnTarget lockTarget)
        {
            Material spiderMat = CreateOrUpdateJumpingSpiderMaterial();

            GameObject bossRoot = new GameObject("ArachnoCorsair_SpiderBoss_1A");
            bossRoot.transform.position = worldPos;
            bossRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Sleek battleplex boss pedestal ring underneath the jumping spider
            GameObject pedestal = TestArenaBuilder.AddPart(bossRoot.transform, "SpiderStagePad", PrimitiveType.Cylinder, new Vector3(0f, -0.22f, 0f), new Vector3(7.4f, 0.22f, 7.4f), matIron, null, true);
            pedestal.AddComponent<MeshCollider>();

            // Expanding ground shockwave ring triggered on every jumping-spider slam!
            GameObject shockRing = TestArenaBuilder.AddPart(bossRoot.transform, "SpiderSlamShockwave", PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f), new Vector3(1.5f, 0.06f, 1.5f), matPrimaryGlow, null, true);
            primaryRenderers.Add(shockRing.GetComponent<Renderer>());
            shockRing.SetActive(false);

            // Pivot for animated spider model squash/stretch/leap
            GameObject modelPivot = new GameObject("SpiderModelPivot");
            modelPivot.transform.SetParent(bossRoot.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;

            GameObject spiderPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpiderFbxPath);
            Renderer spiderMeshRenderer = null;
            if (spiderPrefab != null)
            {
                GameObject spiderInstance = (GameObject)PrefabUtility.InstantiatePrefab(spiderPrefab, modelPivot.transform);
                spiderInstance.name = "JumpingSpiderBoss_Mesh";
                spiderInstance.transform.localPosition = Vector3.zero;
                spiderInstance.transform.localRotation = Quaternion.identity;
                spiderInstance.transform.localScale = Vector3.one;

                Renderer[] renderers = spiderInstance.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    renderers[i].sharedMaterial = spiderMat;
                    if (spiderMeshRenderer == null) spiderMeshRenderer = renderers[i];
                }
            }
            else
            {
                Debug.LogWarning($"[TezosArena] Spider FBX not found at {SpiderFbxPath}; falling back to placeholder sphere.");
                GameObject fallback = TestArenaBuilder.AddPart(modelPivot.transform, "SpiderFallback", PrimitiveType.Sphere, new Vector3(0f, 1.8f, 0f), new Vector3(4.5f, 3.2f, 4.5f), spiderMat, null, true);
                spiderMeshRenderer = fallback.GetComponent<Renderer>();
            }

            // Solid arena collision capsule so the hero can't clip through the giant spider body
            GameObject colGo = new GameObject("SpiderBodyCollider");
            colGo.transform.SetParent(bossRoot.transform, false);
            colGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            SphereCollider sc = colGo.AddComponent<SphereCollider>();
            sc.radius = 2.35f;

            // Dedicated dramatic key/rim point light above & in front of spider so its indigo/magenta carapace pops!
            GameObject bossLightGo = new GameObject("SpiderShowcaseLight");
            bossLightGo.transform.SetParent(bossRoot.transform, false);
            bossLightGo.transform.localPosition = new Vector3(0f, 4.6f, 3.8f);
            Light bossLight = bossLightGo.AddComponent<Light>();
            bossLight.type = LightType.Point;
            bossLight.range = 16f;
            bossLight.intensity = 11f;
            bossLight.color = new Color(0.95f, 0.86f, 1.0f);

            // Subtle orbiting Battleplex energy halo nodes high around the spider stage
            GameObject ring = new GameObject("BossEnergyHalo");
            ring.transform.SetParent(bossRoot.transform, false);
            ring.transform.localPosition = new Vector3(0f, 3.8f, 0f);
            for (int n = 0; n < 4; n++)
            {
                float a = n * 90f * Mathf.Deg2Rad;
                GameObject node = TestArenaBuilder.AddPart(ring.transform, $"HaloNode_{n}", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 4.4f, 0f, Mathf.Sin(a) * 4.4f), new Vector3(0.42f, 0.42f, 0.42f), n % 2 == 0 ? matPrimaryGlow : matAccent, null, true);
                if (n % 2 == 0) primaryRenderers.Add(node.GetComponent<Renderer>());
                else accentRenderers.Add(node.GetComponent<Renderer>());
            }

            lockTarget = bossRoot.AddComponent<LockOnTarget>();
            lockTarget.displayName = "[1A] ARACHNO-CORSAIR";
            lockTarget.aimOffset = new Vector3(0f, 2.0f, 1.1f);
            lockTarget.maxLockDistance = 48f;
            lockTarget.isBoss = true;

            BossArenaPresence presence = bossRoot.AddComponent<BossArenaPresence>();
            presence.isJumpingSpiderMode = true;
            presence.heroTarget = heroTransform;
            presence.spiderModelPivot = modelPivot.transform;
            presence.shockwaveRing = shockRing.transform;
            presence.spiderMeshRenderer = spiderMeshRenderer;
            presence.rotatingRing = ring.transform;

            return bossRoot;
        }

        private static GameObject BuildCaptainScrapbeardBoss(
            Vector3 worldPos,
            Transform heroTransform,
            Material matIron,
            Material matBrass,
            Material matCore,
            Material matPrimaryGlow,
            Material matAccent,
            List<Renderer> primaryRenderers,
            List<Renderer> accentRenderers,
            out LockOnTarget lockTarget)
        {
            GameObject bossRoot = new GameObject("CaptainScrapbeard_Boss");
            bossRoot.transform.position = worldPos;
            bossRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // Heavy armored hydraulic base legs (MeshCollider avoids CapsuleCollider non-uniform inflation)
            GameObject bossPedestal = TestArenaBuilder.AddPart(bossRoot.transform, "BossPedestalBase", PrimitiveType.Cylinder, new Vector3(0f, 0.35f, 0f), new Vector3(5.6f, 0.35f, 5.6f), matIron, null, true);
            bossPedestal.AddComponent<MeshCollider>();
            TestArenaBuilder.AddPart(bossRoot.transform, "LegLeft", PrimitiveType.Cube, new Vector3(-1.15f, 1.45f, 0f), new Vector3(0.95f, 2.2f, 1.15f), matIron, null, false);
            TestArenaBuilder.AddPart(bossRoot.transform, "LegRight", PrimitiveType.Cube, new Vector3(1.15f, 1.45f, 0f), new Vector3(0.95f, 2.2f, 1.15f), matIron, null, false);

            GameObject upper = new GameObject("UpperBodyPivot");
            upper.transform.SetParent(bossRoot.transform, false);
            upper.transform.localPosition = new Vector3(0f, 2.55f, 0f);

            // Massive Pirate Mech Torso + Brass Shoulder Pauldrons
            TestArenaBuilder.AddPart(upper.transform, "MechChest", PrimitiveType.Cube, new Vector3(0f, 1.25f, 0f), new Vector3(3.4f, 2.9f, 2.4f), matIron, null, false);
            TestArenaBuilder.AddPart(upper.transform, "BrassBelts", PrimitiveType.Cube, new Vector3(0f, 0.25f, 0f), new Vector3(3.6f, 0.55f, 2.55f), matBrass, null, true);
            TestArenaBuilder.AddPart(upper.transform, "PauldronL", PrimitiveType.Sphere, new Vector3(-2.15f, 2.25f, 0f), new Vector3(1.55f, 1.25f, 1.55f), matBrass, null, true);
            TestArenaBuilder.AddPart(upper.transform, "PauldronR", PrimitiveType.Sphere, new Vector3(2.15f, 2.25f, 0f), new Vector3(1.55f, 1.25f, 1.55f), matBrass, null, true);

            // Head + Armored Tricorn Pirate Hat + Glowing Visor Eye
            TestArenaBuilder.AddPart(upper.transform, "MechHead", PrimitiveType.Cube, new Vector3(0f, 3.15f, 0.1f), new Vector3(1.45f, 1.15f, 1.35f), matIron, null, true);
            GameObject bossVisor = TestArenaBuilder.AddPart(upper.transform, "VisorEye", PrimitiveType.Cube, new Vector3(0f, 3.22f, 0.78f), new Vector3(1.05f, 0.26f, 0.16f), matAccent, null, true);
            accentRenderers.Add(bossVisor.GetComponent<Renderer>());
            TestArenaBuilder.AddPart(upper.transform, "PirateHatBrim", PrimitiveType.Cube, new Vector3(0f, 3.95f, 0.1f), new Vector3(4.1f, 0.95f, 1.65f), matIron, new Vector3(0f, 0f, -6f), true);
            TestArenaBuilder.AddPart(upper.transform, "PirateHatGoldTrim", PrimitiveType.Cube, new Vector3(0f, 3.60f, 0.92f), new Vector3(3.8f, 0.24f, 0.14f), matBrass, new Vector3(0f, 0f, -6f), true);

            // Vulnerable Pulsing Energy Core
            GameObject core = TestArenaBuilder.AddPart(upper.transform, "EnergyCore", PrimitiveType.Sphere, new Vector3(0f, 1.40f, 1.22f), new Vector3(1.15f, 1.15f, 0.72f), matCore, null, true);
            accentRenderers.Add(core.GetComponent<Renderer>());

            // Right Cannon Arm
            GameObject cannonPivot = new GameObject("CannonArmPivot");
            cannonPivot.transform.SetParent(upper.transform, false);
            cannonPivot.transform.localPosition = new Vector3(2.45f, 1.85f, 0.2f);
            TestArenaBuilder.AddPart(cannonPivot.transform, "CannonBarrel", PrimitiveType.Cylinder, new Vector3(0f, 0f, 1.35f), new Vector3(1.05f, 1.75f, 1.05f), matBrass, new Vector3(90f, 0f, 0f), false);
            GameObject cannonMuzzle = TestArenaBuilder.AddPart(cannonPivot.transform, "CannonMuzzleGlow", PrimitiveType.Cylinder, new Vector3(0f, 0f, 3.05f), new Vector3(0.75f, 0.12f, 0.75f), matPrimaryGlow, new Vector3(90f, 0f, 0f), true);
            primaryRenderers.Add(cannonMuzzle.GetComponent<Renderer>());

            // Left Mechanical Anchor Weapon Arm
            GameObject anchorPivot = new GameObject("AnchorArmPivot");
            anchorPivot.transform.SetParent(upper.transform, false);
            anchorPivot.transform.localPosition = new Vector3(-2.45f, 1.85f, 0.1f);
            TestArenaBuilder.AddPart(anchorPivot.transform, "AnchorShaft", PrimitiveType.Cube, new Vector3(0f, -1.25f, 0.55f), new Vector3(0.65f, 2.9f, 0.65f), matIron, new Vector3(-16f, 0f, 0f), false);
            TestArenaBuilder.AddPart(anchorPivot.transform, "AnchorFlukeCross", PrimitiveType.Cube, new Vector3(0f, -2.45f, 0.95f), new Vector3(2.3f, 0.45f, 0.55f), matBrass, new Vector3(-16f, 0f, 0f), true);

            // Rotating Halo Nodes
            GameObject ring = new GameObject("BossEnergyHalo");
            ring.transform.SetParent(upper.transform, false);
            ring.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            for (int n = 0; n < 4; n++)
            {
                float a = n * 90f * Mathf.Deg2Rad;
                GameObject node = TestArenaBuilder.AddPart(ring.transform, $"HaloNode_{n}", PrimitiveType.Cube, new Vector3(Mathf.Cos(a) * 3.8f, 0f, Mathf.Sin(a) * 3.8f), new Vector3(0.45f, 0.45f, 0.45f), n % 2 == 0 ? matPrimaryGlow : matAccent, null, true);
                if (n % 2 == 0) primaryRenderers.Add(node.GetComponent<Renderer>());
                else accentRenderers.Add(node.GetComponent<Renderer>());
            }

            lockTarget = bossRoot.AddComponent<LockOnTarget>();
            lockTarget.displayName = "CAPTAIN SCRAPBEARD";
            lockTarget.aimOffset = new Vector3(0f, 3.9f, 0f);
            lockTarget.maxLockDistance = 48f;
            lockTarget.isBoss = true;

            BossArenaPresence presence = bossRoot.AddComponent<BossArenaPresence>();
            presence.heroTarget = heroTransform;
            presence.upperBodyPivot = upper.transform;
            presence.cannonArmPivot = cannonPivot.transform;
            presence.anchorArmPivot = anchorPivot.transform;
            presence.energyCore = core.transform;
            presence.rotatingRing = ring.transform;

            return bossRoot;
        }

        private static GameObject BuildArenaHero(
            Vector3 spawnPos,
            Material matFurCopper, Material matFurSand, Material matFurCream, Material matEyeAmber,
            Material matDarkBrow, Material matArmorPurple, Material matWrenchMetal, Material matTrimCyan, Material matGlowPurple,
            out HeroCharacterMotor motor,
            out HeroProceduralAnimator heroAnim)
        {
            GameObject heroGo = new GameObject("TezosArenaHero");
            heroGo.layer = IgnoreRaycastLayer;
            heroGo.transform.position = spawnPos;

            CharacterController cc = heroGo.AddComponent<CharacterController>();
            cc.height = 1.82f;
            cc.radius = 0.42f;
            cc.center = new Vector3(0f, 0.91f, 0f);
            cc.slopeLimit = 48f;
            cc.stepOffset = 0.42f;
            cc.skinWidth = 0.04f;

            motor = heroGo.AddComponent<HeroCharacterMotor>();
            motor.spawnPosition = spawnPos;

            heroAnim = heroGo.AddComponent<HeroProceduralAnimator>();
            heroAnim.motor = motor;

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.layer = IgnoreRaycastLayer;
            visualRoot.transform.SetParent(heroGo.transform, false);
            heroAnim.visualRoot = visualRoot.transform;

            GameObject leftLeg = new GameObject("LeftLegPivot");
            leftLeg.transform.SetParent(visualRoot.transform, false);
            leftLeg.transform.localPosition = new Vector3(-0.18f, 0.68f, 0f);
            TestArenaBuilder.AddPart(leftLeg.transform, "LeftThigh", PrimitiveType.Capsule, new Vector3(0f, -0.28f, 0f), new Vector3(0.22f, 0.30f, 0.22f), matFurCopper, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(leftLeg.transform, "LeftBoot", PrimitiveType.Cube, new Vector3(0f, -0.58f, 0.06f), new Vector3(0.24f, 0.20f, 0.36f), matArmorPurple, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(leftLeg.transform, "LeftBootTrim", PrimitiveType.Cube, new Vector3(0f, -0.52f, 0.06f), new Vector3(0.26f, 0.06f, 0.38f), matTrimCyan, null, true, IgnoreRaycastLayer);
            heroAnim.leftLegPivot = leftLeg.transform;

            GameObject rightLeg = new GameObject("RightLegPivot");
            rightLeg.transform.SetParent(visualRoot.transform, false);
            rightLeg.transform.localPosition = new Vector3(0.18f, 0.68f, 0f);
            TestArenaBuilder.AddPart(rightLeg.transform, "RightThigh", PrimitiveType.Capsule, new Vector3(0f, -0.28f, 0f), new Vector3(0.22f, 0.30f, 0.22f), matFurCopper, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(rightLeg.transform, "RightBoot", PrimitiveType.Cube, new Vector3(0f, -0.58f, 0.06f), new Vector3(0.24f, 0.20f, 0.36f), matArmorPurple, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(rightLeg.transform, "RightBootTrim", PrimitiveType.Cube, new Vector3(0f, -0.52f, 0.06f), new Vector3(0.26f, 0.06f, 0.38f), matTrimCyan, null, true, IgnoreRaycastLayer);
            heroAnim.rightLegPivot = rightLeg.transform;

            GameObject torso = new GameObject("TorsoPivot");
            torso.transform.SetParent(visualRoot.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            heroAnim.torsoPivot = torso.transform;

            TestArenaBuilder.AddPart(torso.transform, "PelvisBelt", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0f), new Vector3(0.54f, 0.16f, 0.38f), matArmorPurple, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(torso.transform, "BeltBuckleCyan", PrimitiveType.Cube, new Vector3(0f, 0.02f, 0.20f), new Vector3(0.16f, 0.11f, 0.05f), matTrimCyan, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(torso.transform, "ChestBody", PrimitiveType.Capsule, new Vector3(0f, 0.34f, 0f), new Vector3(0.52f, 0.34f, 0.38f), matFurCopper, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(torso.transform, "ChestCreamMark", PrimitiveType.Sphere, new Vector3(0f, 0.34f, 0.14f), new Vector3(0.32f, 0.42f, 0.20f), matFurCream, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(torso.transform, "AsymPauldronLeft", PrimitiveType.Sphere, new Vector3(-0.34f, 0.56f, 0f), new Vector3(0.30f, 0.24f, 0.32f), matArmorPurple, new Vector3(0f, 0f, 18f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(torso.transform, "AsymPauldronGlow", PrimitiveType.Cube, new Vector3(-0.42f, 0.58f, 0.04f), new Vector3(0.08f, 0.14f, 0.22f), matTrimCyan, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(torso.transform, "DiagonalHarness", PrimitiveType.Cube, new Vector3(0f, 0.38f, 0.19f), new Vector3(0.56f, 0.10f, 0.06f), matArmorPurple, new Vector3(0f, 0f, -36f), true, IgnoreRaycastLayer);

            TestArenaBuilder.AddPart(torso.transform, "MechanicBackpack", PrimitiveType.Cube, new Vector3(0f, 0.38f, -0.28f), new Vector3(0.46f, 0.50f, 0.24f), matArmorPurple, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(torso.transform, "BackpackPurpleCore", PrimitiveType.Cylinder, new Vector3(0f, 0.44f, -0.40f), new Vector3(0.20f, 0.06f, 0.20f), matGlowPurple, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
            GameObject thrusterGlow = TestArenaBuilder.AddPart(torso.transform, "BackpackThrusterGlow", PrimitiveType.Cube, new Vector3(0f, 0.16f, -0.34f), new Vector3(0.34f, 0.10f, 0.14f), matTrimCyan, null, true, IgnoreRaycastLayer);
            heroAnim.backpackThrusterGlow = thrusterGlow.transform;

            GameObject head = new GameObject("HeadPivot");
            head.transform.SetParent(torso.transform, false);
            head.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            heroAnim.headPivot = head.transform;

            TestArenaBuilder.AddPart(head.transform, "HeadSphere", PrimitiveType.Sphere, new Vector3(0f, 0.24f, 0f), new Vector3(0.56f, 0.52f, 0.54f), matFurCopper, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "CheekCreamL", PrimitiveType.Sphere, new Vector3(-0.18f, 0.18f, 0.18f), new Vector3(0.22f, 0.18f, 0.16f), matFurCream, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "CheekCreamR", PrimitiveType.Sphere, new Vector3(0.18f, 0.18f, 0.18f), new Vector3(0.22f, 0.18f, 0.16f), matFurCream, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "Muzzle", PrimitiveType.Sphere, new Vector3(0f, 0.17f, 0.26f), new Vector3(0.24f, 0.17f, 0.22f), matFurCream, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "Nose", PrimitiveType.Sphere, new Vector3(0f, 0.20f, 0.36f), new Vector3(0.09f, 0.07f, 0.08f), matDarkBrow, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "EyeLeft", PrimitiveType.Sphere, new Vector3(-0.13f, 0.29f, 0.23f), new Vector3(0.14f, 0.16f, 0.10f), matEyeAmber, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "EyeRight", PrimitiveType.Sphere, new Vector3(0.13f, 0.29f, 0.23f), new Vector3(0.14f, 0.16f, 0.10f), matEyeAmber, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "PupilLeft", PrimitiveType.Sphere, new Vector3(-0.13f, 0.29f, 0.275f), new Vector3(0.06f, 0.08f, 0.04f), matDarkBrow, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "PupilRight", PrimitiveType.Sphere, new Vector3(0.13f, 0.29f, 0.275f), new Vector3(0.06f, 0.08f, 0.04f), matDarkBrow, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "BrowLeft", PrimitiveType.Cube, new Vector3(-0.14f, 0.39f, 0.25f), new Vector3(0.15f, 0.045f, 0.05f), matDarkBrow, new Vector3(0f, 0f, -10f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(head.transform, "BrowRight", PrimitiveType.Cube, new Vector3(0.14f, 0.39f, 0.25f), new Vector3(0.15f, 0.045f, 0.05f), matDarkBrow, new Vector3(0f, 0f, 10f), true, IgnoreRaycastLayer);

            GameObject earL = new GameObject("LeftEarPivot");
            earL.transform.SetParent(head.transform, false);
            earL.transform.localPosition = new Vector3(-0.22f, 0.42f, -0.02f);
            TestArenaBuilder.AddPart(earL.transform, "EarBaseL", PrimitiveType.Cube, new Vector3(-0.04f, 0.20f, 0f), new Vector3(0.16f, 0.36f, 0.09f), matFurCopper, new Vector3(0f, 0f, 10f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(earL.transform, "EarSplitTipL_A", PrimitiveType.Cube, new Vector3(-0.11f, 0.44f, 0f), new Vector3(0.07f, 0.20f, 0.07f), matFurSand, new Vector3(0f, 0f, 24f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(earL.transform, "EarSplitTipL_B", PrimitiveType.Cube, new Vector3(0.01f, 0.43f, 0f), new Vector3(0.07f, 0.18f, 0.07f), matFurCream, new Vector3(0f, 0f, -8f), true, IgnoreRaycastLayer);
            heroAnim.leftEarPivot = earL.transform;

            GameObject earR = new GameObject("RightEarPivot");
            earR.transform.SetParent(head.transform, false);
            earR.transform.localPosition = new Vector3(0.22f, 0.42f, -0.02f);
            TestArenaBuilder.AddPart(earR.transform, "EarBaseR", PrimitiveType.Cube, new Vector3(0.04f, 0.20f, 0f), new Vector3(0.16f, 0.36f, 0.09f), matFurCopper, new Vector3(0f, 0f, -10f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(earR.transform, "EarSplitTipR_A", PrimitiveType.Cube, new Vector3(0.11f, 0.44f, 0f), new Vector3(0.07f, 0.20f, 0.07f), matFurSand, new Vector3(0f, 0f, -24f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(earR.transform, "EarSplitTipR_B", PrimitiveType.Cube, new Vector3(-0.01f, 0.43f, 0f), new Vector3(0.07f, 0.18f, 0.07f), matFurCream, new Vector3(0f, 0f, 8f), true, IgnoreRaycastLayer);
            heroAnim.rightEarPivot = earR.transform;

            GameObject armL = new GameObject("LeftArmPivot");
            armL.transform.SetParent(torso.transform, false);
            armL.transform.localPosition = new Vector3(-0.34f, 0.52f, 0f);
            TestArenaBuilder.AddPart(armL.transform, "LeftArmLimb", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), new Vector3(0.16f, 0.26f, 0.16f), matFurCopper, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(armL.transform, "LeftBracer", PrimitiveType.Cube, new Vector3(0f, -0.36f, 0f), new Vector3(0.20f, 0.18f, 0.20f), matArmorPurple, null, true, IgnoreRaycastLayer);
            heroAnim.leftArmPivot = armL.transform;

            GameObject armR = new GameObject("RightArmPivot");
            armR.transform.SetParent(torso.transform, false);
            armR.transform.localPosition = new Vector3(0.34f, 0.52f, 0f);
            TestArenaBuilder.AddPart(armR.transform, "RightArmLimb", PrimitiveType.Capsule, new Vector3(0f, -0.24f, 0f), new Vector3(0.16f, 0.26f, 0.16f), matFurCopper, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(armR.transform, "RightGlove", PrimitiveType.Cube, new Vector3(0f, -0.42f, 0f), new Vector3(0.18f, 0.16f, 0.18f), matArmorPurple, null, true, IgnoreRaycastLayer);
            heroAnim.rightArmPivot = armR.transform;

            GameObject wrench = new GameObject("ModularWrenchPivot");
            wrench.transform.SetParent(armR.transform, false);
            wrench.transform.localPosition = new Vector3(0.04f, -0.44f, 0.10f);
            TestArenaBuilder.AddPart(wrench.transform, "WrenchShaft", PrimitiveType.Cylinder, new Vector3(0f, 0f, 0.34f), new Vector3(0.09f, 0.42f, 0.09f), matWrenchMetal, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(wrench.transform, "WrenchCoreGlow", PrimitiveType.Cube, new Vector3(0f, 0f, 0.55f), new Vector3(0.14f, 0.12f, 0.14f), matTrimCyan, null, true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(wrench.transform, "WrenchJawL", PrimitiveType.Cube, new Vector3(-0.14f, 0f, 0.78f), new Vector3(0.09f, 0.12f, 0.30f), matWrenchMetal, new Vector3(0f, 18f, 0f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(wrench.transform, "WrenchJawR", PrimitiveType.Cube, new Vector3(0.14f, 0f, 0.78f), new Vector3(0.09f, 0.12f, 0.30f), matWrenchMetal, new Vector3(0f, -18f, 0f), true, IgnoreRaycastLayer);
            TestArenaBuilder.AddPart(wrench.transform, "WrenchHeadBridge", PrimitiveType.Cube, new Vector3(0f, 0f, 0.65f), new Vector3(0.34f, 0.13f, 0.12f), matWrenchMetal, null, true, IgnoreRaycastLayer);
            heroAnim.wrenchPivot = wrench.transform;

            Transform tailParent = torso.transform;
            Transform[] tailSegs = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject seg = new GameObject($"TailSeg_{i}");
                seg.transform.SetParent(tailParent, false);
                seg.transform.localPosition = i == 0 ? new Vector3(0f, 0.08f, -0.22f) : new Vector3(0f, 0.02f, -0.22f);
                Material segMat = (i % 2 == 0) ? matFurCopper : matFurSand;
                TestArenaBuilder.AddPart(seg.transform, $"TailMesh_{i}", PrimitiveType.Capsule, new Vector3(0f, 0f, -0.10f), new Vector3(0.14f - i * 0.015f, 0.13f, 0.14f - i * 0.015f), segMat, new Vector3(90f, 0f, 0f), true, IgnoreRaycastLayer);
                if (i == 3)
                {
                    TestArenaBuilder.AddPart(seg.transform, "TailMechClamp", PrimitiveType.Cube, new Vector3(0f, 0f, -0.22f), new Vector3(0.16f, 0.16f, 0.18f), matArmorPurple, null, true, IgnoreRaycastLayer);
                    TestArenaBuilder.AddPart(seg.transform, "TailMechTipGlow", PrimitiveType.Sphere, new Vector3(0f, 0f, -0.33f), new Vector3(0.12f, 0.12f, 0.12f), matTrimCyan, null, true, IgnoreRaycastLayer);
                }
                tailSegs[i] = seg.transform;
                tailParent = seg.transform;
            }
            heroAnim.tailSegments = tailSegs;

            return heroGo;
        }

        private static void ExportDualSceneWebGL()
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
                scenes = new[] { TestArenaScenePath, PirateArenaScenePath },
                locationPathName = WebGLBuildDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[TezosArena] Hub+PirateArena WebGL build FAILED: {summary.result} ({summary.totalErrors} error(s))");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[TezosArena] Hub+PirateArena WebGL build SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s -> {Path.GetFullPath(WebGLBuildDir)} (total size: {summary.totalSize / (1024f * 1024f):F2} MiB)");
        }
    }
}
