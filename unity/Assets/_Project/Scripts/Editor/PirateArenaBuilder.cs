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
    /// Generates the MASSIVE 104m-diameter Multi-Realm Grand Siege Coliseum (PiratesCove.unity):
    /// - Over 5x larger arena space (52m radius!) with elevated assault battlements, ramps & cover walls
    /// - Premium URP Graphics: ACES Filmic Tonemapping, HDR Bloom, Vignette, Procedural Skybox, Animated Realm Sea,
    ///   and procedural normal-mapped Sci-Fi Panel / Hex Coliseum / Pirate Plank materials
    /// - 12 perimeter laser pylons with crossed HDR beams, 8 orbiting Armada Warships, 4 distant sea monoliths
    /// - 6 high-impulse Jump Pads & 8 clusters of REAL Shootable/Explodable Red Hazard Barrels
    /// - Real Upgraded Blender 3D Skinned Alien-Fox Hero + 2 AI Co-Op Squad Rangers ([BOT] VEX & [BOT] KORA)
    /// - ALL 6 REAL 3D BOSSES pre-wired (1A Captain Scrapbeard, 1B Arachno-Corsair Spider, 2A Magma Hound,
    ///   3A Ice Elemental, 4A Void Guardian, 4B Monster Alien) + full 3-Phase SiegeCombatController!
    /// </summary>
    public static class PirateArenaBuilder
    {
        private const string TestArenaScenePath = "Assets/_Project/Scenes/TestArena.unity";
        private const string PirateArenaScenePath = "Assets/_Project/Scenes/PiratesCove.unity";
        private const string SmokeScenePath = "Assets/_Project/Scenes/SmokeTest.unity";
        private const string WebGLBuildDir = "Builds/WebGL";
        private const int IgnoreRaycastLayer = 2;

        private const string SpiderFbxPath = "Assets/_Project/Art/Models/Bosses/JumpingSpider/JumpingSpiderBoss.fbx";
        private const string SpiderTexDir = "Assets/_Project/Art/Models/Bosses/JumpingSpider/Textures";
        private const string ScrapbeardFbxPath = "Assets/_Project/Art/Models/Bosses/CaptainScrapbeard/Boss1A_CaptainScrapbeard.fbx";
        private const string MagmaHoundFbxPath = "Assets/_Project/Art/Models/Bosses/MagmaHound/Boss2A_MagmaHound.fbx";
        private const string EmberHellhoundFbxPath = "Assets/_Project/Art/Models/Bosses/EmberHellhound/Boss2B_EmberHellhound.fbx";
        private const string IceElementalFbxPath = "Assets/_Project/Art/Models/Bosses/IceElemental/Boss3A_IceElemental.fbx";
        private const string FrostPredatorFbxPath = "Assets/_Project/Art/Models/Bosses/FrostPredator/Boss3B_FrostPredator.fbx";
        private const string VoidGuardianFbxPath = "Assets/_Project/Art/Models/Bosses/VoidGuardian/Boss4A_VoidGuardian.fbx";
        private const string MonsterAlienFbxPath = "Assets/_Project/Art/Models/Bosses/MonsterAlien/Boss4B_MonsterAlien.fbx";

        [MenuItem("TezosArena/Pirate Arena/Create Hub + Grand Siege Arena Scenes")]
        public static void CreateAllArenaScenes()
        {
            TestArenaBuilder.CreateTestArenaSceneOnly();
            BuildPirateArenaScene();
            RegisterAllScenesInBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TezosArena] Generated Grand Sanctuary Hub + 104m Multi-Realm Siege Coliseum with 6 real 3D Bosses.");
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

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.24f, 0.34f, 0.56f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.24f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.08f, 0.10f, 0.16f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.07f, 0.14f, 0.28f);
            RenderSettings.fogStartDistance = 78f;
            RenderSettings.fogEndDistance = 260f;

            // Main directional arena key light
            GameObject keyLightGo = new GameObject("ArenaKeyLight");
            Light keyLight = keyLightGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(0.92f, 0.96f, 1.0f);
            keyLight.intensity = 1.75f;
            keyLight.shadows = LightShadows.Soft;
            keyLightGo.transform.rotation = Quaternion.Euler(46f, -32f, 0f);

            // Premium Textured Stylized PBR Materials
            Material matDeckSteel = TestArenaBuilder.MakeUrpMat("Mat_PirateArenaDeck", new Color(0.26f, 0.29f, 0.38f), 0.48f, 0.38f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matDeckSteel, "HexDeck", new Vector2(22f, 22f));
            Material matDeckWood = TestArenaBuilder.MakeUrpMat("Mat_PirateWoodPlanks", new Color(0.46f, 0.31f, 0.18f), 0.30f, 0.08f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matDeckWood, "WoodPlanks", new Vector2(14f, 14f));
            Material matHullDark = TestArenaBuilder.MakeUrpMat("Mat_PirateHullDark", new Color(0.15f, 0.18f, 0.26f), 0.56f, 0.52f);
            PremiumVisualsFactory.ApplyProceduralSurfaceDetail(matHullDark, "SciFiPanel", new Vector2(6f, 6f));
            Material matOcean = PremiumVisualsFactory.CreateOrUpdateOceanMaterial("Mat_SiegeRealmSea", new Color(0.02f, 0.14f, 0.26f), new Color(0.06f, 0.52f, 0.68f), new Color(0.32f, 0.94f, 1.00f));
            Material matPrimaryGlow = TestArenaBuilder.MakeUrpMat("Mat_ArenaPrimaryEnergy", new Color(0.14f, 0.92f, 1.00f), 0.85f, 0f, new Color(0.22f, 1.80f, 2.30f));
            Material matLaserAccent = TestArenaBuilder.MakeUrpMat("Mat_ArenaLaserAccent", new Color(1.00f, 0.58f, 0.14f), 0.85f, 0f, new Color(2.35f, 1.15f, 0.18f));
            Material matBarrelRed = TestArenaBuilder.MakeUrpMat("Mat_PirateExplosiveBarrel", new Color(0.88f, 0.16f, 0.12f), 0.44f, 0.20f, new Color(0.35f, 0.04f, 0.02f));
            Material matBossIron = TestArenaBuilder.MakeUrpMat("Mat_BossIron", new Color(0.22f, 0.24f, 0.32f), 0.58f, 0.68f);
            Material matBossBrass = TestArenaBuilder.MakeUrpMat("Mat_BossBrass", new Color(0.82f, 0.58f, 0.20f), 0.68f, 0.72f);
            Material matFloodLight = TestArenaBuilder.MakeUrpMat("Mat_StadiumFloodLamp", new Color(1.0f, 0.88f, 0.62f), 0.90f, 0f, new Color(2.4f, 1.85f, 0.85f));

            // Combat VFX HDR Materials (glow beautifully under URP Bloom!)
            Material matPlayerBolt = TestArenaBuilder.MakeUrpMat("Mat_CombatPlayerBolt", new Color(0.14f, 0.96f, 1.00f), 0.90f, 0f, new Color(0.30f, 2.40f, 3.00f));
            Material matNovaRocket = TestArenaBuilder.MakeUrpMat("Mat_CombatNovaRocket", new Color(0.76f, 0.26f, 1.00f), 0.90f, 0f, new Color(2.20f, 0.55f, 3.20f));
            Material matBossOrb = TestArenaBuilder.MakeUrpMat("Mat_CombatBossOrb", new Color(1.00f, 0.34f, 0.08f), 0.90f, 0f, new Color(3.00f, 0.95f, 0.18f));
            Material matBlastVfx = TestArenaBuilder.MakeUrpMat("Mat_CombatBlastVfx", new Color(1.00f, 0.68f, 0.18f), 0.85f, 0f, new Color(2.80f, 1.40f, 0.25f));

            RiftWorldCatalog worldCatalog = TestArenaBuilder.CreateOrUpdateRiftWorldCatalog();
            Material matPortalSurface = TestArenaBuilder.CreateOrUpdatePortalMaterial();
            Material matRiftParticle = TestArenaBuilder.CreateOrUpdateParticleMaterial();
            Material matArenaSky = PremiumVisualsFactory.CreateOrUpdateSkyMaterial(
                "Mat_StylizedSky_SiegeArena",
                new Color(0.04f, 0.07f, 0.18f),
                new Color(0.10f, 0.44f, 0.62f),
                new Color(0.24f, 0.84f, 0.98f),
                new Color(1.00f, 0.78f, 0.36f));

            List<Renderer> primaryEnergyRenderers = new List<Renderer>();
            List<Renderer> secondaryAccentRenderers = new List<Renderer>();
            List<Light> stadiumLights = new List<Light>();

            // =========================================================================
            // 1. MASSIVE 104m GRAND SIEGE COLISEUM & ANIMATED REALM SEA
            // =========================================================================
            GameObject env = new GameObject("GrandSiegeColiseum");

            GameObject seaPlane = TestArenaBuilder.AddPart(env.transform, "AnimatedRealmSea", PrimitiveType.Plane, new Vector3(0f, -15f, 0f), new Vector3(80f, 1f, 80f), matOcean, null, true);
            Renderer seaRenderer = seaPlane.GetComponent<Renderer>();

            // Massive 104m diameter coliseum floor (52m radius! Exact MeshCollider!)
            GameObject mainDeck = TestArenaBuilder.AddPart(env.transform, "ColiseumMainDeck", PrimitiveType.Cylinder, new Vector3(0f, -1.0f, 0f), new Vector3(104f, 1.0f, 104f), matDeckSteel, null, true);
            mainDeck.AddComponent<MeshCollider>();
            TestArenaBuilder.AddPart(env.transform, "ColiseumUnderHull", PrimitiveType.Cylinder, new Vector3(0f, -5.5f, 0f), new Vector3(88f, 4.5f, 88f), matHullDark, null, true);

            // Multi-ring armored siege floor inlays + glowing HDR energy rings
            TestArenaBuilder.AddPart(env.transform, "InnerCombatTimberRing", PrimitiveType.Cylinder, new Vector3(0f, 0.015f, 0f), new Vector3(58f, 0.015f, 58f), matDeckWood, null, true);
            GameObject ringOuter = TestArenaBuilder.AddPart(env.transform, "EnergyRing_Outer", PrimitiveType.Cylinder, new Vector3(0f, 0.025f, 0f), new Vector3(84f, 0.015f, 84f), matPrimaryGlow, null, true);
            TestArenaBuilder.AddPart(env.transform, "EnergyRing_OuterMask", PrimitiveType.Cylinder, new Vector3(0f, 0.032f, 0f), new Vector3(82.4f, 0.015f, 82.4f), matDeckSteel, null, true);
            GameObject ringMid = TestArenaBuilder.AddPart(env.transform, "EnergyRing_Mid", PrimitiveType.Cylinder, new Vector3(0f, 0.038f, 0f), new Vector3(44f, 0.015f, 44f), matPrimaryGlow, null, true);
            TestArenaBuilder.AddPart(env.transform, "EnergyRing_MidMask", PrimitiveType.Cylinder, new Vector3(0f, 0.045f, 0f), new Vector3(42.6f, 0.015f, 42.6f), matDeckWood, null, true);
            GameObject ringCenter = TestArenaBuilder.AddPart(env.transform, "EnergyRing_Center", PrimitiveType.Cylinder, new Vector3(0f, 0.052f, 0f), new Vector3(18f, 0.015f, 18f), matPrimaryGlow, null, true);
            TestArenaBuilder.AddPart(env.transform, "EnergyRing_CenterMask", PrimitiveType.Cylinder, new Vector3(0f, 0.058f, 0f), new Vector3(16.6f, 0.015f, 16.6f), matDeckSteel, null, true);
            primaryEnergyRenderers.Add(ringOuter.GetComponent<Renderer>());
            primaryEnergyRenderers.Add(ringMid.GetComponent<Renderer>());
            primaryEnergyRenderers.Add(ringCenter.GetComponent<Renderer>());

            // =========================================================================
            // 2. 12 MONUMENTAL PERIMETER LASER PYLONS & CROSSED ENERGY BARRIERS
            // =========================================================================
            const int sides = 12;
            const float ringRadius = 49.5f;
            Vector3[] pylonPositions = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float ang = (i * 360f / sides + 15f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(Mathf.Sin(ang) * ringRadius, 0f, Mathf.Cos(ang) * ringRadius);
                pylonPositions[i] = pos;

                TestArenaBuilder.AddPart(env.transform, $"LaserPylon_{i}", PrimitiveType.Cylinder, pos + Vector3.up * 3.8f, new Vector3(1.8f, 3.8f, 1.8f), matHullDark, null, false);
                GameObject cap = TestArenaBuilder.AddPart(env.transform, $"LaserPylonCap_{i}", PrimitiveType.Sphere, pos + Vector3.up * 7.9f, new Vector3(1.45f, 1.45f, 1.45f), matLaserAccent, null, true);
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

                GameObject barrierCol = new GameObject($"PerimeterBarrierCollider_{i}");
                barrierCol.transform.SetParent(env.transform, false);
                barrierCol.transform.SetPositionAndRotation(mid + Vector3.up * 4.5f, rot);
                BoxCollider bc = barrierCol.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.8f, 9.0f, segLen);

                GameObject beamLow = CreateLaserBeam(env.transform, $"LaserRailLow_{i}", a + Vector3.up * 1.4f, b + Vector3.up * 1.4f, 0.20f, matLaserAccent);
                GameObject beamHigh = CreateLaserBeam(env.transform, $"LaserRailHigh_{i}", a + Vector3.up * 4.2f, b + Vector3.up * 4.2f, 0.20f, matLaserAccent);
                GameObject beamCrossA = CreateLaserBeam(env.transform, $"LaserCrossA_{i}", a + Vector3.up * 0.6f, b + Vector3.up * 5.0f, 0.13f, matLaserAccent);
                GameObject beamCrossB = CreateLaserBeam(env.transform, $"LaserCrossB_{i}", a + Vector3.up * 5.0f, b + Vector3.up * 0.6f, 0.13f, matLaserAccent);
                secondaryAccentRenderers.Add(beamLow.GetComponent<Renderer>());
                secondaryAccentRenderers.Add(beamHigh.GetComponent<Renderer>());
                secondaryAccentRenderers.Add(beamCrossA.GetComponent<Renderer>());
                secondaryAccentRenderers.Add(beamCrossB.GetComponent<Renderer>());
            }

            // =========================================================================
            // 3. 4 ELEVATED TACTICAL ASSAULT BATTLEMENTS WITH RAMPS + COVER BARRICADES
            // =========================================================================
            Vector3[] battlementCenters = { new Vector3(-31f, 0f, -6f), new Vector3(31f, 0f, -6f), new Vector3(-28f, 0f, 18f), new Vector3(28f, 0f, 18f) };
            for (int i = 0; i < battlementCenters.Length; i++)
            {
                Vector3 c = battlementCenters[i];
                TestArenaBuilder.AddPart(env.transform, $"Battlement_{i}", PrimitiveType.Cube, c + Vector3.up * 1.8f, new Vector3(9.5f, 3.6f, 12.5f), matHullDark, null, false);
                GameObject trim = TestArenaBuilder.AddPart(env.transform, $"BattlementTrim_{i}", PrimitiveType.Cube, c + Vector3.up * 3.66f, new Vector3(9.2f, 0.14f, 12.2f), matPrimaryGlow, null, true);
                primaryEnergyRenderers.Add(trim.GetComponent<Renderer>());
                // Sloped assault ramp leading onto each elevated platform
                float rampZ = c.z - 10.2f;
                TestArenaBuilder.AddPart(env.transform, $"BattlementRamp_{i}", PrimitiveType.Cube, new Vector3(c.x, 1.75f, rampZ), new Vector3(5.6f, 0.5f, 10.5f), matDeckWood, new Vector3(-20f, 0f, 0f), false);
            }

            // Tactical low cover walls across mid-field (great for dodging boss plasma spreads!)
            Vector3[] coverWalls = { new Vector3(-15f, 1.1f, -12f), new Vector3(15f, 1.1f, -12f), new Vector3(-18f, 1.1f, 6f), new Vector3(18f, 1.1f, 6f) };
            for (int i = 0; i < coverWalls.Length; i++)
            {
                TestArenaBuilder.AddPart(env.transform, $"TacticalCover_{i}", PrimitiveType.Cube, coverWalls[i], new Vector3(5.8f, 2.2f, 1.1f), matHullDark, new Vector3(0f, i % 2 == 0 ? 22f : -22f, 0f), false);
                GameObject glow = TestArenaBuilder.AddPart(env.transform, $"TacticalCoverGlow_{i}", PrimitiveType.Cube, coverWalls[i] + Vector3.up * 1.14f, new Vector3(5.4f, 0.12f, 0.35f), matPrimaryGlow, new Vector3(0f, i % 2 == 0 ? 22f : -22f, 0f), true);
                primaryEnergyRenderers.Add(glow.GetComponent<Renderer>());
            }

            // =========================================================================
            // 4. 8 HOVERING ARMADA WARSHIPS & 4 DISTANT SEA MONOLITHS
            // =========================================================================
            for (int i = 0; i < 8; i++)
            {
                float a = (i * 45f) * Mathf.Deg2Rad;
                float dist = (i % 2 == 0) ? 70f : 78f;
                float height = 16f + (i % 3) * 4.5f;
                BuildFloatingPirateBarge(
                    env.transform, $"ArmadaWarship_{i}",
                    new Vector3(Mathf.Sin(a) * dist, height, Mathf.Cos(a) * dist),
                    i * 0.95f, matHullDark, matDeckWood, matBossBrass, matFloodLight, matPrimaryGlow,
                    primaryEnergyRenderers, stadiumLights);
            }

            for (int i = 0; i < 4; i++)
            {
                float a = (i * 90f + 45f) * Mathf.Deg2Rad;
                Vector3 mp = new Vector3(Mathf.Sin(a) * 112f, 8f, Mathf.Cos(a) * 112f);
                TestArenaBuilder.AddPart(env.transform, $"SeaMonolith_{i}", PrimitiveType.Cube, mp, new Vector3(14f, 52f, 14f), matHullDark, new Vector3(0f, i * 35f, 0f), true);
                GameObject strip = TestArenaBuilder.AddPart(env.transform, $"SeaMonolithStrip_{i}", PrimitiveType.Cube, mp + Vector3.up * 27f, new Vector3(7f, 7f, 7f), i % 2 == 0 ? matPrimaryGlow : matLaserAccent, null, true);
                if (i % 2 == 0) primaryEnergyRenderers.Add(strip.GetComponent<Renderer>());
                else secondaryAccentRenderers.Add(strip.GetComponent<Renderer>());
            }

            // =========================================================================
            // 5. 8 CLUSTERS OF REAL SHOOTABLE / EXPLODABLE HAZARD BARRELS
            // =========================================================================
            List<ExplosiveBarrelTarget> barrelTargets = new List<ExplosiveBarrelTarget>();
            Vector3[] barrelSpots =
            {
                new Vector3(-11f, 0f, 18f), new Vector3(11f, 0f, 18f),
                new Vector3(-17f, 0f, 12f), new Vector3(17f, 0f, 12f),
                new Vector3(-14f, 0f, -4f), new Vector3(14f, 0f, -4f),
                new Vector3(-8f, 0f, 25f),  new Vector3(8f, 0f, 25f),
            };
            for (int i = 0; i < barrelSpots.Length; i++)
            {
                GameObject bRoot = new GameObject($"ExplosiveBarrelCluster_{i}");
                bRoot.transform.SetParent(env.transform, false);
                bRoot.transform.position = barrelSpots[i];
                TestArenaBuilder.AddPart(bRoot.transform, "BarrelMain", PrimitiveType.Cylinder, new Vector3(0f, 0.85f, 0f), new Vector3(1.1f, 0.85f, 1.1f), matBarrelRed, null, false);
                TestArenaBuilder.AddPart(bRoot.transform, "BarrelBand", PrimitiveType.Cylinder, new Vector3(0f, 0.85f, 0f), new Vector3(1.16f, 0.14f, 1.16f), matBossBrass, null, true);
                TestArenaBuilder.AddPart(bRoot.transform, "BarrelSide", PrimitiveType.Cylinder, new Vector3(1.25f, 0.80f, 0.45f), new Vector3(1.02f, 0.80f, 1.02f), matBarrelRed, null, false);
                barrelTargets.Add(bRoot.AddComponent<ExplosiveBarrelTarget>());
            }

            // =========================================================================
            // 6. REAL 3D UPGRADED HERO + 2 AI CO-OP SQUAD COMPANIONS
            // =========================================================================
            GameObject heroGo = PremiumVisualsFactory.BuildUpgraded3DHero(
                new Vector3(0f, 0.25f, -26f),
                out HeroCharacterMotor motor,
                out HeroProceduralAnimator heroAnim);

            CoopSquadBot botVex = PremiumVisualsFactory.BuildCoopSquadBot(
                "VEX", "Rift Ranger", new Vector3(-9f, 0.25f, -23f),
                new Color(0.10f, 0.78f, 0.96f), orbitRadius: 24f, orbitSpeed: 0.44f, phaseOffset: 0.4f);
            CoopSquadBot botKora = PremiumVisualsFactory.BuildCoopSquadBot(
                "KORA", "Heavy Gunner", new Vector3(9f, 0.25f, -23f),
                new Color(0.95f, 0.34f, 0.22f), orbitRadius: 27f, orbitSpeed: -0.38f, phaseOffset: 2.6f);

            // =========================================================================
            // 7. 6 HIGH-IMPULSE ARENA JUMP PADS
            // =========================================================================
            Vector3[] padPositions =
            {
                new Vector3(-16f, 0.05f, -22f), new Vector3(16f, 0.05f, -22f),
                new Vector3(-24f, 0.05f, 2f),   new Vector3(24f, 0.05f, 2f),
                new Vector3(-18f, 0.05f, 24f),  new Vector3(18f, 0.05f, 24f),
            };
            for (int i = 0; i < padPositions.Length; i++)
            {
                GameObject padRoot = new GameObject($"ArenaJumpPad_{i}");
                padRoot.transform.SetParent(env.transform, false);
                padRoot.transform.position = padPositions[i];
                TestArenaBuilder.AddPart(padRoot.transform, "PadBase", PrimitiveType.Cylinder, Vector3.zero, new Vector3(3.8f, 0.14f, 3.8f), matHullDark, null, true);
                GameObject padGlow = TestArenaBuilder.AddPart(padRoot.transform, "PadGlowDisc", PrimitiveType.Cylinder, new Vector3(0f, 0.10f, 0f), new Vector3(3.0f, 0.09f, 3.0f), matPrimaryGlow, null, true);
                primaryEnergyRenderers.Add(padGlow.GetComponent<Renderer>());

                ArenaJumpPad jp = padRoot.AddComponent<ArenaJumpPad>();
                jp.heroMotor = motor;
                jp.glowRing = padGlow.transform;
                jp.launchVelocity = 20.5f;
            }

            // =========================================================================
            // 8. ALL 8 REAL RIGGED & ANIMATED 3D WORLD BOSSES (GROUNDED DIRECTLY ON DECK — NO PEDESTAL CIRCLE!)
            // =========================================================================
            Vector3 bossStagePos = new Vector3(0f, 0.04f, 20f);
            List<BossRosterSlot> roster = new List<BossRosterSlot>
            {
                BuildReal3DBossSlot("pirate-scrapbeard", "Boss1A_CaptainScrapbeard", ScrapbeardFbxPath, "Scrapbeard", BossAnimArchetype.HeavyPirateMech,
                    bossStagePos, 1.35f, new Vector3(0f, 3.6f, 0f), 3.0f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: false),

                BuildReal3DBossSlot("pirate-spider", "Boss1B_ArachnoCorsair_Spider", SpiderFbxPath, "JumpingSpider", BossAnimArchetype.JumpingSpider,
                    bossStagePos, 1.25f, new Vector3(0f, 2.4f, 1.2f), 2.8f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: true),

                BuildReal3DBossSlot("infernal-hound", "Boss2A_InfernalMagmaHound", MagmaHoundFbxPath, "MagmaHound", BossAnimArchetype.VolcanicBeast,
                    bossStagePos, 1.35f, new Vector3(0f, 2.8f, 1.4f), 2.9f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: false),

                BuildReal3DBossSlot("infernal-emberhound", "Boss2B_EmberHellhound", EmberHellhoundFbxPath, "EmberHellhound", BossAnimArchetype.EmberDemonHound,
                    bossStagePos, 1.35f, new Vector3(0f, 3.1f, 1.4f), 3.0f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: false),

                BuildReal3DBossSlot("frozen-elemental", "Boss3A_CryoLeviathan", IceElementalFbxPath, "IceElemental", BossAnimArchetype.GlacialColossus,
                    bossStagePos, 1.35f, new Vector3(0f, 3.8f, 0f), 3.0f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: false),

                BuildReal3DBossSlot("frozen-predator", "Boss3B_GlacierStalker", FrostPredatorFbxPath, "FrostPredator", BossAnimArchetype.FrostApexPredator,
                    bossStagePos, 1.35f, new Vector3(0f, 2.6f, 1.8f), 3.1f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: false),

                BuildReal3DBossSlot("alien-guardian", "Boss4A_AstralVoidlord", VoidGuardianFbxPath, "VoidGuardian", BossAnimArchetype.FloatingVoidMonolith,
                    bossStagePos, 1.35f, new Vector3(0f, 4.4f, 0f), 3.2f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: false),

                BuildReal3DBossSlot("alien-monster", "Boss4B_XenoStalker", MonsterAlienFbxPath, "MonsterAlien", BossAnimArchetype.XenoStalker,
                    bossStagePos, 1.35f, new Vector3(0f, 3.8f, 0f), 2.8f, heroGo.transform, matBossIron, matPrimaryGlow, matLaserAccent,
                    primaryEnergyRenderers, secondaryAccentRenderers, useCustomSpiderPbr: false),
            };

            // Default active in editor preview: 1A Captain Scrapbeard (ArenaThemeApplier selects active boss at runtime!)
            for (int i = 0; i < roster.Count; i++)
            {
                roster[i].bossRoot.SetActive(i == 0);
            }

            // =========================================================================
            // 9. SOUTH RETURN RIFT GATE (BACK TO GRAND SANCTUARY HUB)
            // =========================================================================
            GameObject returnRift = new GameObject("ReturnRiftGate");
            returnRift.transform.position = new Vector3(0f, 0f, -43.5f);
            returnRift.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            TestArenaBuilder.AddPart(returnRift.transform, "RiftFrame_PillarLeft", PrimitiveType.Cube, new Vector3(-3.8f, 2.8f, 0f), new Vector3(1.25f, 5.6f, 1.25f), matHullDark, null, false);
            TestArenaBuilder.AddPart(returnRift.transform, "RiftFrame_PillarRight", PrimitiveType.Cube, new Vector3(3.8f, 2.8f, 0f), new Vector3(1.25f, 5.6f, 1.25f), matHullDark, null, false);
            TestArenaBuilder.AddPart(returnRift.transform, "RiftFrame_TopLintel", PrimitiveType.Cube, new Vector3(0f, 5.6f, 0f), new Vector3(9.2f, 0.95f, 1.4f), matHullDark, null, false);

            GameObject rRuneTop = TestArenaBuilder.AddPart(returnRift.transform, "RiftRune_Top", PrimitiveType.Cube, new Vector3(0f, 5.05f, 0f), new Vector3(6.6f, 0.22f, 0.38f), matPrimaryGlow, null, true);
            GameObject rRuneL = TestArenaBuilder.AddPart(returnRift.transform, "RiftRune_Left", PrimitiveType.Cube, new Vector3(-3.16f, 2.5f, 0f), new Vector3(0.20f, 4.7f, 0.38f), matPrimaryGlow, null, true);
            GameObject rRuneR = TestArenaBuilder.AddPart(returnRift.transform, "RiftRune_Right", PrimitiveType.Cube, new Vector3(3.16f, 2.5f, 0f), new Vector3(0.20f, 4.7f, 0.38f), matPrimaryGlow, null, true);

            GameObject rQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rQuad.name = "ReturnRiftPortalSurface";
            rQuad.layer = IgnoreRaycastLayer;
            rQuad.transform.SetParent(returnRift.transform, false);
            rQuad.transform.localPosition = new Vector3(0f, 2.55f, 0f);
            rQuad.transform.localScale = new Vector3(6.6f, 4.7f, 1f);
            Object.DestroyImmediate(rQuad.GetComponent<Collider>());
            Renderer rPortalRenderer = rQuad.GetComponent<Renderer>();
            rPortalRenderer.sharedMaterial = matPortalSurface;
            rPortalRenderer.shadowCastingMode = ShadowCastingMode.Off;

            GameObject rQuadBack = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rQuadBack.name = "ReturnRiftPortalSurface_Back";
            rQuadBack.layer = IgnoreRaycastLayer;
            rQuadBack.transform.SetParent(returnRift.transform, false);
            rQuadBack.transform.localPosition = new Vector3(0f, 2.55f, 0.02f);
            rQuadBack.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            rQuadBack.transform.localScale = new Vector3(6.6f, 4.7f, 1f);
            Object.DestroyImmediate(rQuadBack.GetComponent<Collider>());
            Renderer rPortalBackRenderer = rQuadBack.GetComponent<Renderer>();
            rPortalBackRenderer.sharedMaterial = matPortalSurface;
            rPortalBackRenderer.shadowCastingMode = ShadowCastingMode.Off;

            GameObject rLightGo = new GameObject("ReturnRiftLight");
            rLightGo.transform.SetParent(returnRift.transform, false);
            rLightGo.transform.localPosition = new Vector3(0f, 2.6f, -1.3f);
            Light rLight = rLightGo.AddComponent<Light>();
            rLight.type = LightType.Point;
            rLight.range = 18f;
            rLight.intensity = 7.5f;

            ParticleSystem rPrimaryPs = TestArenaBuilder.CreateRiftParticleSystem(returnRift.transform, "ReturnRift_PrimaryPs", matRiftParticle, 44, 22f, 0.28f, 1.1f);
            ParticleSystem rSparkPs = TestArenaBuilder.CreateRiftParticleSystem(returnRift.transform, "ReturnRift_SparkPs", matRiftParticle, 36, 14f, 0.13f, 2.0f);

            RiftGateController returnGateCtrl = returnRift.AddComponent<RiftGateController>();
            returnGateCtrl.catalog = worldCatalog;
            returnGateCtrl.portalCenter = returnRift.transform;
            returnGateCtrl.portalSurfaceRenderer = rPortalRenderer;
            returnGateCtrl.portalBackSurfaceRenderer = rPortalBackRenderer;
            returnGateCtrl.frameAccentRenderers = new[] { rRuneTop.GetComponent<Renderer>(), rRuneL.GetComponent<Renderer>(), rRuneR.GetComponent<Renderer>() };
            returnGateCtrl.portalLight = rLight;
            returnGateCtrl.primaryParticles = rPrimaryPs;
            returnGateCtrl.sparkParticles = rSparkPs;
            returnGateCtrl.isReturnToHubGate = true;
            returnGateCtrl.hubSceneName = "TestArena";
            returnGateCtrl.presenceRadius = 11f;
            returnGateCtrl.interactRadius = 6.2f;

            // Expansive Ambient Realm Particles across the 104m Coliseum
            ParticleSystem ambientPs = TestArenaBuilder.CreateRiftParticleSystem(env.transform, "ArenaAmbientAtmosphere", matRiftParticle, 80, 24f, 0.26f, 1.0f);
            ambientPs.transform.position = new Vector3(0f, 6.5f, 0f);
            var ambShape = ambientPs.shape;
            ambShape.scale = new Vector3(84f, 14f, 84f);

            // =========================================================================
            // 10. CAMERA + URP BLOOM / ACES + COMBAT ENGINE + THEME APPLIER + HUD
            // =========================================================================
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            UnityEngine.Camera cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.fieldOfView = 65f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 380f;
            PremiumVisualsFactory.EnsurePostProcessingAndSky(
                cam,
                new Color(0.04f, 0.07f, 0.18f),
                new Color(0.10f, 0.44f, 0.62f),
                new Color(0.24f, 0.84f, 0.98f),
                new Color(1.00f, 0.78f, 0.36f));

            ThirdPersonCameraRig camRig = camGo.AddComponent<ThirdPersonCameraRig>();
            camRig.heroMotor = motor;
            camRig.targetCamera = cam;
            camRig.collisionMask = ~(1 << IgnoreRaycastLayer);

            GameObject sysGo = new GameObject("ArenaSystems");
            PerformanceMonitor perf = sysGo.AddComponent<PerformanceMonitor>();
            TezosInputMonitor input = sysGo.AddComponent<TezosInputMonitor>();
            TestArenaHud hud = sysGo.AddComponent<TestArenaHud>();
            ArenaThemeApplier themeApplier = sysGo.AddComponent<ArenaThemeApplier>();
            SiegeCombatController combat = sysGo.AddComponent<SiegeCombatController>();

            motor.inputMonitor = input;
            camRig.inputMonitor = input;
            returnGateCtrl.inputMonitor = input;
            returnGateCtrl.heroMotor = motor;

            themeApplier.mainCamera = cam;
            themeApplier.heroMotor = motor;
            themeApplier.primaryEnergyRenderers = primaryEnergyRenderers.ToArray();
            themeApplier.secondaryAccentRenderers = secondaryAccentRenderers.ToArray();
            themeApplier.stadiumLights = stadiumLights.ToArray();
            themeApplier.ambientParticles = ambientPs;
            themeApplier.oceanSeaRenderer = seaRenderer;
            themeApplier.arenaSkyboxMaterial = matArenaSky;
            themeApplier.bossRoster = roster.ToArray();

            Material matBossFireball   = TestArenaBuilder.MakeUrpMat("Mat_BossFireball",   new Color(1.00f, 0.42f, 0.05f), 0.90f, 0f, new Color(3.40f, 1.15f, 0.10f));
            Material matBossFireBlast  = TestArenaBuilder.MakeUrpMat("Mat_BossFireBlast",  new Color(1.00f, 0.28f, 0.04f), 0.88f, 0f, new Color(3.10f, 0.85f, 0.08f));
            Material matBossCannonball = TestArenaBuilder.MakeUrpMat("Mat_BossCannonball", new Color(1.00f, 0.68f, 0.16f), 0.86f, 0.35f, new Color(2.60f, 1.45f, 0.22f));
            Material matBossVenom      = TestArenaBuilder.MakeUrpMat("Mat_BossVenomOrb",   new Color(0.18f, 1.00f, 0.45f), 0.90f, 0f, new Color(0.32f, 2.65f, 0.95f));
            Material matBossIceShard   = TestArenaBuilder.MakeUrpMat("Mat_BossIceShard",   new Color(0.38f, 0.94f, 1.00f), 0.94f, 0.15f, new Color(0.55f, 2.45f, 3.10f));
            Material matBossVoidPlasma = TestArenaBuilder.MakeUrpMat("Mat_BossVoidPlasma", new Color(0.76f, 0.22f, 1.00f), 0.90f, 0f, new Color(2.25f, 0.45f, 3.00f));
            Material matBossSilkWeb    = TestArenaBuilder.MakeUrpMat("Mat_BossSilkWeb",    new Color(0.92f, 0.98f, 0.94f), 0.74f, 0f, new Color(0.50f, 1.35f, 0.85f));

            combat.inputMonitor = input;
            combat.heroMotor = motor;
            combat.heroAnimator = heroAnim;
            combat.mainCamera = cam;
            combat.themeApplier = themeApplier;
            combat.playerBoltMat = matPlayerBolt;
            combat.novaRocketMat = matNovaRocket;
            combat.bossOrbMat = matBossOrb;
            combat.blastVfxMat = matBlastVfx;
            combat.fireballMat = matBossFireball;
            combat.fireBlastMat = matBossFireBlast;
            combat.cannonballMat = matBossCannonball;
            combat.venomOrbMat = matBossVenom;
            combat.iceShardMat = matBossIceShard;
            combat.voidPlasmaMat = matBossVoidPlasma;
            combat.ironDarkMat = matBossIron;
            combat.brassGoldMat = matBossBrass;
            combat.barrelRedMat = matBarrelRed;
            combat.silkWebMat = matBossSilkWeb;
            combat.barrels = barrelTargets.ToArray();
            combat.coopBots = new[] { botVex, botKora };

            hud.perfMonitor = perf;
            hud.inputMonitor = input;
            hud.heroMotor = motor;
            hud.heroAnimator = heroAnim;
            hud.cameraRig = camRig;
            hud.riftGate = returnGateCtrl;
            hud.combat = combat;
            hud.isBossArenaScene = true;
            hud.sceneBannerTitle = "PIRATE'S COVE — GRAND SIEGE";

            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Path.GetDirectoryName(PirateArenaScenePath) ?? "Assets/_Project/Scenes");
            EditorSceneManager.SaveScene(scene, PirateArenaScenePath);
        }

        private static Transform FindBoneRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (string.Equals(root.name, exactName, System.StringComparison.OrdinalIgnoreCase)) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform hit = FindBoneRecursive(root.GetChild(i), exactName);
                if (hit != null) return hit;
            }
            return null;
        }

        private static BossRosterSlot BuildReal3DBossSlot(
            string bossId,
            string rootName,
            string fbxPath,
            string animCtrlKey,
            BossAnimArchetype archetype,
            Vector3 worldPos,
            float uniformScale,
            Vector3 aimOffset,
            float colliderRadius,
            Transform heroTransform,
            Material matIron,
            Material matPrimaryGlow,
            Material matAccent,
            List<Renderer> primaryRenderers,
            List<Renderer> accentRenderers,
            bool useCustomSpiderPbr)
        {
            GameObject bossRoot = new GameObject(rootName);
            bossRoot.transform.position = worldPos;
            bossRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

            // NO BossStagePad cylinder or ground disc under the boss — bosses walk directly on their own feet/paws/claws!
            GameObject modelPivot = new GameObject("BossModelPivot");
            modelPivot.transform.SetParent(bossRoot.transform, false);
            modelPivot.transform.localPosition = Vector3.zero;
            // Put 180 deg Y orientation on the plain scene GameObject pivot (and instantiate unpacked via Object.Instantiate)
            // so later FBX/Texture imports never reset Boss forward (+Z) facing!
            modelPivot.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            modelPivot.transform.localScale = Vector3.one * uniformScale;

            RuntimeAnimatorController bossCtrl = AnimationRigFactory.EnsureBossAnimatorController(animCtrlKey, fbxPath);
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            Renderer[] flashRends = null;
            Animator bossAnimator = null;
            Transform attackMuzzle = null;
            Transform secondaryMuzzle = null;
            Transform chargeGlow = null;
            if (fbx != null)
            {
                GameObject inst = UnityEngine.Object.Instantiate(fbx, modelPivot.transform);
                inst.name = rootName + "_Mesh";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                bossAnimator = inst.GetComponent<Animator>();
                if (bossAnimator == null) bossAnimator = inst.AddComponent<Animator>();
                bossAnimator.runtimeAnimatorController = bossCtrl;
                bossAnimator.applyRootMotion = false;
                bossAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

                if (useCustomSpiderPbr)
                {
                    Material spiderMat = CreateOrUpdateJumpingSpiderMaterial();
                    flashRends = inst.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < flashRends.Length; i++) flashRends[i].sharedMaterial = spiderMat;
                }
                else
                {
                    PremiumVisualsFactory.ApplyUrpMaterialsToInstance(inst);
                    flashRends = inst.GetComponentsInChildren<Renderer>(true);
                }

                // Wire animated Mouth / Jaw / Cannon muzzle bone so fireballs & projectiles erupt straight out of the boss's jaws or cannon!
                Transform hostBone = null;
                Vector3 fwdOffset = bossRoot.transform.forward * 1.25f;
                Color chargeCol = new Color(1.0f, 0.45f, 0.08f);
                switch (archetype)
                {
                    case BossAnimArchetype.HeavyPirateMech:
                        hostBone = FindBoneRecursive(inst.transform, "Arm_R") ?? FindBoneRecursive(inst.transform, "Torso");
                        fwdOffset = bossRoot.transform.forward * 2.15f + Vector3.up * 0.15f;
                        chargeCol = new Color(1.0f, 0.72f, 0.18f);
                        Transform leftAnchorBone = FindBoneRecursive(inst.transform, "Arm_L");
                        if (leftAnchorBone != null)
                        {
                            GameObject anchorMuzzleGo = new GameObject("BossAnchorMuzzle");
                            anchorMuzzleGo.transform.position = leftAnchorBone.position + bossRoot.transform.forward * 1.95f + Vector3.up * 0.22f;
                            anchorMuzzleGo.transform.rotation = bossRoot.transform.rotation;
                            anchorMuzzleGo.transform.SetParent(leftAnchorBone, true);
                            secondaryMuzzle = anchorMuzzleGo.transform;
                        }
                        break;
                    case BossAnimArchetype.JumpingSpider:
                        hostBone = FindBoneRecursive(inst.transform, "HeadFangs") ?? FindBoneRecursive(inst.transform, "Thorax");
                        fwdOffset = bossRoot.transform.forward * 1.45f;
                        chargeCol = new Color(0.20f, 1.0f, 0.48f);
                        break;
                    case BossAnimArchetype.VolcanicBeast:
                    case BossAnimArchetype.EmberDemonHound:
                        hostBone = FindBoneRecursive(inst.transform, "Head") ?? FindBoneRecursive(inst.transform, "Neck");
                        fwdOffset = bossRoot.transform.forward * 1.35f - Vector3.up * 0.12f;
                        chargeCol = new Color(1.0f, 0.36f, 0.04f);
                        break;
                    case BossAnimArchetype.GlacialColossus:
                        hostBone = FindBoneRecursive(inst.transform, "Forearm_R") ?? FindBoneRecursive(inst.transform, "Torso");
                        fwdOffset = bossRoot.transform.forward * 1.15f;
                        chargeCol = new Color(0.35f, 0.94f, 1.0f);
                        break;
                    case BossAnimArchetype.FrostApexPredator:
                        hostBone = FindBoneRecursive(inst.transform, "Head") ?? FindBoneRecursive(inst.transform, "Neck");
                        fwdOffset = bossRoot.transform.forward * 1.45f - Vector3.up * 0.10f;
                        chargeCol = new Color(0.35f, 0.94f, 1.0f);
                        break;
                    case BossAnimArchetype.FloatingVoidMonolith:
                        hostBone = FindBoneRecursive(inst.transform, "CoreBody");
                        fwdOffset = bossRoot.transform.forward * 1.45f;
                        chargeCol = new Color(0.76f, 0.24f, 1.0f);
                        break;
                    case BossAnimArchetype.XenoStalker:
                        hostBone = FindBoneRecursive(inst.transform, "Head") ?? FindBoneRecursive(inst.transform, "Chest");
                        fwdOffset = bossRoot.transform.forward * 1.05f;
                        chargeCol = new Color(0.22f, 1.0f, 0.50f);
                        break;
                }

                if (hostBone != null)
                {
                    GameObject muzzleGo = new GameObject("BossAttackMuzzle");
                    muzzleGo.transform.position = hostBone.position + fwdOffset;
                    muzzleGo.transform.rotation = bossRoot.transform.rotation;
                    muzzleGo.transform.SetParent(hostBone, true);
                    attackMuzzle = muzzleGo.transform;

                    Material chargeMat = TestArenaBuilder.MakeUrpMat($"Mat_BossCharge_{animCtrlKey}", chargeCol, 0.92f, 0f, chargeCol * 3.2f);
                    GameObject glowOrb = TestArenaBuilder.AddPart(muzzleGo.transform, "BossMouthChargeOrb", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.72f, chargeMat, null, true, IgnoreRaycastLayer);
                    glowOrb.transform.localScale = Vector3.zero;
                    chargeGlow = glowOrb.transform;
                }
            }
            else
            {
                Debug.LogWarning($"[TezosArena] Boss FBX not found at {fbxPath}; fallback sphere created.");
                GameObject fb = TestArenaBuilder.AddPart(modelPivot.transform, "BossFallback", PrimitiveType.Sphere, new Vector3(0f, 2.2f, 0f), Vector3.one * 4.5f, matIron, null, true);
                flashRends = new[] { fb.GetComponent<Renderer>() };
            }

            GameObject colGo = new GameObject("BossBodyCollider");
            colGo.transform.SetParent(bossRoot.transform, false);
            colGo.transform.localPosition = new Vector3(0f, colliderRadius * 0.75f, 0f);
            SphereCollider sc = colGo.AddComponent<SphereCollider>();
            sc.radius = colliderRadius;

            // Dedicated dramatic showcase spotlight illuminating the boss cleanly
            GameObject bossLightGo = new GameObject("BossShowcaseLight");
            bossLightGo.transform.SetParent(bossRoot.transform, false);
            bossLightGo.transform.localPosition = new Vector3(0f, 6.5f, 5.5f);
            Light bossLight = bossLightGo.AddComponent<Light>();
            bossLight.type = LightType.Point;
            bossLight.range = 24f;
            bossLight.intensity = 15f;
            bossLight.color = new Color(0.96f, 0.90f, 1.0f);

            LockOnTarget lockTarget = bossRoot.AddComponent<LockOnTarget>();
            lockTarget.displayName = rootName;
            lockTarget.aimOffset = aimOffset;
            lockTarget.maxLockDistance = 85f;
            lockTarget.isBoss = true;

            BossArenaPresence presence = bossRoot.AddComponent<BossArenaPresence>();
            presence.heroTarget = heroTransform;
            presence.bossAnimator = bossAnimator;
            presence.archetype = archetype;
            presence.isJumpingSpiderMode = (archetype == BossAnimArchetype.JumpingSpider);
            presence.modelPivot = modelPivot.transform;
            presence.attackMuzzleBone = attackMuzzle;
            presence.secondaryAttackBone = secondaryMuzzle;
            presence.attackChargeGlow = chargeGlow;
            presence.flashRenderers = flashRends;

            return new BossRosterSlot
            {
                bossId = bossId,
                bossRoot = bossRoot,
                lockTarget = lockTarget,
                presence = presence
            };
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
            Transform parent, string name, Vector3 worldPos, float phaseOffset,
            Material matHull, Material matWood, Material matBrass, Material matLamp, Material matThruster,
            List<Renderer> primaryEnergyRenderers, List<Light> stadiumLights)
        {
            GameObject barge = new GameObject(name);
            barge.transform.SetParent(parent, false);
            barge.transform.position = worldPos;
            barge.transform.LookAt(new Vector3(0f, worldPos.y, 0f));

            TestArenaBuilder.AddPart(barge.transform, "LowerHull", PrimitiveType.Cube, new Vector3(0f, -2.0f, 0f), new Vector3(18f, 2.8f, 7.6f), matHull, null, true);
            TestArenaBuilder.AddPart(barge.transform, "DeckPlanks", PrimitiveType.Cube, new Vector3(0f, -0.4f, 0.2f), new Vector3(17.2f, 0.5f, 7.0f), matWood, null, true);
            TestArenaBuilder.AddPart(barge.transform, "UpperTierStand", PrimitiveType.Cube, new Vector3(0f, 2.8f, -1.0f), new Vector3(16.2f, 3.6f, 5.4f), matHull, null, true);
            TestArenaBuilder.AddPart(barge.transform, "RoofCanopy", PrimitiveType.Cube, new Vector3(0f, 5.2f, -0.6f), new Vector3(17.8f, 0.75f, 6.8f), matHull, null, true);
            TestArenaBuilder.AddPart(barge.transform, "BrassFrontRail", PrimitiveType.Cube, new Vector3(0f, 0.55f, 3.6f), new Vector3(16.8f, 0.42f, 0.30f), matBrass, null, true);

            TestArenaBuilder.AddPart(barge.transform, "CannonLeft", PrimitiveType.Cylinder, new Vector3(-5.6f, -1.5f, 4.2f), new Vector3(0.95f, 1.6f, 0.95f), matBrass, new Vector3(102f, 0f, 0f), true);
            TestArenaBuilder.AddPart(barge.transform, "CannonRight", PrimitiveType.Cylinder, new Vector3(5.6f, -1.5f, 4.2f), new Vector3(0.95f, 1.6f, 0.95f), matBrass, new Vector3(102f, 0f, 0f), true);

            for (int l = -2; l <= 2; l++)
            {
                TestArenaBuilder.AddPart(barge.transform, $"FloodLamp_{l}", PrimitiveType.Sphere, new Vector3(l * 3.1f, 4.7f, 2.9f), new Vector3(0.95f, 0.95f, 0.55f), matLamp, null, true);
            }

            Transform[] flames = new Transform[2];
            float[] tx = { -5.2f, 5.2f };
            for (int t = 0; t < 2; t++)
            {
                TestArenaBuilder.AddPart(barge.transform, $"ThrusterPod_{t}", PrimitiveType.Cylinder, new Vector3(tx[t], -3.9f, 0f), new Vector3(2.8f, 1.1f, 2.8f), matHull, null, true);
                GameObject flame = TestArenaBuilder.AddPart(barge.transform, $"ThrusterJet_{t}", PrimitiveType.Cylinder, new Vector3(tx[t], -7.4f, 0f), new Vector3(2.0f, 3.2f, 2.0f), matThruster, null, true);
                primaryEnergyRenderers.Add(flame.GetComponent<Renderer>());
                flames[t] = flame.transform;
            }

            GameObject lightGo = new GameObject("BargeSpotLight");
            lightGo.transform.SetParent(barge.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 4.2f, 3.5f);
            Light spot = lightGo.AddComponent<Light>();
            spot.type = LightType.Point;
            spot.range = 65f;
            spot.intensity = 14f;
            spot.color = new Color(0.20f, 0.85f, 1.0f);
            stadiumLights.Add(spot);

            FloatingSpectatorBarge floater = barge.AddComponent<FloatingSpectatorBarge>();
            floater.thrusterFlames = flames;
            floater.phaseOffset = phaseOffset;
        }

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
            Texture2D texBase = ConfigureSpiderTexture("Tex_JumpingSpider_BaseColor.png", false, true);
            Texture2D texNormal = ConfigureSpiderTexture("Tex_JumpingSpider_Normal.png", true, false);
            Texture2D texMetalSmooth = ConfigureSpiderTexture("Tex_JumpingSpider_MetallicSmoothness.png", false, false);
            Texture2D texAo = ConfigureSpiderTexture("Tex_JumpingSpider_AO.png", false, false);
            Texture2D texEmissive = ConfigureSpiderTexture("Tex_JumpingSpider_Emissive.png", false, true);

            string matPath = "Assets/_Project/Art/Materials/Mat_JumpingSpiderBoss.mat";
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) { mat = new Material(litShader); AssetDatabase.CreateAsset(mat, matPath); }
            else mat.shader = litShader;

            mat.SetColor("_BaseColor", Color.white);
            mat.SetTexture("_BaseMap", texBase);
            if (texNormal != null) { mat.EnableKeyword("_NORMALMAP"); mat.SetTexture("_BumpMap", texNormal); mat.SetFloat("_BumpScale", 1.15f); }
            if (texMetalSmooth != null) { mat.EnableKeyword("_METALLICSPECGLOSSMAP"); mat.SetTexture("_MetallicGlossMap", texMetalSmooth); mat.SetFloat("_Smoothness", 0.92f); }
            if (texAo != null) { mat.SetTexture("_OcclusionMap", texAo); mat.SetFloat("_OcclusionStrength", 0.85f); }
            if (texEmissive != null) { mat.EnableKeyword("_EMISSION"); mat.SetTexture("_EmissionMap", texEmissive); mat.SetColor("_EmissionColor", new Color(2.4f, 1.45f, 0.55f, 1f)); }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ExportDualSceneWebGL()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            if (Directory.Exists(WebGLBuildDir)) Directory.Delete(WebGLBuildDir, true);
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
                Debug.LogError($"[TezosArena] Grand Siege WebGL build FAILED: {summary.result} ({summary.totalErrors} error(s))");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log($"[TezosArena] Grand Siege WebGL build SUCCEEDED in {summary.totalTime.TotalSeconds:F1}s -> {Path.GetFullPath(WebGLBuildDir)} (total size: {summary.totalSize / (1024f * 1024f):F2} MiB)");
        }
    }
}
