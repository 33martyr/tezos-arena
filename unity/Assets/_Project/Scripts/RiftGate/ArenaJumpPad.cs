using UnityEngine;
using TezosArena.Player;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Glowing battleplex launch pad that vaults the hero high into the air and refreshes Double Jump.
    /// </summary>
    public sealed class ArenaJumpPad : MonoBehaviour
    {
        public HeroCharacterMotor heroMotor;
        public Transform glowRing;
        public float triggerRadius = 1.65f;
        public float launchVelocity = 17.5f;
        public float cooldownSeconds = 0.45f;

        private float _cooldown;
        private float _pulseTimer;
        private Vector3 _baseRingScale = Vector3.one;

        private void Awake()
        {
            if (glowRing != null) _baseRingScale = glowRing.localScale;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_cooldown > 0f) _cooldown = Mathf.Max(0f, _cooldown - dt);
            if (_pulseTimer > 0f) _pulseTimer = Mathf.Max(0f, _pulseTimer - dt);

            if (glowRing != null)
            {
                float idlePulse = 1f + 0.06f * Mathf.Sin(Time.time * 4.5f);
                float burst = _pulseTimer > 0f ? 1f + (_pulseTimer / 0.35f) * 0.45f : 1f;
                glowRing.localScale = _baseRingScale * (idlePulse * burst);
            }

            if (heroMotor == null || _cooldown > 0f) return;

            Vector3 hp = heroMotor.transform.position;
            Vector3 pp = transform.position;
            float flatDist = Vector2.Distance(new Vector2(hp.x, hp.z), new Vector2(pp.x, pp.z));
            float vertDist = Mathf.Abs(hp.y - pp.y);

            if (flatDist <= triggerRadius && vertDist <= 1.25f)
            {
                heroMotor.ApplyExternalLaunch(launchVelocity);
                _cooldown = cooldownSeconds;
                _pulseTimer = 0.35f;
            }
        }
    }
}
