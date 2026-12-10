using UnityEngine;

namespace TezosArena.Core
{
    public enum WeaponElement
    {
        KineticPlasma = 0, // Balanced starter plasma (1.0x vs all)
        WaterHydro    = 1, // Counteracts Fire/Magma bosses (2A Cinderfang, 2B Ember Hellhound) -> 1.65x!
        FireSolar     = 2, // Counteracts Ice/Glacial bosses (3A Cryo-Leviathan, 3B Glacier Stalker) -> 1.65x + Burn DoT!
        IceCryo       = 3, // Counteracts Bio/Alien bosses (1B Arachno-Corsair, 4B Xeno-Stalker) -> 1.65x + Boss Chill Slow!
        StormElectro  = 4, // Counteracts Mech/Construct bosses (1A Captain Scrapbeard, 4A Astral Voidlord) -> 1.70x!
        VoidCosmic    = 5  // Apex high-tier Antimatter Cannon (1.50x+ across bosses, never resisted!)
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

    public struct BossVictoryRewardSummary
    {
        public int xpEarned;
        public int shardsEarned;
        public int previousLevel;
        public int newLevel;
        public bool leveledUp;
    }

    /// <summary>
    /// Persistent Hero RPG Progression (starting at Level 1 with progressive Boss Clear XP)
    /// and Elemental Counter-Boss Weapon Shop & Armory (persisted via PlayerPrefs / WebGL IndexedDB).
    /// Zero MonoBehaviours — accessible cleanly across Core, Player, RiftGate, UI, and Editor assemblies.
    /// </summary>
    public static class HeroProgressionAndArmory
    {
        private const string PrefInitialized  = "TezosArena_Prog_Init_v1";
        private const string PrefHeroLevel    = "TezosArena_Hero_Level";
        private const string PrefHeroXp       = "TezosArena_Hero_Xp";
        private const string PrefHeroShards   = "TezosArena_Hero_Shards";
        private const string PrefBossClears   = "TezosArena_Hero_BossClears";
        private const string PrefEquippedIdx  = "TezosArena_Armory_Equipped";
        private const string PrefOwnedPrefix  = "TezosArena_Armory_Owned_";

        private static bool _loaded;
        private static int _heroLevel = 1;
        private static int _currentXp = 0;
        private static int _riftShards = 350; // Enough to buy your first elemental counter-weapon right away or save up!
        private static int _totalBossClears = 0;
        private static int _equippedWeaponIndex = 0;
        private static readonly bool[] _ownedWeapons = new bool[6];

        public static string LevelUpBannerText { get; private set; } = string.Empty;
        public static float LevelUpBannerTimer { get; set; }
        public static BossVictoryRewardSummary LastVictoryReward { get; private set; }

        public static readonly HeroWeaponDefinition[] Catalog =
        {
            new HeroWeaponDefinition
            {
                index = 0,
                weaponId = "rift-blaster-mk4",
                displayName = "Rift-Blaster Mk-IV",
                element = WeaponElement.KineticPlasma,
                elementBadge = "KINETIC PLASMA",
                skillsetSummary = "Rapid-fire dual-coil assault plasma rifle.",
                counterSummary = "Balanced 1.0x damage against all bosses.",
                shardCost = 0,
                requiredHeroLevel = 1,
                pelletDamage = 48f,
                pelletCount = 1,
                spreadDegrees = 0f,
                fireInterval = 0.155f,
                projectileSpeed = 64f,
                projectileRadius = 0.36f,
                novaDamage = 265f,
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
                skillsetSummary = "High-pressure twin hydro-jet pulse with splash douse.",
                counterSummary = "1.65x SUPER EFFECTIVE vs Fire Bosses (Cinderfang & Hellhound)!",
                shardCost = 300,
                requiredHeroLevel = 1,
                pelletDamage = 36f,
                pelletCount = 2, // 72 base DMG per trigger pull -> 119 DMG/shot vs Fire Bosses!
                spreadDegrees = 3.2f,
                fireInterval = 0.185f,
                projectileSpeed = 62f,
                projectileRadius = 0.44f,
                novaDamage = 345f,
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
                skillsetSummary = "Superheated solar firebolts + scorching Ignite Burn DoT!",
                counterSummary = "1.65x SUPER EFFECTIVE vs Ice Bosses (Cryo-Leviathan & Glacier Stalker)!",
                shardCost = 450,
                requiredHeroLevel = 1,
                pelletDamage = 82f,
                pelletCount = 1,
                spreadDegrees = 0f,
                fireInterval = 0.205f,
                projectileSpeed = 66f,
                projectileRadius = 0.46f,
                novaDamage = 395f,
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
                skillsetSummary = "3-shard razor frost blast that CHILLS & slows bosses (-18% speed)!",
                counterSummary = "1.65x SUPER EFFECTIVE vs Bio/Alien Bosses (Arachno-Corsair & Xeno-Stalker)!",
                shardCost = 600,
                requiredHeroLevel = 2,
                pelletDamage = 35f,
                pelletCount = 3, // 105 base DMG spread -> 173 DMG/shot vs Spider/Alien + Boss Chill!
                spreadDegrees = 9.5f,
                fireInterval = 0.245f,
                projectileSpeed = 60f,
                projectileRadius = 0.38f,
                novaDamage = 440f,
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
                skillsetSummary = "Hyper-velocity 92 m/s EMP railgun beam that overloads armor circuits!",
                counterSummary = "1.70x SUPER EFFECTIVE vs Mech/Construct Bosses (Scrapbeard & Voidlord)!",
                shardCost = 800,
                requiredHeroLevel = 2,
                pelletDamage = 114f,
                pelletCount = 1,
                spreadDegrees = 0f,
                fireInterval = 0.240f,
                projectileSpeed = 92f,
                projectileRadius = 0.40f,
                novaDamage = 485f,
                splashOnEveryShot = true,
                primaryColor = new Color(1.00f, 0.84f, 0.16f),
                hdrEmission  = new Color(3.25f, 2.35f, 0.25f)
            },
            new HeroWeaponDefinition
            {
                index = 5,
                weaponId = "abyssal-void-annihilator",
                displayName = "Abyssal Void Annihilator",
                element = WeaponElement.VoidCosmic,
                elementBadge = "VOID / COSMIC",
                skillsetSummary = "Apex twin-core antimatter cannon with explosive singularity blasts!",
                counterSummary = "1.55x RESONANT DAMAGE against ALL bosses (never resisted)!",
                shardCost = 1250,
                requiredHeroLevel = 3,
                pelletDamage = 76f,
                pelletCount = 2, // 152 base DMG + 1.55x universal resonance!
                spreadDegrees = 4.2f,
                fireInterval = 0.255f,
                projectileSpeed = 70f,
                projectileRadius = 0.50f,
                novaDamage = 590f,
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
                _riftShards = 350;
                _totalBossClears = 0;
                _equippedWeaponIndex = 0;
                _ownedWeapons[0] = true;
                for (int i = 1; i < _ownedWeapons.Length; i++) _ownedWeapons[i] = false;
                Save();
                return;
            }

            _heroLevel = Mathf.Max(1, PlayerPrefs.GetInt(PrefHeroLevel, 1));
            _currentXp = Mathf.Max(0, PlayerPrefs.GetInt(PrefHeroXp, 0));
            _riftShards = Mathf.Max(0, PlayerPrefs.GetInt(PrefHeroShards, 350));
            _totalBossClears = Mathf.Max(0, PlayerPrefs.GetInt(PrefBossClears, 0));
            _ownedWeapons[0] = true;
            for (int i = 1; i < _ownedWeapons.Length; i++)
            {
                _ownedWeapons[i] = PlayerPrefs.GetInt(PrefOwnedPrefix + Catalog[i].weaponId, 0) == 1;
            }
            int eq = Mathf.Clamp(PlayerPrefs.GetInt(PrefEquippedIdx, 0), 0, Catalog.Length - 1);
            _equippedWeaponIndex = _ownedWeapons[eq] ? eq : 0;
        }

        private static void Save()
        {
            PlayerPrefs.SetInt(PrefInitialized, 1);
            PlayerPrefs.SetInt(PrefHeroLevel, _heroLevel);
            PlayerPrefs.SetInt(PrefHeroXp, _currentXp);
            PlayerPrefs.SetInt(PrefHeroShards, _riftShards);
            PlayerPrefs.SetInt(PrefBossClears, _totalBossClears);
            PlayerPrefs.SetInt(PrefEquippedIdx, _equippedWeaponIndex);
            for (int i = 0; i < _ownedWeapons.Length; i++)
            {
                PlayerPrefs.SetInt(PrefOwnedPrefix + Catalog[i].weaponId, _ownedWeapons[i] ? 1 : 0);
            }
            PlayerPrefs.Save();
        }

        public static int HeroLevel { get { EnsureLoaded(); return _heroLevel; } }
        public static int CurrentXp { get { EnsureLoaded(); return _currentXp; } }
        public static int RiftShards { get { EnsureLoaded(); return _riftShards; } }
        public static int TotalBossClears { get { EnsureLoaded(); return _totalBossClears; } }
        public static int EquippedWeaponIndex { get { EnsureLoaded(); return _equippedWeaponIndex; } }
        public static HeroWeaponDefinition EquippedWeapon { get { EnsureLoaded(); return Catalog[_equippedWeaponIndex]; } }

        public static int GetXpRequiredForNextLevel(int level)
        {
            return 250 + Mathf.Max(0, level - 1) * 175;
        }

        public static int XpToNextLevel => GetXpRequiredForNextLevel(HeroLevel);
        public static float XpProgress01 => Mathf.Clamp01((float)CurrentXp / Mathf.Max(1, XpToNextLevel));

        // Progressive Hero Stat Scaling as you level up from Level 1!
        public static float ScaledMaxHp => 100f + (HeroLevel - 1) * 14f;
        public static float ScaledMaxShield => 50f + (HeroLevel - 1) * 8f;
        public static float LevelDamageMultiplier => 1.0f + (HeroLevel - 1) * 0.07f;

        public static bool IsWeaponOwned(int index)
        {
            EnsureLoaded();
            return index >= 0 && index < _ownedWeapons.Length && _ownedWeapons[index];
        }

        public static bool CanPurchaseWeapon(int index, out string failReason)
        {
            EnsureLoaded();
            if (index < 0 || index >= Catalog.Length) { failReason = "Invalid weapon"; return false; }
            if (_ownedWeapons[index]) { failReason = "Already owned"; return false; }
            HeroWeaponDefinition def = Catalog[index];
            if (_heroLevel < def.requiredHeroLevel)
            {
                failReason = $"Requires Hero LVL {def.requiredHeroLevel}";
                return false;
            }
            if (_riftShards < def.shardCost)
            {
                failReason = $"Need {def.shardCost} Shards";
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

        public static BossVictoryRewardSummary AwardBossVictory(bool isCoopRaid, float clearSeconds, int bestCombo)
        {
            EnsureLoaded();
            int prevLvl = _heroLevel;
            int baseXp = isCoopRaid ? 480 : 300;
            int speedBonusXp = clearSeconds < 75f ? 65 : (clearSeconds < 120f ? 30 : 0);
            int comboBonusXp = Mathf.Min(75, bestCombo * 2);
            int totalXp = baseXp + speedBonusXp + comboBonusXp;

            int baseShards = isCoopRaid ? 550 : 360;
            int speedShards = clearSeconds < 75f ? 90 : 40;
            int totalShards = baseShards + speedShards;

            _totalBossClears++;
            _riftShards += totalShards;
            bool leveled = AddXpInternal(totalXp);
            Save();

            LastVictoryReward = new BossVictoryRewardSummary
            {
                xpEarned = totalXp,
                shardsEarned = totalShards,
                previousLevel = prevLvl,
                newLevel = _heroLevel,
                leveledUp = leveled
            };
            return LastVictoryReward;
        }

        private static bool AddXpInternal(int amount)
        {
            if (amount <= 0) return false;
            _currentXp += amount;
            bool leveled = false;
            while (_currentXp >= GetXpRequiredForNextLevel(_heroLevel))
            {
                _currentXp -= GetXpRequiredForNextLevel(_heroLevel);
                _heroLevel++;
                leveled = true;
            }
            if (leveled)
            {
                LevelUpBannerText = $"LEVEL UP!  HERO LEVEL {_heroLevel}  (+14 HP | +8 SHD | +7% DMG)";
                LevelUpBannerTimer = 4.5f;
            }
            return leveled;
        }

        /// <summary>
        /// Elemental Rock-Paper-Scissors Counter Matrix against all 8 World Bosses:
        /// - WATER / HYDRO  (1.65x) -> Fire/Lava Bosses (2A Cinderfang, 2B Ember Hellhound)
        /// - FIRE / SOLAR   (1.65x) -> Ice/Frost Bosses (3A Cryo-Leviathan, 3B Glacier Stalker)
        /// - ICE / CRYO     (1.65x) -> Bio/Alien Bosses (1B Arachno-Corsair, 4B Xeno-Stalker)
        /// - STORM / ELECTRO(1.70x) -> Mech/Construct Bosses (1A Captain Scrapbeard, 4A Astral Voidlord)
        /// - VOID / COSMIC  (1.55x) -> Universal Apex Resonance across all bosses!
        /// </summary>
        public static float EvaluateElementalMultiplier(WeaponElement weaponElem, string bossVariantCode, out string relationTag)
        {
            string code = (bossVariantCode ?? "1A").ToUpperInvariant();
            bool isFireBoss = code == "2A" || code == "2B";
            bool isIceBoss  = code == "3A" || code == "3B";
            bool isBioBoss  = code == "1B" || code == "4B";
            bool isMechBoss = code == "1A" || code == "4A";

            switch (weaponElem)
            {
                case WeaponElement.WaterHydro:
                    if (isFireBoss) { relationTag = "SUPER EFFECTIVE! (1.65x WATER > FIRE)"; return 1.65f; }
                    if (isIceBoss)  { relationTag = "RESISTED (0.78x vs ICE)"; return 0.78f; }
                    if (isMechBoss) { relationTag = "CONDUCTIVE (1.15x)"; return 1.15f; }
                    relationTag = ""; return 1.0f;

                case WeaponElement.FireSolar:
                    if (isIceBoss)  { relationTag = "SUPER EFFECTIVE! (1.65x FIRE > ICE)"; return 1.65f; }
                    if (isBioBoss)  { relationTag = "SCORCHING (1.25x vs BIO)"; return 1.25f; }
                    if (isFireBoss) { relationTag = "RESISTED (0.75x vs FIRE)"; return 0.75f; }
                    relationTag = ""; return 1.0f;

                case WeaponElement.IceCryo:
                    if (isBioBoss)  { relationTag = "SUPER EFFECTIVE! (1.65x ICE > BIO/ALIEN)"; return 1.65f; }
                    if (code == "4A") { relationTag = "CRYO-BRITTLE (1.25x)"; return 1.25f; }
                    if (isIceBoss)  { relationTag = "RESISTED (0.75x vs ICE)"; return 0.75f; }
                    relationTag = ""; return 1.0f;

                case WeaponElement.StormElectro:
                    if (isMechBoss) { relationTag = "SUPER EFFECTIVE! (1.70x ELECTRO > MECH/VOID)"; return 1.70f; }
                    if (isBioBoss)  { relationTag = "SHOCKING (1.15x)"; return 1.15f; }
                    if (isFireBoss) { relationTag = ""; return 1.0f; }
                    relationTag = ""; return 0.92f;

                case WeaponElement.VoidCosmic:
                    relationTag = "VOID RESONANCE! (1.55x APEX)";
                    return 1.55f;

                default:
                    relationTag = "";
                    return 1.0f;
            }
        }

        public static string GetBossWeaknessHint(string bossVariantCode)
        {
            string code = (bossVariantCode ?? "1A").ToUpperInvariant();
            if (code == "2A" || code == "2B") return "Weakness: WATER / HYDRO (1.65x)";
            if (code == "3A" || code == "3B") return "Weakness: FIRE / SOLAR (1.65x)";
            if (code == "1B" || code == "4B") return "Weakness: ICE / CRYO (1.65x)";
            return "Weakness: STORM / ELECTRO (1.70x)";
        }
    }
}
