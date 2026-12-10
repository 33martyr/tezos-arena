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

    public enum BossManeuverType
    {
        OrbitClockwise = 0,
        OrbitCounterClockwise = 1,
        ZigZagSerpentineRush = 2,
        DiagonalAmbushDash = 3,
        FeintDoubleDash = 4,
        BackstepRetreatLeap = 5,
        WideFlankSprint = 6,
        CoiledStalkFakeout = 7
    }

    /// <summary>
    /// Drives all 8 skeletal Animator clips (Boss_Idle, Boss_Stalk, Boss_Attack, Boss_Special,
    /// Boss_Dash, Boss_Ultimate, Boss_Hit, Boss_Defeat) and an unpredictable Fisher-Yates shuffled
    /// 8-Maneuver Tactical Footwork Director (Orbit CW, Orbit CCW, Serpentine Zig-Zag Rush,
    /// Diagonal Ambush Cut, Feint Double-Dash, Backstep Leap, Wide Flank Sprint, Coiled Fakeout)
    /// so no boss ever repeats the same movement pattern twice!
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
        public BossManeuverType CurrentManeuver => _activeManeuver;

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
        public bool IsChilled => _cryoChillTimer > 0f;
        public float ChillSpeedMultiplier => _cryoChillTimer > 0f ? 0.82f : 1.0f;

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
        private float _lungeSteerBias;
        private BossAttackTier _currentAttackTier;

        // Zero-GC Fisher-Yates Shuffled 8-Maneuver Deck (re-shuffled every cycle so sequences always rotate randomly!)
        private readonly BossManeuverType[] _maneuverDeck = new BossManeuverType[8];
        private int _maneuverCursor = 8;
        private BossManeuverType _activeManeuver = BossManeuverType.OrbitClockwise;
        private BossManeuverType _lastManeuver = BossManeuverType.CoiledStalkFakeout;
        private float _maneuverTimer;
        private float _maneuverSpeedScale = 1.0f;
        private float _maneuverDistJitter;
        private float _zigZagFreq = 8.0f;
        private float _zigZagPhaseOffset;

        // Dash & Feint Double-Dash state
        private float _dashTimer;
        private float _dashDuration = 0.52f;
        private float _dashCooldown = 1.4f;
        private Vector3 _dashVelocity;
        private bool _pendingSecondFeintDash;
        private float _feintFirstSideSign = 1f;
        private float _strafeSign = 1f;
        private float _stalkPhase;
        private float _cryoChillTimer;
        private int _accumulatedHitsSinceDash;
        private int _nextEvadeHitThreshold = 7;

        private int _currentAnimHash;
        private bool _hasBaseTintOverride;
        private Color _baseTintOverride = Color.white;
        private MaterialPropertyBlock _mpb;
        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private bool HasSkeletalAnimator =>
            bossAnimator != null &&
            bossAnimator.isActiveAndEnabled &&
            bossAnimator.runtimeAnimatorController != null;

        private bool IsRangedArchetype =>
            archetype == BossAnimArchetype.HeavyPirateMech ||
            archetype == BossAnimArchetype.GlacialColossus ||
            archetype == BossAnimArchetype.FloatingVoidMonolith;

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
            ReshuffleManeuverDeck();
            RollNextEvadeThreshold();
        }

        private void OnEnable()
        {
            ReshuffleManeuverDeck();
            AdvanceToNextRandomManeuver(0f);
            if (HasSkeletalAnimator && !IsDefeated)
            {
                _currentAnimHash = HashIdle;
                bossAnimator.Play(HashIdle, 0, 0f);
            }
        }

        private void RollNextEvadeThreshold()
        {
            int minHits = RaidMobilityMultiplier > 1.05f ? 5 : 6;
            int maxHits = RaidMobilityMultiplier > 1.05f ? 10 : 13;
            _nextEvadeHitThreshold = Random.Range(minHits, maxHits + 1);
        }

        /// <summary>
        /// Fisher-Yates shuffles all 8 tactical movement maneuvers into a brand-new random order
        /// and ensures the first maneuver of the new deck never duplicates the final maneuver of the previous deck.
        /// </summary>
        public void ReshuffleManeuverDeck()
        {
            _maneuverDeck[0] = BossManeuverType.OrbitClockwise;
            _maneuverDeck[1] = BossManeuverType.OrbitCounterClockwise;
            _maneuverDeck[2] = BossManeuverType.ZigZagSerpentineRush;
            _maneuverDeck[3] = BossManeuverType.DiagonalAmbushDash;
            _maneuverDeck[4] = BossManeuverType.FeintDoubleDash;
            _maneuverDeck[5] = BossManeuverType.BackstepRetreatLeap;
            _maneuverDeck[6] = BossManeuverType.WideFlankSprint;
            _maneuverDeck[7] = IsRangedArchetype ? BossManeuverType.CoiledStalkFakeout : BossManeuverType.ZigZagSerpentineRush;

            for (int i = _maneuverDeck.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                BossManeuverType tmp = _maneuverDeck[i];
                _maneuverDeck[i] = _maneuverDeck[j];
                _maneuverDeck[j] = tmp;
            }

            if (_maneuverDeck[0] == _lastManeuver)
            {
                int swapIdx = Random.Range(1, _maneuverDeck.Length);
                BossManeuverType tmp = _maneuverDeck[0];
                _maneuverDeck[0] = _maneuverDeck[swapIdx];
                _maneuverDeck[swapIdx] = tmp;
            }

            _maneuverCursor = 0;
        }

        private void AdvanceToNextRandomManeuver(float currentDistToTarget)
        {
            if (_maneuverCursor >= _maneuverDeck.Length)
            {
                ReshuffleManeuverDeck();
            }

            BossManeuverType picked = _maneuverDeck[_maneuverCursor++];
            // Contextual smart adaptation while preserving randomness:
            // If target is already far (> 25m), turn a Backstep into an aggressive Serpentine Rush or Ambush Dash!
            if (picked == BossManeuverType.BackstepRetreatLeap && currentDistToTarget > 24f)
            {
                picked = Random.value < 0.5f ? BossManeuverType.ZigZagSerpentineRush : BossManeuverType.DiagonalAmbushDash;
            }
            // If ranged boss is crowded very close (< 7.8m), bias spontaneously toward Backstep or Feint Double-Dash!
            else if (IsRangedArchetype && currentDistToTarget > 0.1f && currentDistToTarget < 7.8f && Random.value < 0.55f)
            {
                picked = Random.value < 0.6f ? BossManeuverType.BackstepRetreatLeap : BossManeuverType.FeintDoubleDash;
            }

            _lastManeuver = picked;
            _activeManeuver = picked;
            _maneuverSpeedScale = Random.Range(0.84f, 1.24f);
            _maneuverDistJitter = Random.Range(-3.6f, 3.8f);
            _zigZagFreq = Random.Range(6.4f, 10.2f);
            _zigZagPhaseOffset = Random.Range(0f, Mathf.PI * 2f);

            float tempoDiv = Mathf.Max(1f, EnrageMultiplier * Mathf.Lerp(1f, RaidMobilityMultiplier, 0.5f));

            switch (picked)
            {
                case BossManeuverType.OrbitClockwise:
                    _strafeSign = 1f;
                    _maneuverTimer = Random.Range(0.85f, 1.75f) / tempoDiv;
                    break;

                case BossManeuverType.OrbitCounterClockwise:
                    _strafeSign = -1f;
                    _maneuverTimer = Random.Range(0.85f, 1.75f) / tempoDiv;
                    break;

                case BossManeuverType.ZigZagSerpentineRush:
                    _maneuverTimer = Random.Range(1.15f, 1.95f) / tempoDiv;
                    break;

                case BossManeuverType.WideFlankSprint:
                    _strafeSign = Random.value < 0.5f ? -1f : 1f;
                    _maneuverTimer = Random.Range(0.95f, 1.65f) / tempoDiv;
                    break;

                case BossManeuverType.CoiledStalkFakeout:
                    // Brief coiled pause tracking the player before exploding into the next move!
                    _maneuverTimer = Random.Range(0.38f, 0.72f) / tempoDiv;
                    break;

                case BossManeuverType.DiagonalAmbushDash:
                    _maneuverTimer = 0.75f;
                    TriggerTacticalDash(isBackstep: false, forceSideSign: Random.value < 0.5f ? -1f : 1f, inwardBias: 0.62f);
                    break;

                case BossManeuverType.BackstepRetreatLeap:
                    _maneuverTimer = 0.72f;
                    TriggerTacticalDash(isBackstep: true, forceSideSign: Random.value < 0.5f ? -1f : 1f);
                    break;

                case BossManeuverType.FeintDoubleDash:
                    // Fake-out juke one way -> immediately snap-dash the opposite direction!
                    _maneuverTimer = 0.96f;
                    _feintFirstSideSign = Random.value < 0.5f ? -1f : 1f;
                    _pendingSecondFeintDash = true;
                    StartDashVector(_feintFirstSideSign, isBackstep: false, duration: 0.28f, speedScale: 0.92f, inwardBias: 0.15f);
                    break;
            }
        }

        public void SetAggroTarget(Transform target, string callsign)
        {
            _aggroTarget = target != null ? target : heroTarget;
            ActiveAggroCallsign = string.IsNullOrEmpty(callsign) ? "YOU" : callsign;
        }

        public void ApplyCryoChill(float duration)
        {
            if (IsDefeated) return;
            _cryoChillTimer = Mathf.Max(_cryoChillTimer, duration);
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
            if (_accumulatedHitsSinceDash >= _nextEvadeHitThreshold && _actionLockTimer <= 0.10f && _dashTimer <= 0f && _dashCooldown <= 0f)
            {
                _accumulatedHitsSinceDash = 0;
                RollNextEvadeThreshold();

                // Unpredictable reactive evasion: randomly pick Left Flank, Right Flank, Feint Double-Dash, or Backstep!
                float roll = Random.value;
                float side = Random.value < 0.5f ? -1f : 1f;
                if (roll < 0.28f)
                {
                    _feintFirstSideSign = side;
                    _pendingSecondFeintDash = true;
                    StartDashVector(side, isBackstep: false, duration: 0.26f, speedScale: 0.95f, inwardBias: 0.18f);
                }
                else if (roll < 0.48f && IsRangedArchetype)
                {
                    TriggerTacticalDash(isBackstep: true, forceSideSign: side);
                }
                else
                {
                    TriggerTacticalDash(isBackstep: false, forceSideSign: side, inwardBias: Random.Range(0.20f, 0.55f));
                }
                return;
            }

            if (!heavyHit || _actionLockTimer > 0.25f || _dashTimer > 0f) return;
            if (HasSkeletalAnimator)
            {
                _actionLockTimer = 0.40f;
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
            _pendingSecondFeintDash = false;
            // Randomize slight lateral curve on lunges/charges so charges aren't robotic straight lines
            _lungeSteerBias = Random.Range(-0.22f, 0.22f);

            switch (tier)
            {
                case BossAttackTier.Ultimate:
                    _actionLockTimer = 1.48f;
                    _chargeGlowDuration = 0.52f;
                    _chargeGlowTimer = 0.52f;
                    _chargeGlowPeakScale = 1.92f;
                    _pounceLungeTimer = 0.90f;
                    if (HasSkeletalAnimator) PlayBossClip(HashUltimate, 0.08f, forceRestart: true);
                    break;

                case BossAttackTier.Special:
                    _actionLockTimer = 1.24f;
                    _chargeGlowDuration = 0.40f;
                    _chargeGlowTimer = 0.40f;
                    _chargeGlowPeakScale = 1.50f;
                    _pounceLungeTimer = 0.84f;
                    if (HasSkeletalAnimator) PlayBossClip(HashSpecial, 0.07f, forceRestart: true);
                    break;

                case BossAttackTier.Tactical:
                    _actionLockTimer = 0.76f;
                    _chargeGlowDuration = 0.23f;
                    _chargeGlowTimer = 0.23f;
                    _chargeGlowPeakScale = 1.25f;
                    _pounceLungeTimer = 0.38f;
                    if (HasSkeletalAnimator) PlayBossClip(HashAttack, 0.06f, forceRestart: true);
                    break;

                default:
                    _actionLockTimer = 0.90f;
                    _chargeGlowDuration = 0.29f;
                    _chargeGlowTimer = 0.29f;
                    _chargeGlowPeakScale = 1.35f;
                    _pounceLungeTimer = 0.44f;
                    if (HasSkeletalAnimator) PlayBossClip(HashAttack, 0.07f, forceRestart: true);
                    break;
            }
        }

        public bool TriggerTacticalDash(bool isBackstep = false, float forceSideSign = 0f, float inwardBias = 0.38f)
        {
            if (IsDefeated || _actionLockTimer > 0.15f || _dashTimer > 0f) return false;
            float side = Mathf.Abs(forceSideSign) > 0.1f ? Mathf.Sign(forceSideSign) : (Random.value < 0.5f ? -1f : 1f);
            _pendingSecondFeintDash = false;
            StartDashVector(side, isBackstep, isBackstep ? 0.46f : Random.Range(0.44f, 0.58f), Random.Range(0.92f, 1.14f), inwardBias);
            return true;
        }

        private void StartDashVector(float side, bool isBackstep, float duration, float speedScale, float inwardBias)
        {
            Transform tgt = ActiveCombatTarget;
            Vector3 toTarget = tgt != null ? (tgt.position - transform.position) : transform.forward;
            toTarget.y = 0f;
            Vector3 fwd = toTarget.sqrMagnitude > 0.05f ? toTarget.normalized : transform.forward;
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);

            _strafeSign = Random.value < 0.7f ? -side : side;

            float baseDashSpeed = (archetype == BossAnimArchetype.JumpingSpider ||
                                   archetype == BossAnimArchetype.EmberDemonHound ||
                                   archetype == BossAnimArchetype.FrostApexPredator ||
                                   archetype == BossAnimArchetype.XenoStalker) ? 21.0f : 17.0f;
            float speed = baseDashSpeed * speedScale * Mathf.Lerp(1.0f, 1.32f, EnrageMultiplier - 1.0f) * RaidMobilityMultiplier;

            if (isBackstep)
            {
                _dashVelocity = (-fwd * Random.Range(0.72f, 0.90f) + right * (side * Random.Range(0.40f, 0.68f))).normalized * (speed * 0.94f);
            }
            else
            {
                _dashVelocity = (right * (side * Random.Range(0.74f, 0.96f)) + fwd * inwardBias).normalized * speed;
            }

            _dashDuration = Mathf.Max(0.20f, duration);
            _dashTimer = _dashDuration;
            _dashCooldown = (RaidMobilityMultiplier > 1.05f ? Random.Range(1.6f, 2.5f) : Random.Range(2.1f, 3.2f)) / Mathf.Max(EnrageMultiplier, 1f);
            if (HasSkeletalAnimator)
            {
                PlayBossClip(HashDash, 0.05f, forceRestart: true);
            }
        }

        public void TriggerDefeat()
        {
            if (IsDefeated) return;
            IsDefeated = true;
            _actionLockTimer = 99f;
            _dashTimer = 0f;
            _pendingSecondFeintDash = false;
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
            _pendingSecondFeintDash = false;
            _dashCooldown = Random.Range(1.1f, 2.0f);
            _cryoChillTimer = 0f;
            _accumulatedHitsSinceDash = 0;
            _currentAttackTier = BossAttackTier.Primary;
            transform.position = _basePos;
            ReshuffleManeuverDeck();
            AdvanceToNextRandomManeuver(18f);
            RollNextEvadeThreshold();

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
            if (planar.magnitude > 36.5f)
            {
                planar = planar.normalized * 36.5f;
                pos.x = planar.x;
                pos.z = planar.y;
                // Bounce orbit sign naturally if reaching outer coliseum ring
                _strafeSign = -_strafeSign;
            }
            if (pos.z < -26f)
            {
                pos.z = -26f;
                _strafeSign = -_strafeSign;
            }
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
            if (_cryoChillTimer > 0f) _cryoChillTimer = Mathf.Max(0f, _cryoChillTimer - dt);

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
                    float turnSpeed = (_dashTimer > 0f ? 10.5f : 6.8f) * RaidMobilityMultiplier;
                    Quaternion look = Quaternion.LookRotation(toTargetPlanar, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, turnSpeed * dt);
                }
            }

            _stalkPhase += dt * (1.20f * EnrageMultiplier * RaidMobilityMultiplier);
            float movedDist = 0f;
            Vector3 rightVec = new Vector3(toTargetPlanar.z, 0f, -toTargetPlanar.x);

            // 1. ACTIVE FLANK-DASH / FEINT DOUBLE-DASH / BACKSTEP LEAP!
            if (_dashTimer > 0f)
            {
                _dashTimer = Mathf.Max(0f, _dashTimer - dt);
                float ease = Mathf.Clamp01(_dashTimer / _dashDuration);
                Vector3 nextPos = ClampArenaPosition(transform.position + _dashVelocity * (Mathf.Lerp(0.50f, 1.18f, ease) * ChillSpeedMultiplier * dt));
                movedDist = Vector3.Distance(transform.position, nextPos);
                transform.position = nextPos;

                // Chain second opposite snap-dash on FeintDoubleDash!
                if (_dashTimer <= 0f && _pendingSecondFeintDash && _actionLockTimer <= 0.05f)
                {
                    _pendingSecondFeintDash = false;
                    StartDashVector(-_feintFirstSideSign, isBackstep: false, duration: 0.48f, speedScale: 1.16f, inwardBias: 0.42f);
                }
            }
            // 2. SHUFFLED 8-MANEUVER TACTICAL FOOTWORK DIRECTOR!
            else if (_actionLockTimer <= 0f)
            {
                _maneuverTimer -= dt;
                if (_maneuverTimer <= 0f)
                {
                    AdvanceToNextRandomManeuver(distToTarget);
                }

                // If AdvanceToNextRandomManeuver just kicked off a Dash, move on the next frame cleanly
                if (_dashTimer <= 0f)
                {
                    Vector3 moveVel = Vector3.zero;
                    float mobScale = EnrageMultiplier * RaidMobilityMultiplier * _maneuverSpeedScale * ChillSpeedMultiplier;

                    switch (_activeManeuver)
                    {
                        case BossManeuverType.ZigZagSerpentineRush:
                            float weave = Mathf.Sin(Time.time * _zigZagFreq + _zigZagPhaseOffset) * 12.2f;
                            float rushInward = distToTarget > 6.8f ? 11.8f : 1.5f;
                            moveVel = (toTargetPlanar * rushInward + rightVec * weave) * mobScale;
                            break;

                        case BossManeuverType.WideFlankSprint:
                            float flankIdeal = (IsRangedArchetype ? 19.5f : 14.0f) + _maneuverDistJitter;
                            float flankPull = Mathf.Clamp((distToTarget - flankIdeal) * 0.55f, -4.5f, 7.5f);
                            moveVel = (toTargetPlanar * flankPull + rightVec * (12.4f * _strafeSign)) * mobScale;
                            break;

                        case BossManeuverType.CoiledStalkFakeout:
                            // Menacing coiled tracking pause (very subtle micro-step) before lunging/attacking!
                            moveVel = rightVec * (1.2f * _strafeSign);
                            break;

                        default:
                            float idealDist = Mathf.Max(7.0f, (IsRangedArchetype ? 17.8f : 12.2f) + _maneuverDistJitter);
                            float radialPull = Mathf.Clamp((distToTarget - idealDist) * 0.68f, -5.8f, 8.8f);
                            float orbitSpeed = (7.8f + Mathf.Sin(_stalkPhase * 1.7f) * 2.6f) * _strafeSign;
                            moveVel = (toTargetPlanar * radialPull + rightVec * orbitSpeed) * mobScale;
                            break;
                    }

                    Vector3 nextPos = ClampArenaPosition(transform.position + moveVel * dt);
                    movedDist = Vector3.Distance(transform.position, nextPos);
                    transform.position = nextPos;
                }
            }
            // 3. ATTACK LUNGE / BULL-CHARGE / SKY-POUNCE / CYCLONE ADVANCE (with subtle curved steer bias)!
            else if (_pounceLungeTimer > 0f)
            {
                _pounceLungeTimer = Mathf.Max(0f, _pounceLungeTimer - dt);
                bool isHeavyCharge = (_currentAttackTier == BossAttackTier.Special || _currentAttackTier == BossAttackTier.Ultimate);
                float minStopDist = isHeavyCharge ? 2.2f : 4.6f;
                if (_pounceLungeTimer < 0.70f && distToTarget > minStopDist)
                {
                    float lungeSpeed = 7.8f;
                    if (_currentAttackTier == BossAttackTier.Special && archetype == BossAnimArchetype.EmberDemonHound)
                        lungeSpeed = 19.5f;
                    else if (_currentAttackTier == BossAttackTier.Ultimate &&
                             (archetype == BossAnimArchetype.HeavyPirateMech || archetype == BossAnimArchetype.EmberDemonHound ||
                              archetype == BossAnimArchetype.FrostApexPredator || archetype == BossAnimArchetype.XenoStalker))
                        lungeSpeed = 14.5f;
                    else if (isHeavyCharge && (archetype == BossAnimArchetype.FrostApexPredator || archetype == BossAnimArchetype.XenoStalker || archetype == BossAnimArchetype.JumpingSpider))
                        lungeSpeed = 17.5f;
                    else if (!IsRangedArchetype)
                        lungeSpeed = 13.5f;

                    Vector3 lungeDir = (toTargetPlanar + rightVec * _lungeSteerBias).normalized;
                    Vector3 nextPos = ClampArenaPosition(transform.position + lungeDir * (lungeSpeed * EnrageMultiplier * RaidMobilityMultiplier * ChillSpeedMultiplier * dt));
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
                    bossAnimator.speed = 1.28f * RaidMobilityMultiplier * ChillSpeedMultiplier;
                    PlayBossClip(HashDash, 0.05f);
                }
                else if (_actionLockTimer <= 0f)
                {
                    bool isMoving = movedDist > (1.25f * dt) && _activeManeuver != BossManeuverType.CoiledStalkFakeout;
                    float sprintBoost = (_activeManeuver == BossManeuverType.ZigZagSerpentineRush || _activeManeuver == BossManeuverType.WideFlankSprint) ? 1.26f : 1.0f;
                    bossAnimator.speed = (isMoving
                        ? Mathf.Lerp(1.20f, 1.56f, EnrageMultiplier - 1.0f)
                        : Mathf.Lerp(1.06f, 1.30f, EnrageMultiplier - 1.0f)) * sprintBoost * Mathf.Lerp(1f, RaidMobilityMultiplier, 0.6f) * ChillSpeedMultiplier;
                    PlayBossClip(isMoving ? HashStalk : HashIdle, 0.14f);
                }
                else
                {
                    float tierBoost = _currentAttackTier == BossAttackTier.Tactical ? 1.22f : 1.0f;
                    bossAnimator.speed = Mathf.Lerp(1.08f, 1.36f, EnrageMultiplier - 1.0f) * tierBoost * ChillSpeedMultiplier;
                }
            }
        }

        public void SetBaseTintOverride(Color hdrTint)
        {
            _hasBaseTintOverride = true;
            _baseTintOverride = hdrTint;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            ApplyFlashOverlay(false);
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
                else if (_hasBaseTintOverride)
                {
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetColor(PropBaseColor, _baseTintOverride);
                    _mpb.SetColor(PropEmissionColor, _baseTintOverride * 0.45f);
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
