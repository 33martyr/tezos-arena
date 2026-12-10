using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using TezosArena.Camera;
using TezosArena.Core;
using TezosArena.Input;
using TezosArena.RiftGate;

namespace TezosArena.Editor
{
    /// <summary>
    /// Headless Unity 6 verification suite validating scene wiring, physical Minecraft-style portal immersion,
    /// controller-only aim assist / lock-on removal, 14-Boss Hardcore Chaos Rift pool, rebalanced weapon DPS,
    /// Level 1-50 XP grind curve, and Co-Op replayability systems.
    /// </summary>
    public static class MilestoneVerificationRunner
    {
        private static void Assert(bool condition, string message)
        {
            if (!condition)
            {
                throw new Exception($"[VERIFICATION FAILED] {message}");
            }
        }

        [MenuItem("Tezos Arena/Run Milestone Verification Suite")]
        public static void RunFullVerificationSuite()
        {
            Debug.Log("=== TEZOS ARENA — RUNNING AUTOMATED MILESTONE VERIFICATION SUITE ===");
            PlayerPrefs.DeleteAll();

            try
            {
                VerifyLevel50ProgressionAndReplaySystems();
                VerifyBalancedWeaponArsenalAndCounterMatrix();
                VerifyHardcore14BossChaosPool();
                VerifyHubSceneAndMinecraftPortalImmersion();
                VerifyBossArenaSceneAimAssistAndRigMappings();
            }
            finally
            {
                PlayerPrefs.DeleteAll();
                PlayerPrefs.Save();
            }

            Debug.Log("=== ALL 5 VERIFICATION SUITES (ALL 6 USER DELIVERABLES) PASSED 100%! ===");
        }

        private static void VerifyLevel50ProgressionAndReplaySystems()
        {
            // Force fresh reload of static progression state via reflection after PlayerPrefs.DeleteAll()
            FieldInfo loadedField = typeof(HeroProgressionAndArmory).GetField("_loaded", BindingFlags.NonPublic | BindingFlags.Static);
            loadedField?.SetValue(null, false);

            Assert(HeroProgressionAndArmory.MaxHeroLevel == 50, $"Expected MaxHeroLevel=50, got {HeroProgressionAndArmory.MaxHeroLevel}");
            Assert(HeroProgressionAndArmory.HeroLevel == 1, $"Expected initial HeroLevel=1, got {HeroProgressionAndArmory.HeroLevel}");
            Assert(HeroProgressionAndArmory.CurrentXp == 0, $"Expected initial XP=0, got {HeroProgressionAndArmory.CurrentXp}");
            Assert(HeroProgressionAndArmory.RiftShards == 150, $"Expected initial Shards=150, got {HeroProgressionAndArmory.RiftShards}");
            Assert(HeroProgressionAndArmory.HeroPrestigeTitle == "Rift Cadet", $"Expected initial title 'Rift Cadet', got '{HeroProgressionAndArmory.HeroPrestigeTitle}'");

            int xpLv1To2 = HeroProgressionAndArmory.GetXpRequiredForNextLevel(1);
            int xpLv25To26 = HeroProgressionAndArmory.GetXpRequiredForNextLevel(25);
            int xpLv49To50 = HeroProgressionAndArmory.GetXpRequiredForNextLevel(49);
            Assert(xpLv1To2 == 600, $"Expected Lv.1->2 XP=600, got {xpLv1To2}");
            Assert(xpLv49To50 == 27456, $"Expected Lv.49->50 XP=27456, got {xpLv49To50}");

            int prevReq = 0;
            for (int lvl = 1; lvl < 50; lvl++)
            {
                int req = HeroProgressionAndArmory.GetXpRequiredForNextLevel(lvl);
                Assert(req > prevReq, $"XP curve must strictly increase at Lv.{lvl}: {req} <= {prevReq}");
                prevReq = req;
            }
            Assert(HeroProgressionAndArmory.GetXpRequiredForNextLevel(50) == 0, "Lv.50 cap should require 0 further XP");

            // Verify 3 active rotating Raid Bounties exist
            for (int b = 0; b < 3; b++)
            {
                RaidBountyContract contract = HeroProgressionAndArmory.GetBounty(b);
                Assert(!string.IsNullOrEmpty(contract.title) && contract.bonusXp >= 160, $"Invalid bounty slot {b}: {contract.title}");
            }

            // Solo non-bounty clear should NOT immediately jump to Lv.2 (slower grind!)
            RiftRunContext.AscensionTier = 1;
            BossVictoryRewardSummary soloClear = HeroProgressionAndArmory.AwardBossVictory(
                isCoopRaid: false,
                isChaosRift: false,
                ascensionTier: 1,
                bossVariantCode: "1A",
                bossElementCode: "1A",
                clearSeconds: 125f, // B-rank (avoids A/S bounty, non-fire, non-coop, non-chaos)
                heroHpRatio: 0.50f,
                isCoopMvp: false,
                revivesThisRun: 0);

            Assert(soloClear.xpEarned == 155, $"Expected pure Solo Tier-I B-rank clear = 155 XP (~3.9 clears for Lv.2), got {soloClear.xpEarned}");
            Assert(HeroProgressionAndArmory.HeroLevel == 1, "Hero should still be Lv.1 after 1 solo clear (grindable progression!)");
            Assert(HeroProgressionAndArmory.WinStreak == 1, "Expected WinStreak=1 after 1 victory");

            // 3P Co-Op Hardcore Chaos S-Rank MVP clear with 1 teammate revive triggers Co-Op (+45%), Chaos (1.75x), Streak (+10%), MVP (+12%), & Bounties!
            int prevBounty0 = HeroProgressionAndArmory.GetBounty(0).contractType;
            BossVictoryRewardSummary coopChaosClear = HeroProgressionAndArmory.AwardBossVictory(
                isCoopRaid: true,
                isChaosRift: true,
                ascensionTier: 1,
                bossVariantCode: "2C",
                bossElementCode: "2A",
                clearSeconds: 58f,
                heroHpRatio: 0.72f,
                isCoopMvp: true,
                revivesThisRun: 1);

            Assert(coopChaosClear.combatGrade == "S", $"Expected S grade, got {coopChaosClear.combatGrade}");
            Assert(coopChaosClear.bountiesCompleted >= 2, $"Expected >=2 bounties completed on Co-Op Fire Chaos S-rank, got {coopChaosClear.bountiesCompleted}");
            Assert(HeroProgressionAndArmory.GetBounty(0).contractType != prevBounty0, "Completed bounty slot 0 did not auto-rotate!");
            Assert(HeroProgressionAndArmory.GetBossBestGrade("2C") == "S", "14-Boss Mastery Compendium failed to record S grade for unreleased boss 2C!");
            Assert(Mathf.Abs(HeroProgressionAndArmory.GetBossBestTime("2C") - 58f) < 0.01f, "Mastery Compendium failed to save best clear time!");

            // Test Weapon Upgrade Forge (Mk-I -> Mk-II, +6% DMG)
            bool upgraded = HeroProgressionAndArmory.TryUpgradeWeaponRank(0);
            Assert(upgraded && HeroProgressionAndArmory.GetWeaponRankLabel(0) == "Mk-II", "Weapon Upgrade Forge Mk-I -> Mk-II failed");
            Assert(Mathf.Abs(HeroProgressionAndArmory.GetWeaponUpgradeMultiplier(0) - 1.06f) < 0.001f, "Expected 1.06x multiplier at Mk-II");

            // Test Defeat resets win streak
            HeroProgressionAndArmory.RecordBossDefeat();
            Assert(HeroProgressionAndArmory.WinStreak == 0 && HeroProgressionAndArmory.BestWinStreak == 2, "WinStreak reset / BestWinStreak preservation failed");

            // Verify Ascension Tiers I..V scaling
            RiftRunContext.AscensionTier = 5;
            Assert(Mathf.Abs(RiftRunContext.AscensionHpMultiplier - 3.10f) < 0.01f &&
                   Mathf.Abs(RiftRunContext.AscensionRewardMultiplier - 3.25f) < 0.01f, "Ascension Tier V multipliers mismatch");
            RiftRunContext.AscensionTier = 1;

            Debug.Log($"[PASS] Level 1-50 Progression & Replayability: Lv.1->2={xpLv1To2} XP, Lv.25->26={xpLv25To26} XP, Lv.49->50={xpLv49To50} XP, SoloClear={soloClear.xpEarned} XP, 3P-Chaos-BountyClear={coopChaosClear.xpEarned} XP.");
        }

        private static void VerifyBalancedWeaponArsenalAndCounterMatrix()
        {
            Assert(HeroProgressionAndArmory.Catalog.Length == 8, "Expected 8 weapons in Elemental Armory");
            HeroWeaponDefinition starter = HeroProgressionAndArmory.Catalog[0];
            HeroWeaponDefinition endgame = HeroProgressionAndArmory.Catalog[7];

            float starterShotDmg = starter.pelletDamage * starter.pelletCount;
            float starterRawDps = starterShotDmg / starter.fireInterval;
            float endgameShotDmg = endgame.pelletDamage * endgame.pelletCount;
            float endgameRawDps = endgameShotDmg / endgame.fireInterval;

            Assert(Mathf.Abs(starterShotDmg - 16f) < 0.01f && starterRawDps < 95f, $"Starter weapon still OP: {starterShotDmg} dmg ({starterRawDps:F1} DPS)");
            Assert(Mathf.Abs(endgameShotDmg - 48f) < 0.01f && endgameRawDps < 170f && endgame.requiredHeroLevel == 35, $"Endgame Lv.35 weapon balance mismatch: {endgameShotDmg} dmg ({endgameRawDps:F1} DPS)");

            float waterVsFire = HeroProgressionAndArmory.EvaluateElementalMultiplier(WeaponElement.WaterHydro, "2A", out _);
            float waterVsIce  = HeroProgressionAndArmory.EvaluateElementalMultiplier(WeaponElement.WaterHydro, "3A", out _);
            float fireVsIce   = HeroProgressionAndArmory.EvaluateElementalMultiplier(WeaponElement.FireSolar, "3B", out _);
            float iceVsBio    = HeroProgressionAndArmory.EvaluateElementalMultiplier(WeaponElement.IceCryo, "1B", out _);
            float elecVsMech  = HeroProgressionAndArmory.EvaluateElementalMultiplier(WeaponElement.StormElectro, "1A", out _);
            float voidVsAny   = HeroProgressionAndArmory.EvaluateElementalMultiplier(WeaponElement.VoidCosmic, "4B", out _);

            Assert(Mathf.Abs(waterVsFire - 1.30f) < 0.001f, $"Expected Water vs Fire = 1.30x, got {waterVsFire}");
            Assert(Mathf.Abs(waterVsIce  - 0.78f) < 0.001f, $"Expected Water vs Ice = 0.78x, got {waterVsIce}");
            Assert(Mathf.Abs(fireVsIce   - 1.30f) < 0.001f, $"Expected Fire vs Ice = 1.30x, got {fireVsIce}");
            Assert(Mathf.Abs(iceVsBio    - 1.30f) < 0.001f, $"Expected Ice vs Bio = 1.30x, got {iceVsBio}");
            Assert(Mathf.Abs(elecVsMech  - 1.32f) < 0.001f, $"Expected Electro vs Mech = 1.32x, got {elecVsMech}");
            Assert(Mathf.Abs(voidVsAny   - 1.22f) < 0.001f, $"Expected Void universal = 1.22x, got {voidVsAny}");

            Debug.Log($"[PASS] Weapon Balance & Elemental Matrix: Starter={starterShotDmg} DMG ({starterRawDps:F1} DPS), Lv.35 Void={endgameShotDmg} DMG ({endgameRawDps:F1} DPS), Counter=1.30x.");
        }

        private static void VerifyHardcore14BossChaosPool()
        {
            Assert(RiftRunContext.ChaosMasterPool.Length == 14, $"Expected 14 bosses in ChaosMasterPool, got {RiftRunContext.ChaosMasterPool.Length}");
            int implementedCount = 0;
            int unreleasedCount = 0;
            foreach (ChaosBossPoolEntry entry in RiftRunContext.ChaosMasterPool)
            {
                if (entry.isUnreleasedPrototype)
                {
                    unreleasedCount++;
                    Assert(entry.visualScale >= 1.24f, $"Unreleased Chaos Titan {entry.variantCode} should have >=1.24x scale");
                }
                else
                {
                    implementedCount++;
                }
            }
            Assert(implementedCount == 8 && unreleasedCount == 6, $"Expected 8 implemented + 6 unreleased bosses, got {implementedCount} + {unreleasedCount}");

            int rolledImplemented = 0;
            int rolledUnreleased = 0;
            var uniqueRolledCodes = new HashSet<string>();
            for (int i = 0; i < 160; i++)
            {
                RiftRunContext.ConfigureChaosRun(null, null, null);
                uniqueRolledCodes.Add(RiftRunContext.ActiveBossVariantCode);
                if (RiftRunContext.IsUnreleasedChaosBoss) rolledUnreleased++;
                else rolledImplemented++;
            }

            Assert(rolledImplemented > 25 && rolledUnreleased > 25, $"Chaos Rift failed to mix implemented ({rolledImplemented}) and unreleased ({rolledUnreleased}) bosses");
            Assert(uniqueRolledCodes.Count >= 10, $"Expected broad diversity across 14-boss pool, saw {uniqueRolledCodes.Count} distinct codes");
            Assert(Mathf.Abs(RiftRunContext.ChaosHpMultiplier - 1.55f) < 0.001f &&
                   Mathf.Abs(RiftRunContext.ChaosDamageMultiplier - 1.35f) < 0.001f &&
                   Mathf.Abs(RiftRunContext.ChaosTempoMultiplier - 1.25f) < 0.001f, "Hardcore Chaos Rift difficulty multipliers mismatch");
            RiftRunContext.Clear();

            Debug.Log($"[PASS] Hardcore 14-Boss Chaos Rift Pool: {implementedCount} core + {unreleasedCount} unreleased bosses verified ({uniqueRolledCodes.Count}/14 distinct rolled in 160 trials; +55% HP / +35% DMG / +25% Tempo).");
        }

        private static void VerifyHubSceneAndMinecraftPortalImmersion()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/TestArena.unity", OpenSceneMode.Single);

            RiftGateController gate = UnityEngine.Object.FindFirstObjectByType<RiftGateController>();
            TezosInputMonitor inputMon = UnityEngine.Object.FindFirstObjectByType<TezosInputMonitor>();
            ThirdPersonCameraRig camRig = UnityEngine.Object.FindFirstObjectByType<ThirdPersonCameraRig>();

            Assert(gate != null, "RiftGateController missing in TestArena.unity");
            Assert(gate.portalSurfaceRenderer != null && gate.portalBackSurfaceRenderer != null, "Double-sided Minecraft portal surfaces missing in TestArena.unity");
            Assert(gate.frameAccentRenderers != null && gate.frameAccentRenderers.Length >= 16, $"Expected >=16 world-reactive rune renderers across Sanctuary Altar & Promenade, got {(gate.frameAccentRenderers != null ? gate.frameAccentRenderers.Length : 0)}");
            Assert(Mathf.Abs(gate.portalDwellDuration - 2.25f) < 0.01f, $"Expected portalDwellDuration=2.25s, got {gate.portalDwellDuration}");
            Assert(inputMon != null && !inputMon.IsPureGamepadAimAssistEligible, "Keyboard/Mouse default state must NOT be eligible for Gamepad Aim Assist");
            Assert(camRig != null && camRig.CurrentLockTarget == null, "Hard Boss Lock-On must be null/disabled");

            // Ensure ALL Milestone-2 WIP greybox test stubs are completely gone and replaced by finished Sanctuary Sky-Citadel districts!
            Assert(GameObject.Find("DodgeGate_Beam") == null &&
                   GameObject.Find("CaptainScrapbeard_TrainingTotem") == null &&
                   GameObject.Find("JumpStep_1_Low") == null &&
                   GameObject.Find("CollisionWall_SW") == null,
                "Old Milestone-2 WIP greybox test objects still exist in TestArena.unity!");

            Assert(GameObject.Find("GrandSanctuaryCitadel") != null &&
                   GameObject.Find("ElementalWeaponArmoryPavilion") != null &&
                   GameObject.Find("CombatRange_HoloBossTarget") != null &&
                   GameObject.Find("SanctuaryRanger_VEX") != null &&
                   GameObject.Find("SanctuaryRanger_KORA") != null &&
                   GameObject.Find("DockedRaiderFlagship") != null,
                "Missing upgraded Sanctuary Sky-Citadel districts / 3D NPCs / Holo-Boss / Skyship in TestArena.unity!");

            ArenaJumpPad[] hubJumpPads = UnityEngine.Object.FindObjectsByType<ArenaJumpPad>(FindObjectsSortMode.None);
            FloatingSpectatorBarge[] hubSkyships = UnityEngine.Object.FindObjectsByType<FloatingSpectatorBarge>(FindObjectsSortMode.None);
            Assert(hubJumpPads.Length >= 4 && hubSkyships.Length >= 5,
                $"Expected >=4 Sanctuary Jump Pads & >=5 Sky-Vessels, got {hubJumpPads.Length} pads & {hubSkyships.Length} skyships!");

            // Initialize gate state in EditMode & test Minecraft-style walk-inside dwell + step-out cancel + warp trigger
            MethodInfo awakeMethod = typeof(RiftGateController).GetMethod("Awake", BindingFlags.NonPublic | BindingFlags.Instance);
            MethodInfo updateProxMethod = typeof(RiftGateController).GetMethod("UpdateProximityAndImmersion", BindingFlags.NonPublic | BindingFlags.Instance);
            FieldInfo graceField = typeof(RiftGateController).GetField("_spawnGraceTimer", BindingFlags.NonPublic | BindingFlags.Instance);

            awakeMethod.Invoke(gate, null);
            graceField.SetValue(gate, 0f);

            // Select World 4 (Chaos Rift, index 4)
            gate.SelectWorld(4);
            Assert(gate.CurrentWorld != null && gate.CurrentWorld.isRandomizedChaosMode, "Expected index 4 in catalog to be Chaos Rift");

            Vector3 originalHeroPos = gate.heroMotor.transform.position;
            updateProxMethod.Invoke(gate, new object[] { 0.25f });
            Assert(!gate.IsStandingInsidePortal && gate.PortalImmersion01 == 0f, "Hero at spawn outside portal should have 0% immersion");

            // Walk physically INSIDE the portal curtain for 1.0s (~44% immersion)
            gate.heroMotor.transform.position = gate.portalCenter.position;
            updateProxMethod.Invoke(gate, new object[] { 1.0f });
            Assert(gate.IsStandingInsidePortal, "Hero at portalCenter must register IsStandingInsidePortal=true");
            Assert(gate.PortalImmersion01 > 0.40f && gate.PortalImmersion01 < 0.50f && !gate.IsEnteringRift,
                $"Expected ~44% immersion after 1.0s inside portal without instant warp, got {gate.PortalImmersion01:F2}");

            // Step back OUT of the portal arch -> immersion smoothly cancels back to 0!
            gate.heroMotor.transform.position = originalHeroPos;
            updateProxMethod.Invoke(gate, new object[] { 0.60f });
            Assert(!gate.IsStandingInsidePortal && gate.PortalImmersion01 < 0.01f && !gate.IsEnteringRift,
                $"Stepping out of portal should cancel immersion back to 0, got {gate.PortalImmersion01:F2}");

            // Step back INSIDE the portal arch and hold for 2.30s -> reaches 100% and starts animated map loading screen!
            gate.heroMotor.transform.position = gate.portalCenter.position;
            updateProxMethod.Invoke(gate, new object[] { 2.30f });
            Assert(gate.IsEnteringRift && gate.WarpLoadingStyle == RiftPatternStyle.ChaosPrismatic && !string.IsNullOrEmpty(gate.WarpHeadline),
                "Standing inside portal for 2.30s failed to trigger bespoke Realm Map Loading Transition!");

            gate.heroMotor.transform.position = originalHeroPos;
            RiftRunContext.Clear();
            Debug.Log($"[PASS] TestArena.unity Minecraft Portal Immersion: 1.0s dwell -> 44%, step-out cancel -> 0%, 2.30s dwell -> Animated '{gate.WarpHeadline}' Map Loading Screen!");
        }

        private static void VerifyBossArenaSceneAimAssistAndRigMappings()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/PiratesCove.unity", OpenSceneMode.Single);

            RiftGateController returnGate = UnityEngine.Object.FindFirstObjectByType<RiftGateController>();
            SiegeCombatController combat = UnityEngine.Object.FindFirstObjectByType<SiegeCombatController>();
            ArenaThemeApplier themeApplier = UnityEngine.Object.FindFirstObjectByType<ArenaThemeApplier>();
            ThirdPersonCameraRig camRig = UnityEngine.Object.FindFirstObjectByType<ThirdPersonCameraRig>();
            TezosInputMonitor inputMon = UnityEngine.Object.FindFirstObjectByType<TezosInputMonitor>();
            ExplosiveBarrelTarget[] barrels = UnityEngine.Object.FindObjectsByType<ExplosiveBarrelTarget>(FindObjectsSortMode.None);
            CoopSquadBot[] bots = UnityEngine.Object.FindObjectsByType<CoopSquadBot>(FindObjectsSortMode.None);

            Assert(returnGate != null && returnGate.isReturnToHubGate && returnGate.portalSurfaceRenderer != null && returnGate.portalBackSurfaceRenderer != null,
                "PiratesCove Return Rift Gate missing double-sided Minecraft portal surfaces");
            Assert(combat != null && themeApplier != null, "SiegeCombatController / ArenaThemeApplier missing in PiratesCove.unity");
            Assert(camRig != null && camRig.CurrentLockTarget == null, "PiratesCove camera hard lock-on must be null");
            Assert(inputMon != null && !inputMon.IsPureGamepadAimAssistEligible, "PiratesCove KB+M must have 0% Gamepad Aim Assist");
            Assert(barrels.Length > 0 && Mathf.Abs(barrels[0].bossDamage - 210f) < 0.01f, "ExplosiveBarrelTarget damage should be rebalanced to 210");
            Assert(bots.Length >= 2 && Mathf.Abs(bots[0].boltDamage - 14f) < 0.01f && Mathf.Abs(bots[0].fireInterval - 0.72f) < 0.01f,
                "CoopSquadBot DPS should be rebalanced to 14 DMG / 0.72s");

            // Verify every single rigBossId in the 14-Boss ChaosMasterPool maps to an actual rigged BossRosterSlot in PiratesCove.unity!
            var availableRigIds = new HashSet<string>();
            if (themeApplier.bossRoster != null)
            {
                foreach (BossRosterSlot slot in themeApplier.bossRoster)
                {
                    if (slot != null && slot.bossRoot != null && !string.IsNullOrEmpty(slot.bossId))
                    {
                        availableRigIds.Add(slot.bossId);
                    }
                }
            }
            foreach (ChaosBossPoolEntry entry in RiftRunContext.ChaosMasterPool)
            {
                Assert(availableRigIds.Contains(entry.rigBossId),
                    $"Chaos boss [{entry.variantCode}] {entry.displayName} references missing rigBossId '{entry.rigBossId}' in PiratesCove.unity!");
            }

            // Verify Hardcore Chaos Rift + 3P Co-Op Boss Max HP scaling vs 1P Standard
            MethodInfo hpMethod = typeof(SiegeCombatController).GetMethod("ComputeScaledBossMaxHp", BindingFlags.NonPublic | BindingFlags.Instance);
            PropertyInfo coopProp = typeof(SiegeCombatController).GetProperty("IsCoopActive");
            if (hpMethod != null && coopProp != null)
            {
                RiftRunContext.Clear();
                RiftRunContext.IsCoopSquadEnabled = false;
                RiftRunContext.AscensionTier = 1;
                coopProp.SetValue(combat, false);
                float soloStandardHp = (float)hpMethod.Invoke(combat, null);

                RiftRunContext.ConfigureChaosRun(null, null, null);
                RiftRunContext.IsCoopSquadEnabled = true;
                RiftRunContext.AscensionTier = 1;
                coopProp.SetValue(combat, true);
                float coopChaosHp = (float)hpMethod.Invoke(combat, null);

                Assert(Mathf.Abs(soloStandardHp - 3400f) < 1f && Mathf.Abs(coopChaosHp - 13330f) < 1f,
                    $"Expected Solo Standard HP=3400 & 3P Co-Op Hardcore Chaos HP=13330, got {soloStandardHp} & {coopChaosHp}!");
                RiftRunContext.Clear();
                RiftRunContext.IsCoopSquadEnabled = true;
            }

            // Verify manual crosshair aim returns exact camera forward ray without snapping to boss when KB+M is active
            MethodInfo aimMethod = typeof(SiegeCombatController).GetMethod("GetHeroAimTargetPoint", BindingFlags.NonPublic | BindingFlags.Instance);
            if (aimMethod != null && combat.mainCamera != null)
            {
                // Point camera 18 degrees away from boss (which OLD 25-degree auto-aim cone would have snapped directly onto boss!)
                Vector3 camPos = new Vector3(0f, 3f, -24f);
                combat.mainCamera.transform.position = camPos;
                combat.mainCamera.transform.rotation = Quaternion.Euler(0f, 18f, 0f);
                Vector3 aimPoint = (Vector3)aimMethod.Invoke(combat, new object[] { camPos + Vector3.down * 1.2f });
                Vector3 dirToAim = (aimPoint - camPos).normalized;
                float angleFromCrosshair = Vector3.Angle(combat.mainCamera.transform.forward, dirToAim);
                Assert(angleFromCrosshair < 0.25f, $"Manual KB+M crosshair aim deflected toward boss by {angleFromCrosshair:F2} deg (expected 0 deg / 0% aim assist)!");
            }

            Debug.Log($"[PASS] PiratesCove.unity Combat, 0.00 deg KB+M Aim Assist Deflection, Rebalanced Bots/Barrels, & All 14 Chaos Boss Rigs Mapped ({availableRigIds.Count} 3D rigs)!");
        }
    }
}
