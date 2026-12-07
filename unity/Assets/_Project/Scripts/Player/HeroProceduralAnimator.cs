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
        MeleeSwing,
        Aim
    }

    /// <summary>
    /// Procedural animation state machine driving our original alien adventurer rig
    /// (split-tip ears, striped mechanical tail, articulated limbs, backpack thruster, and oversized wrench).
    /// Also forwards state parameters to an optional Unity Animator for seamless future Blender rig swap.
    /// </summary>
    public sealed class HeroProceduralAnimator : MonoBehaviour
    {
        public HeroCharacterMotor motor;
        public Animator optionalUnityAnimator;

        [Header("Articulated Hero Rig Transforms")]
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
        public Transform[] tailSegments;

        public HeroAnimState CurrentState { get; private set; } = HeroAnimState.Idle;

        private float _stridePhase;
        private float _idleTime;
        private float _doubleJumpFlipAngle;
        private bool _doingDoubleJumpFlip;
        private Vector3 _baseVisualScale = Vector3.one;
        private Vector3 _baseThrusterScale = Vector3.one;
        private Vector3 _lastForward = Vector3.forward;
        private float _smoothedTurnLean;

        private void Awake()
        {
            if (visualRoot != null) _baseVisualScale = visualRoot.localScale;
            if (backpackThrusterGlow != null) _baseThrusterScale = backpackThrusterGlow.localScale;
            _lastForward = transform.forward;
        }

        private void LateUpdate()
        {
            if (motor == null || visualRoot == null) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            _idleTime += dt;

            if (motor.JustDoubleJumped)
            {
                _doingDoubleJumpFlip = true;
                _doubleJumpFlipAngle = 0f;
            }
            if (motor.IsGrounded)
            {
                _doingDoubleJumpFlip = false;
                _doubleJumpFlipAngle = 0f;
            }

            CurrentState = EvaluateState();
            SyncOptionalUnityAnimator();

            float speed01 = motor.NormalizedSpeed;
            if (motor.IsGrounded && speed01 > 0.05f && !motor.IsDodging)
            {
                _stridePhase += dt * Mathf.Lerp(7.5f, 14.5f, speed01);
            }
            else
            {
                _stridePhase = Mathf.MoveTowards(_stridePhase, Mathf.Round(_stridePhase / Mathf.PI) * Mathf.PI, dt * 8f);
            }

            // Calculate horizontal banking lean into turns
            float signedTurn = Vector3.SignedAngle(_lastForward, transform.forward, Vector3.up);
            _lastForward = transform.forward;
            float targetLean = Mathf.Clamp(-signedTurn * 1.4f, -16f, 16f) * speed01;
            _smoothedTurnLean = Mathf.Lerp(_smoothedTurnLean, targetLean, 10f * dt);

            // Squash & stretch on landing / jumping / dodging
            Vector3 targetScale = _baseVisualScale;
            if (motor.LandPulseNormalized > 0f)
            {
                float s = Mathf.Sin(motor.LandPulseNormalized * Mathf.PI);
                targetScale = new Vector3(_baseVisualScale.x * (1f + 0.16f * s), _baseVisualScale.y * (1f - 0.18f * s), _baseVisualScale.z * (1f + 0.16f * s));
            }
            else if (!motor.IsGrounded && motor.VerticalVelocity > 1.5f)
            {
                targetScale = new Vector3(_baseVisualScale.x * 0.92f, _baseVisualScale.y * 1.10f, _baseVisualScale.z * 0.92f);
            }
            else if (motor.IsDodging)
            {
                targetScale = new Vector3(_baseVisualScale.x * 0.94f, _baseVisualScale.y * 0.88f, _baseVisualScale.z * 1.12f);
            }
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, 18f * dt);

            // Double jump forward flip or dodge athletic roll
            float rootPitch = 0f;
            float bobY = 0f;
            if (motor.IsDodging)
            {
                rootPitch = motor.DodgeNormalized * 360f;
                bobY = Mathf.Sin(motor.DodgeNormalized * Mathf.PI) * 0.18f;
            }
            else if (_doingDoubleJumpFlip)
            {
                _doubleJumpFlipAngle += dt * 760f;
                if (_doubleJumpFlipAngle >= 360f)
                {
                    _doingDoubleJumpFlip = false;
                    _doubleJumpFlipAngle = 0f;
                }
                rootPitch = _doubleJumpFlipAngle;
            }
            else if (motor.IsGrounded && speed01 > 0.05f)
            {
                bobY = Mathf.Abs(Mathf.Sin(_stridePhase)) * 0.10f * speed01;
            }
            else if (motor.IsGrounded)
            {
                bobY = Mathf.Sin(_idleTime * 2.6f) * 0.025f;
            }

            visualRoot.localPosition = new Vector3(0f, bobY, 0f);
            visualRoot.localRotation = Quaternion.Euler(rootPitch, 0f, _smoothedTurnLean);

            // Torso lean forward while sprinting
            if (torsoPivot != null)
            {
                float forwardLean = motor.IsGrounded ? (speed01 * 12f) : Mathf.Clamp(-motor.VerticalVelocity * 1.2f, -14f, 16f);
                if (motor.IsSwingingWrench)
                {
                    float swingYaw = Mathf.Sin(motor.WrenchSwingNormalized * Mathf.PI) * 38f;
                    torsoPivot.localRotation = Quaternion.Euler(forwardLean + 8f, swingYaw, 0f);
                }
                else
                {
                    torsoPivot.localRotation = Quaternion.Euler(forwardLean, 0f, 0f);
                }
            }

            // Head counter-stabilization & lively idle look
            if (headPivot != null)
            {
                float idleHeadYaw = motor.IsGrounded && speed01 < 0.05f ? Mathf.Sin(_idleTime * 1.3f) * 6f : 0f;
                float headPitch = !motor.IsGrounded ? Mathf.Clamp(-motor.VerticalVelocity * 1.6f, -15f, 18f) : 0f;
                headPivot.localRotation = Quaternion.Euler(headPitch, idleHeadYaw, 0f);
            }

            // Expressive split-tip ears sway with movement & jump velocity
            float earLag = Mathf.Clamp(motor.VerticalVelocity * 2.2f, -24f, 24f) + speed01 * 16f;
            float earTwitch = Mathf.Sin(_idleTime * 4.2f) * 3.5f;
            if (leftEarPivot != null)
            {
                leftEarPivot.localRotation = Quaternion.Euler(-earLag, 0f, 26f + earTwitch);
            }
            if (rightEarPivot != null)
            {
                rightEarPivot.localRotation = Quaternion.Euler(-earLag, 0f, -26f - earTwitch);
            }

            // Legs & Arms stride
            float legSwing = motor.IsGrounded ? Mathf.Sin(_stridePhase) * 44f * speed01 : 22f;
            float armSwing = motor.IsGrounded ? Mathf.Sin(_stridePhase) * 36f * speed01 : -38f;

            if (leftLegPivot != null)
            {
                leftLegPivot.localRotation = Quaternion.Euler(motor.IsGrounded ? legSwing : -24f, 0f, 0f);
            }
            if (rightLegPivot != null)
            {
                rightLegPivot.localRotation = Quaternion.Euler(motor.IsGrounded ? -legSwing : 18f, 0f, 0f);
            }
            if (leftArmPivot != null)
            {
                float lPitch = motor.IsAiming ? -58f : -armSwing;
                leftArmPivot.localRotation = Quaternion.Euler(lPitch, 0f, 10f);
            }
            if (rightArmPivot != null)
            {
                if (motor.IsSwingingWrench)
                {
                    float swing = Mathf.Lerp(-125f, 65f, motor.WrenchSwingNormalized);
                    rightArmPivot.localRotation = Quaternion.Euler(swing, -18f, -18f);
                }
                else if (motor.IsAiming || motor.IsShootingPulse)
                {
                    float recoil = motor.IsShootingPulse ? -10f : 0f;
                    rightArmPivot.localRotation = Quaternion.Euler(-82f + recoil, 0f, -6f);
                }
                else
                {
                    rightArmPivot.localRotation = Quaternion.Euler(armSwing, 0f, -10f);
                }
            }

            // Oversized wrench subtle angle accent during swing
            if (wrenchPivot != null)
            {
                float wrenchRoll = motor.IsSwingingWrench ? Mathf.Sin(motor.WrenchSwingNormalized * Mathf.PI) * 40f : 0f;
                wrenchPivot.localRotation = Quaternion.Euler(18f, 0f, wrenchRoll);
            }

            // Striped mechanical tail secondary motion
            if (tailSegments != null)
            {
                for (int i = 0; i < tailSegments.Length; i++)
                {
                    Transform seg = tailSegments[i];
                    if (seg == null) continue;
                    float wave = Mathf.Sin(_idleTime * (3.2f + speed01 * 5.5f) - i * 0.7f) * (10f + speed01 * 10f);
                    float lift = !motor.IsGrounded ? Mathf.Clamp(-motor.VerticalVelocity * 1.4f, -12f, 20f) : 6f;
                    seg.localRotation = Quaternion.Euler(lift, wave, 0f);
                }
            }

            // Backpack cyan thruster glow flare on double-jump, dodge, or sprint
            if (backpackThrusterGlow != null)
            {
                bool boosted = _doingDoubleJumpFlip || motor.IsDodging || motor.IsInvulnerable;
                float mult = boosted ? 1.85f : (0.85f + 0.15f * Mathf.Sin(_idleTime * 6f));
                backpackThrusterGlow.localScale = Vector3.Lerp(backpackThrusterGlow.localScale, _baseThrusterScale * mult, 18f * dt);
            }
        }

        private HeroAnimState EvaluateState()
        {
            if (motor.IsDodging) return HeroAnimState.Dodge;
            if (motor.IsSwingingWrench) return HeroAnimState.MeleeSwing;
            if (!motor.IsGrounded)
            {
                if (_doingDoubleJumpFlip) return HeroAnimState.DoubleJump;
                return motor.VerticalVelocity > 0.2f ? HeroAnimState.Jump : HeroAnimState.Fall;
            }
            if (motor.IsAiming) return HeroAnimState.Aim;
            if (motor.NormalizedSpeed > 0.55f) return HeroAnimState.Run;
            if (motor.NormalizedSpeed > 0.08f) return HeroAnimState.Walk;
            return HeroAnimState.Idle;
        }

        private void SyncOptionalUnityAnimator()
        {
            if (optionalUnityAnimator == null || !optionalUnityAnimator.isActiveAndEnabled) return;
            optionalUnityAnimator.SetFloat("Speed", motor.NormalizedSpeed);
            optionalUnityAnimator.SetBool("Grounded", motor.IsGrounded);
            optionalUnityAnimator.SetBool("Dodging", motor.IsDodging);
            optionalUnityAnimator.SetBool("Aiming", motor.IsAiming);
        }
    }
}
