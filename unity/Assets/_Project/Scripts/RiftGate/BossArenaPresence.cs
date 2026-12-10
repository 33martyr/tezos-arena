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
        public Transform attackMuzzleBone;
        public Transform secondaryAttackBone;
        public Transform attackChargeGlow;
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
        public bool IsPaused { get; set; }
        public float EnrageMultiplier { get; set; } = 1.0f;
        public Vector3 AttackMuzzlePosition =>
            attackMuzzleBone != null
                ? attackMuzzleBone.position
                : (transform.position + transform.rotation * new Vector3(0f, 2.8f, 2.4f));

        public Vector3 SecondaryMuzzlePosition =>
            secondaryAttackBone != null
                ? secondaryAttackBone.position
                : AttackMuzzlePosition;

        public bool IsSpecialActionActive => _isCurrentActionSpecial && _actionLockTimer > 0f;
        public bool IsLungingMeleeActive => !IsDefeated && _pounceLungeTimer > 0.04f && _pounceLungeTimer < 0.64f;

        private static readonly int HashIdle    = Animator.StringToHash("Boss_Idle");
        private static readonly int HashStalk   = Animator.StringToHash("Boss_Stalk");
        private static readonly int HashAttack  = Animator.StringToHash("Boss_Attack");
        private static readonly int HashSpecial = Animator.StringToHash("Boss_Special");
        private static readonly int HashHit     = Animator.StringToHash("Boss_Hit");
        private static readonly int HashDefeat  = Animator.StringToHash("Boss_Defeat");

        private Vector3 _basePos;
        private Vector3 _basePivotScale = Vector3.one;
        private Quaternion _basePivotRot = Quaternion.identity;
        private float _hitFlashTimer;
        private float _actionLockTimer;
        private float _chargeGlowTimer;
        private float _chargeGlowDuration = 0.30f;
        private float _pounceLungeTimer;
        private bool _isCurrentActionSpecial;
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
            if (modelPivot != null)
            {
                _basePivotScale = modelPivot.localScale;
                _basePivotRot = modelPivot.localRotation;
            }
            if (bossAnimator == null && modelPivot != null)
            {
                bossAnimator = modelPivot.GetComponentInChildren<Animator>(true);
            }
            if ((flashRenderers == null || flashRenderers.Length == 0) && spiderMeshRenderer != null)
            {
                flashRenderers = new[] { spiderMeshRenderer };
            }
            if (attackChargeGlow != null)
            {
                attackChargeGlow.localScale = Vector3.zero;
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
            _isCurrentActionSpecial = isSpecial;
            if (isSpecial)
            {
                _actionLockTimer = 1.28f;
                _chargeGlowDuration = 0.42f;
                _chargeGlowTimer = 0.42f;
                _pounceLungeTimer = 0.86f;
                _shockwaveTimer = 0f;
                if (HasSkeletalAnimator) PlayBossClip(HashSpecial, 0.07f, forceRestart: true);
            }
            else
            {
                _actionLockTimer = 0.92f;
                _chargeGlowDuration = 0.30f;
                _chargeGlowTimer = 0.30f;
                _pounceLungeTimer = 0.42f;
                if (HasSkeletalAnimator) PlayBossClip(HashAttack, 0.07f, forceRestart: true);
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
            _chargeGlowTimer = 0f;
            _pounceLungeTimer = 0f;
            _isCurrentActionSpecial = false;
            _shockwaveTimer = 0f;
            transform.position = _basePos;
            if (attackChargeGlow != null) attackChargeGlow.localScale = Vector3.zero;
            if (modelPivot != null)
            {
                modelPivot.localScale = _basePivotScale;
                modelPivot.localRotation = _basePivotRot;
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
            if (IsPaused)
            {
                if (HasSkeletalAnimator) bossAnimator.speed = 0f;
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            // Hit flash HDR overlay decay
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
                ApplyFlashOverlay(_hitFlashTimer > 0f);
            }

            // Glowing elemental mouth / cannon charge orb right before fireball spit / attack release!
            if (_chargeGlowTimer > 0f)
            {
                _chargeGlowTimer = Mathf.Max(0f, _chargeGlowTimer - dt);
                if (attackChargeGlow != null)
                {
                    float u = 1f - (_chargeGlowTimer / Mathf.Max(_chargeGlowDuration, 0.05f));
                    float s = _chargeGlowTimer > 0.01f ? Mathf.Sin(u * Mathf.PI) * 1.35f : 0f;
                    attackChargeGlow.localScale = Vector3.one * s;
                }
            }

            if (IsDefeated)
            {
                if (attackChargeGlow != null) attackChargeGlow.localScale = Vector3.zero;
                if (!HasSkeletalAnimator && modelPivot != null)
                {
                    modelPivot.localRotation = Quaternion.Slerp(modelPivot.localRotation, Quaternion.Euler(72f, 0f, 24f), 2.5f * dt);
                }
                return;
            }

            // Smoothly track hero across the 104m Grand Siege Coliseum
            Vector3 toHeroPlanar = Vector3.forward;
            float distToHero = 18f;
            if (heroTarget != null)
            {
                Vector3 rawToHero = heroTarget.position - transform.position;
                rawToHero.y = 0f;
                distToHero = rawToHero.magnitude;
                if (distToHero > 0.35f)
                {
                    toHeroPlanar = rawToHero / distToHero;
                    Quaternion look = Quaternion.LookRotation(toHeroPlanar, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 5.2f * dt);
                }
            }

            // Active combat pursuit, flanking strafe & pounce lunges across the arena floor!
            _stalkPhase += dt * (0.95f * EnrageMultiplier);
            float movedDist = 0f;

            if (_actionLockTimer <= 0f)
            {
                Vector3 rightVec = new Vector3(toHeroPlanar.z, 0f, -toHeroPlanar.x);
                float strafeSign = Mathf.Sin(_stalkPhase * 0.78f);
                float idealDist = (archetype == BossAnimArchetype.FloatingVoidMonolith || archetype == BossAnimArchetype.HeavyPirateMech) ? 18.5f : 13.5f;
                float radialPull = Mathf.Clamp((distToHero - idealDist) * 0.45f, -3.5f, 6.5f);
                Vector3 moveVel = (toHeroPlanar * radialPull + rightVec * (strafeSign * 6.4f)) * EnrageMultiplier;

                Vector3 nextPos = transform.position + moveVel * dt;
                nextPos.y = _basePos.y;
                // Keep boss safely inside the open central combat ring (radius <= 34m, away from South Gate)
                Vector2 planar = new Vector2(nextPos.x, nextPos.z);
                if (planar.magnitude > 34f)
                {
                    planar = planar.normalized * 34f;
                    nextPos.x = planar.x;
                    nextPos.z = planar.y;
                }
                nextPos.z = Mathf.Max(nextPos.z, -24f);

                movedDist = Vector3.Distance(transform.position, nextPos);
                transform.position = nextPos;
            }
            else if (_pounceLungeTimer > 0f)
            {
                _pounceLungeTimer = Mathf.Max(0f, _pounceLungeTimer - dt);
                // Physical forward lunge / bull-charge / sky-pounce during boss melee & special attacks!
                float minStopDist = _isCurrentActionSpecial ? 2.4f : 4.8f;
                if (_pounceLungeTimer < 0.64f && distToHero > minStopDist)
                {
                    float lungeSpeed = 7.0f;
                    if (_isCurrentActionSpecial && archetype == BossAnimArchetype.EmberDemonHound)
                        lungeSpeed = 18.8f; // Horned Demon Bull-Charge Gore!
                    else if (_isCurrentActionSpecial && (archetype == BossAnimArchetype.FrostApexPredator || archetype == BossAnimArchetype.XenoStalker || archetype == BossAnimArchetype.JumpingSpider))
                        lungeSpeed = 16.8f; // Apex Pounce / Corkscrew Scythe Rend!
                    else if (archetype == BossAnimArchetype.JumpingSpider || archetype == BossAnimArchetype.VolcanicBeast ||
                             archetype == BossAnimArchetype.EmberDemonHound || archetype == BossAnimArchetype.FrostApexPredator ||
                             archetype == BossAnimArchetype.XenoStalker)
                        lungeSpeed = 13.0f;

                    Vector3 nextPos = transform.position + toHeroPlanar * (lungeSpeed * EnrageMultiplier * dt);
                    nextPos.y = _basePos.y;
                    Vector2 planar = new Vector2(nextPos.x, nextPos.z);
                    if (planar.magnitude <= 36f && nextPos.z >= -26f)
                    {
                        transform.position = nextPos;
                    }
                }
            }

            if (_actionLockTimer > 0f)
            {
                _actionLockTimer = Mathf.Max(0f, _actionLockTimer - dt);
            }

            if (HasSkeletalAnimator)
            {
                bool isMoving = movedDist > (1.4f * dt);
                if (_actionLockTimer <= 0f)
                {
                    bossAnimator.speed = isMoving
                        ? Mathf.Lerp(1.18f, 1.52f, EnrageMultiplier - 1.0f)
                        : Mathf.Lerp(1.05f, 1.28f, EnrageMultiplier - 1.0f);
                    PlayBossClip(isMoving ? HashStalk : HashIdle, 0.16f);
                }
                else
                {
                    bossAnimator.speed = Mathf.Lerp(1.08f, 1.35f, EnrageMultiplier - 1.0f);
                }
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
