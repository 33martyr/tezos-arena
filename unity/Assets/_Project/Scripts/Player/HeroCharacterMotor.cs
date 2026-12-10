using UnityEngine;
using TezosArena.Core;
using TezosArena.Input;

namespace TezosArena.Player
{
    public enum HeroDodgeStyle
    {
        ForwardRoll = 0,
        SideFlipRight = 1,
        SideFlipLeft = 2,
        BackFlip = 3
    }

    /// <summary>
    /// Responsive third-person CharacterController motor with console action-platformer tuning:
    /// analog walk/run, coyote time, jump buffering, variable jump height, double jump,
    /// directional i-frame dodge, OTS aim & boss lock-on strafing, and fall respawn.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class HeroCharacterMotor : MonoBehaviour
    {
        public TezosInputMonitor inputMonitor;

        [Header("Movement Tuning")]
        public float maxRunSpeed = 9.0f;
        public float groundAcceleration = 46f;
        public float groundDeceleration = 38f;
        public float airAcceleration = 22f;
        public float rotationSpeed = 16f;
        public float aimRotationSpeed = 24f;
        public float aimMoveMultiplier = 0.72f;

        [Header("Jump & Gravity Tuning")]
        public float jumpHeight = 2.65f;
        public float doubleJumpHeight = 2.35f;
        public float gravity = -29f;
        public float fallGravityMultiplier = 1.35f;
        public float jumpCutMultiplier = 0.48f;
        public float coyoteTime = 0.12f;
        public float jumpBufferTime = 0.12f;
        public int maxAirJumps = 1;

        [Header("Dodge Tuning")]
        public float dodgeSpeed = 18.2f;
        public float dodgeDuration = 0.44f;
        public float dodgeInvulnDuration = 0.46f;
        public float dodgeCooldown = 0.50f;

        [Header("Respawn Safety")]
        public Vector3 spawnPosition = new Vector3(0f, 0.2f, -10f);
        public float respawnKillY = -12f;

        private CharacterController _controller;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _coyoteTimer;
        private float _jumpBufferTimer;
        private int _airJumpsRemaining;

        private float _dodgeTimer;
        private float _invulnTimer;
        private float _dodgeCooldownTimer;
        private Vector3 _dodgeDirection = Vector3.forward;
        private bool _usedAirDodge;
        private int _dodgeSequence;
        private float _standingHeight = 1.84f;
        private Vector3 _standingCenter = new Vector3(0f, 0.92f, 0f);
        private bool _colliderDucked;

        private float _wrenchSwingTimer;
        private float _meleeComboResetTimer;
        private int _meleeComboIndex;
        private int _meleeSwingSequence;
        private float _novaCastTimer;
        private float _shootPulseTimer;
        private float _landPulseTimer;
        private bool _wasGrounded;
        private bool _isVictory;
        private bool _isPaused;
        private Vector3 _externalImpulse;
        private float _slowTimer;

        // Driven each frame by ThirdPersonCameraRig before or alongside motor tick
        public Vector3 CameraForwardPlanar { get; set; } = Vector3.forward;
        public Vector3 CameraRightPlanar { get; set; } = Vector3.right;
        public LockOnTarget LockedTarget { get; set; }
        public bool IsPaused
        {
            get => _isPaused;
            set
            {
                if (_isPaused == value) return;
                _isPaused = value;
                if (_isPaused)
                {
                    // Immediately halt walking/running/dodging/shooting when paused so character never keeps jogging!
                    _horizontalVelocity = Vector3.zero;
                    _jumpBufferTimer = 0f;
                    _shootPulseTimer = 0f;
                    _wrenchSwingTimer = 0f;
                    _novaCastTimer = 0f;
                    _dodgeTimer = 0f;
                    IsAiming = false;
                    _externalImpulse = Vector3.zero;
                    SetColliderDucked(false);
                }
            }
        }

        // Read-only runtime state for HeroProceduralAnimator & HUD
        public bool IsGrounded { get; private set; }
        public bool IsDodging => _dodgeTimer > 0f;
        public bool IsInvulnerable => _invulnTimer > 0f;
        public bool IsAiming { get; private set; }
        public bool IsSwingingWrench => _wrenchSwingTimer > 0f;
        public int MeleeComboIndex => _meleeComboIndex;
        public int MeleeSwingSequence => _meleeSwingSequence;
        public float WrenchSwingNormalized => _wrenchSwingTimer > 0f ? 1f - (_wrenchSwingTimer / 0.42f) : 0f;
        public bool IsCastingNova => _novaCastTimer > 0f;
        public bool IsVictory => _isVictory;
        public bool IsShootingPulse => _shootPulseTimer > 0f;
        public bool JustDoubleJumped { get; private set; }
        public bool JustLanded { get; private set; }
        public float LandPulseNormalized => _landPulseTimer > 0f ? _landPulseTimer / 0.16f : 0f;
        public int AirJumpsRemaining => _airJumpsRemaining;
        public float DodgeCooldownNormalized => dodgeCooldown > 0f ? Mathf.Clamp01(1f - (_dodgeCooldownTimer / dodgeCooldown)) : 1f;
        public float PlanarSpeed => _horizontalVelocity.magnitude;
        public float NormalizedSpeed => maxRunSpeed > 0.01f ? Mathf.Clamp01(PlanarSpeed / maxRunSpeed) : 0f;
        public float VerticalVelocity => _verticalVelocity;
        public Vector3 PlanarVelocity => _horizontalVelocity;
        public Vector3 DodgeDirection => _dodgeDirection;
        public HeroDodgeStyle ActiveDodgeStyle { get; private set; } = HeroDodgeStyle.ForwardRoll;
        public int DodgeSequence => _dodgeSequence;
        public float DodgeNormalized => dodgeDuration > 0f && _dodgeTimer > 0f ? 1f - (_dodgeTimer / dodgeDuration) : 0f;
        public bool IsSlowed => _slowTimer > 0f;
        public float SpeedMultiplier => _slowTimer > 0f ? 0.58f : 1.0f;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            if (_controller != null)
            {
                _standingHeight = _controller.height;
                _standingCenter = _controller.center;
            }
            _airJumpsRemaining = maxAirJumps;
            _wasGrounded = true;
        }

        public void ApplyExternalLaunch(float launchVelocity)
        {
            _verticalVelocity = Mathf.Max(_verticalVelocity, launchVelocity);
            IsGrounded = false;
            _coyoteTimer = 0f;
            _airJumpsRemaining = maxAirJumps;
            _usedAirDodge = false;
        }

        public void ApplyExternalPush(Vector3 worldPush)
        {
            _externalImpulse = Vector3.ClampMagnitude(_externalImpulse + worldPush, 22f);
        }

        public void ApplySlowEffect(float duration)
        {
            _slowTimer = Mathf.Max(_slowTimer, duration);
        }

        public void TriggerNovaCast()
        {
            _novaCastTimer = 0.52f;
        }

        public void SetVictory(bool victory)
        {
            _isVictory = victory;
        }

        public void ResetToSpawn()
        {
            if (_controller == null) _controller = GetComponent<CharacterController>();
            _controller.enabled = false;
            transform.position = spawnPosition;
            transform.rotation = Quaternion.identity;
            _controller.enabled = true;

            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
            _dodgeTimer = 0f;
            _invulnTimer = 0f;
            _dodgeCooldownTimer = 0f;
            _wrenchSwingTimer = 0f;
            _meleeComboIndex = 0;
            _meleeComboResetTimer = 0f;
            _novaCastTimer = 0f;
            _isVictory = false;
            _airJumpsRemaining = maxAirJumps;
            _usedAirDodge = false;
            _externalImpulse = Vector3.zero;
            _slowTimer = 0f;
            SetColliderDucked(false);
        }

        private void SetColliderDucked(bool ducked)
        {
            if (_controller == null || _colliderDucked == ducked) return;
            _colliderDucked = ducked;
            if (ducked)
            {
                _controller.height = 0.96f;
                _controller.center = new Vector3(0f, 0.48f, 0f);
            }
            else
            {
                _controller.height = _standingHeight;
                _controller.center = _standingCenter;
            }
        }

        private void Update()
        {
            JustDoubleJumped = false;
            JustLanded = false;

            if (IsPaused || inputMonitor == null) return;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            InputSnapshot input = inputMonitor.Current;

            if (_dodgeCooldownTimer > 0f) _dodgeCooldownTimer = Mathf.Max(0f, _dodgeCooldownTimer - dt);
            if (_invulnTimer > 0f) _invulnTimer = Mathf.Max(0f, _invulnTimer - dt);
            if (_wrenchSwingTimer > 0f) _wrenchSwingTimer = Mathf.Max(0f, _wrenchSwingTimer - dt);
            if (_meleeComboResetTimer > 0f)
            {
                _meleeComboResetTimer = Mathf.Max(0f, _meleeComboResetTimer - dt);
                if (_meleeComboResetTimer <= 0f) _meleeComboIndex = 0;
            }
            if (_novaCastTimer > 0f) _novaCastTimer = Mathf.Max(0f, _novaCastTimer - dt);
            if (_shootPulseTimer > 0f) _shootPulseTimer = Mathf.Max(0f, _shootPulseTimer - dt);
            if (_landPulseTimer > 0f) _landPulseTimer = Mathf.Max(0f, _landPulseTimer - dt);
            if (_slowTimer > 0f) _slowTimer = Mathf.Max(0f, _slowTimer - dt);
            if (_externalImpulse.sqrMagnitude > 0.0001f)
            {
                _externalImpulse = Vector3.MoveTowards(_externalImpulse, Vector3.zero, 28f * dt);
            }

            IsAiming = input.AimHeld;

            // 3-Hit Omni-Wrench Melee Combo (Slash 1 -> Slash 2 -> Overhead Slam Finisher!)
            if (input.MeleePressed && _wrenchSwingTimer <= 0.10f && !IsDodging)
            {
                _meleeComboIndex = (_meleeComboIndex % 3) + 1;
                _meleeSwingSequence++;
                _wrenchSwingTimer = _meleeComboIndex == 3 ? 0.52f : 0.40f;
                _meleeComboResetTimer = 0.95f;
            }
            // Continuously sustain shooting state while trigger/LMB is held or tapped (prevents 1-frame walk/shoot animation glitch!)
            if (input.ShootPressed || input.ShootHeld || input.ShootAnalog > 0.25f)
            {
                _shootPulseTimer = 0.28f;
            }

            // Compute camera-relative desired move vector
            Vector3 camFwd = CameraForwardPlanar.sqrMagnitude > 0.001f ? CameraForwardPlanar.normalized : Vector3.forward;
            Vector3 camRight = CameraRightPlanar.sqrMagnitude > 0.001f ? CameraRightPlanar.normalized : Vector3.right;
            Vector3 desiredMove = camFwd * input.Move.y + camRight * input.Move.x;
            float moveMag = Mathf.Clamp01(desiredMove.magnitude);
            Vector3 moveDir = moveMag > 0.001f ? (desiredMove / desiredMove.magnitude) : Vector3.zero;

            // Jump buffer & coyote timers
            if (IsGrounded)
            {
                _coyoteTimer = coyoteTime;
                _airJumpsRemaining = maxAirJumps;
                _usedAirDodge = false;
            }
            else
            {
                _coyoteTimer = Mathf.Max(0f, _coyoteTimer - dt);
            }

            if (input.JumpPressed)
            {
                _jumpBufferTimer = jumpBufferTime;
            }
            else
            {
                _jumpBufferTimer = Mathf.Max(0f, _jumpBufferTimer - dt);
            }

            // Ratchet-style Ground 360 Dive-Roll & Strafe Cartwheel/Backflip with i-frames
            bool canDodge = _dodgeCooldownTimer <= 0f && !IsDodging && (IsGrounded || !_usedAirDodge);
            if (input.DodgePressed && canDodge)
            {
                _dodgeSequence++;
                _wrenchSwingTimer = 0f; // Responsive dodge-cancel out of melee recovery!
                _slowTimer = 0f; // Rolling breaks free of sticky spiderwebs & frost chill!
                _dodgeTimer = dodgeDuration;
                _invulnTimer = dodgeInvulnDuration;
                _dodgeCooldownTimer = dodgeCooldown;
                _dodgeDirection = moveMag > 0.05f ? moveDir : transform.forward;

                bool strafeContext = IsAiming || LockedTarget != null;
                if (strafeContext && Mathf.Abs(input.Move.x) > 0.52f && Mathf.Abs(input.Move.x) >= Mathf.Abs(input.Move.y))
                {
                    ActiveDodgeStyle = input.Move.x > 0f ? HeroDodgeStyle.SideFlipRight : HeroDodgeStyle.SideFlipLeft;
                }
                else if (strafeContext && input.Move.y < -0.50f)
                {
                    ActiveDodgeStyle = HeroDodgeStyle.BackFlip;
                }
                else
                {
                    ActiveDodgeStyle = HeroDodgeStyle.ForwardRoll;
                }

                if (!IsGrounded)
                {
                    _usedAirDodge = true;
                    _verticalVelocity = Mathf.Max(_verticalVelocity, 1.5f);
                }
            }

            // Horizontal velocity update + low-profile roll hitbox
            if (_dodgeTimer > 0f)
            {
                _dodgeTimer = Mathf.Max(0f, _dodgeTimer - dt);
                SetColliderDucked(true);
                float rollT = DodgeNormalized;
                float burstSpeed = Mathf.Lerp(dodgeSpeed * 1.12f, maxRunSpeed * 1.04f, rollT * rollT);
                _horizontalVelocity = _dodgeDirection * burstSpeed;
            }
            else
            {
                SetColliderDucked(false);
                float targetSpeed = maxRunSpeed * moveMag * SpeedMultiplier * (IsAiming ? aimMoveMultiplier : 1f);
                Vector3 targetVel = moveDir * targetSpeed;
                float accel = IsGrounded
                    ? (moveMag > 0.01f ? groundAcceleration : groundDeceleration)
                    : airAcceleration;
                _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, targetVel, accel * dt);
            }

            // Grounded jump (with coyote + buffer) or midair Double Jump
            if (_jumpBufferTimer > 0f && !IsDodging)
            {
                if (_coyoteTimer > 0f)
                {
                    _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * jumpHeight);
                    _coyoteTimer = 0f;
                    _jumpBufferTimer = 0f;
                    IsGrounded = false;
                }
                else if (_airJumpsRemaining > 0)
                {
                    _verticalVelocity = Mathf.Sqrt(2f * Mathf.Abs(gravity) * doubleJumpHeight);
                    _airJumpsRemaining--;
                    _jumpBufferTimer = 0f;
                    JustDoubleJumped = true;
                }
            }

            // Variable jump height when player releases Jump early while ascending
            if (input.JumpReleased && _verticalVelocity > 0f)
            {
                _verticalVelocity *= jumpCutMultiplier;
            }

            // Apply gravity (snappier descent for console platformer feel)
            float effectiveGravity = _verticalVelocity < 0f ? gravity * fallGravityMultiplier : gravity;
            if (IsGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = -3.5f; // Keeps CharacterController cleanly grounded on ramps/slopes
            }
            else
            {
                _verticalVelocity += effectiveGravity * dt;
                _verticalVelocity = Mathf.Max(_verticalVelocity, -34f);
            }

            // Move via CharacterController
            Vector3 planarImpulse = new Vector3(_externalImpulse.x, 0f, _externalImpulse.z);
            Vector3 motion = (_horizontalVelocity + planarImpulse + Vector3.up * (_verticalVelocity + _externalImpulse.y)) * dt;
            CollisionFlags flags = _controller.Move(motion);
            bool nowGrounded = (flags & CollisionFlags.Below) != 0 || _controller.isGrounded;

            if (nowGrounded && !_wasGrounded && _verticalVelocity <= 0f)
            {
                JustLanded = true;
                _landPulseTimer = 0.16f;
            }
            IsGrounded = nowGrounded;
            _wasGrounded = nowGrounded;

            // Character facing orientation
            Vector3 desiredFacing = Vector3.zero;
            float turnRate = rotationSpeed;
            if (IsDodging)
            {
                if (ActiveDodgeStyle == HeroDodgeStyle.ForwardRoll)
                {
                    desiredFacing = _dodgeDirection;
                    turnRate = 38f;
                }
                else if (IsAiming)
                {
                    desiredFacing = camFwd;
                    turnRate = aimRotationSpeed;
                }
                else if (LockedTarget != null)
                {
                    Vector3 toBoss = LockedTarget.AimWorldPosition - transform.position;
                    toBoss.y = 0f;
                    if (toBoss.sqrMagnitude > 0.01f) desiredFacing = toBoss.normalized;
                    turnRate = aimRotationSpeed;
                }
                else
                {
                    desiredFacing = _dodgeDirection;
                    turnRate = 30f;
                }
            }
            else if (IsAiming)
            {
                desiredFacing = camFwd;
                turnRate = 28f;
            }
            else if (IsShootingPulse || IsCastingNova)
            {
                if (LockedTarget != null)
                {
                    Vector3 toBoss = LockedTarget.AimWorldPosition - transform.position;
                    toBoss.y = 0f;
                    desiredFacing = toBoss.sqrMagnitude > 0.01f ? toBoss.normalized : camFwd;
                }
                else
                {
                    desiredFacing = camFwd;
                }
                turnRate = 28f;
            }
            else if (LockedTarget != null && (moveMag < 0.05f || IsSwingingWrench))
            {
                Vector3 toBoss = LockedTarget.AimWorldPosition - transform.position;
                toBoss.y = 0f;
                if (toBoss.sqrMagnitude > 0.01f) desiredFacing = toBoss.normalized;
                turnRate = aimRotationSpeed;
            }
            else if (moveMag > 0.05f)
            {
                desiredFacing = moveDir;
            }

            if (desiredFacing.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(desiredFacing, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, turnRate * dt);
            }

            // Safety respawn if player falls off the test arena
            if (transform.position.y < respawnKillY)
            {
                ResetToSpawn();
            }
        }
    }
}
