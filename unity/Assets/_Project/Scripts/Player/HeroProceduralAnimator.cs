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
    /// Procedural animation state machine driving BOTH our upgraded Blender 3D Skinned Hero Rig
    /// (preserving exact Blender rest bone orientations via character-space delta math!)
    /// AND modular fallback/Co-Op rigs.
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

        // Cached exact rest poses so Blender Armature bones NEVER twist or lose their authored stance!
        private Quaternion _restTorso = Quaternion.identity;
        private Quaternion _restHead = Quaternion.identity;
        private Quaternion _restLeftArm = Quaternion.identity;
        private Quaternion _restRightArm = Quaternion.identity;
        private Quaternion _restLeftLeg = Quaternion.identity;
        private Quaternion _restRightLeg = Quaternion.identity;
        private Quaternion _restWrench = Quaternion.identity;
        private Quaternion[] _restTail;

        private void Awake()
        {
            if (visualRoot != null) _baseVisualScale = visualRoot.localScale;
            if (backpackThrusterGlow != null) _baseThrusterScale = backpackThrusterGlow.localScale;
            _lastForward = transform.forward;

            if (torsoPivot != null) _restTorso = torsoPivot.localRotation;
            if (headPivot != null) _restHead = headPivot.localRotation;
            if (leftArmPivot != null) _restLeftArm = leftArmPivot.localRotation;
            if (rightArmPivot != null) _restRightArm = rightArmPivot.localRotation;
            if (leftLegPivot != null) _restLeftLeg = leftLegPivot.localRotation;
            if (rightLegPivot != null) _restRightLeg = rightLegPivot.localRotation;
            if (wrenchPivot != null) _restWrench = wrenchPivot.localRotation;
            if (tailSegments != null && tailSegments.Length > 0)
            {
                _restTail = new Quaternion[tailSegments.Length];
                for (int i = 0; i < tailSegments.Length; i++)
                {
                    _restTail[i] = tailSegments[i] != null ? tailSegments[i].localRotation : Quaternion.identity;
                }
            }
        }

        /// <summary>
        /// Applies a character-space Euler delta (pitch around Hero Right, yaw around Hero Up, roll around Hero Forward)
        /// cleanly on top of a bone's authored rest localRotation regardless of Blender bone axis roll!
        /// </summary>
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

            // Convert character-space delta cleanly into bone.parent's local space
            Quaternion parentInChar = Quaternion.Inverse(visualRoot.rotation) * parent.rotation;
            Quaternion deltaInParent = Quaternion.Inverse(parentInChar) * charDelta * parentInChar;
            bone.localRotation = deltaInParent * restLocal;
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
                _stridePhase += dt * Mathf.Lerp(7.8f, 15.2f, speed01);
            }
            else
            {
                _stridePhase = Mathf.MoveTowards(_stridePhase, Mathf.Round(_stridePhase / Mathf.PI) * Mathf.PI, dt * 8f);
            }

            float signedTurn = Vector3.SignedAngle(_lastForward, transform.forward, Vector3.up);
            _lastForward = transform.forward;
            float targetLean = Mathf.Clamp(-signedTurn * 1.4f, -16f, 16f) * speed01;
            _smoothedTurnLean = Mathf.Lerp(_smoothedTurnLean, targetLean, 10f * dt);

            Vector3 targetScale = _baseVisualScale;
            if (motor.LandPulseNormalized > 0f)
            {
                float s = Mathf.Sin(motor.LandPulseNormalized * Mathf.PI);
                targetScale = new Vector3(_baseVisualScale.x * (1f + 0.14f * s), _baseVisualScale.y * (1f - 0.16f * s), _baseVisualScale.z * (1f + 0.14f * s));
            }
            else if (!motor.IsGrounded && motor.VerticalVelocity > 1.5f)
            {
                targetScale = new Vector3(_baseVisualScale.x * 0.93f, _baseVisualScale.y * 1.09f, _baseVisualScale.z * 0.93f);
            }
            else if (motor.IsDodging)
            {
                targetScale = new Vector3(_baseVisualScale.x * 0.95f, _baseVisualScale.y * 0.89f, _baseVisualScale.z * 1.10f);
            }
            visualRoot.localScale = Vector3.Lerp(visualRoot.localScale, targetScale, 18f * dt);

            float rootPitch = 0f;
            float bobY = 0f;
            if (motor.IsDodging)
            {
                rootPitch = motor.DodgeNormalized * 360f;
                bobY = Mathf.Sin(motor.DodgeNormalized * Mathf.PI) * 0.22f;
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
                bobY = Mathf.Sin(_idleTime * 2.6f) * 0.022f;
            }

            visualRoot.localPosition = new Vector3(0f, bobY, 0f);
            visualRoot.localRotation = Quaternion.Euler(rootPitch, 0f, _smoothedTurnLean);

            // Torso lean forward while sprinting & twist dynamically on Wrench swing
            if (torsoPivot != null)
            {
                float forwardLean = motor.IsGrounded ? (speed01 * 12f) : Mathf.Clamp(-motor.VerticalVelocity * 1.1f, -12f, 15f);
                float swingYaw = motor.IsSwingingWrench ? Mathf.Sin(motor.WrenchSwingNormalized * Mathf.PI) * 38f : 0f;
                ApplyCharSpaceDelta(torsoPivot, _restTorso, forwardLean + (motor.IsSwingingWrench ? 8f : 0f), swingYaw, 0f);
            }

            // Head counter-stabilization & lively idle look
            if (headPivot != null)
            {
                float idleHeadYaw = motor.IsGrounded && speed01 < 0.05f ? Mathf.Sin(_idleTime * 1.4f) * 6f : 0f;
                float headPitch = !motor.IsGrounded ? Mathf.Clamp(-motor.VerticalVelocity * 1.4f, -14f, 16f) : 0f;
                ApplyCharSpaceDelta(headPivot, _restHead, headPitch, idleHeadYaw, 0f);
            }

            // Optional separate ear pivots (used on legacy/procedural co-op bots)
            float earLag = Mathf.Clamp(motor.VerticalVelocity * 2.2f, -24f, 24f) + speed01 * 16f;
            float earTwitch = Mathf.Sin(_idleTime * 4.2f) * 3.5f;
            if (leftEarPivot != null) leftEarPivot.localRotation = Quaternion.Euler(-earLag, 0f, 26f + earTwitch);
            if (rightEarPivot != null) rightEarPivot.localRotation = Quaternion.Euler(-earLag, 0f, -26f - earTwitch);

            // Legs & Arms stride using safe character-space delta math!
            float legSwing = motor.IsGrounded ? Mathf.Sin(_stridePhase) * 38f * speed01 : 20f;
            float armSwing = motor.IsGrounded ? Mathf.Sin(_stridePhase) * 30f * speed01 : -28f;

            if (leftLegPivot != null) ApplyCharSpaceDelta(leftLegPivot, _restLeftLeg, motor.IsGrounded ? legSwing : -20f, 0f, 0f);
            if (rightLegPivot != null) ApplyCharSpaceDelta(rightLegPivot, _restRightLeg, motor.IsGrounded ? -legSwing : 16f, 0f, 0f);
            if (leftArmPivot != null)
            {
                float lPitch = motor.IsAiming ? -46f : -armSwing;
                ApplyCharSpaceDelta(leftArmPivot, _restLeftArm, lPitch, 0f, 0f);
            }
            if (rightArmPivot != null)
            {
                if (motor.IsSwingingWrench)
                {
                    float swing = Mathf.Lerp(-110f, 65f, motor.WrenchSwingNormalized);
                    ApplyCharSpaceDelta(rightArmPivot, _restRightArm, swing, -22f, -14f);
                }
                else if (motor.IsAiming || motor.IsShootingPulse)
                {
                    float recoil = motor.IsShootingPulse ? -12f : 0f;
                    ApplyCharSpaceDelta(rightArmPivot, _restRightArm, -68f + recoil, 0f, 0f);
                }
                else
                {
                    ApplyCharSpaceDelta(rightArmPivot, _restRightArm, armSwing, 0f, 0f);
                }
            }

            if (wrenchPivot != null)
            {
                float wrenchRoll = motor.IsSwingingWrench ? Mathf.Sin(motor.WrenchSwingNormalized * Mathf.PI) * 38f : 0f;
                ApplyCharSpaceDelta(wrenchPivot, _restWrench, 0f, 0f, wrenchRoll);
            }

            // Striped mechanical tail lively wagging
            if (tailSegments != null && _restTail != null)
            {
                for (int i = 0; i < tailSegments.Length && i < _restTail.Length; i++)
                {
                    Transform seg = tailSegments[i];
                    if (seg == null) continue;
                    float wave = Mathf.Sin(_idleTime * (3.4f + speed01 * 5.8f) - i * 0.7f) * (9f + speed01 * 10f);
                    float lift = !motor.IsGrounded ? Mathf.Clamp(-motor.VerticalVelocity * 1.2f, -10f, 16f) : 4f;
                    ApplyCharSpaceDelta(seg, _restTail[i], lift, wave, 0f);
                }
            }

            if (backpackThrusterGlow != null)
            {
                bool boosted = _doingDoubleJumpFlip || motor.IsDodging || motor.IsInvulnerable;
                float mult = boosted ? 1.85f : (0.88f + 0.12f * Mathf.Sin(_idleTime * 6f));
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
