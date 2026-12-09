using UnityEngine;

namespace TezosArena.RiftGate
{
    public enum BossAnimArchetype
    {
        HeavyPirateMech = 0,
        JumpingSpider = 1,
        VolcanicBeast = 2,
        GlacialColossus = 3,
        FloatingVoidMonolith = 4,
        XenoStalker = 5
    }

    /// <summary>
    /// Animates any of our 6 real 3D World Bosses inside the Grand Siege Coliseum:
    /// tracks the hero smoothly, performs archetype-specific idle/leap/hover/stomp motions,
    /// drives shockwave rings, flashes bright HDR emission on hit, and plays a defeat collapse.
    /// </summary>
    public sealed class BossArenaPresence : MonoBehaviour
    {
        public Transform heroTarget;
        public BossAnimArchetype archetype = BossAnimArchetype.HeavyPirateMech;
        public bool isJumpingSpiderMode = false;

        [Header("Rig References")]
        public Transform modelPivot;
        public Transform shockwaveRing;
        public Transform rotatingRing;
        public Renderer[] flashRenderers;

        // Legacy fields preserved for compatibility
        public Transform upperBodyPivot;
        public Transform cannonArmPivot;
        public Transform anchorArmPivot;
        public Transform energyCore;
        public Transform spiderModelPivot;
        public Renderer spiderMeshRenderer;

        public bool IsDefeated { get; private set; }
        public float EnrageMultiplier { get; set; } = 1.0f;
        public Vector3 AttackMuzzlePosition => transform.position + transform.rotation * new Vector3(0f, 3.0f, 2.2f);

        private Vector3 _basePos;
        private Vector3 _basePivotScale = Vector3.one;
        private float _hitFlashTimer;
        private float _defeatTimer;
        private MaterialPropertyBlock _mpb;
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private void Awake()
        {
            _basePos = transform.position;
            if (modelPivot == null) modelPivot = spiderModelPivot != null ? spiderModelPivot : upperBodyPivot;
            if (modelPivot != null) _basePivotScale = modelPivot.localScale;
            if ((flashRenderers == null || flashRenderers.Length == 0) && spiderMeshRenderer != null)
            {
                flashRenderers = new[] { spiderMeshRenderer };
            }
            if (isJumpingSpiderMode) archetype = BossAnimArchetype.JumpingSpider;
            _mpb = new MaterialPropertyBlock();
        }

        public void TriggerHitFlash()
        {
            _hitFlashTimer = 0.14f;
        }

        public void TriggerDefeat()
        {
            if (IsDefeated) return;
            IsDefeated = true;
            _defeatTimer = 0f;
        }

        public void ResetBossState()
        {
            IsDefeated = false;
            _defeatTimer = 0f;
            _hitFlashTimer = 0f;
            transform.position = _basePos;
            if (modelPivot != null)
            {
                modelPivot.localScale = _basePivotScale;
                modelPivot.localRotation = Quaternion.identity;
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float t = Time.time * Mathf.Lerp(1.0f, 1.35f, EnrageMultiplier - 1.0f);

            if (IsDefeated)
            {
                _defeatTimer += dt;
                float fall = Mathf.Clamp01(_defeatTimer / 1.4f);
                float ease = fall * fall;
                transform.position = _basePos - new Vector3(0f, ease * 1.6f, 0f);
                if (modelPivot != null)
                {
                    modelPivot.localRotation = Quaternion.Euler(ease * 72f, 0f, ease * 24f);
                    modelPivot.localScale = _basePivotScale * Mathf.Lerp(1f, 0.72f, ease);
                }
                if (shockwaveRing != null) shockwaveRing.gameObject.SetActive(false);
                return;
            }

            // Track hero cleanly across the massive siege coliseum
            if (heroTarget != null)
            {
                Vector3 toHero = heroTarget.position - transform.position;
                toHero.y = 0f;
                if (toHero.sqrMagnitude > 0.35f)
                {
                    Quaternion look = Quaternion.LookRotation(toHero.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 3.2f * dt);
                }
            }

            float yOff = 0f;
            float pitch = 0f;
            float roll = 0f;
            float sx = 1f, sy = 1f, sz = 1f;
            float ringScale = 0.01f;

            switch (archetype)
            {
                case BossAnimArchetype.JumpingSpider:
                case BossAnimArchetype.VolcanicBeast:
                {
                    const float cycle = 5.0f;
                    float phase = t % cycle;
                    if (phase < 2.7f)
                    {
                        float b = Mathf.Sin(t * 3.8f);
                        sy = 1f + b * 0.045f; sx = 1f - b * 0.025f; sz = 1f - b * 0.025f;
                        pitch = Mathf.Sin(t * 2.4f) * 3.5f;
                        roll = Mathf.Sin(t * 3.1f) * 2.5f;
                    }
                    else if (phase < 3.45f)
                    {
                        float u = (phase - 2.7f) / 0.75f;
                        float e = u * u * (3f - 2f * u);
                        sy = Mathf.Lerp(1f, 0.76f, e); sx = Mathf.Lerp(1f, 1.12f, e); sz = Mathf.Lerp(1f, 1.10f, e);
                        pitch = Mathf.Lerp(0f, 11f, e);
                    }
                    else if (phase < 4.25f)
                    {
                        float u = (phase - 3.45f) / 0.80f;
                        yOff = Mathf.Sin(u * Mathf.PI) * 3.2f;
                        float s = Mathf.Sin(u * Mathf.PI);
                        sy = 1f + s * 0.14f; sx = 1f - s * 0.06f; sz = 1f + s * 0.06f;
                        pitch = Mathf.Lerp(-16f, 14f, u);
                    }
                    else
                    {
                        float u = (phase - 4.25f) / 0.75f;
                        sy = 1f - 0.16f * Mathf.Exp(-u * 5f);
                        sx = 1f + 0.10f * Mathf.Exp(-u * 5f);
                        sz = 1f + 0.10f * Mathf.Exp(-u * 5f);
                        ringScale = Mathf.Lerp(1.6f, 14.0f, u);
                    }
                    break;
                }

                case BossAnimArchetype.FloatingVoidMonolith:
                {
                    yOff = 1.6f + Mathf.Sin(t * 1.9f) * 0.65f;
                    pitch = Mathf.Sin(t * 1.3f) * 7f;
                    roll = Mathf.Cos(t * 1.6f) * 9f;
                    float p = 1f + 0.04f * Mathf.Sin(t * 4.2f);
                    sx = p; sy = p; sz = p;
                    break;
                }

                case BossAnimArchetype.GlacialColossus:
                {
                    yOff = Mathf.Abs(Mathf.Sin(t * 1.6f)) * 0.25f;
                    pitch = Mathf.Sin(t * 1.6f) * 5.5f;
                    roll = Mathf.Sin(t * 0.9f) * 4.0f;
                    float stomp = (t % 4.6f);
                    if (stomp > 3.8f)
                    {
                        float u = (stomp - 3.8f) / 0.8f;
                        ringScale = Mathf.Lerp(1.8f, 15.0f, u);
                    }
                    break;
                }

                case BossAnimArchetype.XenoStalker:
                {
                    yOff = Mathf.Sin(t * 2.5f) * 0.16f;
                    pitch = 5f + Mathf.Sin(t * 2.1f) * 6f;
                    roll = Mathf.Sin(t * 2.8f) * 5.5f;
                    break;
                }

                default: // HeavyPirateMech (Captain Scrapbeard!)
                {
                    yOff = Mathf.Sin(t * 2.2f) * 0.14f;
                    pitch = Mathf.Sin(t * 1.5f) * 3.8f;
                    roll = Mathf.Sin(t * 1.9f) * 3.0f;
                    float blast = (t % 5.4f);
                    if (blast > 4.6f)
                    {
                        float u = (blast - 4.6f) / 0.8f;
                        ringScale = Mathf.Lerp(1.8f, 13.5f, u);
                    }
                    break;
                }
            }

            transform.position = new Vector3(_basePos.x, _basePos.y + yOff, _basePos.z);

            if (modelPivot != null)
            {
                modelPivot.localScale = new Vector3(_basePivotScale.x * sx, _basePivotScale.y * sy, _basePivotScale.z * sz);
                modelPivot.localRotation = Quaternion.Euler(pitch, 0f, roll);
            }

            if (rotatingRing != null)
            {
                rotatingRing.Rotate(Vector3.up, 48f * EnrageMultiplier * dt, Space.Self);
            }

            if (shockwaveRing != null)
            {
                bool activeRing = ringScale > 0.15f;
                if (shockwaveRing.gameObject.activeSelf != activeRing)
                {
                    shockwaveRing.gameObject.SetActive(activeRing);
                }
                if (activeRing)
                {
                    shockwaveRing.localScale = new Vector3(ringScale, 0.10f, ringScale);
                }
            }

            // Hit flash HDR feedback
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
                ApplyFlashOverlay(_hitFlashTimer > 0f);
            }
        }

        private void ApplyFlashOverlay(bool flashing)
        {
            if (flashRenderers == null) return;
            for (int i = 0; i < flashRenderers.Length; i++)
            {
                Renderer r = flashRenderers[i];
                if (r == null) continue;
                if (flashing)
                {
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(PropEmissionColor, new Color(2.4f, 2.4f, 2.8f, 1f));
                    r.SetPropertyBlock(_mpb);
                }
                else
                {
                    r.SetPropertyBlock(null);
                }
            }
        }
    }
}
