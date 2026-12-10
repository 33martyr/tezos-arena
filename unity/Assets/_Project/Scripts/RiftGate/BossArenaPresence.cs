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

    public enum BossAttackTier
    {
        Primary = 0,
        Special = 1,
        Tactical = 2,
        Ultimate = 3
    }

    /// <summary>
    /// Drives all 8 skeletal Animator clips (Boss_Idle, Boss_Stalk, Boss_Attack, Boss_Special,
    /// Boss_Dash, Boss_Ultimate, Boss_Hit, Boss_Defeat) and tactical arena maneuvers
    /// (Lateral Flank-Dashes, Backstep Retreat Leaps, Predator Zig-Zag Sprint Rushes, Bull-Charges,
    /// and 3P Co-Op Raid Aggro Target Switching) across ALL 8 real 3D World Bosses!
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
        public float RaidMobilityMultiplier { get; set; } = 1.0f;
        public Transform ActiveCombatTarget => _aggroTarget != null ? _aggroTarget : heroTarget;
        public string ActiveAggroCallsign { get; private set; } = "YOU";

        public Vector3 AttackMuzzlePosition =>
            attackMuzzleBone != null
                ? attackMuzzleBone.position
                : (transform.position + transform.rotation * new Vector3(0f, 2.8f, 2.4f));

        public Vector3 SecondaryMuzzlePosition =>
            secondaryAttackBone != null
                ? secondaryAttackBone.position
                : AttackMuzzlePosition;

        public BossAttackTier CurrentAttackTier => _currentAttackTier;
        public bool IsSpecialActionActive => (_currentAttackTier == BossAttackTier.Special || _currentAttackTier == BossAttackTier.Ultimate) && _actionLockTimer > 0f;
        public bool IsLungingMeleeActive => !IsDefeated && _pounceLungeTimer > 0.04f && _pounceLungeTimer < 0.72f;
        public bool IsDashing => !IsDefeated && _dashTimer > 0f;

        private static readonly int HashIdle     = Animator.StringToHash("Boss_Idle");
        private static readonly int HashStalk    = Animator.StringToHash("Boss_Stalk");
        private static readonly int HashAttack   = Animator.StringToHash("Boss_Attack");
        private static readonly int HashSpecial  = Animator.StringToHash("Boss_Special");
        private static readonly int HashDash     = Animator.StringToHash("Boss_Dash");
        private static readonly int HashUltimate = Animator.StringToHash("Boss_Ultimate");
        private static readonly int HashHit      = Animator.StringToHash("Boss_Hit");
        private static readonly int HashDefeat   = Animator.StringToHash("Boss_Defeat");

        private Transform _aggroTarget;
        private Vector3 _basePos;
        private Vector3 _basePivotScale = Vector3.one;
        private Quaternion _basePivotRot = Quaternion.identity;
        private float _hitFlashTimer;
        private float _actionLockTimer;
        private float _chargeGlowTimer;
        private float _chargeGlowDuration = 0.30f;
        private float _chargeGlowPeakScale = 1.35f;
        private float _pounceLungeTimer;
        private BossAttackTier _currentAttackTier;

        // Tactical movement state machine (Flank-Dash, Backstep Leap, Zig-Zag Rush, Orbit Prowl)
        private float _dashTimer;
        private float _dashCooldown = 2.4f;
        private Vector3 _dashVelocity;
        private float _zigZagRushTimer;
        private float _zigZagCooldown = 4.2f;
        private float _strafeSign = 1f;
        private float _stalkPhase;
        private int _accumulatedHitsSinceDash;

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
            _aggroTarget = heroTarget;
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

        public void SetAggroTarget(Transform target, string callsign)
        {
            _aggroTarget = target != null ? target : heroTarget;
            ActiveAggroCallsign = string.IsNullOrEmpty(callsign) ? "YOU" : callsign;
        }

        public void TriggerHitFlash()
        {
            _hitFlashTimer = 0.14f;
        }

        public void TriggerHitReact(bool heavyHit)
        {
            _hitFlashTimer = heavyHit ? 0.22f : 0.14f;
            if (IsDefeated) return;

            _accumulatedHitsSinceDash++;
            // Reactive Evasive Flank-Dash when taking concentrated gunfire (especially in 3P Co-Op Raid!)
            int evadeThreshold = RaidMobilityMultiplier > 1.05f ? 7 : 10;
            if (_accumulatedHitsSinceDash >= evadeThreshold && _actionLockTimer <= 0.10f && _dashTimer <= 0f && _dashCooldown <= 0f)
            {
                _accumulatedHitsSinceDash = 0;
                TriggerTacticalDash(isBackstep: false, forceSideSign: Random.value < 0.5f ? -1f : 1f);
                return;
            }

            if (!heavyHit || _actionLockTimer > 0.25f || _dashTimer > 0f) return;
            if (HasSkeletalAnimator)
            {
                _actionLockTimer = 0.42f;
                PlayBossClip(HashHit, 0.05f, forceRestart: true);
            }
        }

        public void TriggerAttackAnim(bool isSpecial)
        {
            TriggerAttackAnim(isSpecial ? BossAttackTier.Special : BossAttackTier.Primary);
        }

        public void TriggerAttackAnim(BossAttackTier tier)
        {
            if (IsDefeated) return;
            _currentAttackTier = tier;
            _dashTimer = 0f;
            _zigZagRushTimer = 0f;

            switch (tier)
            {
                case BossAttackTier.Ultimate:
                    _actionLockTimer = 1.52f;
                    _chargeGlowDuration = 0.54f;
                    _chargeGlowTimer = 0.54f;
                    _chargeGlowPeakScale = 1.92f;
                    _pounceLungeTimer = 0.92f;
                    if (HasSkeletalAnimator) PlayBossClip(HashUltimate, 0.08f, forceRestart: true);
                    break;

                case BossAttackTier.Special:
                    _actionLockTimer = 1.26f;
                    _chargeGlowDuration = 0.42f;
                    _chargeGlowTimer = 0.42f;
                    _chargeGlowPeakScale = 1.50f;
                    _pounceLungeTimer = 0.86f;
                    if (HasSkeletalAnimator) PlayBossClip(HashSpecial, 0.07f, forceRestart: true);
                    break;

                case BossAttackTier.Tactical:
                    _actionLockTimer = 0.78f;
                    _chargeGlowDuration = 0.24f;
                    _chargeGlowTimer = 0.24f;
                    _chargeGlowPeakScale = 1.25f;
                    _pounceLungeTimer = 0.38f;
                    if (HasSkeletalAnimator) PlayBossClip(HashAttack, 0.06f, forceRestart: true);
                    break;

                default:
                    _actionLockTimer = 0.92f;
                    _chargeGlowDuration = 0.30f;
                    _chargeGlowTimer = 0.30f;
                    _chargeGlowPeakScale = 1.35f;
                    _pounceLungeTimer = 0.44f;
                    if (HasSkeletalAnimator) PlayBossClip(HashAttack, 0.07f, forceRestart: true);
                    break;
            }
        }

        public bool TriggerTacticalDash(bool isBackstep = false, float forceSideSign = 0f)
        {
            if (IsDefeated || _actionLockTimer > 0.15f || _dashTimer > 0f) return false;

            Transform tgt = ActiveCombatTarget;
            Vector3 toTarget = tgt != null ? (tgt.position - transform.position) : transform.forward;
            toTarget.y = 0f;
            Vector3 fwd = toTarget.sqrMagnitude > 0.05f ? toTarget.normalized : transform.forward;
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            float side = Mathf.Abs(forceSideSign) > 0.1f ? Mathf.Sign(forceSideSign) : (_strafeSign >= 0f ? 1f : -1f);
            _strafeSign = -side; // Flip orbit direction after every tactical dash for unpredictable footwork!

            float baseDashSpeed = (archetype == BossAnimArchetype.JumpingSpider ||
                                   archetype == BossAnimArchetype.EmberDemonHound ||
                                   archetype == BossAnimArchetype.FrostApexPredator ||
                                   archetype == BossAnimArchetype.XenoStalker) ? 20.5f : 16.5f;
            float speed = baseDashSpeed * Mathf.Lerp(1.0f, 1.32f, EnrageMultiplier - 1.0f) * RaidMobilityMultiplier;

            if (isBackstep)
            {
                _dashVelocity = (-fwd * 0.82f + right * (side * 0.56f)).normalized * (speed * 0.92f);
                _dashTimer = 0.48f;
            }
            else
            {
                // Flanking diagonal arc dash around the target!
                _dashVelocity = (right * (side * 0.88f) + fwd * 0.38f).normalized * speed;
                _dashTimer = 0.54f;
            }

            _dashCooldown = (RaidMobilityMultiplier > 1.05f ? 2.5f : 3.4f) / Mathf.Max(EnrageMultiplier, 1f);
            if (HasSkeletalAnimator)
            {
                PlayBossClip(HashDash, 0.06f, forceRestart: true);
            }
            return true;
        }

        public void TriggerDefeat()
        {
            if (IsDefeated) return;
            IsDefeated = true;
            _actionLockTimer = 99f;
            _dashTimer = 0f;
            _zigZagRushTimer = 0f;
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
            _aggroTarget = heroTarget;
            ActiveAggroCallsign = "YOU";
            _hitFlashTimer = 0f;
            _actionLockTimer = 0f;
            _chargeGlowTimer = 0f;
            _pounceLungeTimer = 0f;
            _dashTimer = 0f;
            _dashCooldown = 2.0f;
            _zigZagRushTimer = 0f;
            _zigZagCooldown = 3.8f;
            _accumulatedHitsSinceDash = 0;
            _currentAttackTier = BossAttackTier.Primary;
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

        private Vector3 ClampArenaPosition(Vector3 pos)
        {
            pos.y = _basePos.y;
            Vector2 planar = new Vector2(pos.x, pos.z);
            if (planar.magnitude > 36f)
            {
                planar = planar.normalized * 36f;
                pos.x = planar.x;
                pos.z = planar.y;
            }
            pos.z = Mathf.Max(pos.z, -26f);
            return pos;
        }

        private void Update()
        {
            if (IsPaused)
            {
                if (HasSkeletalAnimator) bossAnimator.speed = 0f;
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - dt);
                ApplyFlashOverlay(_hitFlashTimer > 0f);
            }

            if (_chargeGlowTimer > 0f)
            {
                _chargeGlowTimer = Mathf.Max(0f, _chargeGlowTimer - dt);
                if (attackChargeGlow != null)
                {
                    float u = 1f - (_chargeGlowTimer / Mathf.Max(_chargeGlowDuration, 0.05f));
                    float s = _chargeGlowTimer > 0.01f ? Mathf.Sin(u * Mathf.PI) * _chargeGlowPeakScale : 0f;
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

            if (_dashCooldown > 0f) _dashCooldown = Mathf.Max(0f, _dashCooldown - dt);
            if (_zigZagCooldown > 0f) _zigZagCooldown = Mathf.Max(0f, _zigZagCooldown - dt);

            // Track active raid aggro target across the 104m Grand Siege Coliseum
            Transform targetTf = ActiveCombatTarget;
            Vector3 toTargetPlanar = Vector3.forward;
            float distToTarget = 18f;
            if (targetTf != null)
            {
                Vector3 rawToTarget = targetTf.position - transform.position;
                rawToTarget.y = 0f;
                distToTarget = rawToTarget.magnitude;
                if (distToTarget > 0.35f)
                {
                    toTargetPlanar = rawToTarget / distToTarget;
                    float turnSpeed = (_dashTimer > 0f ? 9.5f : 6.4f) * RaidMobilityMultiplier;
                    Quaternion look = Quaternion.LookRotation(toTargetPlanar, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * dt);
                }
            }

            _stalkPhase += dt * (1.15f * EnrageMultiplier * RaidMobilityMultiplier);
            float movedDist = 0f;
            Vector3 rightVec = new Vector3(toTargetPlanar.z, 0f, -toTargetPlanar.x);

            // 1. ACTIVE EVASIVE FLANK-DASH OR BACKSTEP RETREAT LEAP!
            if (_dashTimer > 0f)
            {
                _dashTimer = Mathf.Max(0f, _dashTimer - dt);
                float ease = Mathf.Clamp01(_dashTimer / 0.54f);
                Vector3 nextPos = ClampArenaPosition(transform.position + _dashVelocity * (Mathf.Lerp(0.45f, 1.15f, ease) * dt));
                movedDist = Vector3.Distance(transform.position, nextPos);
                transform.position = nextPos;
            }
            // 2. FREE TACTICAL MANEUVERING (Zig-Zag Predator Rush, Backstep Leaps, Flank Dashes, Orbit Prowl)
            else if (_actionLockTimer <= 0f)
            {
                bool isRangedArchetype = (archetype == BossAnimArchetype.HeavyPirateMech ||
                                          archetype == BossAnimArchetype.GlacialColossus ||
                                          archetype == BossAnimArchetype.FloatingVoidMonolith);

                // Autonomous tactical maneuvers!
                if (_dashCooldown <= 0f && isRangedArchetype && distToTarget < 8.4f)
                {
                    // Ranged warlord/monolith leaps backward out of close-quarters pressure!
                    TriggerTacticalDash(isBackstep: true);
                }
                else if (_dashCooldown <= 0f && distToTarget < 24f && Random.value < (0.55f * dt * EnrageMultiplier * RaidMobilityMultiplier))
                {
                    // Spontaneous lateral flank-dash to break player reticle!
                    TriggerTacticalDash(isBackstep: false);
                }
                else if (_zigZagRushTimer <= 0f && _zigZagCooldown <= 0f && (!isRangedArchetype && distToTarget > 17.5f || distToTarget > 26f))
                {
                    // Initiate high-speed Zig-Zag Predator Gap-Closer Rush!
                    _zigZagRushTimer = 1.65f;
                    _zigZagCooldown = (RaidMobilityMultiplier > 1.05f ? 4.2f : 5.6f) / Mathf.Max(EnrageMultiplier, 1f);
                }

                Vector3 moveVel;
                if (_zigZagRushTimer > 0f)
                {
                    _zigZagRushTimer = Mathf.Max(0f, _zigZagRushTimer - dt);
                    float weave = Mathf.Sin(Time.time * 8.2f) * 11.5f;
                    float rushInward = distToTarget > 7.5f ? 12.0f : 2.0f;
                    moveVel = (toTargetPlanar * rushInward + rightVec * weave) * (EnrageMultiplier * RaidMobilityMultiplier);
                }
                else
                {
                    float idealDist = isRangedArchetype ? 18.0f : 12.2f;
                    float radialPull = Mathf.Clamp((distToTarget - idealDist) * 0.62f, -5.2f, 8.4f);
                    float orbitSpeed = (7.6f + Mathf.Sin(_stalkPhase * 1.4f) * 2.4f) * _strafeSign;
                    moveVel = (toTargetPlanar * radialPull + rightVec * orbitSpeed) * (EnrageMultiplier * RaidMobilityMultiplier);
                }

                Vector3 nextPos = ClampArenaPosition(transform.position + moveVel * dt);
                movedDist = Vector3.Distance(transform.position, nextPos);
                transform.position = nextPos;
            }
            // 3. ATTACK LUNGE / BULL-CHARGE / SKY-POUNCE / CYCLONE ADVANCE!
            else if (_pounceLungeTimer > 0f)
            {
                _pounceLungeTimer = Mathf.Max(0f, _pounceLungeTimer - dt);
                bool isHeavyCharge = (_currentAttackTier == BossAttackTier.Special || _currentAttackTier == BossAttackTier.Ultimate);
                float minStopDist = isHeavyCharge ? 2.2f : 4.6f;
                if (_pounceLungeTimer < 0.70f && distToTarget > minStopDist)
                {
                    float lungeSpeed = 7.8f;
                    if (_currentAttackTier == BossAttackTier.Special && archetype == BossAnimArchetype.EmberDemonHound)
                        lungeSpeed = 19.5f; // Horned Demon Bull-Charge Gore!
                    else if (_currentAttackTier == BossAttackTier.Ultimate &&
                             (archetype == BossAnimArchetype.HeavyPirateMech || archetype == BossAnimArchetype.EmberDemonHound ||
                              archetype == BossAnimArchetype.FrostApexPredator || archetype == BossAnimArchetype.XenoStalker))
                        lungeSpeed = 14.5f; // Advancing 360° Cyclone Spin!
                    else if (isHeavyCharge && (archetype == BossAnimArchetype.FrostApexPredator || archetype == BossAnimArchetype.XenoStalker || archetype == BossAnimArchetype.JumpingSpider))
                        lungeSpeed = 17.5f; // Apex Pounce / Corkscrew Scythe Rend!
                    else if (archetype == BossAnimArchetype.JumpingSpider || archetype == BossAnimArchetype.VolcanicBeast ||
                             archetype == BossAnimArchetype.EmberDemonHound || archetype == BossAnimArchetype.FrostApexPredator ||
                             archetype == BossAnimArchetype.XenoStalker)
                        lungeSpeed = 13.5f;

                    Vector3 nextPos = ClampArenaPosition(transform.position + toTargetPlanar * (lungeSpeed * EnrageMultiplier * RaidMobilityMultiplier * dt));
                    transform.position = nextPos;
                }
            }

            if (_actionLockTimer > 0f)
            {
                _actionLockTimer = Mathf.Max(0f, _actionLockTimer - dt);
            }

            if (HasSkeletalAnimator)
            {
                if (_dashTimer > 0f)
                {
                    bossAnimator.speed = 1.25f * RaidMobilityMultiplier;
                    PlayBossClip(HashDash, 0.06f);
                }
                else if (_actionLockTimer <= 0f)
                {
                    bool isMoving = movedDist > (1.3f * dt);
                    float sprintBoost = _zigZagRushTimer > 0f ? 1.25f : 1.0f;
                    bossAnimator.speed = (isMoving
                        ? Mathf.Lerp(1.20f, 1.56f, EnrageMultiplier - 1.0f)
                        : Mathf.Lerp(1.06f, 1.30f, EnrageMultiplier - 1.0f)) * sprintBoost * Mathf.Lerp(1f, RaidMobilityMultiplier, 0.6f);
                    PlayBossClip(isMoving ? HashStalk : HashIdle, 0.14f);
                }
                else
                {
                    float tierBoost = _currentAttackTier == BossAttackTier.Tactical ? 1.22f : 1.0f;
                    bossAnimator.speed = Mathf.Lerp(1.08f, 1.36f, EnrageMultiplier - 1.0f) * tierBoost;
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
