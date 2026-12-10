using UnityEngine;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Animated 3D Co-Op Squad Ranger companion mimicking a real human co-op teammate (ready for Milestone 9 netcode):
    /// - Full 25-bone Hero rig + 2-layer Run-and-Gun aiming, reactive 360° Hero_DodgeRoll evasion with i-frames
    /// - Real Raid HP pool: takes real boss projectile, ground-hazard & charge damage
    /// - Downed & Team Revive state: if reduced to 0 HP, enters DOWNED state (0 DPS); Hero can stand nearby (<= 4.6m)
    ///   to fast-revive in ~1.6s, or emergency shield auto-recovers after 9.0s.
    /// </summary>
    public sealed class CoopSquadBot : MonoBehaviour
    {
        public string callsign = "VEX";
        public string roleTitle = "Rift Ranger";
        public Color accentColor = new Color(0.14f, 0.94f, 1f);
        public Animator botAnimator;
        public float orbitRadius = 23f;
        public float orbitSpeed = 0.46f;
        public float phaseOffset = 0f;
        public float fireInterval = 0.72f;
        public float boltDamage = 14f;
        public float totalDamageDealt;
        public int timesFastRevivedThisRun;
        public float currentHp = 135f;
        public float maxHp = 135f;

        private const float DownedAutoRecoverDuration = 9.0f;

        private static readonly int HashIdle      = Animator.StringToHash("Hero_Idle");
        private static readonly int HashRun       = Animator.StringToHash("Hero_Run");
        private static readonly int HashAim       = Animator.StringToHash("Hero_AimShoot");
        private static readonly int HashJumpUp    = Animator.StringToHash("Hero_JumpUp");
        private static readonly int HashFall      = Animator.StringToHash("Hero_Fall");
        private static readonly int HashDodgeRoll = Animator.StringToHash("Hero_DodgeRoll");
        private static readonly int HashVictory   = Animator.StringToHash("Hero_Victory");

        private float _fireTimer;
        private float _shootAnimTimer;
        private float _jumpPhase;
        private float _dodgeTimer;
        private float _invulnTimer;
        private float _dodgeCooldown;
        private Vector3 _dodgeDir = Vector3.right;
        private float _downedTimer;
        private int _activeHash;
        private bool _victory;

        public bool IsDowned => _downedTimer > 0f;
        public bool IsDodging => _dodgeTimer > 0f;
        public bool IsInvulnerable => _invulnTimer > 0f || _victory;
        public bool IsBeingFastRevived { get; private set; }
        public float DownedSecondsRemaining => _downedTimer;
        public float HpNormalized => maxHp > 0.01f ? Mathf.Clamp01(currentHp / maxHp) : 1f;

        private void Awake()
        {
            if (botAnimator == null) botAnimator = GetComponentInChildren<Animator>(true);
            currentHp = maxHp;
        }

        public void ResetBotState()
        {
            _victory = false;
            totalDamageDealt = 0f;
            timesFastRevivedThisRun = 0;
            currentHp = maxHp;
            _downedTimer = 0f;
            _dodgeTimer = 0f;
            _invulnTimer = 0f;
            _dodgeCooldown = 0f;
            IsBeingFastRevived = false;
            SetUpperGunLayerWeight(0f);
            PlayBotClip(HashIdle, 0.10f, 1.0f);
        }

        public void SetVictory(bool isVictory)
        {
            _victory = isVictory;
            if (isVictory)
            {
                _downedTimer = 0f;
                IsBeingFastRevived = false;
                SetUpperGunLayerWeight(0f);
                PlayBotClip(HashVictory, 0.14f, 1.0f);
            }
        }

        /// <summary>
        /// Called when an incoming boss projectile or melee charge approaches this teammate.
        /// Mimics human reaction by rolling sideways when dodge cooldown is ready!
        /// </summary>
        public bool TryReactiveDodge(Vector3 threatPos)
        {
            if (IsDowned || _victory || _dodgeTimer > 0f || _dodgeCooldown > 0f) return false;
            if (Random.value > 0.66f)
            {
                // Human-like imperfect reaction window
                _dodgeCooldown = 0.55f;
                return false;
            }

            Vector3 away = transform.position - threatPos;
            away.y = 0f;
            Vector3 perp = away.sqrMagnitude > 0.05f
                ? new Vector3(-away.normalized.z, 0f, away.normalized.x)
                : transform.right;
            if (Random.value < 0.5f) perp = -perp;

            _dodgeDir = (perp * 0.85f + (away.sqrMagnitude > 0.05f ? away.normalized * 0.35f : Vector3.zero)).normalized;
            _dodgeTimer = 0.44f;
            _invulnTimer = 0.48f;
            _dodgeCooldown = 2.75f;
            SetUpperGunLayerWeight(0f);
            PlayBotClip(HashDodgeRoll, 0.05f, 1.1f);
            return true;
        }

        public bool ApplyRaidDamage(float dmg)
        {
            if (IsDowned || IsInvulnerable || dmg <= 0f) return false;
            currentHp = Mathf.Max(0f, currentHp - dmg);
            if (currentHp <= 0f)
            {
                _downedTimer = DownedAutoRecoverDuration;
                _dodgeTimer = 0f;
                _shootAnimTimer = 0f;
                SetUpperGunLayerWeight(0f);
                return true; // Newly downed!
            }
            return false;
        }

        private void SetUpperGunLayerWeight(float w)
        {
            if (botAnimator == null || !botAnimator.isActiveAndEnabled || botAnimator.runtimeAnimatorController == null) return;
            if (botAnimator.layerCount > 1)
            {
                botAnimator.SetLayerWeight(1, w);
                if (w > 0.5f)
                {
                    botAnimator.Play(HashAim, 1);
                }
            }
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

        public bool TickAndShouldFire(Transform bossTarget, Vector3 heroWorldPos, float dt, out Vector3 fireOrigin, out Vector3 fireDir)
        {
            fireOrigin = transform.position + Vector3.up * 1.25f;
            fireDir = transform.forward;
            IsBeingFastRevived = false;

            if (_invulnTimer > 0f) _invulnTimer = Mathf.Max(0f, _invulnTimer - dt);
            if (_dodgeCooldown > 0f) _dodgeCooldown = Mathf.Max(0f, _dodgeCooldown - dt);

            if (_victory)
            {
                transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                SetUpperGunLayerWeight(0f);
                PlayBotClip(HashVictory, 0.15f, 1.0f);
                return false;
            }

            // DOWNED STATE: 0 DPS until Hero sprints nearby (<= 4.6m) for 1.6s fast-revive or 9s emergency reboot!
            if (_downedTimer > 0f)
            {
                transform.position = new Vector3(transform.position.x, 0f, transform.position.z);
                float heroDist = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(heroWorldPos.x, heroWorldPos.z));
                if (heroDist <= 4.6f)
                {
                    IsBeingFastRevived = true;
                    _downedTimer = Mathf.Max(0f, _downedTimer - dt * 5.6f);
                }
                else
                {
                    _downedTimer = Mathf.Max(0f, _downedTimer - dt);
                }

                if (_downedTimer <= 0f)
                {
                    if (IsBeingFastRevived)
                    {
                        timesFastRevivedThisRun++;
                        TezosArena.Core.HeroProgressionAndArmory.RecordCoopTeammateRevive();
                    }
                    currentHp = IsBeingFastRevived ? maxHp : (maxHp * 0.65f);
                    _invulnTimer = 1.6f;
                    IsBeingFastRevived = false;
                }
                else
                {
                    SetUpperGunLayerWeight(0f);
                    PlayBotClip(HashFall, 0.14f, 0.35f);
                    return false;
                }
            }

            if (bossTarget == null)
            {
                SetUpperGunLayerWeight(0f);
                PlayBotClip(HashIdle, 0.16f, 1.0f);
                return false;
            }

            // Active 360° Evasive Dodge-Roll!
            if (_dodgeTimer > 0f)
            {
                _dodgeTimer = Mathf.Max(0f, _dodgeTimer - dt);
                Vector3 next = transform.position + _dodgeDir * (16.8f * dt);
                next.y = 0f;
                Vector2 p = new Vector2(next.x, next.z);
                if (p.magnitude > 42f) { p = p.normalized * 42f; next.x = p.x; next.z = p.y; }
                transform.position = next;
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(_dodgeDir, Vector3.up), 24f * dt);
                SetUpperGunLayerWeight(0f);
                PlayBotClip(HashDodgeRoll, 0.05f, 1.15f);
                return false;
            }

            // Dynamic flanking raid movement around the active boss position!
            float t = Time.time * orbitSpeed + phaseOffset;
            float r = orbitRadius + Mathf.Sin(t * 2.3f) * 6.5f;
            Vector3 orbitCenter = Vector3.Lerp(Vector3.zero, new Vector3(bossTarget.position.x, 0f, bossTarget.position.z), 0.35f);
            Vector3 desired = orbitCenter + new Vector3(Mathf.Sin(t) * r, 0f, Mathf.Cos(t) * r - 3f);
            Vector2 dp = new Vector2(desired.x, desired.z);
            if (dp.magnitude > 41f) { dp = dp.normalized * 41f; desired.x = dp.x; desired.z = dp.y; }

            Vector3 toDesired = desired - transform.position;
            toDesired.y = 0f;
            float moved = 0f;
            if (toDesired.sqrMagnitude > 0.35f)
            {
                float step = Mathf.Min(toDesired.magnitude, 9.8f * dt);
                transform.position += toDesired.normalized * step;
                moved = step / Mathf.Max(dt, 0.001f);
            }

            // Acrobatic thruster hop over low ground hazards
            _jumpPhase += dt * 1.25f;
            float hopWave = Mathf.Sin(_jumpPhase);
            float hop = hopWave > 0.74f ? Mathf.Sin(((hopWave - 0.74f) / 0.26f) * Mathf.PI) * 1.25f : 0f;
            transform.position = new Vector3(transform.position.x, hop, transform.position.z);
            fireOrigin = transform.position + Vector3.up * 1.25f;

            Vector3 toBoss = (bossTarget.position + Vector3.up * 2.4f) - fireOrigin;
            Vector3 flatLook = new Vector3(toBoss.x, 0f, toBoss.z);
            if (flatLook.sqrMagnitude > 0.1f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flatLook.normalized, Vector3.up), 11f * dt);
            }

            currentHp = Mathf.Min(maxHp, currentHp + 2.6f * dt);
            if (_shootAnimTimer > 0f) _shootAnimTimer -= dt;

            bool fired = false;
            _fireTimer -= dt;
            if (_fireTimer <= 0f)
            {
                _fireTimer = fireInterval + Random.Range(-0.08f, 0.12f);
                _shootAnimTimer = 0.32f;
                fireDir = toBoss.normalized;
                fired = true;
            }

            // Smooth 2-layer Run-and-Gun animation (legs stride cleanly on Layer 0 while rifle aims on Layer 1!)
            SetUpperGunLayerWeight(_shootAnimTimer > 0f && hop <= 0.15f ? 1f : 0f);
            if (hop > 0.18f) PlayBotClip(HashJumpUp, 0.08f, 1.0f);
            else if (moved > 1.4f) PlayBotClip(HashRun, 0.12f, Mathf.Clamp(moved / 8.2f, 0.88f, 1.35f));
            else if (_shootAnimTimer > 0f) PlayBotClip(HashAim, 0.08f, 1.2f);
            else PlayBotClip(HashIdle, 0.16f, 1.0f);

            return fired;
        }
    }
}
