using System.Collections.Generic;
using UnityEngine;

namespace TezosArena.Core
{
    /// <summary>
    /// Marks a boss or targetable entity for the Boss Lock-On camera and targeting system.
    /// Uses a static registry to avoid per-frame allocations or FindObjectsByType calls.
    /// </summary>
    public sealed class LockOnTarget : MonoBehaviour
    {
        private static readonly List<LockOnTarget> ActiveTargets = new List<LockOnTarget>(8);

        public string displayName = "BOSS TARGET";
        public Vector3 aimOffset = new Vector3(0f, 2.2f, 0f);
        public float maxLockDistance = 42f;
        public bool isBoss = true;

        public Vector3 AimWorldPosition => transform.position + transform.rotation * aimOffset;

        private void OnEnable()
        {
            if (!ActiveTargets.Contains(this))
            {
                ActiveTargets.Add(this);
            }
        }

        private void OnDisable()
        {
            ActiveTargets.Remove(this);
        }

        public static LockOnTarget FindBestTarget(Vector3 origin, Vector3 cameraForward)
        {
            LockOnTarget best = null;
            float bestScore = float.NegativeInfinity;

            for (int i = 0; i < ActiveTargets.Count; i++)
            {
                LockOnTarget candidate = ActiveTargets[i];
                if (candidate == null || !candidate.isActiveAndEnabled) continue;

                Vector3 toTarget = candidate.AimWorldPosition - origin;
                float dist = toTarget.magnitude;
                if (dist < 0.5f || dist > candidate.maxLockDistance) continue;

                float facingDot = Vector3.Dot(cameraForward.normalized, toTarget / dist);
                float score = facingDot * 2.0f - (dist / candidate.maxLockDistance) + (candidate.isBoss ? 0.5f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }
    }
}
