using System.Collections.Generic;
using UnityEngine;

namespace TezosArena.Core
{
    /// <summary>
    /// Persists active Rift Gate destination, alternating A/B boss selection, color theme,
    /// randomized Chaos Rift rolls, and environmental modifiers across Unity scene transitions.
    /// </summary>
    public static class RiftRunContext
    {
        private const string BossCursorPrefPrefix = "TezosArena_BossCursor_";
        private static readonly Dictionary<string, int> WorldBossCursors = new Dictionary<string, int>();

        public static bool HasActiveRun { get; private set; }
        public static bool IsChaosRandomized { get; private set; }
        public static string ArenaDisplayName { get; private set; } = "PIRATE'S COVE ARENA";
        public static string ThemeSourceName { get; private set; } = "PIRATE'S COVE";
        public static string ActiveBossId { get; private set; } = "pirate-spider";
        public static string ActiveBossVariantCode { get; private set; } = "1A";
        public static bool ActiveBossUsesArachnidModel { get; private set; } = true;
        public static string BossDisplayName { get; private set; } = "ARACHNO-CORSAIR";
        public static string BossSubtitle { get; private set; } = "Abyssal Jumping Spider Queen";
        public static string ChaosModifierLabel { get; private set; } = string.Empty;

        // Visual palette applied to the loaded arena environment so it matches the portal's colors
        public static Color PrimaryEnergyColor { get; private set; } = new Color(0.12f, 0.88f, 0.96f, 1f);
        public static Color SecondaryAccentColor { get; private set; } = new Color(1.00f, 0.68f, 0.16f, 1f);
        public static Color SkyAtmosphereColor { get; private set; } = new Color(0.08f, 0.12f, 0.24f, 1f);
        public static Color AmbientTintColor { get; private set; } = new Color(0.22f, 0.42f, 0.58f, 1f);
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

        /// <summary>
        /// Peeks at whichever A/B boss will spawn on the next entry into this world without advancing alternation.
        /// </summary>
        public static BossVariantEntry PeekNextBossVariant(RiftWorldDefinition world)
        {
            if (world == null) return null;
            return world.GetVariantOrFallback(GetWorldCursor(world));
        }

        /// <summary>
        /// Manually flips the upcoming boss variant (e.g. 1A <-> 1B) at the Rift Gate.
        /// </summary>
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

            int cursor = GetWorldCursor(world);
            BossVariantEntry chosen = world.GetVariantOrFallback(cursor);
            ApplyBossVariant(chosen, isChaos: false);

            // Automatically alternate to the other boss (e.g. 1A -> 1B -> 1A) for the next visit!
            SetWorldCursor(world, cursor + 1);

            ChaosModifierLabel = string.Empty;
            GravityMultiplier = 1.0f;
            ApplyPaletteFromWorld(world);
        }

        public static void ConfigureChaosRun(RiftWorldDefinition mapWorld, RiftWorldDefinition paletteWorld, RiftWorldDefinition bossWorld)
        {
            HasActiveRun = true;
            IsChaosRandomized = true;

            RiftWorldDefinition map = mapWorld ?? paletteWorld;
            RiftWorldDefinition palette = paletteWorld ?? mapWorld;
            RiftWorldDefinition boss = bossWorld ?? mapWorld;

            ArenaDisplayName = $"CHAOS RIFT: {(map != null ? map.displayName : "PIRATE'S COVE")}";
            ThemeSourceName = palette != null ? palette.displayName : "CHAOS";

            if (boss != null)
            {
                int variantCount = (boss.bossVariants != null && boss.bossVariants.Count > 0) ? boss.bossVariants.Count : 1;
                int rolledIdx = Random.Range(0, variantCount);
                ApplyBossVariant(boss.GetVariantOrFallback(rolledIdx), isChaos: true);
            }
            else
            {
                ActiveBossId = "pirate-spider";
                ActiveBossVariantCode = "1A";
                ActiveBossUsesArachnidModel = true;
                BossDisplayName = "ARACHNO-CORSAIR";
                BossSubtitle = "Chaos Rift Boss";
            }

            if (palette != null)
            {
                ApplyPaletteFromWorld(palette);
                if (palette.patternStyle == RiftPatternStyle.AlienDistortion)
                {
                    GravityMultiplier = 0.78f;
                    ChaosModifierLabel = $"Theme: {palette.displayName}  |  Astral Low-Gravity";
                }
                else if (palette.patternStyle == RiftPatternStyle.InfernalHellfire)
                {
                    GravityMultiplier = 1.0f;
                    ChaosModifierLabel = $"Theme: {palette.displayName}  |  Hellfire Overdrive";
                }
                else if (palette.patternStyle == RiftPatternStyle.FrozenCrystals)
                {
                    GravityMultiplier = 0.94f;
                    ChaosModifierLabel = $"Theme: {palette.displayName}  |  Cryo Surge";
                }
                else
                {
                    GravityMultiplier = 1.0f;
                    ChaosModifierLabel = $"Theme: {palette.displayName}  |  Corsair Storm";
                }
            }
            else
            {
                GravityMultiplier = 1.0f;
                ChaosModifierLabel = "Chaos Rift Active";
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
            SkyAtmosphereColor = Color.Lerp(w.coreColor, new Color(0.05f, 0.04f, 0.11f, 1f), 0.55f);
            AmbientTintColor = Color.Lerp(w.midColor, new Color(0.35f, 0.35f, 0.45f, 1f), 0.45f);
        }
    }
}
