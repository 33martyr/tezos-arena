using UnityEngine;
using TezosArena.Input;

namespace TezosArena.UI
{
    /// <summary>
    /// Minimal Milestone 1 smoke-test controller: moves a stylized hero proxy on the lit 3D floor
    /// and orbits the preview camera so controller/KB+M responsiveness is verified directly in WebGL.
    /// (Replaced in Milestone 2 by the full CharacterController + Free/Locked/OTS/Lock-On camera rig.)
    /// </summary>
    public sealed class SmokeTestRigController : MonoBehaviour
    {
        public TezosInputMonitor inputMonitor;
        public Transform heroProxy;
        public Transform cameraTransform;
        public Transform spinningBeacon;

        [Header("Smoke Test Tuning")]
        public float moveSpeed = 7.5f;
        public float jumpVelocity = 7.8f;
        public float gravity = -22f;
        public float dodgeBurstSpeed = 14f;
        public float dodgeDuration = 0.22f;
        public float orbitDistance = 9.5f;
        public float orbitHeight = 4.2f;
        public float lookSpeed = 135f;

        private float _yaw = 20f;
        private float _pitch = 22f;
        private float _verticalVelocity;
        private float _dodgeTimer;
        private Vector3 _dodgeDir = Vector3.forward;

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (spinningBeacon != null)
            {
                spinningBeacon.Rotate(Vector3.up, 70f * dt, Space.World);
                spinningBeacon.Rotate(Vector3.right, 35f * dt, Space.Self);
            }

            if (inputMonitor == null || heroProxy == null) return;
            InputSnapshot input = inputMonitor.Current;

            if (inputMonitor.HasUserInteracted)
            {
                _yaw += input.Look.x * lookSpeed * dt;
                _pitch = Mathf.Clamp(_pitch - input.Look.y * lookSpeed * 0.75f * dt, 8f, 65f);
            }
            else
            {
                // Gentle idle orbit before user interacts
                _yaw += 12f * dt;
            }

            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 forward = yawRot * Vector3.forward;
            Vector3 right = yawRot * Vector3.right;
            Vector3 desiredMove = forward * input.Move.y + right * input.Move.x;
            if (desiredMove.sqrMagnitude > 1f) desiredMove.Normalize();

            if (input.DodgePressed && _dodgeTimer <= 0f)
            {
                _dodgeTimer = dodgeDuration;
                _dodgeDir = desiredMove.sqrMagnitude > 0.01f ? desiredMove : heroProxy.forward;
            }

            Vector3 horizVelocity;
            if (_dodgeTimer > 0f)
            {
                _dodgeTimer -= dt;
                horizVelocity = _dodgeDir * dodgeBurstSpeed;
            }
            else
            {
                horizVelocity = desiredMove * moveSpeed;
            }

            if (horizVelocity.sqrMagnitude > 0.01f)
            {
                Quaternion targetFacing = Quaternion.LookRotation(horizVelocity.normalized, Vector3.up);
                heroProxy.rotation = Quaternion.Slerp(heroProxy.rotation, targetFacing, 14f * dt);
            }

            Vector3 pos = heroProxy.position;
            bool grounded = pos.y <= 0.001f;
            if (grounded && input.JumpPressed)
            {
                _verticalVelocity = jumpVelocity;
                grounded = false;
            }

            _verticalVelocity += gravity * dt;
            pos += horizVelocity * dt;
            pos.y += _verticalVelocity * dt;

            if (pos.y < 0f)
            {
                pos.y = 0f;
                _verticalVelocity = 0f;
            }

            // Keep proxy within test floor bounds
            pos.x = Mathf.Clamp(pos.x, -16f, 16f);
            pos.z = Mathf.Clamp(pos.z, -16f, 16f);
            heroProxy.position = pos;

            if (cameraTransform != null)
            {
                Vector3 pivot = pos + Vector3.up * 1.6f;
                Quaternion orbitRot = Quaternion.Euler(_pitch, _yaw, 0f);
                Vector3 camOffset = orbitRot * new Vector3(0f, 0f, -orbitDistance);
                cameraTransform.position = pivot + camOffset + Vector3.up * (orbitHeight * 0.25f);
                cameraTransform.LookAt(pivot);
            }
        }
    }
}
