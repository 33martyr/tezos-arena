using UnityEngine;

namespace TezosArena.Core
{
    public enum WeaponElement
    {
        KineticPlasma = 0, // Balanced starter plasma (1.0x vs all)
        WaterHydro    = 1, // Counteracts Fire/Magma bosses (2A, 2B, 2C, X1) -> 1.30x!
        FireSolar     = 2, // Counteracts Ice/Glacial bosses (3A, 3B, 3C) -> 1.30x + Burn DoT!
        IceCryo       = 3, // Counteracts Bio/Alien bosses (1B, 4B, X2) -> 1.30x + Boss Chill Slow!
        StormElectro  = 4, // Counteracts Mech/Construct bosses (1A, 4A, 1C, 4C) -> 1.32x!
        VoidCosmic    = 5  // Endgame Antimatter Cannon (1.22x across all bosses, never resisted!)
    }

    public sealed class HeroWeaponDefinition
    {
        public int index;
        public string weaponId;
        public string displayName;
        public WeaponElement element;
        public string elementBadge;
        public string skillsetSummary;
        public string counterSummary;
        public int shardCost;
        public int requiredHeroLevel;
        public float pelletDamage;
        public int pelletCount;
        public float spreadDegrees;
        public float fireInterval;
        public float projectileSpeed;
        public float projectileRadius;
        public float novaDamage;
        public bool appliesBurnDot;
        public bool appliesCryoChill;
        public bool splashOnEveryShot;
        public Color primaryColor;
        public Color hdrEmission;
    }

    public struct RaidBountyContract
    {
        public int contractType; // 0=CoopWin, 1=CoopMvp, 2=FireBoss, 3=IceBoss, 4=BioBoss, 5=MechBoss, 6=ChaosClear, 7=SRank, 8=Streak2
        public string title;
        public int bonusXp;
        public int bonusShards;
    }

    public struct BossVictoryRewardSummary
    {
        public int xpEarned;
        public int shardsEarned;
        public int bountyBonusXp;
        public int bountyBonusShards;
        public int bountiesCompleted;
        public int previousLevel;
        public int newLevel;
        public bool leveledUp;
        public string combatGrade;
        public int activeWinStreak;
        public bool isNewBestTime;
        public bool isCoopMvp;
    }

    /// <summary>
    /// Persistent Level 1 -> Level 50 Hero RPG Progression, Balanced 8-Weapon Elemental Counter Shop
    /// (with Mk-I..Mk-V Weapon Upgrade Forge), Co-Op Replayability Systems (Win Streaks, 3 Rotating Raid
    /// Bounties, Ascension Tier unlocks, Co-Op MVP & Revive bonuses, Boss Mastery S/A/B/C Compendium,
    /// and Raider Prestige Titles). Zero MonoBehaviours.
    /// </summary>
    public static class HeroProgressionAndArmory
    {
        public const int MaxHeroLevel = 50;
        public const int MaxWeaponUpgradeRank = 5;

        private const string PrefInitialized   = "TezosArena_Prog_Init_v2";
        private const string PrefHeroLevel     = "TezosArena_Hero_Level_v2";
        private const string PrefHeroXp        = "TezosArena_Hero_Xp_v2";
        private const string PrefHeroShards    = "TezosArena_Hero_Shards_v2";
        private const string PrefBossClears    = "TezosArena_Hero_BossClears_v2";
        private const string PrefWinStreak     = "TezosArena_Hero_WinStreak_v2";
        private const string PrefBestStreak    = "TezosArena_Hero_BestStreak_v2";
        private const string PrefCoopRevives   = "TezosArena_Hero_CoopRevives_v2";
        private const string PrefEquippedIdx   = "TezosArena_Armory_Equipped_v2";
        private const string PrefOwnedPrefix   = "TezosArena_Armory_Owned_v2_";
        private const string PrefRankPrefix    = "TezosArena_Armory_Rank_v2_";
        private const string PrefBountyPrefix  = "TezosArena_Bounty_Slot_v2_";
        private const string PrefBossKillsPref = "TezosArena_Mastery_Kills_";
        private const string PrefBossTimePref  = "TezosArena_Mastery_BestSec_";
        private const string PrefBossGradePref = "TezosArena_Mastery_Grade_";

        private static bool _loaded;
        private static int _heroLevel = 1;
        private static int _currentXp = 0;
        private static int _riftShards = 150;
        private static int _totalBossClears = 0;
        private static int _winStreak = 0;
        private static int _bestWinStreak = 0;
        private static int _totalCoopRevives = 0;
        private static int _equippedWeaponIndex = 0;
        private static readonly bool[] _ownedWeapons = new bool[8];
        private static readonly int[] _weaponUpgradeRanks = new int[8]; // 1..5 (Mk-I .. Mk-V)
        private static readonly RaidBountyContract[] _activeBounties = new RaidBountyContract[3];

        public static string LevelUpBannerText { get; private set; } = string.Empty;
        public static float LevelUpBannerTimer { get; set; }
        public static BossVictoryRewardSummary LastVictoryReward { get; private set; }

        // Balanced, Skill-Based 8-Weapon Arsenal spanning Hero Levels 1 -> 35 (No instant boss melts!)
        public static readonly HeroWeaponDefinition[] Catalog =
        {
            new HeroWeaponDefinition
            {
                index = 0,
                weaponId = "rift-blaster-mk1",
                displayName = "Rift-Blaster",
                element = WeaponElement.KineticPlasma,
                elementBadge = "KINETIC PLASMA",
                skillsetSummary = "Balanced dual-coil starter plasma carbine.",
                counterSummary = "1.00x neutral damage against all bosses.",
                shardCost = 0,
                requiredHeroLevel = 1,
                pelletDamage = 16f,
                pelletCount = 1,
                spreadDegrees = 0f,
                fireInterval = 0.180f,
                projectileSpeed = 64f,
                projectileRadius = 0.34f,
                novaDamage = 95f,
                primaryColor = new Color(0.16f, 0.95f, 1.00f),
                hdrEmission  = new Color(0.32f, 2.45f, 3.10f)
            },
            new HeroWeaponDefinition
            {
                index = 1,
                weaponId = "tidal-hydro-cannon",
                displayName = "Tidal Hydro-Cannon",
                element = WeaponElement.WaterHydro,
                elementBadge = "WATER / HYDRO",
                skillsetSummary = "Twin pressurized hydro-jet burst with dousing splash.",
                counterSummary = "1.30x EFFECTIVE vs Fire Bosses (Cinderfang, Hellhound, Vulcanos)!",
                shardCost = 420,
                requiredHeroLevel = 2,
                pelletDamage = 11f,
                pelletCount = 2, // 22 base DMG/shot
                spreadDegrees = 3.0f,
                fireInterval = 0.220f,
                projectileSpeed = 62f,
                projectileRadius = 0.40f,
                novaDamage = 115f,
                splashOnEveryShot = true,
                primaryColor = new Color(0.08f, 0.58f, 1.00f),
                hdrEmission  = new Color(0.15f, 1.45f, 3.35f)
            },
            new HeroWeaponDefinition
            {
                index = 2,
                weaponId = "solar-inferno-lance",
                displayName = "Solar Inferno Lance",
                element = WeaponElement.FireSolar,
                elementBadge = "FIRE / SOLAR",
                skillsetSummary = "Focused solar firebolts + steady Ignite Burn DoT (14 DPS).",
                counterSummary = "1.30x EFFECTIVE vs Ice Bosses (Cryo-Leviathan, Glacier Stalker, Borealis)!",
                shardCost = 680,
                requiredHeroLevel = 4,
                pelletDamage = 25f,
                pelletCount = 1,
                spreadDegrees = 0f,
                fireInterval = 0.240f,
                projectileSpeed = 66f,
                projectileRadius = 0.42f,
                novaDamage = 125f,
                appliesBurnDot = true,
                primaryColor = new Color(1.00f, 0.40f, 0.06f),
                hdrEmission  = new Color(3.35f, 1.10f, 0.12f)
            },
            new HeroWeaponDefinition
            {
                index = 3,
                weaponId = "cryo-frost-shattergun",
                displayName = "Cryo-Frost Shattergun",
                element = WeaponElement.IceCryo,
                elementBadge = "ICE / CRYO",
                skillsetSummary = "Close/mid-range 3-shard frost spread + Boss Chill (-15% speed).",
                counterSummary = "1.30x EFFECTIVE vs Bio/Alien Bosses (Arachno-Corsair & Xeno-Stalker)!",
                shardCost = 1050,
                requiredHeroLevel = 7,
                pelletDamage = 10f,
                pelletCount = 3, // 30 base DMG if all 3 shards hit!
                spreadDegrees = 8.8f,
                fireInterval = 0.275f,
                projectileSpeed = 60f,
                projectileRadius = 0.36f,
                novaDamage = 138f,
                appliesCryoChill = true,
                primaryColor = new Color(0.56f, 0.96f, 1.00f),
                hdrEmission  = new Color(0.85f, 2.65f, 3.30f)
            },
            new HeroWeaponDefinition
            {
                index = 4,
                weaponId = "volt-storm-railcaster",
                displayName = "Volt-Storm Railcaster",
                element = WeaponElement.StormElectro,
                elementBadge = "STORM / ELECTRO",
                skillsetSummary = "Precision 92 m/s EMP sniper railbeam — rewards pinpoint manual aim!",
                counterSummary = "1.32x EFFECTIVE vs Mech/Construct Bosses (Scrapbeard & Voidlord)!",
                shardCost = 1550,
                requiredHeroLevel = 12,
                pelletDamage = 36f,
                pelletCount = 1,
                spreadDegrees = 0f,
                fireInterval = 0.315f,
                projectileSpeed = 92f,
                projectileRadius = 0.36f,
                novaDamage = 152f,
                splashOnEveryShot = true,
                primaryColor = new Color(1.00f, 0.84f, 0.16f),
                hdrEmission  = new Color(3.25f, 2.35f, 0.25f)
            },
            new HeroWeaponDefinition
            {
                index = 5,
                weaponId = "abyssal-geyser-trident",
                displayName = "Abyssal Geyser Trident",
                element = WeaponElement.WaterHydro,
                elementBadge = "WATER / HYDRO",
                skillsetSummary = "Heavy 3-stream abyssal torrent cannon for Veteran Fire Raids.",
                counterSummary = "1.32x EFFECTIVE vs Fire & Chaos Magma Bosses!",
                shardCost = 2300,
                requiredHeroLevel = 18,
                pelletDamage = 13f,
                pelletCount = 3, // 39 base DMG
                spreadDegrees = 5.4f,
                fireInterval = 0.295f,
                projectileSpeed = 68f,
                projectileRadius = 0.40f,
                novaDamage = 168f,
                splashOnEveryShot = true,
                primaryColor = new Color(0.04f, 0.76f, 0.96f),
                hdrEmission  = new Color(0.12f, 2.05f, 3.40f)
            },
            new HeroWeaponDefinition
            {
                index = 6,
                weaponId = "glacial-tempest-repeater",
                displayName = "Glacial Tempest Repeater",
                element = WeaponElement.IceCryo,
                elementBadge = "ICE / CRYO",
                skillsetSummary = "High-ROF sub-zero rotary repeater with continuous Boss Chill.",
                counterSummary = "1.32x EFFECTIVE vs Bio/Alien Bosses!",
                shardCost = 3250,
                requiredHeroLevel = 26,
                pelletDamage = 21f,
                pelletCount = 1,
                spreadDegrees = 1.2f,
                fireInterval = 0.155f,
                projectileSpeed = 72f,
                projectileRadius = 0.34f,
                novaDamage = 185f,
                appliesCryoChill = true,
                primaryColor = new Color(0.68f, 0.98f, 1.00f),
                hdrEmission  = new Color(1.15f, 2.85f, 3.50f)
            },
            new HeroWeaponDefinition
            {
                index = 7,
                weaponId = "abyssal-void-annihilator",
                displayName = "Abyssal Void Annihilator",
                element = WeaponElement.VoidCosmic,
                elementBadge = "VOID / COSMIC",
                skillsetSummary = "Endgame twin-core antimatter cannon with burn + singularity splash!",
                counterSummary = "1.22x UNIVERSAL RESONANCE against ALL bosses (never resisted)!",
                shardCost = 4800,
                requiredHeroLevel = 35,
                pelletDamage = 24f,
                pelletCount = 2, // 48 base DMG
                spreadDegrees = 3.5f,
                fireInterval = 0.295f,
                projectileSpeed = 74f,
                projectileRadius = 0.46f,
                novaDamage = 210f,
                appliesBurnDot = true,
                splashOnEveryShot = true,
                primaryColor = new Color(0.78f, 0.24f, 1.00f),
                hdrEmission  = new Color(2.45f, 0.50f, 3.40f)
            }
        };

        public static void EnsureLoaded()
        {
            if (_loaded) return;
            _loaded = true;

            if (PlayerPrefs.GetInt(PrefInitialized, 0) == 0)
            {
                _heroLevel = 1;
                _currentXp = 0;
                _riftShards = 150;
                _totalBossClears = 0;
                _winStreak = 0;
                _bestWinStreak = 0;
                _totalCoopRevives = 0;
                _equippedWeaponIndex = 0;
                _ownedWeapons[0] = true;
                _weaponUpgradeRanks[0] = 1;
                for (int i = 1; i < Catalog.Length; i++)
                {
                    _ownedWeapons[i] = false;
                    _weaponUpgradeRanks[i] = 1;
                }
                _activeBounties[0] = BuildBountyByType(0);
                _activeBounties[1] = BuildBountyByType(2);
                _activeBounties[2] = BuildBountyByType(6);
                Save();
                return;
            }

            _heroLevel = Mathf.Clamp(PlayerPrefs.GetInt(PrefHeroLevel, 1), 1, MaxHeroLevel);
            _currentXp = Mathf.Max(0, PlayerPrefs.GetInt(PrefHeroXp, 0));
            _riftShards = Mathf.Max(0, PlayerPrefs.GetInt(PrefHeroShards, 150));
            _totalBossClears = Mathf.Max(0, PlayerPrefs.GetInt(PrefBossClears, 0));
            _winStreak = Mathf.Max(0, PlayerPrefs.GetInt(PrefWinStreak, 0));
            _bestWinStreak = Mathf.Max(_winStreak, PlayerPrefs.GetInt(PrefBestStreak, 0));
            _totalCoopRevives = Mathf.Max(0, PlayerPrefs.GetInt(PrefCoopRevives, 0));

            _ownedWeapons[0] = true;
            _weaponUpgradeRanks[0] = Mathf.Clamp(PlayerPrefs.GetInt(PrefRankPrefix + Catalog[0].weaponId, 1), 1, MaxWeaponUpgradeRank);
            for (int i = 1; i < Catalog.Length; i++)
            {
                _ownedWeapons[i] = PlayerPrefs.GetInt(PrefOwnedPrefix + Catalog[i].weaponId, 0) == 1;
                _weaponUpgradeRanks[i] = Mathf.Clamp(PlayerPrefs.GetInt(PrefRankPrefix + Catalog[i].weaponId, 1), 1, MaxWeaponUpgradeRank);
            }
            int eq = Mathf.Clamp(PlayerPrefs.GetInt(PrefEquippedIdx, 0), 0, Catalog.Length - 1);
            _equippedWeaponIndex = _ownedWeapons[eq] ? eq : 0;

            _activeBounties[0] = BuildBountyByType(PlayerPrefs.GetInt(PrefBountyPrefix + "0", 0));
            _activeBounties[1] = BuildBountyByType(PlayerPrefs.GetInt(PrefBountyPrefix + "1", 2));
            _activeBounties[2] = BuildBountyByType(PlayerPrefs.GetInt(PrefBountyPrefix + "2", 6));
        }

        private static void Save()
        {
            PlayerPrefs.SetInt(PrefInitialized, 1);
            PlayerPrefs.SetInt(PrefHeroLevel, _heroLevel);
            PlayerPrefs.SetInt(PrefHeroXp, _currentXp);
            PlayerPrefs.SetInt(PrefHeroShards, _riftShards);
            PlayerPrefs.SetInt(PrefBossClears, _totalBossClears);
            PlayerPrefs.SetInt(PrefWinStreak, _winStreak);
            PlayerPrefs.SetInt(PrefBestStreak, _bestWinStreak);
            PlayerPrefs.SetInt(PrefCoopRevives, _totalCoopRevives);
            PlayerPrefs.SetInt(PrefEquippedIdx, _equippedWeaponIndex);
            for (int i = 0; i < Catalog.Length; i++)
            {
                PlayerPrefs.SetInt(PrefOwnedPrefix + Catalog[i].weaponId, _ownedWeapons[i] ? 1 : 0);
                PlayerPrefs.SetInt(PrefRankPrefix + Catalog[i].weaponId, _weaponUpgradeRanks[i]);
            }
            for (int b = 0; b < 3; b++)
            {
                PlayerPrefs.SetInt(PrefBountyPrefix + b, _activeBounties[b].contractType);
            }
            PlayerPrefs.Save();
        }

        public static int HeroLevel { get { EnsureLoaded(); return _heroLevel; } }
        public static int CurrentXp { get { EnsureLoaded(); return _currentXp; } }
        public static int RiftShards { get { EnsureLoaded(); return _riftShards; } }
        public static int TotalBossClears { get { EnsureLoaded(); return _totalBossClears; } }
        public static int WinStreak { get { EnsureLoaded(); return _winStreak; } }
        public static int BestWinStreak { get { EnsureLoaded(); return _bestWinStreak; } }
        public static int TotalCoopRevives { get { EnsureLoaded(); return _totalCoopRevives; } }
        public static int EquippedWeaponIndex { get { EnsureLoaded(); return _equippedWeaponIndex; } }
        public static HeroWeaponDefinition EquippedWeapon { get { EnsureLoaded(); return Catalog[_equippedWeaponIndex]; } }
        public static RaidBountyContract GetBounty(int slot) { EnsureLoaded(); return _activeBounties[Mathf.Clamp(slot, 0, 2)]; }

        public static string HeroPrestigeTitle
        {
            get
            {
                int lvl = HeroLevel;
                if (lvl >= 50) return "Eternal Tezos Legend";
                if (lvl >= 40) return "Mythic Rift Archon";
                if (lvl >= 30) return "Chaos Overlord Slayer";
                if (lvl >= 20) return "Grand Raid Commander";
                if (lvl >= 12) return "Elemental Vanguard";
                if (lvl >= 5)  return "Seasoned Rift Raider";
                return "Rift Cadet";
            }
        }

        public static int MaxUnlockedAscensionTier
        {
            get
            {
                int lvl = HeroLevel;
                int clears = TotalBossClears;
                if (lvl >= 25 || clears >= 15) return 5;
                if (lvl >= 14 || clears >= 8)  return 4;
                if (lvl >= 6  || clears >= 3)  return 3;
                return 2; // Tier I & Tier II unlocked from the start so groups can raise difficulty right away!
            }
        }

        /// <summary>
        /// Long-term grindable XP curve from Level 1 up to Level 50:
        /// Lv.1->2 = 600 XP (~3-4 solo clears or 2-3 Co-Op/Chaos clears), scaling smoothly to Lv.49->50 = 27,456 XP.
        /// </summary>
        public static int GetXpRequiredForNextLevel(int level)
        {
            if (level >= MaxHeroLevel) return 0;
            int n = Mathf.Max(0, level - 1);
            return 600 + n * 240 + Mathf.RoundToInt(Mathf.Pow(n, 1.55f) * 38f);
        }

        public static int XpToNextLevel => HeroLevel >= MaxHeroLevel ? 1 : GetXpRequiredForNextLevel(HeroLevel);
        public static float XpProgress01 => HeroLevel >= MaxHeroLevel ? 1f : Mathf.Clamp01((float)CurrentXp / Mathf.Max(1, XpToNextLevel));

        // Balanced 50-Level Character Stat Growth (+3 HP, +2 Shield, +1.2% Mastery DMG per Level!)
        public static float ScaledMaxHp => 100f + (HeroLevel - 1) * 3f;
        public static float ScaledMaxShield => 50f + (HeroLevel - 1) * 2f;
        public static float LevelDamageMultiplier => 1.0f + (HeroLevel - 1) * 0.012f;

        public static int GetWeaponUpgradeRank(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= _weaponUpgradeRanks.Length) return 1;
            return Mathf.Clamp(_weaponUpgradeRanks[index], 1, MaxWeaponUpgradeRank);
        }

        public static string GetWeaponRankLabel(int index)
        {
            return GetWeaponUpgradeRank(index) switch
            {
                2 => "Mk-II", 3 => "Mk-III", 4 => "Mk-IV", 5 => "Mk-V", _ => "Mk-I"
            };
        }

        public static float GetWeaponUpgradeMultiplier(int index)
        {
            return 1.0f + (GetWeaponUpgradeRank(index) - 1) * 0.06f; // Up to +24% at Mk-V
        }

        public static int GetWeaponNextUpgradeCost(int index)
        {
            int rank = GetWeaponUpgradeRank(index);
            if (rank >= MaxWeaponUpgradeRank || index < 0 || index >= Catalog.Length) return 0;
            int baseCost = Mathf.Max(220, Catalog[index].shardCost / 2);
            return baseCost * rank;
        }

        public static bool TryUpgradeWeaponRank(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= Catalog.Length || !_ownedWeapons[index]) return false;
            int rank = _weaponUpgradeRanks[index];
            if (rank >= MaxWeaponUpgradeRank) return false;
            int cost = GetWeaponNextUpgradeCost(index);
            if (_riftShards < cost) return false;
            _riftShards -= cost;
            _weaponUpgradeRanks[index] = rank + 1;
            Save();
            return true;
        }

        public static bool IsWeaponOwned(int index)
        {
            EnsureLoaded();
            return index >= 0 && index < _ownedWeapons.Length && _ownedWeapons[index];
        }

        public static bool CanPurchaseWeapon(int index, out string failReason)
        {
            EnsureLoaded();
            if (index < 0 || index >= Catalog.Length) { failReason = "Invalid"; return false; }
            if (_ownedWeapons[index]) { failReason = "Owned"; return false; }
            HeroWeaponDefinition def = Catalog[index];
            if (_heroLevel < def.requiredHeroLevel)
            {
                failReason = $"Unlock LVL {def.requiredHeroLevel}";
                return false;
            }
            if (_riftShards < def.shardCost)
            {
                failReason = $"{def.shardCost} Shards";
                return false;
            }
            failReason = string.Empty;
            return true;
        }

        public static bool TryPurchaseAndEquipWeapon(int index)
        {
            if (!CanPurchaseWeapon(index, out _)) return false;
            HeroWeaponDefinition def = Catalog[index];
            _riftShards -= def.shardCost;
            _ownedWeapons[index] = true;
            _weaponUpgradeRanks[index] = 1;
            _equippedWeaponIndex = index;
            Save();
            return true;
        }

        public static bool EquipWeapon(int index)
        {
            EnsureLoaded();
            if (index < 0 || index >= Catalog.Length || !_ownedWeapons[index]) return false;
            _equippedWeaponIndex = index;
            Save();
            return true;
        }

        public static HeroWeaponDefinition CycleNextOwnedWeapon()
        {
            EnsureLoaded();
            for (int step = 1; step <= Catalog.Length; step++)
            {
                int candidate = (_equippedWeaponIndex + step) % Catalog.Length;
                if (_ownedWeapons[candidate])
                {
                    _equippedWeaponIndex = candidate;
                    Save();
                    return Catalog[candidate];
                }
            }
            return Catalog[_equippedWeaponIndex];
        }

        public static void AwardPhaseBreakBonus(int shards, int xp)
        {
            EnsureLoaded();
            _riftShards += Mathf.Max(0, shards);
            AddXpInternal(Mathf.Max(0, xp));
            Save();
        }

        public static void RecordCoopTeammateRevive()
        {
            EnsureLoaded();
            _totalCoopRevives++;
            _riftShards += 15;
            AddXpInternal(25);
            Save();
        }

        public static void RecordBossDefeat()
        {
            EnsureLoaded();
            if (_winStreak != 0)
            {
                _winStreak = 0;
                Save();
            }
        }

        public static int GetBossKillCount(string variantCode) =>
            PlayerPrefs.GetInt(PrefBossKillsPref + (variantCode ?? "1A").ToUpperInvariant(), 0);

        public static float GetBossBestTime(string variantCode) =>
            PlayerPrefs.GetFloat(PrefBossTimePref + (variantCode ?? "1A").ToUpperInvariant(), 0f);

        public static string GetBossBestGrade(string variantCode) =>
            PlayerPrefs.GetString(PrefBossGradePref + (variantCode ?? "1A").ToUpperInvariant(), "-");

        private static int GradeRank(string g) => g == "S" ? 4 : (g == "A" ? 3 : (g == "B" ? 2 : (g == "C" ? 1 : 0)));

        public static BossVictoryRewardSummary AwardBossVictory(
            bool isCoopRaid,
            bool isChaosRift,
            int ascensionTier,
            string bossVariantCode,
            string bossElementCode,
            float clearSeconds,
            float heroHpRatio,
            bool isCoopMvp,
            int revivesThisRun)
        {
            EnsureLoaded();
            int prevLvl = _heroLevel;
            _totalBossClears++;
            _winStreak++;
            if (_winStreak > _bestWinStreak) _bestWinStreak = _winStreak;

            // Combat Grade (S / A / B / C) for replay mastery!
            string grade;
            if (clearSeconds <= 65f && heroHpRatio >= 0.55f) grade = "S";
            else if (clearSeconds <= 105f && heroHpRatio >= 0.30f) grade = "A";
            else if (clearSeconds <= 165f) grade = "B";
            else grade = "C";

            string codeKey = (bossVariantCode ?? "1A").ToUpperInvariant();
            PlayerPrefs.SetInt(PrefBossKillsPref + codeKey, GetBossKillCount(codeKey) + 1);
            float prevBest = GetBossBestTime(codeKey);
            bool isNewRecord = prevBest <= 0.01f || clearSeconds < prevBest;
            if (isNewRecord) PlayerPrefs.SetFloat(PrefBossTimePref + codeKey, clearSeconds);
            if (GradeRank(grade) > GradeRank(GetBossBestGrade(codeKey)))
                PlayerPrefs.SetString(PrefBossGradePref + codeKey, grade);

            // Slower, rewarding 50-Level Grind XP Calculation + Co-Op / Chaos / Ascension / Streak Multipliers!
            float baseXp = 155f;
            float baseShards = 120f;
            if (grade == "S") { baseXp += 35f; baseShards += 30f; }
            else if (grade == "A") { baseXp += 18f; baseShards += 15f; }

            float coopMult = isCoopRaid ? 1.45f : 1.0f;         // +45% Co-Op Replay Synergy Bonus!
            float chaosMult = isChaosRift ? 1.75f : 1.0f;       // +75% Hardcore Chaos Rift Bonus!
            float tierMult = RiftRunContext.AscensionRewardMultiplier;
            float streakMult = 1.0f + Mathf.Min(0.50f, (_winStreak - 1) * 0.10f); // Up to +50% Hot-Streak Bonus!
            float mvpMult = (isCoopRaid && isCoopMvp) ? 1.12f : 1.0f;

            float totalMult = coopMult * chaosMult * tierMult * streakMult * mvpMult;
            int earnedXp = Mathf.RoundToInt(baseXp * totalMult) + revivesThisRun * 20;
            int earnedShards = Mathf.RoundToInt(baseShards * totalMult) + revivesThisRun * 15;

            // Evaluate & Rotate Active Raid Bounties!
            int bountyXp = 0;
            int bountyShards = 0;
            int bountiesDone = 0;
            for (int b = 0; b < 3; b++)
            {
                if (DoesRunCompleteBounty(_activeBounties[b].contractType, isCoopRaid, isCoopMvp, isChaosRift, bossElementCode, grade, _winStreak))
                {
                    bountiesDone++;
                    bountyXp += _activeBounties[b].bonusXp;
                    bountyShards += _activeBounties[b].bonusShards;
                    _activeBounties[b] = RollReplacementBounty(b, _activeBounties[b].contractType);
                }
            }

            int grandXp = earnedXp + bountyXp;
            int grandShards = earnedShards + bountyShards;

            _riftShards += grandShards;
            bool leveled = AddXpInternal(grandXp);
            Save();

            LastVictoryReward = new BossVictoryRewardSummary
            {
                xpEarned = grandXp,
                shardsEarned = grandShards,
                bountyBonusXp = bountyXp,
                bountyBonusShards = bountyShards,
                bountiesCompleted = bountiesDone,
                previousLevel = prevLvl,
                newLevel = _heroLevel,
                leveledUp = leveled,
                combatGrade = grade,
                activeWinStreak = _winStreak,
                isNewBestTime = isNewRecord,
                isCoopMvp = isCoopRaid && isCoopMvp
            };
            return LastVictoryReward;
        }

        private static RaidBountyContract BuildBountyByType(int t)
        {
            switch (t)
            {
                case 0: return new RaidBountyContract { contractType = 0, title = "CO-OP RAID: Defeat any Boss with a 3P Co-Op Squad", bonusXp = 175, bonusShards = 145 };
                case 1: return new RaidBountyContract { contractType = 1, title = "RAID MVP: Finish #1 Damage Dealer in 3P Co-Op Raid", bonusXp = 210, bonusShards = 170 };
                case 2: return new RaidBountyContract { contractType = 2, title = "INFERNAL HUNT: Slay a Fire Boss (2A / 2B / 2C)", bonusXp = 165, bonusShards = 135 };
                case 3: return new RaidBountyContract { contractType = 3, title = "GLACIAL HUNT: Slay a Frozen Boss (3A / 3B / 3C)", bonusXp = 165, bonusShards = 135 };
                case 4: return new RaidBountyContract { contractType = 4, title = "XENO HUNT: Slay a Bio/Alien Boss (1B / 4B / X2)", bonusXp = 170, bonusShards = 140 };
                case 5: return new RaidBountyContract { contractType = 5, title = "DREADNOUGHT HUNT: Slay a Mech/Void Boss (1A / 4A / 1C / 4C)", bonusXp = 170, bonusShards = 140 };
                case 6: return new RaidBountyContract { contractType = 6, title = "CHAOS CONQUEROR: Defeat a Hardcore Chaos Rift Boss", bonusXp = 260, bonusShards = 220 };
                case 7: return new RaidBountyContract { contractType = 7, title = "SPEED SLAYER: Earn an A or S-Rank Boss Clear", bonusXp = 195, bonusShards = 160 };
                default:return new RaidBountyContract { contractType = 8, title = "HOT STREAK: Reach a 2+ Consecutive Victory Streak", bonusXp = 200, bonusShards = 165 };
            }
        }

        private static bool DoesRunCompleteBounty(int t, bool isCoop, bool isMvp, bool isChaos, string elemCode, string grade, int streak)
        {
            string c = (elemCode ?? "1A").ToUpperInvariant();
            return t switch
            {
                0 => isCoop,
                1 => isCoop && isMvp,
                2 => c == "2A" || c == "2B",
                3 => c == "3A" || c == "3B",
                4 => c == "1B" || c == "4B",
                5 => c == "1A" || c == "4A",
                6 => isChaos,
                7 => grade == "S" || grade == "A",
                _ => streak >= 2
            };
        }

        private static RaidBountyContract RollReplacementBounty(int slot, int prevType)
        {
            if (slot == 0) return BuildBountyByType(prevType == 0 ? 1 : 0);
            if (slot == 1) return BuildBountyByType(2 + ((prevType - 1 + 4) % 4));
            int nextEndgame = prevType == 6 ? 7 : (prevType == 7 ? 8 : 6);
            return BuildBountyByType(nextEndgame);
        }

        private static bool AddXpInternal(int amount)
        {
            if (amount <= 0 || _heroLevel >= MaxHeroLevel) return false;
            _currentXp += amount;
            bool leveled = false;
            while (_heroLevel < MaxHeroLevel && _currentXp >= GetXpRequiredForNextLevel(_heroLevel))
            {
                _currentXp -= GetXpRequiredForNextLevel(_heroLevel);
                _heroLevel++;
                leveled = true;
            }
            if (_heroLevel >= MaxHeroLevel) _currentXp = 0;

            if (leveled)
            {
                LevelUpBannerText = $"LEVEL UP!  HERO LVL {_heroLevel}/{MaxHeroLevel} ({HeroPrestigeTitle})  +3 HP | +2 SHD | +1.2% DMG";
                LevelUpBannerTimer = 4.8f;
            }
            return leveled;
        }

        /// <summary>
        /// Balanced Tactical Counter-Elemental Matrix (+30% / 1.30x advantage — rewarding without melting bosses!):
        /// - WATER / HYDRO   (1.30x) -> Fire/Lava Bosses (2A, 2B, 2C, X1)
        /// - FIRE / SOLAR    (1.30x) -> Ice/Frost Bosses (3A, 3B, 3C)
        /// - ICE / CRYO      (1.30x) -> Bio/Alien Bosses (1B, 4B, X2)
        /// - STORM / ELECTRO (1.32x) -> Mech/Construct Bosses (1A, 4A, 1C, 4C)
        /// - VOID / COSMIC   (1.22x) -> Universal Endgame Resonance across all bosses!
        /// </summary>
        public static float EvaluateElementalMultiplier(WeaponElement weaponElem, string bossElementCode, out string relationTag)
        {
            string code = (bossElementCode ?? "1A").ToUpperInvariant();
            bool isFireBoss = code == "2A" || code == "2B";
            bool isIceBoss  = code == "3A" || code == "3B";
            bool isBioBoss  = code == "1B" || code == "4B";
            bool isMechBoss = code == "1A" || code == "4A";

            switch (weaponElem)
            {
                case WeaponElement.WaterHydro:
                    if (isFireBoss) { relationTag = "EFFECTIVE! (1.30x WATER > FIRE)"; return 1.30f; }
                    if (isIceBoss)  { relationTag = "RESISTED (0.78x vs ICE)"; return 0.78f; }
                    if (isMechBoss) { relationTag = "CONDUCTIVE (1.10x)"; return 1.10f; }
                    relationTag = ""; return 1.0f;

                case WeaponElement.FireSolar:
                    if (isIceBoss)  { relationTag = "EFFECTIVE! (1.30x FIRE > ICE)"; return 1.30f; }
                    if (isBioBoss)  { relationTag = "SCORCHING (1.12x vs BIO)"; return 1.12f; }
                    if (isFireBoss) { relationTag = "RESISTED (0.78x vs FIRE)"; return 0.78f; }
                    relationTag = ""; return 1.0f;

                case WeaponElement.IceCryo:
                    if (isBioBoss)  { relationTag = "EFFECTIVE! (1.30x ICE > BIO/ALIEN)"; return 1.30f; }
                    if (code == "4A") { relationTag = "BRITTLE (1.12x)"; return 1.12f; }
                    if (isIceBoss)  { relationTag = "RESISTED (0.78x vs ICE)"; return 0.78f; }
                    relationTag = ""; return 1.0f;

                case WeaponElement.StormElectro:
                    if (isMechBoss) { relationTag = "EFFECTIVE! (1.32x ELECTRO > MECH/VOID)"; return 1.32f; }
                    if (isBioBoss)  { relationTag = "SHOCKING (1.10x)"; return 1.10f; }
                    relationTag = ""; return 0.95f;

                case WeaponElement.VoidCosmic:
                    relationTag = "VOID RESONANCE (1.22x)";
                    return 1.22f;

                default:
                    relationTag = "";
                    return 1.0f;
            }
        }

        public static string GetBossWeaknessHint(string bossElementCode)
        {
            string code = (bossElementCode ?? "1A").ToUpperInvariant();
            if (code == "2A" || code == "2B") return "Weakness: WATER / HYDRO (1.30x)";
            if (code == "3A" || code == "3B") return "Weakness: FIRE / SOLAR (1.30x)";
            if (code == "1B" || code == "4B") return "Weakness: ICE / CRYO (1.30x)";
            return "Weakness: STORM / ELECTRO (1.32x)";
        }
    }
}
