using System.Collections.Generic;
using UnityEngine;

namespace TezosArena.Core
{
    public struct ChaosBossPoolEntry
    {
        public string variantCode;
        public string elementCode; // "1A","1B","2A","2B","3A","3B","4A","4B" for elemental weakness matching
        public string rigBossId;   // Underlying rigged 3D FBX slot in PiratesCove.unity
        public string displayName;
        public string subtitle;
        public bool isUnreleasedPrototype;
        public float visualScale;
        public Color tintColor;
    }

    /// <summary>
    /// Persists active Rift Gate destination, Ascension Threat Tier (I..V), alternating A/B boss selection,
    /// Hardcore Chaos Rift 14-Boss Master Pool (all 8 implemented World Bosses + 6 Unreleased/Future Raid Bosses!),
    /// realm sky/ocean/energy theme, and 3P Co-Op Squad toggle across scenes.
    /// </summary>
    public static class RiftRunContext
    {
        private const string BossCursorPrefPrefix = "TezosArena_BossCursor_";
        private static readonly Dictionary<string, int> WorldBossCursors = new Dictionary<string, int>();

        // Full 14-Boss Chaos Master Pool: 8 Core Implemented World Bosses + 6 Unreleased Expansion Raid Bosses!
        public static readonly ChaosBossPoolEntry[] ChaosMasterPool =
        {
            // 8 Core Implemented Bosses
            new ChaosBossPoolEntry { variantCode = "1A", elementCode = "1A", rigBossId = "pirate-scrapbeard",  displayName = "CAPTAIN SCRAPBEARD",    subtitle = "Dread Steampunk Pirate Captain",       isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },
            new ChaosBossPoolEntry { variantCode = "1B", elementCode = "1B", rigBossId = "pirate-spider",      displayName = "ARACHNO-CORSAIR",       subtitle = "Abyssal Jumping Spider Queen",         isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },
            new ChaosBossPoolEntry { variantCode = "2A", elementCode = "2A", rigBossId = "infernal-hound",     displayName = "CINDERFANG BEHEMOTH",   subtitle = "Infernal Magma Hound",                 isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },
            new ChaosBossPoolEntry { variantCode = "2B", elementCode = "2B", rigBossId = "infernal-emberhound", displayName = "EMBER HELLHOUND",       subtitle = "Horned Obsidian Demon Hound",          isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },
            new ChaosBossPoolEntry { variantCode = "3A", elementCode = "3A", rigBossId = "frozen-elemental",   displayName = "CRYO-LEVIATHAN",        subtitle = "Sub-Zero Glacial Elemental",           isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },
            new ChaosBossPoolEntry { variantCode = "3B", elementCode = "3B", rigBossId = "frozen-predator",    displayName = "GLACIER STALKER",       subtitle = "Four-Legged Apex Frost Predator",      isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },
            new ChaosBossPoolEntry { variantCode = "4A", elementCode = "4A", rigBossId = "alien-guardian",     displayName = "ASTRAL VOIDLORD",       subtitle = "Winged Void Guardian",                 isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },
            new ChaosBossPoolEntry { variantCode = "4B", elementCode = "4B", rigBossId = "alien-monster",      displayName = "XENO-STALKER",          subtitle = "Bioluminescent Alien Overlord",        isUnreleasedPrototype = false, visualScale = 1.05f, tintColor = Color.white },

            // 6 Unreleased / Future Expansion Raid Bosses (exclusive to Chaos Rift!)
            new ChaosBossPoolEntry { variantCode = "1C", elementCode = "1A", rigBossId = "pirate-scrapbeard",  displayName = "ADMIRAL KRAKEN-GEAR",   subtitle = "[UNRELEASED BOSS] Abyssal Kraken Mech-Lord",   isUnreleasedPrototype = true, visualScale = 1.24f, tintColor = new Color(0.18f, 1.35f, 0.95f) },
            new ChaosBossPoolEntry { variantCode = "2C", elementCode = "2A", rigBossId = "frozen-elemental",   displayName = "VULCANOS ASH-TITAN",    subtitle = "[UNRELEASED BOSS] Primordial Magma Colossus",  isUnreleasedPrototype = true, visualScale = 1.25f, tintColor = new Color(1.65f, 0.42f, 0.08f) },
            new ChaosBossPoolEntry { variantCode = "3C", elementCode = "3A", rigBossId = "pirate-spider",      displayName = "BOREALIS FROST-WEAVER", subtitle = "[UNRELEASED BOSS] Glacial Crystal Arachnid",   isUnreleasedPrototype = true, visualScale = 1.26f, tintColor = new Color(0.35f, 1.35f, 1.75f) },
            new ChaosBossPoolEntry { variantCode = "4C", elementCode = "4A", rigBossId = "alien-guardian",     displayName = "OMEGA CHRONO-ARCHON",   subtitle = "[UNRELEASED BOSS] Time-Warping Rift Sovereign",isUnreleasedPrototype = true, visualScale = 1.25f, tintColor = new Color(1.55f, 1.25f, 0.28f) },
            new ChaosBossPoolEntry { variantCode = "X1", elementCode = "2B", rigBossId = "infernal-emberhound", displayName = "CERBERUS SOLAR-FANG",   subtitle = "[UNRELEASED BOSS] White-Hot Starfire Beast",   isUnreleasedPrototype = true, visualScale = 1.28f, tintColor = new Color(1.75f, 0.85f, 0.22f) },
            new ChaosBossPoolEntry { variantCode = "X2", elementCode = "4B", rigBossId = "alien-monster",      displayName = "HIVEMIND XENO-EMPEROR", subtitle = "[UNRELEASED BOSS] Elder Crimson Bio-Tyrant",   isUnreleasedPrototype = true, visualScale = 1.26f, tintColor = new Color(1.55f, 0.22f, 0.85f) }
        };

        public static bool HasActiveRun { get; private set; }
        public static bool IsChaosRandomized { get; private set; }
        public static bool IsUnreleasedChaosBoss { get; private set; }
        public static bool IsCoopSquadEnabled { get; set; } = true;
        public static int AscensionTier { get; set; } = 1; // Tier 1 (Normal) .. Tier 5 (Apocalypse) for endless replayability!

        public static string AscensionTierName =>
            AscensionTier switch
            {
                2 => "TIER II: VETERAN",
                3 => "TIER III: NIGHTMARE",
                4 => "TIER IV: MYTHIC",
                5 => "TIER V: APOCALYPSE",
                _ => "TIER I: NORMAL"
            };

        public static float AscensionHpMultiplier =>
            AscensionTier switch { 2 => 1.35f, 3 => 1.80f, 4 => 2.35f, 5 => 3.10f, _ => 1.0f };

        public static float AscensionDamageMultiplier =>
            AscensionTier switch { 2 => 1.18f, 3 => 1.38f, 4 => 1.62f, 5 => 1.92f, _ => 1.0f };

        public static float AscensionRewardMultiplier =>
            AscensionTier switch { 2 => 1.40f, 3 => 1.85f, 4 => 2.45f, 5 => 3.25f, _ => 1.0f };

        // Hardcore Chaos Rift Multipliers (Chaos Rift is significantly harder than standard realms!)
        public static float ChaosHpMultiplier => IsChaosRandomized ? 1.55f : 1.0f;
        public static float ChaosDamageMultiplier => IsChaosRandomized ? 1.35f : 1.0f;
        public static float ChaosTempoMultiplier => IsChaosRandomized ? 1.25f : 1.0f;

        public static string ArenaDisplayName { get; private set; } = "PIRATE'S COVE BATTLEPLEX";
        public static string ThemeSourceName { get; private set; } = "PIRATE'S COVE";
        public static RiftPatternStyle ActiveThemeStyle { get; private set; } = RiftPatternStyle.OceanVortex;

        public static string ActiveBossId { get; private set; } = "pirate-scrapbeard";
        public static string ActiveBossVariantCode { get; private set; } = "1A";
        public static string ActiveBossElementCode { get; private set; } = "1A";
        public static bool ActiveBossUsesArachnidModel { get; private set; } = false;
        public static string BossDisplayName { get; private set; } = "CAPTAIN SCRAPBEARD";
        public static string BossSubtitle { get; private set; } = "Dread Steampunk Pirate Captain";
        public static float BossVisualScaleOverride { get; private set; } = 1.0f;
        public static bool HasBossTintOverride { get; private set; } = false;
        public static Color BossTintOverrideColor { get; private set; } = Color.white;
        public static string ChaosModifierLabel { get; private set; } = string.Empty;

        public static Color PrimaryEnergyColor { get; private set; } = new Color(0.14f, 0.92f, 1.00f, 1f);
        public static Color SecondaryAccentColor { get; private set; } = new Color(1.00f, 0.72f, 0.18f, 1f);
        public static Color SkyAtmosphereColor { get; private set; } = new Color(0.05f, 0.09f, 0.20f, 1f);
        public static Color SkyHorizonColor { get; private set; } = new Color(0.10f, 0.44f, 0.62f, 1f);
        public static Color AmbientTintColor { get; private set; } = new Color(0.24f, 0.44f, 0.60f, 1f);
        public static float GravityMultiplier { get; private set; } = 1.0f;

        private static int GetWorldCursor(RiftWorldDefinition world)
        {
            if (world == null || string.IsNullOrEmpty(world.worldId)) return 0;
            if (!WorldBossCursors.TryGetValue(world.worldId, out int idx))
            {
                idx = PlayerPrefs.GetInt(BossCursorPrefPrefix + world.worldId, 0);
                WorldBossCursors[world.worldId] = idx;
            }
            return idx;
        }

        private static void SetWorldCursor(RiftWorldDefinition world, int idx)
        {
            if (world == null || string.IsNullOrEmpty(world.worldId)) return;
            int count = (world.bossVariants != null && world.bossVariants.Count > 0) ? world.bossVariants.Count : 1;
            int wrapped = ((idx % count) + count) % count;
            WorldBossCursors[world.worldId] = wrapped;
            PlayerPrefs.SetInt(BossCursorPrefPrefix + world.worldId, wrapped);
            PlayerPrefs.Save();
        }

        public static BossVariantEntry PeekNextBossVariant(RiftWorldDefinition world)
        {
            if (world == null) return null;
            return world.GetVariantOrFallback(GetWorldCursor(world));
        }

        public static BossVariantEntry CycleNextBossVariant(RiftWorldDefinition world)
        {
            if (world == null) return null;
            int next = GetWorldCursor(world) + 1;
            SetWorldCursor(world, next);
            return world.GetVariantOrFallback(GetWorldCursor(world));
        }

        public static void CycleAscensionTier()
        {
            int maxUnlocked = HeroProgressionAndArmory.MaxUnlockedAscensionTier;
            AscensionTier = (AscensionTier % maxUnlocked) + 1;
        }

        public static void ConfigureStandardRun(RiftWorldDefinition world)
        {
            if (world == null) return;
            HasActiveRun = true;
            IsChaosRandomized = false;
            IsUnreleasedChaosBoss = false;
            BossVisualScaleOverride = 1.0f;
            HasBossTintOverride = false;
            BossTintOverrideColor = Color.white;

            ArenaDisplayName = world.displayName;
            ThemeSourceName = world.displayName;
            ActiveThemeStyle = world.patternStyle;

            int cursor = GetWorldCursor(world);
            BossVariantEntry chosen = world.GetVariantOrFallback(cursor);
            ApplyBossVariant(chosen);

            SetWorldCursor(world, cursor + 1);

            GravityMultiplier = world.patternStyle == RiftPatternStyle.AlienDistortion ? 0.80f : 1.0f;
            string tierBadge = AscensionTier > 1 ? $"{AscensionTierName}  |  " : "";
            ChaosModifierLabel = IsCoopSquadEnabled
                ? $"{tierBadge}3P CO-OP RAID (+45% CO-OP XP/SHARDS)"
                : (AscensionTier > 1 ? $"{AscensionTierName} ({AscensionRewardMultiplier:F2}x REWARDS)" : string.Empty);
            ApplyPaletteFromWorld(world);
        }

        public static void ConfigureChaosRun(RiftWorldDefinition mapWorld, RiftWorldDefinition paletteWorld, RiftWorldDefinition bossWorld)
        {
            HasActiveRun = true;
            IsChaosRandomized = true;

            RiftWorldDefinition palette = paletteWorld ?? mapWorld;
            string squadTag = IsCoopSquadEnabled ? "3P HARDCORE CHAOS" : "HARDCORE CHAOS";
            ArenaDisplayName = $"{squadTag}: {(palette != null ? palette.displayName : "VOID NEXUS")}";
            ThemeSourceName = palette != null ? palette.displayName : "CHAOS";
            ActiveThemeStyle = palette != null ? palette.patternStyle : RiftPatternStyle.ChaosPrismatic;

            // Roll from ALL 14 Bosses (8 Implemented + 6 Unreleased Future Expansion Bosses, slight 48% boost to see wild Chaos bosses!)
            int rolledIndex;
            if (Random.value < 0.48f)
                rolledIndex = Random.Range(8, ChaosMasterPool.Length);
            else
                rolledIndex = Random.Range(0, ChaosMasterPool.Length);

            ChaosBossPoolEntry rolled = ChaosMasterPool[rolledIndex];
            ActiveBossId = rolled.rigBossId;
            ActiveBossVariantCode = rolled.variantCode;
            ActiveBossElementCode = rolled.elementCode;
            ActiveBossUsesArachnidModel = rolled.rigBossId == "pirate-spider";
            BossDisplayName = rolled.displayName;
            BossSubtitle = rolled.subtitle;
            IsUnreleasedChaosBoss = rolled.isUnreleasedPrototype;
            BossVisualScaleOverride = rolled.visualScale;
            HasBossTintOverride = rolled.isUnreleasedPrototype;
            BossTintOverrideColor = rolled.tintColor;

            if (palette != null)
            {
                ApplyPaletteFromWorld(palette);
                string mod;
                if (palette.patternStyle == RiftPatternStyle.AlienDistortion)
                {
                    GravityMultiplier = 0.76f;
                    mod = "Void Low-Gravity";
                }
                else if (palette.patternStyle == RiftPatternStyle.InfernalHellfire)
                {
                    GravityMultiplier = 1.0f;
                    mod = "Hellfire Overdrive";
                }
                else if (palette.patternStyle == RiftPatternStyle.FrozenCrystals)
                {
                    GravityMultiplier = 0.94f;
                    mod = "Absolute-Zero Gale";
                }
                else
                {
                    GravityMultiplier = 1.0f;
                    mod = "Dreadnought Tempest";
                }

                ChaosModifierLabel = $"HARDCORE CHAOS (+55% HP / +35% DMG / 1.75x XP)  |  {AscensionTierName}  |  {mod}";
            }
            else
            {
                GravityMultiplier = 1.0f;
                ChaosModifierLabel = $"HARDCORE CHAOS RIFT (+55% HP / +35% DMG / 1.75x XP)  |  {AscensionTierName}";
            }
        }

        public static void Clear()
        {
            HasActiveRun = false;
            IsChaosRandomized = false;
            IsUnreleasedChaosBoss = false;
            BossVisualScaleOverride = 1.0f;
            HasBossTintOverride = false;
            GravityMultiplier = 1.0f;
            ChaosModifierLabel = string.Empty;
        }

        private static void ApplyBossVariant(BossVariantEntry entry)
        {
            if (entry == null) return;
            ActiveBossId = entry.bossId;
            ActiveBossVariantCode = entry.variantCode;
            ActiveBossElementCode = entry.variantCode;
            ActiveBossUsesArachnidModel = entry.usesArachnidModel;
            BossDisplayName = string.IsNullOrEmpty(entry.displayName) ? "ARENA BOSS" : entry.displayName;
            BossSubtitle = entry.subtitle;
        }

        private static void ApplyPaletteFromWorld(RiftWorldDefinition w)
        {
            PrimaryEnergyColor = w.edgeColor;
            SecondaryAccentColor = w.sparkColor;
            SkyAtmosphereColor = Color.Lerp(w.coreColor, new Color(0.03f, 0.03f, 0.08f, 1f), 0.60f);
            SkyHorizonColor = Color.Lerp(w.midColor, w.edgeColor, 0.35f);
            AmbientTintColor = Color.Lerp(w.midColor, new Color(0.36f, 0.38f, 0.48f, 1f), 0.42f);
        }
    }
}
