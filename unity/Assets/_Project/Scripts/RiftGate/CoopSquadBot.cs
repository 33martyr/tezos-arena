using UnityEngine;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Animated 3D Co-Op Squad AI Ranger companion (shares our 25-bone Hero rig & AC_TezosHero.controller).
    /// Lives in its own matching .cs file so Unity serializes every instance cleanly into WebGL scenes.
    /// </summary>
    public sealed class CoopSquadBot : MonoBehaviour
    {
        public string callsign = "VEX";
        public string roleTitle = "Rift Ranger";
        public Color accentColor = new Color(0.14f, 0.94f, 1f);
        public Animator botAnimator;
        public float orbitRadius = 24f;
        public float orbitSpeed = 0.42f;
        public float phaseOffset = 0f;
        public float fireInterval = 0.58f;
        public float boltDamage = 28f;
        public float totalDamageDealt;
        public float currentHp = 100f;
        public float maxHp = 100f;

        private static readonly int HashIdle    = Animator.StringToHash("Hero_Idle");
        private static readonly int HashRun     = Animator.StringToHash("Hero_Run");
        private static readonly int HashAim     = Animator.StringToHash("Hero_AimShoot");
        private static readonly int HashJumpUp  = Animator.StringToHash("Hero_JumpUp");
        private static readonly int HashVictory = Animator.StringToHash("Hero_Victory");

        private float _fireTimer;
        private float _shootAnimTimer;
        private float _jumpPhase;
        private int _activeHash;
        private bool _victory;

        private void Awake()
        {
            if (botAnimator == null) botAnimator = GetComponentInChildren<Animator>(true);
        }

        public void SetVictory(bool isVictory)
        {
            _victory = isVictory;
            if (isVictory) PlayBotClip(HashVictory, 0.14f, 1.0f);
        }

        private void PlayBotClip(int hash, float fade, float speed)
        {
            if (botAnimator == null || !botAnimator.isActiveAndEnabled || botAnimator.runtimeAnimatorController == null) return;
            botAnimator.speed = speed;
            if (hash != _activeHash)
            {
                _activeHash = hash;
                botAnimator.CrossFadeInFixedTime(hash, fade, 0);
            }
        }

        public bool TickAndShouldFire(Transform bossTarget, float dt, out Vector3 fireOrigin, out Vector3 fireDir)
        {
            fireOrigin = transform.position + Vector3.up * 1.25f;
            fireDir = transform.forward;
            if (_victory)
            {
                transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                PlayBotClip(HashVictory, 0.15f, 1.0f);
                return false;
            }
            if (bossTarget == null)
            {
                PlayBotClip(HashIdle, 0.16f, 1.0f);
                return false;
            }

            float t = Time.time * orbitSpeed + phaseOffset;
            float r = orbitRadius + Mathf.Sin(t * 2.1f) * 6.5f;
            Vector3 desired = new Vector3(Mathf.Sin(t) * r, 0f, Mathf.Cos(t) * r - 4f);
            Vector3 toDesired = desired - transform.position;
            toDesired.y = 0f;
            float moved = 0f;
            if (toDesired.sqrMagnitude > 0.4f)
            {
                float step = Mathf.Min(toDesired.magnitude, 9.5f * dt);
                transform.position += toDesired.normalized * step;
                moved = step / Mathf.Max(dt, 0.001f);
            }

            // Occasional acrobatic thruster hop while flanking the boss!
            _jumpPhase += dt * 1.15f;
            float hopWave = Mathf.Sin(_jumpPhase);
            float hop = hopWave > 0.72f ? Mathf.Sin(((hopWave - 0.72f) / 0.28f) * Mathf.PI) * 1.15f : 0f;
            transform.position = new Vector3(transform.position.x, hop, transform.position.z);

            Vector3 toBoss = (bossTarget.position + Vector3.up * 2.4f) - fireOrigin;
            Vector3 flatLook = new Vector3(toBoss.x, 0f, toBoss.z);
            if (flatLook.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatLook.normalized, Vector3.up), 10f * dt);
            }

            currentHp = Mathf.Min(maxHp, currentHp + 3.5f * dt);
            if (_shootAnimTimer > 0f) _shootAnimTimer -= dt;

            bool fired = false;
            _fireTimer -= dt;
            if (_fireTimer <= 0f)
            {
                _fireTimer = fireInterval + Random.Range(-0.08f, 0.12f);
                _shootAnimTimer = 0.26f;
                fireDir = toBoss.normalized;
                fired = true;
            }

            // Drive real 25-bone skeletal animation on Co-Op Bots (Run / AimShoot / Jump / Idle)!
            if (hop > 0.18f) PlayBotClip(HashJumpUp, 0.08f, 1.0f);
            else if (_shootAnimTimer > 0f) PlayBotClip(HashAim, 0.08f, 1.4f);
            else if (moved > 1.5f) PlayBotClip(HashRun, 0.12f, Mathf.Clamp(moved / 8.0f, 0.85f, 1.35f));
            else PlayBotClip(HashIdle, 0.16f, 1.0f);

            return fired;
        }
    }
}
