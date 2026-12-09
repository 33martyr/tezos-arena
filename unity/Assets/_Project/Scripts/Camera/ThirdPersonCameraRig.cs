using UnityEngine;
using TezosArena.Core;
using TezosArena.Input;
using TezosArena.Player;

namespace TezosArena.Camera
{
    /// <summary>
    /// Deterministic third-person camera controller supporting all 4 TEZOS ARENA camera states:
    /// 1. Free Camera (Right Stick / Pointer-Lock Mouse + sensitivity & distance sliders)
    /// 2. Locked / Auto-Follow Camera (follows hero movement direction with gentle manual nudge)
    /// 3. Over-the-Shoulder Aim (LT / L2 / RMB tighter right-shoulder framing + FOV zoom)
    /// 4. Boss Lock-On (Y / Triangle / Tab / MMB keeping hero & boss cleanly framed)
    /// Includes SphereCast environment collision avoidance.
    /// </summary>
    public sealed class ThirdPersonCameraRig : MonoBehaviour
    {
        public TezosInputMonitor inputMonitor;
        public HeroCharacterMotor heroMotor;
        public UnityEngine.Camera targetCamera;

        [Header("Framing")]
        public Vector3 pivotOffset = new Vector3(0f, 1.55f, 0f);
        public Vector3 aimShoulderOffset = new Vector3(0.85f, 1.62f, 0f);
        public float aimDistance = 2.75f;
        public float normalFov = 62f;
        public float aimFov = 45f;
        public float lockOnFov = 58f;
        public float dodgeFovBoost = 5.5f;

        [Header("Rotation & Limits")]
        public float stickBaseYawSpeed = 165f;
        public float stickBasePitchSpeed = 120f;
        public float mouseBaseSensitivity = 0.18f;
        public float minPitch = -26f;
        public float maxPitch = 66f;
        public float lockedFollowSpeed = 5.5f;
        public float lockOnTurnSpeed = 10f;

        [Header("Collision")]
        public LayerMask collisionMask = ~0;
        public float collisionRadius = 0.28f;
        public float collisionWallPadding = 0.12f;
        public float minCollisionDistance = 1.15f;

        private GameSettings _settings;
        private float _yaw;
        private float _pitch = 16f;
        private float _currentDistance = 6.5f;
        private float _aimBlend;
        private float _dodgeFovOffset;
        private float _manualAdjustCooldown;
        private Vector3 _smoothedPivot;
        private bool _pivotInitialized;

        public GameSettings Settings => _settings;
        public LockOnTarget CurrentLockTarget { get; private set; }
        public bool IsPaused { get; set; }
        public bool IsAiming => _aimBlend > 0.2f;
        public string ActiveModeSummary
        {
            get
            {
                if (IsAiming) return "Aim (OTS)";
                if (CurrentLockTarget != null) return $"Boss Lock-On ({CurrentLockTarget.displayName})";
                return _settings != null && _settings.cameraMode == CameraControlMode.Locked
                    ? "Locked (Auto-Follow)"
                    : "Free Camera";
            }
        }

        public void Initialize(GameSettings settings)
        {
            _settings = settings ?? GameSettings.Load();
            _currentDistance = _settings.cameraDistance;
            if (heroMotor != null)
            {
                _yaw = heroMotor.transform.eulerAngles.y;
                _smoothedPivot = heroMotor.transform.position + pivotOffset;
                _pivotInitialized = true;
            }
        }

        private void Awake()
        {
            if (_settings == null)
            {
                _settings = GameSettings.Load();
                _currentDistance = _settings.cameraDistance;
            }
            if (targetCamera == null)
            {
                targetCamera = GetComponent<UnityEngine.Camera>() ?? UnityEngine.Camera.main;
            }
        }

        public void SnapBehindHero()
        {
            if (heroMotor == null) return;
            _yaw = heroMotor.transform.eulerAngles.y;
            _pitch = 16f;
            _smoothedPivot = heroMotor.transform.position + pivotOffset;
            _pivotInitialized = true;
            CurrentLockTarget = null;
        }

        private void LateUpdate()
        {
            if (heroMotor == null || targetCamera == null || inputMonitor == null) return;
            if (_settings == null) _settings = GameSettings.Load();

            // Sync dead zone from persisted settings
            inputMonitor.stickDeadZone = _settings.stickDeadZone;

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            InputSnapshot input = inputMonitor.Current;

            if (!IsPaused)
            {
                // Toggle Boss Lock-On (Y / Triangle / Tab / Middle Click)
                if (input.LockOnPressed)
                {
                    if (CurrentLockTarget != null)
                    {
                        CurrentLockTarget = null;
                    }
                    else
                    {
                        CurrentLockTarget = LockOnTarget.FindBestTarget(
                            heroMotor.transform.position + pivotOffset,
                            targetCamera.transform.forward);
                    }
                }

                // Auto-clear lock-on if target disabled or out of range
                if (CurrentLockTarget != null)
                {
                    float dist = Vector3.Distance(heroMotor.transform.position, CurrentLockTarget.AimWorldPosition);
                    if (!CurrentLockTarget.isActiveAndEnabled || dist > CurrentLockTarget.maxLockDistance * 1.15f)
                    {
                        CurrentLockTarget = null;
                    }
                }

                // Smooth Over-the-Shoulder Aim blend (LT / L2 / RMB)
                float targetAim = input.AimHeld ? 1f : 0f;
                _aimBlend = Mathf.MoveTowards(_aimBlend, targetAim, dt * 8.5f);

                // Read manual camera input (Right Stick + Mouse)
                float ySign = _settings.invertY ? 1f : -1f;
                float aimSensMult = Mathf.Lerp(1f, 0.62f, _aimBlend);

                float stickYaw = input.LookStick.x * stickBaseYawSpeed * _settings.horizontalSensitivity * aimSensMult * dt;
                float stickPitch = input.LookStick.y * stickBasePitchSpeed * _settings.verticalSensitivity * aimSensMult * ySign * dt;

                float mouseYaw = input.LookMouseDelta.x * mouseBaseSensitivity * _settings.mouseSensitivity * _settings.horizontalSensitivity * aimSensMult;
                float mousePitch = input.LookMouseDelta.y * mouseBaseSensitivity * _settings.mouseSensitivity * _settings.verticalSensitivity * aimSensMult * ySign;

                bool hasManualLook = Mathf.Abs(stickYaw) + Mathf.Abs(stickPitch) + Mathf.Abs(mouseYaw) + Mathf.Abs(mousePitch) > 0.01f;
                if (hasManualLook)
                {
                    _manualAdjustCooldown = 1.1f;
                }
                else if (_manualAdjustCooldown > 0f)
                {
                    _manualAdjustCooldown = Mathf.Max(0f, _manualAdjustCooldown - dt);
                }

                // Apply mode-specific orientation logic
                if (CurrentLockTarget != null && _aimBlend < 0.5f)
                {
                    // Boss Lock-On frames both hero and boss smoothly
                    Vector3 toBoss = CurrentLockTarget.AimWorldPosition - (heroMotor.transform.position + pivotOffset);
                    if (toBoss.sqrMagnitude > 0.01f)
                    {
                        Quaternion lookBoss = Quaternion.LookRotation(toBoss.normalized, Vector3.up);
                        float targetYaw = lookBoss.eulerAngles.y;
                        float rawPitch = lookBoss.eulerAngles.x;
                        if (rawPitch > 180f) rawPitch -= 360f;
                        float targetPitch = Mathf.Clamp(rawPitch + 8f, -10f, 42f);

                        _yaw = Mathf.LerpAngle(_yaw, targetYaw, lockOnTurnSpeed * dt);
                        _pitch = Mathf.Lerp(_pitch, targetPitch, lockOnTurnSpeed * dt);
                    }
                    // Allow minor player pitch nudge even while locked on
                    _pitch = Mathf.Clamp(_pitch + stickPitch * 0.4f + mousePitch * 0.4f, minPitch, maxPitch);
                }
                else
                {
                    _yaw += stickYaw + mouseYaw;
                    _pitch = Mathf.Clamp(_pitch + stickPitch + mousePitch, minPitch, maxPitch);

                    // Locked / Auto-Follow mode gently aligns behind movement when player isn't actively turning camera
                    if (_settings.cameraMode == CameraControlMode.Locked && _aimBlend < 0.15f && _manualAdjustCooldown <= 0f)
                    {
                        if (heroMotor.PlanarSpeed > 0.8f)
                        {
                            float heroYaw = heroMotor.transform.eulerAngles.y;
                            // Avoid snapping when running straight toward the camera
                            float angleDelta = Mathf.Abs(Mathf.DeltaAngle(_yaw, heroYaw));
                            if (angleDelta < 135f)
                            {
                                _yaw = Mathf.LerpAngle(_yaw, heroYaw, lockedFollowSpeed * dt);
                            }
                        }
                        _pitch = Mathf.Lerp(_pitch, 16f, 2.5f * dt);
                    }
                }
            }

            // Smooth follow pivot
            Vector3 desiredPivotBase = heroMotor.transform.position + Vector3.Lerp(pivotOffset, new Vector3(0f, aimShoulderOffset.y, 0f), _aimBlend);
            if (!_pivotInitialized)
            {
                _smoothedPivot = desiredPivotBase;
                _pivotInitialized = true;
            }
            else
            {
                _smoothedPivot = Vector3.Lerp(_smoothedPivot, desiredPivotBase, 1f - Mathf.Exp(-18f * dt));
            }

            Quaternion camRot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 shoulderRight = camRot * Vector3.right * (aimShoulderOffset.x * _aimBlend);
            Vector3 finalPivot = _smoothedPivot + shoulderRight;

            float desiredDistance = Mathf.Lerp(_settings.cameraDistance, aimDistance, _aimBlend);
            if (CurrentLockTarget != null && _aimBlend < 0.5f)
            {
                desiredDistance = Mathf.Clamp(_settings.cameraDistance + 1.0f, 5.5f, 11.5f);
            }

            // SphereCast collision check from hero center-pivot to desired camera position
            Vector3 backDir = camRot * Vector3.back;
            float safeDistance = desiredDistance;
            Vector3 castOrigin = _smoothedPivot;
            Vector3 desiredCamPos = finalPivot + backDir * desiredDistance;
            Vector3 castVec = desiredCamPos - castOrigin;
            float castLen = castVec.magnitude;

            if (castLen > 0.05f)
            {
                if (Physics.SphereCast(castOrigin, collisionRadius, castVec / castLen, out RaycastHit hit, castLen, collisionMask, QueryTriggerInteraction.Ignore))
                {
                    // Ignore collisions with the hero's own CharacterController collider
                    if (hit.collider.transform.root != heroMotor.transform.root)
                    {
                        safeDistance = Mathf.Clamp(hit.distance - collisionWallPadding, minCollisionDistance, desiredDistance);
                    }
                }
            }

            // Pull in immediately on wall hit; ease back out smoothly when clear
            float distSpeed = safeDistance < _currentDistance ? 28f : 10f;
            _currentDistance = Mathf.Lerp(_currentDistance, safeDistance, 1f - Mathf.Exp(-distSpeed * dt));

            Vector3 resolvedCamPos = finalPivot + backDir * _currentDistance;
            targetCamera.transform.SetPositionAndRotation(resolvedCamPos, camRot);

            float targetFov = _aimBlend > 0.01f
                ? Mathf.Lerp(normalFov, aimFov, _aimBlend)
                : (CurrentLockTarget != null ? lockOnFov : normalFov);
            float targetDodgeBoost = heroMotor.IsDodging
                ? Mathf.Sin(heroMotor.DodgeNormalized * Mathf.PI) * dodgeFovBoost
                : 0f;
            _dodgeFovOffset = Mathf.Lerp(_dodgeFovOffset, targetDodgeBoost, 1f - Mathf.Exp(-18f * dt));
            targetCamera.fieldOfView = Mathf.Lerp(targetCamera.fieldOfView, targetFov + _dodgeFovOffset, 1f - Mathf.Exp(-12f * dt));

            // Feed planar basis & lock-on target back to HeroCharacterMotor
            Vector3 fwdPlanar = targetCamera.transform.forward;
            fwdPlanar.y = 0f;
            if (fwdPlanar.sqrMagnitude < 0.0001f) fwdPlanar = Vector3.forward;
            Vector3 rightPlanar = targetCamera.transform.right;
            rightPlanar.y = 0f;
            if (rightPlanar.sqrMagnitude < 0.0001f) rightPlanar = Vector3.right;

            heroMotor.CameraForwardPlanar = fwdPlanar.normalized;
            heroMotor.CameraRightPlanar = rightPlanar.normalized;
            heroMotor.LockedTarget = CurrentLockTarget;
        }
    }
}
