using System.Collections.Generic;
using UnityEngine;

namespace TezosArena.Core
{
    /// <summary>
    /// Persists active Rift Gate destination, alternating A/B boss selection across all 6 real 3D Bosses,
    /// realm sky/ocean/energy theme, Co-Op Squad toggle (for Chaos Rift & Raids), and modifiers across scenes.
    /// </summary>
    public static class RiftRunContext
    {
        private const string BossCursorPrefPrefix = "TezosArena_BossCursor_";
        private static readonly Dictionary<string, int> WorldBossCursors = new Dictionary<string, int>();

        public static bool HasActiveRun { get; private set; }
        public static bool IsChaosRandomized { get; private set; }
        public static bool IsCoopSquadEnabled { get; set; } = true; // Chaos Rift defaults to 3-Player Co-Op Squad!
        public static string ArenaDisplayName { get; private set; } = "PIRATE'S COVE BATTLEPLEX";
        public static string ThemeSourceName { get; private set; } = "PIRATE'S COVE";
        public static RiftPatternStyle ActiveThemeStyle { get; private set; } = RiftPatternStyle.OceanVortex;

        // Exact 3D Boss selection key: "pirate-scrapbeard", "pirate-spider", "infernal-hound",
        // "frozen-elemental", "alien-guardian", "alien-monster"
        public static string ActiveBossId { get; private set; } = "pirate-scrapbeard";
        public static string ActiveBossVariantCode { get; private set; } = "1A";
        public static bool ActiveBossUsesArachnidModel { get; private set; } = false;
        public static string BossDisplayName { get; private set; } = "CAPTAIN SCRAPBEARD";
        public static string BossSubtitle { get; private set; } = "Dread Steampunk Pirate Captain";
        public static string ChaosModifierLabel { get; private set; } = string.Empty;

        // Visual palette applied to Sky, Ocean, Fog, Lasers, Lights & Particles so the whole siege arena matches the portal!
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

        public static void ConfigureStandardRun(RiftWorldDefinition world)
        {
            if (world == null) return;
            HasActiveRun = true;
            IsChaosRandomized = false;
            ArenaDisplayName = world.displayName;
            ThemeSourceName = world.displayName;
            ActiveThemeStyle = world.patternStyle;

            int cursor = GetWorldCursor(world);
            BossVariantEntry chosen = world.GetVariantOrFallback(cursor);
            ApplyBossVariant(chosen, isChaos: false);

            // Auto-alternate to the other variant (e.g., 1A -> 1B -> 1A) on next visit
            SetWorldCursor(world, cursor + 1);

            GravityMultiplier = world.patternStyle == RiftPatternStyle.AlienDistortion ? 0.80f : 1.0f;
            ChaosModifierLabel = IsCoopSquadEnabled ? "3P CO-OP RAID (2.7x BOSS HP  |  +30% DMG  |  +32% TEMPO)" : string.Empty;
            ApplyPaletteFromWorld(world);
        }

        public static void ConfigureChaosRun(RiftWorldDefinition mapWorld, RiftWorldDefinition paletteWorld, RiftWorldDefinition bossWorld)
        {
            HasActiveRun = true;
            IsChaosRandomized = true;

            RiftWorldDefinition map = mapWorld ?? paletteWorld;
            RiftWorldDefinition palette = paletteWorld ?? mapWorld;
            RiftWorldDefinition boss = bossWorld ?? mapWorld;

            string squadTag = IsCoopSquadEnabled ? "CO-OP CHAOS" : "SOLO CHAOS";
            ArenaDisplayName = $"{squadTag}: {(palette != null ? palette.displayName : "SIEGE ARENA")}";
            ThemeSourceName = palette != null ? palette.displayName : "CHAOS";
            ActiveThemeStyle = palette != null ? palette.patternStyle : RiftPatternStyle.ChaosPrismatic;

            if (boss != null)
            {
                int variantCount = (boss.bossVariants != null && boss.bossVariants.Count > 0) ? boss.bossVariants.Count : 1;
                int rolledIdx = Random.Range(0, variantCount);
                ApplyBossVariant(boss.GetVariantOrFallback(rolledIdx), isChaos: true);
            }
            else
            {
                ActiveBossId = "pirate-scrapbeard";
                ActiveBossVariantCode = "1A";
                ActiveBossUsesArachnidModel = false;
                BossDisplayName = "CAPTAIN SCRAPBEARD";
                BossSubtitle = "Chaos Rift Boss";
            }

            if (palette != null)
            {
                ApplyPaletteFromWorld(palette);
                string mod;
                if (palette.patternStyle == RiftPatternStyle.AlienDistortion)
                {
                    GravityMultiplier = 0.78f;
                    mod = "Astral Low-Gravity";
                }
                else if (palette.patternStyle == RiftPatternStyle.InfernalHellfire)
                {
                    GravityMultiplier = 1.0f;
                    mod = "Hellfire Overdrive";
                }
                else if (palette.patternStyle == RiftPatternStyle.FrozenCrystals)
                {
                    GravityMultiplier = 0.94f;
                    mod = "Cryo Surge";
                }
                else
                {
                    GravityMultiplier = 1.0f;
                    mod = "Corsair Storm";
                }

                ChaosModifierLabel = IsCoopSquadEnabled
                    ? $"3P CO-OP RAID  |  Theme: {palette.displayName}  |  {mod}"
                    : $"Theme: {palette.displayName}  |  {mod}";
            }
            else
            {
                GravityMultiplier = 1.0f;
                ChaosModifierLabel = IsCoopSquadEnabled ? "3P CO-OP CHAOS RAID" : "Chaos Rift Active";
            }
        }

        public static void Clear()
        {
            HasActiveRun = false;
            IsChaosRandomized = false;
            GravityMultiplier = 1.0f;
            ChaosModifierLabel = string.Empty;
        }

        private static void ApplyBossVariant(BossVariantEntry entry, bool isChaos)
        {
            if (entry == null) return;
            ActiveBossId = entry.bossId;
            ActiveBossVariantCode = entry.variantCode;
            ActiveBossUsesArachnidModel = entry.usesArachnidModel;
            BossDisplayName = string.IsNullOrEmpty(entry.displayName) ? "ARENA BOSS" : entry.displayName;
            BossSubtitle = isChaos ? $"{entry.subtitle} (Chaos Variant)" : entry.subtitle;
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
