using UnityEngine;
using TezosArena.Core;
using TezosArena.Player;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Dynamically activates the selected alternating Boss Variant (1A Jumping Spider vs 1B Captain Scrapbeard)
    /// and tints the boss arena's lighting, laser perimeter, floating barge thrusters, spotlights, sky/fog,
    /// and ambient particles to match the Rift Gate portal palette (or Chaos Rift roll).
    /// </summary>
    public sealed class ArenaThemeApplier : MonoBehaviour
    {
        public UnityEngine.Camera mainCamera;
        public HeroCharacterMotor heroMotor;
        public Renderer[] primaryEnergyRenderers;
        public Renderer[] secondaryAccentRenderers;
        public Light[] stadiumLights;
        public ParticleSystem ambientParticles;

        [Header("Alternating Boss Rigs")]
        public GameObject bossVariantARoot;
        public LockOnTarget bossVariantALockTarget;
        public GameObject bossVariantBRoot;
        public LockOnTarget bossVariantBLockTarget;

        // Legacy fallback reference
        public LockOnTarget bossLockTarget;

        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Start()
        {
            // Activate the selected alternating boss (defaults to 1A Jumping Spider Monster!)
            bool useArachnid = !RiftRunContext.HasActiveRun || RiftRunContext.ActiveBossUsesArachnidModel;
            if (bossVariantARoot != null && bossVariantBRoot != null)
            {
                bossVariantARoot.SetActive(useArachnid);
                bossVariantBRoot.SetActive(!useArachnid);
            }

            LockOnTarget activeLock = useArachnid
                ? (bossVariantALockTarget != null ? bossVariantALockTarget : bossLockTarget)
                : (bossVariantBLockTarget != null ? bossVariantBLockTarget : bossLockTarget);

            if (activeLock != null)
            {
                string code = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossVariantCode : "1A";
                string bName = RiftRunContext.HasActiveRun && !string.IsNullOrEmpty(RiftRunContext.BossDisplayName)
                    ? RiftRunContext.BossDisplayName
                    : "ARACHNO-CORSAIR";
                activeLock.displayName = $"[{code}] {bName}";
            }

            if (!RiftRunContext.HasActiveRun) return;

            Color primary = RiftRunContext.PrimaryEnergyColor;
            Color secondary = RiftRunContext.SecondaryAccentColor;
            Color sky = RiftRunContext.SkyAtmosphereColor;
            Color ambient = RiftRunContext.AmbientTintColor;

            // Sky, fog, and ambient light tinting so the whole battleplex reflects the portal's realm
            if (mainCamera != null)
            {
                mainCamera.backgroundColor = sky;
            }
            RenderSettings.fogColor = Color.Lerp(sky, primary, 0.22f);
            RenderSettings.ambientSkyColor = Color.Lerp(ambient, primary, 0.45f);
            RenderSettings.ambientEquatorColor = Color.Lerp(sky, secondary, 0.25f);

            MaterialPropertyBlock mpb = new MaterialPropertyBlock();

            if (primaryEnergyRenderers != null)
            {
                for (int i = 0; i < primaryEnergyRenderers.Length; i++)
                {
                    Renderer r = primaryEnergyRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(mpb);
                    mpb.SetColor(PropBaseColor, primary);
                    mpb.SetColor(PropEmissionColor, primary * 1.45f);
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
                    mpb.SetColor(PropEmissionColor, secondary * 1.55f);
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
