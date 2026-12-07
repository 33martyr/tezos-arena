using UnityEngine;

namespace TezosArena.Core
{
    /// <summary>
    /// Persists active Rift Gate destination, color theme, randomized boss, and environmental modifier
    /// across Unity scene transitions (Hub -> Arena -> Hub).
    /// </summary>
    public static class RiftRunContext
    {
        public static bool HasActiveRun { get; private set; }
        public static bool IsChaosRandomized { get; private set; }
        public static string ArenaDisplayName { get; private set; } = "PIRATE'S COVE ARENA";
        public static string ThemeSourceName { get; private set; } = "PIRATE'S COVE";
        public static string BossDisplayName { get; private set; } = "CAPTAIN SCRAPBEARD";
        public static string BossSubtitle { get; private set; } = "Dread Mechanical Pirate Captain";
        public static string ChaosModifierLabel { get; private set; } = string.Empty;

        // Visual palette applied to the loaded arena environment so it matches the portal's colors
        public static Color PrimaryEnergyColor { get; private set; } = new Color(0.12f, 0.88f, 0.96f, 1f);
        public static Color SecondaryAccentColor { get; private set; } = new Color(1.00f, 0.68f, 0.16f, 1f);
        public static Color SkyAtmosphereColor { get; private set; } = new Color(0.08f, 0.12f, 0.24f, 1f);
        public static Color AmbientTintColor { get; private set; } = new Color(0.22f, 0.42f, 0.58f, 1f);
        public static float GravityMultiplier { get; private set; } = 1.0f;

        public static void ConfigureStandardRun(RiftWorldDefinition world)
        {
            if (world == null) return;
            HasActiveRun = true;
            IsChaosRandomized = false;
            ArenaDisplayName = world.displayName;
            ThemeSourceName = world.displayName;
            BossDisplayName = string.IsNullOrEmpty(world.defaultBossName) ? "ARENA BOSS" : world.defaultBossName;
            BossSubtitle = string.IsNullOrEmpty(world.defaultBossSubtitle) ? world.biomeTag : world.defaultBossSubtitle;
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
            BossDisplayName = boss != null && !string.IsNullOrEmpty(boss.defaultBossName) ? boss.defaultBossName : "CAPTAIN SCRAPBEARD";
            BossSubtitle = boss != null ? $"{boss.defaultBossSubtitle} (Chaos Variant)" : "Chaos Rift Boss";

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

        private static void ApplyPaletteFromWorld(RiftWorldDefinition w)
        {
            PrimaryEnergyColor = w.edgeColor;
            SecondaryAccentColor = w.sparkColor;
            SkyAtmosphereColor = Color.Lerp(w.coreColor, new Color(0.05f, 0.04f, 0.11f, 1f), 0.55f);
            AmbientTintColor = Color.Lerp(w.midColor, new Color(0.35f, 0.35f, 0.45f, 1f), 0.45f);
        }
    }
}
