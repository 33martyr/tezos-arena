using System;
using UnityEngine;
using TezosArena.Core;
using TezosArena.Player;

namespace TezosArena.RiftGate
{
    [Serializable]
    public sealed class BossRosterSlot
    {
        public string bossId;
        public GameObject bossRoot;
        public LockOnTarget lockTarget;
        public BossArenaPresence presence;
    }

    /// <summary>
    /// Dynamically activates the selected real 3D Boss (across all 6 upgraded Blender/CC-BY bosses!)
    /// AND re-themes the entire Grand Siege Coliseum: Procedural Skybox, Animated Ocean/Lava/Ice/Void Sea,
    /// Fog, Ambient Lighting, Crossed Laser Barriers, Hovering Warship Thrusters, Spotlights, and Gravity!
    /// </summary>
    public sealed class ArenaThemeApplier : MonoBehaviour
    {
        public UnityEngine.Camera mainCamera;
        public HeroCharacterMotor heroMotor;
        public Renderer[] primaryEnergyRenderers;
        public Renderer[] secondaryAccentRenderers;
        public Light[] stadiumLights;
        public ParticleSystem ambientParticles;
        public Renderer oceanSeaRenderer;
        public Material arenaSkyboxMaterial;

        [Header("All 6 Real 3D World Boss Roster Slots")]
        public BossRosterSlot[] bossRoster;

        // Legacy fields preserved safely
        public GameObject bossVariantARoot;
        public LockOnTarget bossVariantALockTarget;
        public GameObject bossVariantBRoot;
        public LockOnTarget bossVariantBLockTarget;
        public LockOnTarget bossLockTarget;

        public BossArenaPresence ActiveBossPresence { get; private set; }
        public LockOnTarget ActiveBossLockTarget { get; private set; }

        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");
        private static readonly int PropDeepColor = Shader.PropertyToID("_DeepColor");
        private static readonly int PropShallowColor = Shader.PropertyToID("_ShallowColor");
        private static readonly int PropCrestColor = Shader.PropertyToID("_CrestColor");
        private static readonly int PropZenithColor = Shader.PropertyToID("_ZenithColor");
        private static readonly int PropHorizonColor = Shader.PropertyToID("_HorizonColor");
        private static readonly int PropNadirColor = Shader.PropertyToID("_NadirColor");
        private static readonly int PropCloudColor = Shader.PropertyToID("_CloudColor");
        private static readonly int PropSunColor = Shader.PropertyToID("_SunColor");

        private void Awake()
        {
            ActivateSelectedBoss();
        }

        private void Start()
        {
            if (ActiveBossPresence == null) ActivateSelectedBoss();
            ApplyRealmVisualTheme();
        }

        private void ActivateSelectedBoss()
        {
            string wantedId = RiftRunContext.HasActiveRun && !string.IsNullOrEmpty(RiftRunContext.ActiveBossId)
                ? RiftRunContext.ActiveBossId
                : "pirate-scrapbeard";

            BossRosterSlot chosen = null;
            if (bossRoster != null && bossRoster.Length > 0)
            {
                for (int i = 0; i < bossRoster.Length; i++)
                {
                    BossRosterSlot slot = bossRoster[i];
                    if (slot == null || slot.bossRoot == null) continue;
                    bool match = string.Equals(slot.bossId, wantedId, StringComparison.OrdinalIgnoreCase);
                    slot.bossRoot.SetActive(match);
                    if (match) chosen = slot;
                }

                // Fallback to first valid boss if id not matched
                if (chosen == null)
                {
                    chosen = bossRoster[0];
                    if (chosen != null && chosen.bossRoot != null) chosen.bossRoot.SetActive(true);
                }

                if (chosen != null)
                {
                    ActiveBossPresence = chosen.presence;
                    ActiveBossLockTarget = chosen.lockTarget;

                    // Apply Titan-scale & prismatic Chaos Armor Tint + Crown Halo for Unreleased Chaos Raid Bosses!
                    if (ActiveBossPresence != null && RiftRunContext.HasActiveRun)
                    {
                        if (ActiveBossPresence.modelPivot != null && RiftRunContext.BossVisualScaleOverride > 1.01f)
                        {
                            ActiveBossPresence.modelPivot.localScale *= RiftRunContext.BossVisualScaleOverride;
                        }
                        if (RiftRunContext.HasBossTintOverride && ActiveBossPresence.flashRenderers != null)
                        {
                            Color tc = RiftRunContext.BossTintOverrideColor;
                            ActiveBossPresence.SetBaseTintOverride(tc);
                        }
                    }
                }
            }

            if (ActiveBossLockTarget != null)
            {
                string code = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossVariantCode : "1A";
                string bName = RiftRunContext.HasActiveRun && !string.IsNullOrEmpty(RiftRunContext.BossDisplayName)
                    ? RiftRunContext.BossDisplayName
                    : "CAPTAIN SCRAPBEARD";
                ActiveBossLockTarget.displayName = $"[{code}] {bName}";
            }
        }

        private void ApplyRealmVisualTheme()
        {
            Color primary = RiftRunContext.HasActiveRun ? RiftRunContext.PrimaryEnergyColor : new Color(0.14f, 0.92f, 1.00f, 1f);
            Color secondary = RiftRunContext.HasActiveRun ? RiftRunContext.SecondaryAccentColor : new Color(1.00f, 0.72f, 0.18f, 1f);
            Color skyZenith = RiftRunContext.HasActiveRun ? RiftRunContext.SkyAtmosphereColor : new Color(0.05f, 0.09f, 0.22f, 1f);
            Color skyHorizon = RiftRunContext.HasActiveRun ? RiftRunContext.SkyHorizonColor : new Color(0.10f, 0.46f, 0.64f, 1f);
            Color ambient = RiftRunContext.HasActiveRun ? RiftRunContext.AmbientTintColor : new Color(0.24f, 0.42f, 0.58f, 1f);

            // Runtime Skybox clone tinted for the active Rift Realm!
            if (arenaSkyboxMaterial != null)
            {
                Material runtimeSky = new Material(arenaSkyboxMaterial);
                runtimeSky.SetColor(PropZenithColor, skyZenith);
                runtimeSky.SetColor(PropHorizonColor, Color.Lerp(skyHorizon, primary, 0.35f));
                runtimeSky.SetColor(PropNadirColor, skyZenith * 0.55f);
                runtimeSky.SetColor(PropCloudColor, Color.Lerp(primary, secondary, 0.35f));
                runtimeSky.SetColor(PropSunColor, Color.Lerp(secondary, Color.white, 0.35f));
                RenderSettings.skybox = runtimeSky;
                DynamicGI.UpdateEnvironment();
            }
            else if (mainCamera != null)
            {
                mainCamera.backgroundColor = skyZenith;
            }

            RenderSettings.fogColor = Color.Lerp(skyZenith, primary, 0.24f);
            RenderSettings.ambientSkyColor = Color.Lerp(ambient, primary, 0.42f);
            RenderSettings.ambientEquatorColor = Color.Lerp(skyZenith, secondary, 0.28f);

            // Dynamic Animated Sea (Ocean -> Molten Lava -> Frozen Abyss -> Astral Nebula!)
            if (oceanSeaRenderer != null)
            {
                MaterialPropertyBlock oceanMpb = new MaterialPropertyBlock();
                oceanSeaRenderer.GetPropertyBlock(oceanMpb);
                oceanMpb.SetColor(PropDeepColor, Color.Lerp(skyZenith, Color.black, 0.35f));
                oceanMpb.SetColor(PropShallowColor, Color.Lerp(skyHorizon, primary, 0.45f));
                oceanMpb.SetColor(PropCrestColor, Color.Lerp(primary, secondary, 0.45f));
                oceanSeaRenderer.SetPropertyBlock(oceanMpb);
            }

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();

            if (primaryEnergyRenderers != null)
            {
                for (int i = 0; i < primaryEnergyRenderers.Length; i++)
                {
                    Renderer r = primaryEnergyRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(PropBaseColor, primary);
                    mpb.SetColor(PropEmissionColor, primary * 2.15f); // HDR > 1 triggers real URP Bloom!
                    r.SetPropertyBlock(mpb);
                }
            }

            if (secondaryAccentRenderers != null)
            {
                for (int i = 0; i < secondaryAccentRenderers.Length; i++)
                {
                    Renderer r = secondaryAccentRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(PropBaseColor, secondary);
                    mpb.SetColor(PropEmissionColor, secondary * 2.25f);
                    r.SetPropertyBlock(mpb);
                }
            }

            if (stadiumLights != null)
            {
                for (int i = 0; i < stadiumLights.Length; i++)
                {
                    Light l = stadiumLights[i];
                    if (l == null) continue;
                    l.color = (i % 2 == 0) ? primary : secondary;
                }
            }

            if (ambientParticles != null)
            {
                var main = ambientParticles.main;
                main.startColor = new ParticleSystem.MinMaxGradient(primary, secondary);
            }

            if (heroMotor != null)
            {
                heroMotor.gravity = -29f * RiftRunContext.GravityMultiplier;
            }
        }
    }
}
