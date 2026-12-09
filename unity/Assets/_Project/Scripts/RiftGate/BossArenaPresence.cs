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
        XenoStalker = 5,
        EmberDemonHound = 6,
        FrostApexPredator = 7
    }

    /// <summary>
    /// Drives full skeletal Animator animations (Boss_Idle, Boss_Stalk, Boss_Attack, Boss_Special,
    /// Boss_Hit, Boss_Defeat) across ALL 8 real 3D World Bosses inside the Grand Siege Coliseum!
    /// Synchronizes prowling stage movement, attack telegraphs, shockwave rings, HDR hit flashes,
    /// and dramatic skeletal defeat collapses with SiegeCombatController.
    /// </summary>
    public sealed class BossArenaPresence : MonoBehaviour
    {
        public Transform heroTarget;
        public BossAnimArchetype archetype = BossAnimArchetype.HeavyPirateMech;
        public bool isJumpingSpiderMode = false;

        [Header("Rig & Animator References")]
        public Animator bossAnimator;
        public Transform modelPivot;
        public Transform shockwaveRing;
        public Transform rotatingRing;
        public Renderer[] flashRenderers;

        // Legacy fields preserved safely
        public Transform upperBodyPivot;
        public Transform cannonArmPivot;
        public Transform anchorArmPivot;
        public Transform energyCore;
        public Transform spiderModelPivot;
        public Renderer spiderMeshRenderer;

        public bool IsDefeated { get; private set; }
        public float EnrageMultiplier { get; set; } = 1.0f;
        public Vector3 AttackMuzzlePosition => transform.position + transform.rotation * new Vector3(0f, 3.0f, 2.4f);

        private static readonly int HashIdle    = Animator.StringToHash("Boss_Idle");
        private static readonly int HashStalk   = Animator.StringToHash("Boss_Stalk");
        private static readonly int HashAttack  = Animator.StringToHash("Boss_Attack");
        private static readonly int HashSpecial = Animator.StringToHash("Boss_Special");
        private static readonly int HashHit     = Animator.StringToHash("Boss_Hit");
        private static readonly int HashDefeat  = Animator.StringToHash("Boss_Defeat");

        private Vector3 _basePos;
        private Vector3 _basePivotScale = Vector3.one;
        private float _hitFlashTimer;
        private float _actionLockTimer;
        private float _shockwaveTimer;
        private float _stalkPhase;
        private int _currentAnimHash;
        private MaterialPropertyBlock _mpb;
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private bool HasSkeletalAnimator =>
            bossAnimator != null &&
            bossAnimator.isActiveAndEnabled &&
            bossAnimator.runtimeAnimatorController != null;

        private void Awake()
        {
            _basePos = transform.position;
            if (modelPivot == null) modelPivot = spiderModelPivot != null ? spiderModelPivot : upperBodyPivot;
            if (modelPivot != null) _basePivotScale = modelPivot.localScale;
            if (bossAnimator == null && modelPivot != null)
            {
                bossAnimator = modelPivot.GetComponentInChildren<Animator>(true);
            }
            if ((flashRenderers == null || flashRenderers.Length == 0) && spiderMeshRenderer != null)
            {
                flashRenderers = new[] { spiderMeshRenderer };
            }
            if (isJumpingSpiderMode) archetype = BossAnimArchetype.JumpingSpider;
            _mpb = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            if (HasSkeletalAnimator && !IsDefeated)
            {
                _currentAnimHash = HashIdle;
                bossAnimator.Play(HashIdle, 0, 0f);
            }
        }

        public void TriggerHitFlash()
        {
            _hitFlashTimer = 0.14f;
        }

        public void TriggerHitReact(bool heavyHit)
        {
            _hitFlashTimer = heavyHit ? 0.22f : 0.14f;
            if (IsDefeated || !heavyHit || _actionLockTimer > 0.25f) return;
            if (HasSkeletalAnimator)
            {
                _actionLockTimer = 0.45f;
                PlayBossClip(HashHit, 0.05f, forceRestart: true);
            }
        }

        public void TriggerAttackAnim(bool isSpecial)
        {
            if (IsDefeated) return;
            if (isSpecial)
            {
                _actionLockTimer = 1.25f;
                _shockwaveTimer = 0.95f;
                if (HasSkeletalAnimator) PlayBossClip(HashSpecial, 0.08f, forceRestart: true);
            }
            else
            {
                _actionLockTimer = 0.85f;
                if (HasSkeletalAnimator) PlayBossClip(HashAttack, 0.08f, forceRestart: true);
            }
        }

        public void TriggerDefeat()
        {
            if (IsDefeated) return;
            IsDefeated = true;
            _actionLockTimer = 99f;
            _shockwaveTimer = 0f;
            if (shockwaveRing != null) shockwaveRing.gameObject.SetActive(false);
            if (HasSkeletalAnimator)
            {
                bossAnimator.speed = 1.0f;
                PlayBossClip(HashDefeat, 0.10f, forceRestart: true);
            }
        }

        public void ResetBossState()
        {
            IsDefeated = false;
            _hitFlashTimer = 0f;
            _actionLockTimer = 0f;
            _shockwaveTimer = 0f;
            transform.position = _basePos;
            if (modelPivot != null)
            {
                modelPivot.localScale = _basePivotScale;
                modelPivot.localRotation = Quaternion.identity;
            }
            if (HasSkeletalAnimator)
            {
                bossAnimator.speed = 1.0f;
                _currentAnimHash = HashIdle;
                bossAnimator.Play(HashIdle, 0, 0f);
            }
        }

        private void PlayBossClip(int hash, float fade, bool forceRestart = false)
        {
            if (!HasSkeletalAnimator) return;
            if (forceRestart || hash != _currentAnimHash)
            {
                _currentAnimHash = hash;
                bossAnimator.CrossFadeInFixedTime(hash, fade, 0, forceRestart ? 0f : float.NegativeInfinity);
            }
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // Hit flash HDR overlay decay
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
                ApplyFlashOverlay(_hitFlashTimer > 0f);
            }

            if (rotatingRing != null && !IsDefeated)
            {
                rotatingRing.Rotate(Vector3.up, 48f * EnrageMultiplier * dt, Space.Self);
            }

            if (IsDefeated)
            {
                if (!HasSkeletalAnimator && modelPivot != null)
                {
                    modelPivot.localRotation = Quaternion.Slerp(modelPivot.localRotation, Quaternion.Euler(72f, 0f, 24f), 2.5f * dt);
                }
                return;
            }

            // Smoothly track hero across the 104m Grand Siege Coliseum
            if (heroTarget != null)
            {
                Vector3 toHero = heroTarget.position - transform.position;
                toHero.y = 0f;
                if (toHero.sqrMagnitude > 0.35f)
                {
                    Quaternion look = Quaternion.LookRotation(toHero.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 3.6f * dt);
                }
            }

            // Dynamic prowling stage patrol so bosses actively stalk and feel menacingly alive!
            _stalkPhase += dt * (0.55f * EnrageMultiplier);
            float prowlCycle = Mathf.Sin(_stalkPhase);
            bool isProwling = _actionLockTimer <= 0f && Mathf.Abs(prowlCycle) > 0.25f;

            Vector3 desiredOffset = new Vector3(
                Mathf.Sin(_stalkPhase * 0.85f) * 8.5f,
                0f,
                Mathf.Cos(_stalkPhase * 0.65f) * 5.0f);
            Vector3 desiredWorld = _basePos + desiredOffset;

            if (_actionLockTimer <= 0f)
            {
                transform.position = Vector3.MoveTowards(transform.position, desiredWorld, (4.2f * EnrageMultiplier) * dt);
            }

            if (_actionLockTimer > 0f)
            {
                _actionLockTimer = Mathf.Max(0f, _actionLockTimer - dt);
            }

            if (HasSkeletalAnimator)
            {
                bossAnimator.speed = Mathf.Lerp(1.0f, 1.32f, EnrageMultiplier - 1.0f);
                if (_actionLockTimer <= 0f)
                {
                    PlayBossClip(isProwling ? HashStalk : HashIdle, 0.22f);
                }
            }

            // Expanding ground shockwave ring synced to Special Slam animations!
            if (_shockwaveTimer > 0f)
            {
                _shockwaveTimer = Mathf.Max(0f, _shockwaveTimer - dt);
                float u = 1f - (_shockwaveTimer / 0.95f);
                // Show shockwave during second half of slam animation (on impact!)
                bool activeRing = u > 0.32f;
                if (shockwaveRing != null)
                {
                    if (shockwaveRing.gameObject.activeSelf != activeRing) shockwaveRing.gameObject.SetActive(activeRing);
                    if (activeRing)
                    {
                        float r = Mathf.Lerp(2.0f, 16.5f, (u - 0.32f) / 0.68f);
                        shockwaveRing.localScale = new Vector3(r, 0.12f, r);
                    }
                }
            }
            else if (shockwaveRing != null && shockwaveRing.gameObject.activeSelf)
            {
                shockwaveRing.gameObject.SetActive(false);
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
