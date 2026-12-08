using System;
using System.Collections.Generic;
using UnityEngine;

namespace TezosArena.Core
{
    public enum RiftPatternStyle
    {
        OceanVortex = 0,
        InfernalHellfire = 1,
        FrozenCrystals = 2,
        AlienDistortion = 3,
        ChaosPrismatic = 4
    }

    [Serializable]
    public sealed class BossVariantEntry
    {
        public string variantCode = "1A";
        public string bossId = "pirate-spider";
        public string displayName = "ARACHNO-CORSAIR";
        public string subtitle = "Abyssal Jumping Spider Queen";
        public bool usesArachnidModel = true;
    }

    /// <summary>
    /// Modular data definition for a Rift Gate destination world.
    /// Supports alternating A/B boss encounters per world and Chaos Rift cross-world remixing.
    /// </summary>
    [CreateAssetMenu(fileName = "World_New", menuName = "TezosArena/Rift Gate/World Definition")]
    public sealed class RiftWorldDefinition : ScriptableObject
    {
        [Header("Identity")]
        public string worldId = "pirates-cove";
        public string displayName = "PIRATE'S COVE";
        public string biomeTag = "Tropical Boss Arena";
        [TextArea(2, 4)]
        public string description = "Turquoise waters, mechanical pirate ships, and alternating Battleplex bosses.";
        public string targetSceneName = "PiratesCove";
        public string defaultBossName = "ARACHNO-CORSAIR";
        public string defaultBossSubtitle = "Abyssal Jumping Spider Queen";
        public bool isRandomizedChaosMode = false;

        [Header("Alternating Boss Roster (A / B)")]
        public List<BossVariantEntry> bossVariants = new List<BossVariantEntry>();

        [Header("Portal Palette")]
        public Color coreColor = new Color(0.03f, 0.30f, 0.44f, 1f);
        public Color midColor = new Color(0.06f, 0.78f, 0.88f, 1f);
        public Color edgeColor = new Color(0.20f, 0.96f, 1.00f, 1f);
        public Color sparkColor = new Color(1.00f, 0.80f, 0.24f, 1f);
        public Color lightColor = new Color(0.14f, 0.86f, 0.96f, 1f);
        public float lightIntensity = 6.5f;

        [Header("Dimensional Surface Profile")]
        public RiftPatternStyle patternStyle = RiftPatternStyle.OceanVortex;
        public float swirlSpeed = 1.4f;
        public float turbulence = 1.2f;
        public float waveScale = 4.2f;
        public float distortionStrength = 0.28f;

        [Header("Particle Atmosphere")]
        public Color primaryParticleColor = new Color(0.38f, 0.94f, 1.00f, 0.72f);
        public Color sparkParticleColor = new Color(1.00f, 0.82f, 0.28f, 0.95f);
        public float primaryEmissionRate = 28f;
        public float sparkEmissionRate = 14f;
        public float primarySpeed = 1.15f;
        public float primaryGravity = -0.05f;
        public float primarySize = 0.26f;

        [Header("Future Milestone: Live Destination Preview")]
        [Tooltip("Optional RenderTexture or texture showing a live camera feed of the destination world.")]
        public Texture optionalPreviewTexture;
        [Range(0f, 1f)]
        public float previewBlend = 0f;

        public BossVariantEntry GetVariantOrFallback(int index)
        {
            if (bossVariants != null && bossVariants.Count > 0)
            {
                int safe = ((index % bossVariants.Count) + bossVariants.Count) % bossVariants.Count;
                if (bossVariants[safe] != null) return bossVariants[safe];
            }

            return new BossVariantEntry
            {
                variantCode = "1A",
                bossId = worldId + "-default",
                displayName = string.IsNullOrEmpty(defaultBossName) ? "ARENA BOSS" : defaultBossName,
                subtitle = string.IsNullOrEmpty(defaultBossSubtitle) ? biomeTag : defaultBossSubtitle,
                usesArachnidModel = worldId == "pirates-cove"
            };
        }
    }
}
