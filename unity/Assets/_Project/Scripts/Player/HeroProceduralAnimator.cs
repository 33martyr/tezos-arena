using UnityEngine;

namespace TezosArena.Player
{
    public enum HeroAnimState
    {
        Idle,
        Walk,
        Run,
        Jump,
        DoubleJump,
        Fall,
        Dodge,
        MeleeSlash1,
        MeleeSlash2,
        MeleeSlash3,
        AimShoot,
        NovaCast,
        Victory
    }

    /// <summary>
    /// Full console-grade Hero Animation State Machine:
    /// - Drives our real 25-bone Blender Skinned Rig via Unity Animator + AC_TezosHero.controller
    ///   with crisp CrossFadeInFixedTime blending across all 13 authored clips (Idle, Walk, Run,
    ///   JumpUp, Fall, DoubleJump Flip, DodgeRoll, 3-Hit Omni-Wrench Combo, AimShoot, NovaCast, Victory!)
    /// - Adds subtle landing squash/stretch, sprint turn banking lean, and thruster scale polish on visualRoot
    /// - Preserves safe character-space procedural bone fallback if a model has no AnimatorController attached.
    /// </summary>
    public sealed class HeroProceduralAnimator : MonoBehaviour
    {
        public HeroCharacterMotor motor;
        public Animator optionalUnityAnimator;

        [Header("Hero Visual & Fallback Rig Transforms")]
        public Transform visualRoot;
        public Transform torsoPivot;
        public Transform headPivot;
        public Transform leftEarPivot;
        public Transform rightEarPivot;
        public Transform leftArmPivot;
        public Transform rightArmPivot;
        public Transform leftLegPivot;
        public Transform rightLegPivot;
        public Transform backpackThrusterGlow;
        public Transform wrenchPivot;
        public Transform gunMuzzlePoint;
        public Transform gunMuzzleFlash;
        public Renderer[] weaponGlowRenderers;
        public Transform[] tailSegments;
        public TrailRenderer acrobaticTrail;
        public TrailRenderer wrenchArcTrail;

        public HeroAnimState CurrentState { get; private set; } = HeroAnimState.Idle;

        private static readonly int HashIdle       = Animator.StringToHash("Hero_Idle");
        private static readonly int HashWalk       = Animator.StringToHash("Hero_Walk");
        private static readonly int HashRun        = Animator.StringToHash("Hero_Run");
        private static readonly int HashJumpUp     = Animator.StringToHash("Hero_JumpUp");
        private static readonly int HashFall       = Animator.StringToHash("Hero_Fall");
        private static readonly int HashDoubleJump = Animator.StringToHash("Hero_DoubleJump");
        private static readonly int HashDodgeRoll  = Animator.StringToHash("Hero_DodgeRoll");
        private static readonly int HashDodgeSideR = Animator.StringToHash("Hero_DodgeSideR");
        private static readonly int HashDodgeSideL = Animator.StringToHash("Hero_DodgeSideL");
        private static readonly int HashDodgeBack  = Animator.StringToHash("Hero_DodgeBack");
        private static readonly int HashMelee1     = Animator.StringToHash("Hero_MeleeSlash1");
        private static readonly int HashMelee2     = Animator.StringToHash("Hero_MeleeSlash2");
        private static readonly int HashMelee3     = Animator.StringToHash("Hero_MeleeSlash3");
        private static readonly int HashAimShoot   = Animator.StringToHash("Hero_AimShoot");
        private static readonly int HashNovaCast   = Animator.StringToHash("Hero_NovaCast");
        private static readonly int HashVictory    = Animator.StringToHash("Hero_Victory");
        private static readonly int HashUpperNone  = Animator.StringToHash("Upper_None");

        private int _activeClipHash;
        private int _activeUpperHash;
        private float _upperLayerWeight;
        private float _muzzleFlashTimer;
        private int _lastMeleeSeq = -1;
        private int _lastDodgeSeq = -1;
        private bool _doingDoubleJumpFlip;
        private float _doubleJumpTimer;

        private float _stridePhase;
        private float _idleTime;
        private Vector3 _baseVisualScale = Vector3.one;
        private Vector3 _baseThrusterScale = Vector3.one;
        private Vector3 _lastForward = Vector3.forward;
        private float _smoothedTurnLean;

        private Quaternion _restTorso = Quaternion.identity;
        private Quaternion _restHead = Quaternion.identity;
        private Quaternion _restLeftArm = Quaternion.identity;
        private Quaternion _restRightArm = Quaternion.identity;
        private Quaternion _restLeftLeg = Quaternion.identity;
        private Quaternion _restRightLeg = Quaternion.identity;
        private Quaternion[] _restTail;

        private bool HasSkeletalAnimator =>
            optionalUnityAnimator != null &&
            optionalUnityAnimator.isActiveAndEnabled &&
            optionalUnityAnimator.runtimeAnimatorController != null;

        private void Awake()
        {
            if (visualRoot != null) _baseVisualScale = visualRoot.localScale;
            if (backpackThrusterGlow != null) _baseThrusterScale = backpackThrusterGlow.localScale;
            _lastForward = transform.forward;

            if (optionalUnityAnimator == null && visualRoot != null)
            {
                optionalUnityAnimator = visualRoot.GetComponentInChildren<Animator>(true);
            }

            if (torsoPivot != null) _restTorso = torsoPivot.localRotation;
            if (headPivot != null) _restHead = headPivot.localRotation;
            if (leftArmPivot != null) _restLeftArm = leftArmPivot.localRotation;
            if (rightArmPivot != null) _restRightArm = rightArmPivot.localRotation;
            if (leftLegPivot != null) _restLeftLeg = leftLegPivot.localRotation;
            if (rightLegPivot != null) _restRightLeg = rightLegPivot.localRotation;
            if (tailSegments != null && tailSegments.Length > 0)
            {
                _restTail = new Quaternion[tailSegments.Length];
                for (int i = 0; i < tailSegments.Length; i++)
                    _restTail[i] = tailSegments[i] != null ? tailSegments[i].localRotation : Quaternion.identity;
            }
            if (gunMuzzleFlash != null) gunMuzzleFlash.localScale = Vector3.zero;
        }

        public void TriggerMuzzleFlash(float duration = 0.065f)
        {
            _muzzleFlashTimer = Mathf.Max(_muzzleFlashTimer, duration);
            if (gunMuzzleFlash != null)
            {
                gunMuzzleFlash.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                gunMuzzleFlash.localScale = Vector3.one;
            }
        }

        public void ApplyWeaponElementVisuals(Material elemMat, Color elemColor)
        {
            if (elemMat != null)
            {
                if (weaponGlowRenderers != null)
                {
                    for (int i = 0; i < weaponGlowRenderers.Length; i++)
                    {
                        if (weaponGlowRenderers[i] != null)
                            weaponGlowRenderers[i].sharedMaterial = elemMat;
                    }
                }
                if (gunMuzzleFlash != null)
                {
                    Renderer[] flashRends = gunMuzzleFlash.GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < flashRends.Length; i++)
                    {
                        if (flashRends[i] != null)
                            flashRends[i].sharedMaterial = elemMat;
                    }
                }
            }
            if (wrenchArcTrail != null)
            {
                wrenchArcTrail.startColor = elemColor;
                wrenchArcTrail.endColor = new Color(elemColor.r, elemColor.g, elemColor.b, 0f);
            }
        }

        private void LateUpdate()
        {
            if (motor == null || visualRoot == null) return;

            // When paused, immediately stop running/walking animations & trails so hero stands calmly at rest!
            if (motor.IsPaused)
            {
                CurrentState = HeroAnimState.Idle;
                _doingDoubleJumpFlip = false;
                _smoothedTurnLean = 0f;
                _muzzleFlashTimer = 0f;
                if (gunMuzzleFlash != null) gunMuzzleFlash.localScale = Vector3.zero;
                if (acrobaticTrail != null) acrobaticTrail.emitting = false;
                if (wrenchArcTrail != null) wrenchArcTrail.emitting = false;
                visualRoot.localScale = _baseVisualScale;
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.identity;

                if (HasSkeletalAnimator)
                {
                    optionalUnityAnimator.speed = 1.0f;
                    if (optionalUnityAnimator.layerCount > 1)
                    {
                        _upperLayerWeight = 0f;
                        optionalUnityAnimator.SetLayerWeight(1, 0f);
                    }
                    if (_activeClipHash != HashIdle)
                    {
                        _activeClipHash = HashIdle;
                        optionalUnityAnimator.CrossFadeInFixedTime(HashIdle, 0.08f, 0);
                    }
                }
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _idleTime += dt;

            if (_muzzleFlashTimer > 0f)
            {
                _muzzleFlashTimer = Mathf.Max(0f, _muzzleFlashTimer - dt);
                if (gunMuzzleFlash != null)
                {
                    float s = _muzzleFlashTimer > 0f ? Mathf.Lerp(0.35f, 1.15f, _muzzleFlashTimer / 0.065f) : 0f;
                    gunMuzzleFlash.localScale = Vector3.one * s;
                }
            }

            if (motor.JustDoubleJumped)
            {
                _doingDoubleJumpFlip = true;
                _doubleJumpTimer = 0.56f;
            }
            if (_doingDoubleJumpFlip)
            {
                _doubleJumpTimer -= dt;
                if (_doubleJumpTimer <= 0f || motor.IsGrounded)
                {
                    _doingDoubleJumpFlip = false;
                }
            }

            CurrentState = EvaluateState();

            float speed01 = motor.NormalizedSpeed;
            float signedTurn = Vector3.SignedAngle(_lastForward, transform.forward, Vector3.up);
            _lastForward = transform.forward;
            float targetLean = Mathf.Clamp(-signedTurn * 1.15f, -14f, 14f) * speed01;
            _smoothedTurnLean = Mathf.Lerp(_smoothedTurnLean, targetLean, 10f * dt);

            // Subtle console-platformer squash & stretch on landing / jump launch
            Vector3 targetScale = _baseVisualScale;
            if (motor.LandPulseNormalized > 0f)
            {
                float s = Mathf.Sin(motor.LandPulseNormalized * Mathf.PI);
                targetScale = new Vector3(_baseVisualScale.x * (1f + 0.13f * s), _baseVisualScale.y * (1f - 0.14f * s), _baseVisualScale.z * (1f + 0.13f * s));
            }
            else if (!motor.IsGrounded && motor.VerticalVelocity > 2.2f && !_doingDoubleJumpFlip)
            {
                targetScale = new Vector3(_baseVisualScale.x * 0.94f, _baseVisualScale.y * 1.07f, _baseVisualScale.z * 0.94f);
            }
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, 18f * dt);

            if (HasSkeletalAnimator)
            {
                DriveRealSkeletalAnimator(dt, speed01);
                // Keep visualRoot grounded & cleanly banked while the 25-bone Animator handles flips, rolls & strides!
                visualRoot.localPosition = Vector3.zero;
                visualRoot.localRotation = Quaternion.Euler(0f, 0f, _smoothedTurnLean);
            }
            else
            {
                DriveFallbackProceduralRig(dt, speed01);
            }

            if (backpackThrusterGlow != null)
            {
                bool boosted = _doingDoubleJumpFlip || motor.IsDodging || motor.IsInvulnerable || motor.IsCastingNova;
                float mult = boosted ? 2.15f : (0.72f + 0.14f * Mathf.Sin(_idleTime * 7.5f));
                backpackThrusterGlow.localScale = Vector3.Lerp(backpackThrusterGlow.localScale, _baseThrusterScale * mult, 22f * dt);
            }

            if (acrobaticTrail != null)
            {
                acrobaticTrail.emitting = motor.IsDodging || _doingDoubleJumpFlip;
            }

            if (wrenchArcTrail != null)
            {
                wrenchArcTrail.emitting = motor.IsSwingingWrench || motor.IsDodging;
            }
        }

        private void DriveRealSkeletalAnimator(float dt, float speed01)
        {
            int targetHash = HashIdle;
            float fade = 0.12f;
            float animSpeed = 1.0f;
            bool forceRestart = false;

            switch (CurrentState)
            {
                case HeroAnimState.Victory:
                    targetHash = HashVictory; fade = 0.18f; animSpeed = 1.0f;
                    break;
                case HeroAnimState.Dodge:
                    switch (motor.ActiveDodgeStyle)
                    {
                        case HeroDodgeStyle.SideFlipRight: targetHash = HashDodgeSideR; break;
                        case HeroDodgeStyle.SideFlipLeft:  targetHash = HashDodgeSideL; break;
                        case HeroDodgeStyle.BackFlip:      targetHash = HashDodgeBack;  break;
                        default:                           targetHash = HashDodgeRoll;  break;
                    }
                    fade = 0.04f;
                    // Play all 16 frames (@30fps = 0.533s) cleanly across exact motor.dodgeDuration!
                    animSpeed = (16f / 30f) / Mathf.Max(motor.dodgeDuration, 0.22f);
                    forceRestart = motor.DodgeSequence != _lastDodgeSeq;
                    break;
                case HeroAnimState.NovaCast:
                    targetHash = HashNovaCast; fade = 0.06f; animSpeed = 1.25f;
                    break;
                case HeroAnimState.MeleeSlash1:
                    targetHash = HashMelee1; fade = 0.05f; animSpeed = 1.25f;
                    forceRestart = motor.MeleeSwingSequence != _lastMeleeSeq;
                    break;
                case HeroAnimState.MeleeSlash2:
                    targetHash = HashMelee2; fade = 0.05f; animSpeed = 1.28f;
                    forceRestart = motor.MeleeSwingSequence != _lastMeleeSeq;
                    break;
                case HeroAnimState.MeleeSlash3:
                    targetHash = HashMelee3; fade = 0.05f; animSpeed = 1.20f;
                    forceRestart = motor.MeleeSwingSequence != _lastMeleeSeq;
                    break;
                case HeroAnimState.DoubleJump:
                    targetHash = HashDoubleJump; fade = 0.05f; animSpeed = 1.15f;
                    break;
                case HeroAnimState.Jump:
                    targetHash = HashJumpUp; fade = 0.07f; animSpeed = 1.10f;
                    break;
                case HeroAnimState.Fall:
                    targetHash = HashFall; fade = 0.14f; animSpeed = 1.0f;
                    break;
                case HeroAnimState.AimShoot:
                    targetHash = HashAimShoot; fade = 0.08f; animSpeed = motor.IsShootingPulse ? 1.45f : 0.75f;
                    break;
                case HeroAnimState.Run:
                    targetHash = HashRun; fade = 0.10f; animSpeed = Mathf.Lerp(0.85f, 1.32f, speed01);
                    break;
                case HeroAnimState.Walk:
                    targetHash = HashWalk; fade = 0.12f; animSpeed = Mathf.Lerp(0.75f, 1.25f, speed01 / 0.55f);
                    break;
                default:
                    targetHash = HashIdle; fade = 0.16f; animSpeed = 1.0f;
                    break;
            }

            _lastMeleeSeq = motor.MeleeSwingSequence;
            _lastDodgeSeq = motor.DodgeSequence;
            optionalUnityAnimator.speed = animSpeed;

            if (forceRestart)
            {
                _activeClipHash = targetHash;
                optionalUnityAnimator.CrossFadeInFixedTime(targetHash, fade, 0, 0f);
            }
            else if (targetHash != _activeClipHash)
            {
                _activeClipHash = targetHash;
                optionalUnityAnimator.CrossFadeInFixedTime(targetHash, fade, 0);
            }

            // Drive Layer 1 (UpperBodyAim AvatarMask on Spine/Chest/Arms/Gun) so Hero can smoothly RUN & GUN,
            // WALK & GUN, or JUMP & GUN without ever freezing or glitching his leg stride!
            if (optionalUnityAnimator.layerCount > 1)
            {
                bool wantUpperGun = !motor.IsVictory && !motor.IsDodging && !_doingDoubleJumpFlip && !motor.IsSwingingWrench &&
                                    (motor.IsAiming || motor.IsShootingPulse || motor.IsCastingNova);
                float targetWeight = wantUpperGun ? 1.0f : 0.0f;
                _upperLayerWeight = Mathf.MoveTowards(_upperLayerWeight, targetWeight, dt * 14f);
                optionalUnityAnimator.SetLayerWeight(1, _upperLayerWeight);

                int desiredUpper = !wantUpperGun ? HashUpperNone : (motor.IsCastingNova ? HashNovaCast : HashAimShoot);
                if (desiredUpper != _activeUpperHash)
                {
                    _activeUpperHash = desiredUpper;
                    optionalUnityAnimator.CrossFadeInFixedTime(desiredUpper, 0.06f, 1);
                }
            }
        }

        private HeroAnimState EvaluateState()
        {
            if (motor.IsVictory && motor.IsGrounded && motor.NormalizedSpeed < 0.12f) return HeroAnimState.Victory;
            if (motor.IsDodging) return HeroAnimState.Dodge;
            if (motor.IsSwingingWrench)
            {
                if (motor.MeleeComboIndex == 2) return HeroAnimState.MeleeSlash2;
                if (motor.MeleeComboIndex == 3) return HeroAnimState.MeleeSlash3;
                return HeroAnimState.MeleeSlash1;
            }
            if (!motor.IsGrounded)
            {
                if (_doingDoubleJumpFlip) return HeroAnimState.DoubleJump;
                return motor.VerticalVelocity > 0.2f ? HeroAnimState.Jump : HeroAnimState.Fall;
            }
            // Keep full-body Walk & Run legs active while moving; Layer 1 handles upper-body gun aiming/recoil!
            if (motor.NormalizedSpeed > 0.45f) return HeroAnimState.Run;
            if (motor.NormalizedSpeed > 0.06f) return HeroAnimState.Walk;
            if (motor.IsCastingNova) return HeroAnimState.NovaCast;
            if (motor.IsAiming || motor.IsShootingPulse) return HeroAnimState.AimShoot;
            return HeroAnimState.Idle;
        }

        private void ApplyCharSpaceDelta(Transform bone, Quaternion restLocal, float pitchDeg, float yawDeg, float rollDeg)
        {
            if (bone == null || visualRoot == null) return;
            Quaternion charDelta = Quaternion.Euler(pitchDeg, yawDeg, rollDeg);
            Transform parent = bone.parent;
            if (parent == null || parent == visualRoot)
            {
                bone.localRotation = charDelta * restLocal;
                return;
            }
            Quaternion parentInChar = Quaternion.Inverse(visualRoot.rotation) * parent.rotation;
            Quaternion deltaInParent = Quaternion.Inverse(parentInChar) * charDelta * parentInChar;
            bone.localRotation = deltaInParent * restLocal;
        }

        private void DriveFallbackProceduralRig(float dt, float speed01)
        {
            if (motor.IsGrounded && speed01 > 0.05f && !motor.IsDodging)
                _stridePhase += dt * Mathf.Lerp(7.8f, 15.2f, speed01);
            float bobY = motor.IsGrounded && speed01 > 0.05f ? Mathf.Abs(Mathf.Sin(_stridePhase)) * 0.10f * speed01 : Mathf.Sin(_idleTime * 2.6f) * 0.02f;
            float rootPitch = motor.IsDodging ? motor.DodgeNormalized * 360f : 0f;
            visualRoot.localPosition = new Vector3(0f, bobY, 0f);
            visualRoot.localRotation = Quaternion.Euler(rootPitch, 0f, _smoothedTurnLean);

            float legSwing = motor.IsGrounded ? Mathf.Sin(_stridePhase) * 38f * speed01 : 20f;
            if (leftLegPivot != null) ApplyCharSpaceDelta(leftLegPivot, _restLeftLeg, legSwing, 0f, 0f);
            if (rightLegPivot != null) ApplyCharSpaceDelta(rightLegPivot, _restRightLeg, -legSwing, 0f, 0f);
            if (leftArmPivot != null) ApplyCharSpaceDelta(leftArmPivot, _restLeftArm, -legSwing * 0.8f, 0f, 0f);
            if (rightArmPivot != null) ApplyCharSpaceDelta(rightArmPivot, _restRightArm, legSwing * 0.8f, 0f, 0f);
            if (torsoPivot != null) ApplyCharSpaceDelta(torsoPivot, _restTorso, speed01 * 12f, 0f, 0f);
            if (headPivot != null) ApplyCharSpaceDelta(headPivot, _restHead, 0f, Mathf.Sin(_idleTime * 1.4f) * 6f, 0f);
        }
    }
}
