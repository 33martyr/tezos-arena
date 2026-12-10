using System.Collections.Generic;
using UnityEngine;
using TezosArena.Core;
using TezosArena.Input;
using TezosArena.Player;

namespace TezosArena.RiftGate
{
    public struct DamagePopup
    {
        public Vector3 worldPos;
        public string text;
        public Color color;
        public float timer;
        public float maxTime;
    }

    /// <summary>
    /// Full Siege-Worlds / Ratchet-inspired zero-GC Arena Combat Engine:
    /// - Hero Plasma Blaster (LMB / R2), Omni-Wrench Cleave (F / Square), Rift Nova Launcher (Q / R1)
    /// - Real shootable Explosive Barrels with massive AoE boss blast damage
    /// - 3-Phase Boss HP, enrage escalation, telegraphed plasma volleys & dodgeable shockwave slams
    /// - Player HP + regenerating Energy Shield + full Dodge i-Frame protection
    /// - Co-Op Squad Mode (2 AI Rift Rangers fighting alongside you with live Damage Race stats!)
    /// </summary>
    public sealed class SiegeCombatController : MonoBehaviour
    {
        public TezosInputMonitor inputMonitor;
        public HeroCharacterMotor heroMotor;
        public HeroProceduralAnimator heroAnimator;
        public UnityEngine.Camera mainCamera;
        public ArenaThemeApplier themeApplier;
        public LockOnTarget hubPracticeTarget;
        public bool isHubSandboxMode = false;
        public Material playerBoltMat;
        public Material novaRocketMat;
        public Material bossOrbMat;
        public Material blastVfxMat;
        public Material fireballMat;
        public Material fireBlastMat;
        public Material cannonballMat;
        public Material venomOrbMat;
        public Material iceShardMat;
        public Material voidPlasmaMat;
        public ExplosiveBarrelTarget[] barrels;
        public CoopSquadBot[] coopBots;

        // Public HUD state
        public float HeroMaxHp { get; private set; } = 100f;
        public float HeroHp { get; private set; } = 100f;
        public float HeroMaxShield { get; private set; } = 50f;
        public float HeroShield { get; private set; } = 50f;
        public float NovaCooldown01 => Mathf.Clamp01(1f - _novaCooldown / NovaCooldownDuration);
        public float PlayerDamageDealt { get; private set; }
        public int ComboHits { get; private set; }
        public float BossMaxHp { get; private set; } = 3600f;
        public float BossHp { get; private set; } = 3600f;
        public int BossPhase { get; private set; } = 1;
        public bool IsVictory { get; private set; }
        public bool IsDefeat { get; private set; }
        public bool IsCoopActive { get; private set; }
        public float RunElapsedSeconds { get; private set; }
        public float ScreenDamageFlash { get; private set; }
        public bool IsPaused { get; set; }

        public readonly List<DamagePopup> ActivePopups = new List<DamagePopup>(24);

        private const float BlasterFireRate = 0.155f;
        private const float NovaCooldownDuration = 4.2f;
        private const float ShieldRegenDelay = 3.2f;

        private float _blasterTimer;
        private float _novaCooldown;
        private float _wrenchDamageCooldown;
        private float _bossAttackTimer = 2.2f;
        private int _bossAttackCount;
        private float _pendingBossBurstDelay;
        private int _pendingBossStreamShots;
        private bool _pendingBossIsSpecial;
        private float _shieldDelayTimer;
        private float _comboDecayTimer;

        private BossArenaPresence _activeBoss;
        private Transform _activeBossTransform;

        private sealed class PooledBolt
        {
            public GameObject go;
            public TrailRenderer trail;
            public Vector3 velocity;
            public float gravityAccel;
            public float life;
            public float damage;
            public float radius;
            public bool isPlayerSide;
            public bool isExplosive;
            public Material impactBlastMat;
            public CoopSquadBot ownerBot;
        }

        private sealed class PooledBlast
        {
            public GameObject go;
            public Renderer rend;
            public float timer;
            public float duration;
            public float maxScale;
        }

        private readonly List<PooledBolt> _bolts = new List<PooledBolt>(64);
        private readonly List<PooledBlast> _blasts = new List<PooledBlast>(16);

        private void Start()
        {
            IsCoopActive = !isHubSandboxMode && RiftRunContext.IsCoopSquadEnabled;
            BossMaxHp = IsCoopActive ? 5400f : 3400f;
            BossHp = BossMaxHp;
            HeroHp = HeroMaxHp;
            HeroShield = HeroMaxShield;

            if (heroAnimator == null && heroMotor != null)
            {
                heroAnimator = heroMotor.GetComponent<HeroProceduralAnimator>();
            }
            if (isHubSandboxMode && hubPracticeTarget == null)
            {
                hubPracticeTarget = FindFirstObjectByType<LockOnTarget>();
            }

            if (coopBots != null)
            {
                for (int i = 0; i < coopBots.Length; i++)
                {
                    if (coopBots[i] != null)
                    {
                        coopBots[i].gameObject.SetActive(IsCoopActive);
                        coopBots[i].totalDamageDealt = 0f;
                    }
                }
            }

            CreatePools();
            ResolveActiveBoss();
        }

        private void ResolveActiveBoss()
        {
            if (themeApplier != null && themeApplier.ActiveBossPresence != null)
            {
                _activeBoss = themeApplier.ActiveBossPresence;
                _activeBossTransform = _activeBoss.transform;
                return;
            }

            BossArenaPresence[] found = FindObjectsByType<BossArenaPresence>(FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] != null && found[i].gameObject.activeInHierarchy)
                {
                    _activeBoss = found[i];
                    _activeBossTransform = _activeBoss.transform;
                    break;
                }
            }
        }

        private void CreatePools()
        {
            GameObject poolRoot = new GameObject("CombatVfxPool");
            for (int i = 0; i < 48; i++)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = $"Bolt_{i}";
                g.layer = 2; // Ignore Raycast
                g.transform.SetParent(poolRoot.transform, false);
                Destroy(g.GetComponent<Collider>());

                TrailRenderer tr = g.AddComponent<TrailRenderer>();
                tr.time = 0.12f;
                tr.minVertexDistance = 0.05f;
                tr.startWidth = 0.18f;
                tr.endWidth = 0.01f;
                tr.numCornerVertices = 2;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                if (playerBoltMat != null) tr.sharedMaterial = playerBoltMat;

                g.SetActive(false);
                _bolts.Add(new PooledBolt { go = g, trail = tr });
            }
            for (int i = 0; i < 20; i++)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = $"Blast_{i}";
                g.layer = 2; // Ignore Raycast
                g.transform.SetParent(poolRoot.transform, false);
                Destroy(g.GetComponent<Collider>());
                Renderer r = g.GetComponent<Renderer>();
                if (blastVfxMat != null) r.sharedMaterial = blastVfxMat;
                g.SetActive(false);
                _blasts.Add(new PooledBlast { go = g, rend = r });
            }
        }

        public void RestartEncounter()
        {
            IsVictory = false;
            IsDefeat = false;
            BossHp = BossMaxHp;
            BossPhase = 1;
            HeroHp = HeroMaxHp;
            HeroShield = HeroMaxShield;
            PlayerDamageDealt = 0f;
            ComboHits = 0;
            RunElapsedSeconds = 0f;
            _bossAttackTimer = 1.8f;
            _pendingBossStreamShots = 0;
            _pendingBossBurstDelay = 0f;
            if (_activeBoss != null)
            {
                _activeBoss.EnrageMultiplier = 1.0f;
                _activeBoss.ResetBossState();
            }
            if (heroMotor != null) heroMotor.ResetToSpawn();
            if (coopBots != null)
            {
                for (int i = 0; i < coopBots.Length; i++)
                {
                    if (coopBots[i] != null)
                    {
                        coopBots[i].totalDamageDealt = 0f;
                        coopBots[i].SetVictory(false);
                    }
                }
            }
        }

        private void Update()
        {
            if (_activeBoss != null) _activeBoss.IsPaused = IsPaused;
            if (IsPaused) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_activeBoss == null) ResolveActiveBoss();

            ScreenDamageFlash = Mathf.MoveTowards(ScreenDamageFlash, 0f, dt * 2.4f);
            UpdatePopups(dt);
            UpdateBlasts(dt);

            if (IsVictory || IsDefeat)
            {
                UpdateBolts(dt);
                return;
            }

            RunElapsedSeconds += dt;
            _blasterTimer = Mathf.Max(0f, _blasterTimer - dt);
            _novaCooldown = Mathf.Max(0f, _novaCooldown - dt);
            _wrenchDamageCooldown = Mathf.Max(0f, _wrenchDamageCooldown - dt);
            _comboDecayTimer = Mathf.Max(0f, _comboDecayTimer - dt);
            if (_comboDecayTimer <= 0f) ComboHits = 0;

            // Regenerate energy shield out of combat damage
            if (_shieldDelayTimer > 0f) _shieldDelayTimer -= dt;
            else if (HeroShield < HeroMaxShield) HeroShield = Mathf.Min(HeroMaxShield, HeroShield + 14f * dt);

            HandleHeroWeapons();
            UpdateCoopSquad(dt);
            UpdateBossAttacks(dt);
            UpdateBolts(dt);
        }

        private void HandleHeroWeapons()
        {
            if (inputMonitor == null || heroMotor == null || !inputMonitor.HasUserInteracted) return;
            InputSnapshot snap = inputMonitor.Current;

            Vector3 muzzle = (heroAnimator != null && heroAnimator.gunMuzzlePoint != null && !heroMotor.IsDodging)
                ? heroAnimator.gunMuzzlePoint.position
                : (heroMotor.transform.position + Vector3.up * 1.15f + heroMotor.transform.right * 0.26f + heroMotor.transform.forward * 0.72f);
            Vector3 aimPoint = GetHeroAimTargetPoint(muzzle);
            Vector3 fireDir = (aimPoint - muzzle);
            fireDir = fireDir.sqrMagnitude > 0.001f ? fireDir.normalized : heroMotor.transform.forward;

            // 1. Primary Heavy Plasma Assault Cannon (LMB / RT / R2)
            if ((snap.ShootPressed || snap.ShootHeld || snap.ShootAnalog > 0.25f) && _blasterTimer <= 0f)
            {
                _blasterTimer = BlasterFireRate;
                if (heroAnimator != null) heroAnimator.TriggerMuzzleFlash(0.065f);
                SpawnBolt(muzzle, fireDir * 64f, 48f, 0.36f, isPlayerSide: true, isExplosive: false, playerBoltMat, null);
            }

            // 2. Underbarrel Rift Nova Special Launcher (Q / RB / R1)
            if (snap.SpecialPressed && _novaCooldown <= 0f)
            {
                _novaCooldown = NovaCooldownDuration;
                heroMotor.TriggerNovaCast();
                if (heroAnimator != null) heroAnimator.TriggerMuzzleFlash(0.14f);
                SpawnBolt(muzzle, fireDir * 46f, 265f, 0.82f, isPlayerSide: true, isExplosive: true, novaRocketMat, null);
            }

            // 3. Close-Quarters Plasma Rifle Shock-Bash (F / X / Square)
            if (snap.MeleePressed && _wrenchDamageCooldown <= 0f)
            {
                int comboStep = Mathf.Clamp(heroMotor.MeleeComboIndex, 1, 3);
                _wrenchDamageCooldown = comboStep == 3 ? 0.44f : 0.30f;
                float strikeDmg = comboStep == 3 ? 225f : (comboStep == 2 ? 150f : 125f);
                float blastScale = comboStep == 3 ? 4.8f : 2.8f;

                Vector3 strikeCenter = heroMotor.transform.position + heroMotor.transform.forward * 2.2f + Vector3.up * 1.1f;
                SpawnBlast(strikeCenter, blastScale, comboStep == 3 ? 0.30f : 0.20f);

                if (_activeBossTransform != null && Vector3.Distance(strikeCenter, _activeBossTransform.position + Vector3.up * 2.2f) <= (comboStep == 3 ? 8.2f : 7.2f))
                {
                    DamageBoss(strikeDmg, _activeBossTransform.position + Vector3.up * 2.6f, null, isCrit: true);
                }
                else if (isHubSandboxMode && hubPracticeTarget != null && Vector3.Distance(strikeCenter, hubPracticeTarget.AimWorldPosition) <= 5.5f)
                {
                    SpawnFloatingPopup(hubPracticeTarget.AimWorldPosition, $"{Mathf.RoundToInt(strikeDmg)}!", new Color(1f, 0.82f, 0.18f));
                }
                CheckBarrelBlastAt(strikeCenter, comboStep == 3 ? 4.8f : 3.8f);
            }
        }

        private Vector3 GetHeroAimTargetPoint(Vector3 muzzlePos)
        {
            if (heroMotor != null && heroMotor.LockedTarget != null && !heroMotor.IsAiming)
            {
                return heroMotor.LockedTarget.AimWorldPosition;
            }

            if (_activeBossTransform != null && Vector3.Distance(heroMotor.transform.position, _activeBossTransform.position) < 62f)
            {
                Vector3 bossAim = _activeBossTransform.position + Vector3.up * 2.5f;
                if (mainCamera != null)
                {
                    Vector3 camDir = mainCamera.transform.forward;
                    Vector3 toBoss = (bossAim - mainCamera.transform.position).normalized;
                    if (Vector3.Dot(camDir, toBoss) > 0.90f)
                    {
                        return bossAim;
                    }
                }
                else
                {
                    return bossAim;
                }
            }

            if (mainCamera != null)
            {
                Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                if (Physics.Raycast(ray, out RaycastHit hit, 140f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                {
                    if (Vector3.Dot(hit.point - muzzlePos, mainCamera.transform.forward) > 1.0f)
                    {
                        return hit.point;
                    }
                }
                return ray.origin + ray.direction * 75f;
            }
            return heroMotor.transform.position + heroMotor.transform.forward * 45f + Vector3.up * 1.2f;
        }

        private void UpdateCoopSquad(float dt)
        {
            if (!IsCoopActive || coopBots == null || _activeBossTransform == null) return;
            for (int i = 0; i < coopBots.Length; i++)
            {
                CoopSquadBot bot = coopBots[i];
                if (bot == null || !bot.gameObject.activeInHierarchy) continue;
                if (bot.TickAndShouldFire(_activeBossTransform, dt, out Vector3 origin, out Vector3 dir))
                {
                    SpawnBolt(origin, dir * 52f, bot.boltDamage, 0.34f, isPlayerSide: true, isExplosive: false, playerBoltMat, bot);
                }
            }
        }

        private void UpdateBossAttacks(float dt)
        {
            if (_activeBoss == null || _activeBossTransform == null || heroMotor == null) return;

            float hpPct = BossHp / Mathf.Max(BossMaxHp, 1f);
            BossPhase = hpPct > 0.60f ? 1 : (hpPct > 0.25f ? 2 : 3);
            _activeBoss.EnrageMultiplier = BossPhase == 1 ? 1.0f : (BossPhase == 2 ? 1.25f : 1.55f);

            // Emit queued elemental projectiles right at the jaw-snap / cannon-blast peak of the boss animation!
            if (_pendingBossStreamShots > 0)
            {
                _pendingBossBurstDelay -= dt;
                if (_pendingBossBurstDelay <= 0f)
                {
                    EmitBossElementalVolley(_pendingBossIsSpecial, _pendingBossStreamShots);
                    _pendingBossStreamShots--;
                    _pendingBossBurstDelay = 0.11f;
                }
            }

            _bossAttackTimer -= dt;
            if (_bossAttackTimer > 0f) return;

            _bossAttackTimer = BossPhase == 1 ? 2.45f : (BossPhase == 2 ? 1.85f : 1.38f);
            _bossAttackCount++;
            bool isSpecialAttack = (BossPhase >= 2 && _bossAttackCount % 3 == 0) || (BossPhase == 1 && _bossAttackCount % 3 == 0);
            _activeBoss.TriggerAttackAnim(isSpecialAttack);

            BossAnimArchetype arch = _activeBoss.archetype;
            bool isInfernalFireSpitter = (arch == BossAnimArchetype.VolcanicBeast || arch == BossAnimArchetype.EmberDemonHound);
            _pendingBossIsSpecial = isSpecialAttack;
            _pendingBossBurstDelay = isSpecialAttack ? 0.40f : 0.28f;
            // Infernal Hounds spit a rapid flamethrower stream of blazing Fireballs across their jaw-whip!
            _pendingBossStreamShots = (!isSpecialAttack && isInfernalFireSpitter) ? (BossPhase + 2) : 1;
        }

        private void EmitBossElementalVolley(bool isSpecial, int streamRemaining)
        {
            if (_activeBoss == null || heroMotor == null) return;

            BossAnimArchetype arch = _activeBoss.archetype;
            Vector3 muzzle = _activeBoss.AttackMuzzlePosition;
            Vector3 target = heroMotor.transform.position + Vector3.up * 1.05f;
            Vector3 toTarget = target - muzzle;
            float dist = Mathf.Max(toTarget.magnitude, 1f);
            Vector3 baseDir = toTarget / dist;

            // 1. INFERNAL REALM BOSSES (2A Magma Hound & 2B Ember Hellhound) -> SPITTING BLAZING FIREBALLS & METEORS!
            if (arch == BossAnimArchetype.VolcanicBeast || arch == BossAnimArchetype.EmberDemonHound)
            {
                Material fMat = fireballMat != null ? fireballMat : bossOrbMat;
                Material fBlast = fireBlastMat != null ? fireBlastMat : blastVfxMat;
                SpawnBlast(muzzle, 1.9f, 0.14f, fBlast); // Fiery breath flash right at the open jaws!

                if (isSpecial)
                {
                    // Hellfire Meteor Roar: arcing molten fireballs raining across the arena!
                    int meteorCount = BossPhase == 1 ? 6 : (BossPhase == 2 ? 8 : 10);
                    for (int i = 0; i < meteorCount; i++)
                    {
                        float ang = ((float)i / meteorCount - 0.5f) * 96f;
                        Vector3 horizDir = Quaternion.Euler(0f, ang, 0f) * new Vector3(baseDir.x, 0f, baseDir.z).normalized;
                        float spd = Random.Range(21f, 29f);
                        Vector3 vel = horizDir * spd + Vector3.up * Random.Range(6.5f, 9.8f);
                        SpawnBolt(muzzle, vel, 18f, 0.96f, false, true, fMat, null, gravityAccel: -16.5f, trailWidth: 0.62f, trailTime: 0.28f, customBlastMat: fBlast);
                    }
                }
                else
                {
                    // Rapid Jaw-Whip Fireball Spit Stream (slight sweeping weave across the player!)
                    float sweepYaw = ((streamRemaining % 3) - 1) * 9.5f + Random.Range(-3.5f, 3.5f);
                    float speed = BossPhase == 1 ? 28f : (BossPhase == 2 ? 32f : 36f);
                    // Compensate slight gravity arc so spat fireballs land right at player chest height!
                    float flightT = dist / speed;
                    Vector3 arcVel = Quaternion.Euler(0f, sweepYaw, 0f) * (baseDir * speed) + Vector3.up * (0.5f * 5.2f * flightT);
                    SpawnBolt(muzzle, arcVel, 15f, 0.88f, false, true, fMat, null, gravityAccel: -5.2f, trailWidth: 0.54f, trailTime: 0.24f, customBlastMat: fBlast);
                }
                return;
            }

            // 2. PIRATE'S COVE 1A CAPTAIN SCRAPBEARD -> HEAVY ARCING PIRATE CANNONBALL BROADSIDE!
            if (arch == BossAnimArchetype.HeavyPirateMech)
            {
                Material cMat = cannonballMat != null ? cannonballMat : bossOrbMat;
                Material cBlast = fireBlastMat != null ? fireBlastMat : blastVfxMat;
                SpawnBlast(muzzle, 2.2f, 0.15f, cBlast);
                int count = isSpecial ? (BossPhase + 5) : (BossPhase + 2);
                float spread = isSpecial ? 72f : 28f;
                float spd = 27f + BossPhase * 2.5f;
                for (int i = 0; i < count; i++)
                {
                    float frac = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * baseDir;
                    Vector3 vel = dir * spd + Vector3.up * 2.2f;
                    SpawnBolt(muzzle, vel, 16f, 0.84f, false, true, cMat, null, gravityAccel: -4.2f, trailWidth: 0.42f, trailTime: 0.20f, customBlastMat: cBlast);
                }
                return;
            }

            // 3. PIRATE'S COVE 1B ARACHNO-CORSAIR -> TOXIC BIO-VENOM ACID SPIT!
            if (arch == BossAnimArchetype.JumpingSpider)
            {
                Material vMat = venomOrbMat != null ? venomOrbMat : bossOrbMat;
                SpawnBlast(muzzle, 1.6f, 0.12f, vMat);
                int count = isSpecial ? 7 : (BossPhase + 2);
                float spread = isSpecial ? 80f : 34f;
                float spd = 26f + BossPhase * 3f;
                for (int i = 0; i < count; i++)
                {
                    float frac = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * baseDir;
                    SpawnBolt(muzzle, dir * spd + Vector3.up * 1.4f, 14f, 0.72f, false, false, vMat, null, gravityAccel: -3.2f, trailWidth: 0.36f, trailTime: 0.18f, customBlastMat: vMat);
                }
                return;
            }

            // 4. FROZEN WASTES (3A Cryo-Leviathan & 3B Glacier Stalker) -> ELONGATED RAZOR CRYO-ICE COMET SHARDS!
            if (arch == BossAnimArchetype.GlacialColossus || arch == BossAnimArchetype.FrostApexPredator)
            {
                Material iMat = iceShardMat != null ? iceShardMat : bossOrbMat;
                SpawnBlast(muzzle, 1.8f, 0.14f, iMat);
                int count = isSpecial ? (BossPhase + 6) : (BossPhase + 2);
                float spread = isSpecial ? 88f : 36f;
                float spd = 30f + BossPhase * 3f;
                for (int i = 0; i < count; i++)
                {
                    float frac = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * baseDir;
                    SpawnBolt(muzzle, dir * spd, 15f, 0.68f, false, false, iMat, null, gravityAccel: 0f, trailWidth: 0.32f, trailTime: 0.18f, customBlastMat: iMat, elongatedShard: true);
                }
                return;
            }

            // 5. ALIEN DIMENSION (4A Astral Voidlord & 4B Xeno-Stalker) -> COSMIC VOID PLASMA VOLLEY!
            Material aMat = voidPlasmaMat != null ? voidPlasmaMat : bossOrbMat;
            SpawnBlast(muzzle, 1.8f, 0.14f, aMat);
            int orbCount = isSpecial ? (BossPhase == 3 ? 9 : 7) : (BossPhase == 1 ? 3 : (BossPhase == 2 ? 5 : 7));
            float spreadTotal = isSpecial ? 86f : (BossPhase == 1 ? 26f : (BossPhase == 2 ? 48f : 66f));
            float speedVoid = BossPhase == 1 ? 25f : (BossPhase == 2 ? 29f : 33f);
            for (int i = 0; i < orbCount; i++)
            {
                float frac = orbCount > 1 ? ((float)i / (orbCount - 1) - 0.5f) : 0f;
                Vector3 dir = Quaternion.Euler(0f, frac * spreadTotal, 0f) * baseDir;
                SpawnBolt(muzzle, dir * speedVoid, 14f, 0.74f, false, false, aMat, null, gravityAccel: 0f, trailWidth: 0.38f, trailTime: 0.20f, customBlastMat: aMat);
            }
        }

        private void SpawnBolt(
            Vector3 pos,
            Vector3 vel,
            float dmg,
            float radius,
            bool isPlayerSide,
            bool isExplosive,
            Material mat,
            CoopSquadBot owner,
            float gravityAccel = 0f,
            float trailWidth = 0.18f,
            float trailTime = 0.10f,
            Material customBlastMat = null,
            bool elongatedShard = false)
        {
            for (int i = 0; i < _bolts.Count; i++)
            {
                PooledBolt b = _bolts[i];
                if (b.go.activeSelf) continue;
                b.go.transform.position = pos;
                if (vel.sqrMagnitude > 0.001f)
                {
                    b.go.transform.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up);
                }
                b.go.transform.localScale = ((isPlayerSide && !isExplosive) || elongatedShard)
                    ? new Vector3(radius * 0.62f, radius * 0.62f, radius * 3.5f)
                    : Vector3.one * radius;
                Renderer r = b.go.GetComponent<Renderer>();
                if (mat != null) r.sharedMaterial = mat;
                if (b.trail != null)
                {
                    b.trail.emitting = true;
                    if (mat != null) b.trail.sharedMaterial = mat;
                    b.trail.time = isPlayerSide ? (isExplosive ? 0.16f : 0.09f) : trailTime;
                    b.trail.startWidth = isPlayerSide ? (isExplosive ? 0.34f : 0.16f) : trailWidth;
                    b.trail.Clear();
                }
                b.velocity = vel;
                b.gravityAccel = gravityAccel;
                b.life = 3.0f;
                b.damage = dmg;
                b.radius = radius;
                b.isPlayerSide = isPlayerSide;
                b.isExplosive = isExplosive;
                b.impactBlastMat = customBlastMat != null ? customBlastMat : blastVfxMat;
                b.ownerBot = owner;
                b.go.SetActive(true);
                return;
            }
        }

        private void SpawnBlast(Vector3 pos, float maxScale, float duration, Material overrideMat = null)
        {
            for (int i = 0; i < _blasts.Count; i++)
            {
                PooledBlast bl = _blasts[i];
                if (bl.go.activeSelf) continue;
                bl.go.transform.position = pos;
                bl.go.transform.localScale = Vector3.one * 0.4f;
                if (bl.rend != null)
                {
                    Material m = overrideMat != null ? overrideMat : blastVfxMat;
                    if (m != null) bl.rend.sharedMaterial = m;
                }
                bl.timer = 0f;
                bl.duration = duration;
                bl.maxScale = maxScale;
                bl.go.SetActive(true);
                return;
            }
        }

        private void UpdateBolts(float dt)
        {
            Vector3 bossCenter = _activeBossTransform != null ? _activeBossTransform.position + Vector3.up * 2.4f : Vector3.zero;
            Vector3 heroCenter = heroMotor != null ? heroMotor.transform.position + Vector3.up * 1.0f : Vector3.zero;

            for (int i = 0; i < _bolts.Count; i++)
            {
                PooledBolt b = _bolts[i];
                if (!b.go.activeSelf) continue;

                b.life -= dt;
                if (b.life <= 0f)
                {
                    b.go.SetActive(false);
                    continue;
                }

                if (b.gravityAccel != 0f)
                {
                    b.velocity += Vector3.up * (b.gravityAccel * dt);
                    if (b.velocity.sqrMagnitude > 0.01f)
                    {
                        b.go.transform.rotation = Quaternion.LookRotation(b.velocity.normalized, Vector3.up);
                    }
                }
                Vector3 prevPos = b.go.transform.position;
                Vector3 step = b.velocity * dt;
                Vector3 pos = prevPos + step;
                b.go.transform.position = pos;

                if (b.isPlayerSide)
                {
                    // Check explosive barrels first for satisfying chain blasts!
                    if (CheckBarrelBlastAt(pos, b.radius + 1.35f))
                    {
                        b.go.SetActive(false);
                        continue;
                    }

                    // Check Boss hit
                    if (_activeBossTransform != null && !IsVictory && Vector3.Distance(pos, bossCenter) <= (3.6f + b.radius))
                    {
                        DamageBoss(b.damage, pos, b.ownerBot, isCrit: b.isExplosive);
                        SpawnBlast(pos, b.isExplosive ? 6.5f : 1.8f, b.isExplosive ? 0.36f : 0.16f);
                        b.go.SetActive(false);
                        continue;
                    }

                    // Check Hub Sandbox Practice Totem hit!
                    if (isHubSandboxMode && hubPracticeTarget != null &&
                        Vector3.Distance(pos, hubPracticeTarget.AimWorldPosition) <= (2.6f + b.radius))
                    {
                        PlayerDamageDealt += b.damage;
                        ComboHits++;
                        _comboDecayTimer = 3.5f;
                        SpawnFloatingPopup(
                            pos,
                            b.isExplosive ? $"{Mathf.RoundToInt(b.damage)}!" : Mathf.RoundToInt(b.damage).ToString(),
                            b.isExplosive ? new Color(1f, 0.82f, 0.18f) : new Color(0.20f, 0.96f, 1f));
                        SpawnBlast(pos, b.isExplosive ? 5.8f : 1.75f, b.isExplosive ? 0.34f : 0.16f);
                        b.go.SetActive(false);
                        continue;
                    }

                    // Check solid level geometry (walls, floor, pillars, ramps) so every shot sparks on impact!
                    float stepLen = step.magnitude;
                    if (stepLen > 0.001f && Physics.SphereCast(prevPos, 0.14f, step / stepLen, out RaycastHit envHit, stepLen, ~(1 << 2), QueryTriggerInteraction.Ignore))
                    {
                        if (heroMotor == null || envHit.collider.transform.root != heroMotor.transform.root)
                        {
                            CheckBarrelBlastAt(envHit.point, b.isExplosive ? 4.5f : 1.8f);
                            SpawnBlast(envHit.point, b.isExplosive ? 5.5f : 1.35f, b.isExplosive ? 0.32f : 0.14f);
                            b.go.SetActive(false);
                            continue;
                        }
                    }
                }
                else
                {
                    // Boss elemental projectile vs Hero (Dodge i-Frames completely evade!)
                    float hitRad = b.isExplosive ? (1.35f + b.radius * 0.55f) : (1.15f + b.radius * 0.5f);
                    if (heroMotor != null && Vector3.Distance(pos, heroCenter) <= hitRad)
                    {
                        if (!heroMotor.IsInvulnerable)
                        {
                            DamageHero(b.damage);
                            SpawnBlast(pos, b.isExplosive ? 4.2f : 2.4f, b.isExplosive ? 0.30f : 0.20f, b.impactBlastMat);
                            b.go.SetActive(false);
                            continue;
                        }
                    }

                    // Explode fireballs / meteors / cannonballs cleanly when hitting the coliseum floor or tactical cover!
                    if (pos.y <= 0.25f)
                    {
                        Vector3 floorHit = new Vector3(pos.x, 0.15f, pos.z);
                        SpawnBlast(floorHit, b.isExplosive ? 4.6f : 2.2f, b.isExplosive ? 0.34f : 0.18f, b.impactBlastMat);
                        if (b.isExplosive && heroMotor != null && !heroMotor.IsInvulnerable &&
                            Vector3.Distance(floorHit, heroMotor.transform.position) <= 2.6f)
                        {
                            DamageHero(b.damage * 0.65f);
                        }
                        b.go.SetActive(false);
                        continue;
                    }
                }

                if (pos.y < -2f || pos.sqrMagnitude > 6500f)
                {
                    b.go.SetActive(false);
                }
            }
        }

        private bool CheckBarrelBlastAt(Vector3 hitPos, float triggerRadius)
        {
            if (barrels == null) return false;
            for (int i = 0; i < barrels.Length; i++)
            {
                ExplosiveBarrelTarget barrel = barrels[i];
                if (barrel == null || !barrel.IsIntact) continue;
                if (Vector3.Distance(hitPos, barrel.transform.position + Vector3.up * 0.8f) <= triggerRadius)
                {
                    if (barrel.Detonate())
                    {
                        Vector3 bp = barrel.transform.position + Vector3.up * 0.9f;
                        SpawnBlast(bp, 8.5f, 0.45f);
                        if (_activeBossTransform != null && Vector3.Distance(bp, _activeBossTransform.position) <= barrel.blastRadius + 3.5f)
                        {
                            DamageBoss(barrel.bossDamage, _activeBossTransform.position + Vector3.up * 2.8f, null, isCrit: true);
                        }
                        return true;
                    }
                }
            }
            return false;
        }

        private void DamageBoss(float dmg, Vector3 hitPos, CoopSquadBot ownerBot, bool isCrit)
        {
            if (IsVictory || _activeBoss == null) return;
            BossHp = Mathf.Max(0f, BossHp - dmg);
            _activeBoss.TriggerHitReact(heavyHit: isCrit && dmg >= 180f);

            if (ownerBot != null)
            {
                ownerBot.totalDamageDealt += dmg;
            }
            else
            {
                PlayerDamageDealt += dmg;
                ComboHits++;
                _comboDecayTimer = 3.5f;
            }

            if (ActivePopups.Count < 24)
            {
                SpawnFloatingPopup(
                    hitPos,
                    isCrit ? $"{Mathf.RoundToInt(dmg)}!" : Mathf.RoundToInt(dmg).ToString(),
                    ownerBot != null ? ownerBot.accentColor : (isCrit ? new Color(1f, 0.82f, 0.18f) : new Color(0.20f, 0.96f, 1f)));
            }

            if (BossHp <= 0f)
            {
                IsVictory = true;
                _activeBoss.TriggerDefeat();
                if (heroMotor != null) heroMotor.SetVictory(true);
                if (coopBots != null)
                {
                    for (int i = 0; i < coopBots.Length; i++)
                        if (coopBots[i] != null) coopBots[i].SetVictory(true);
                }
                SpawnBlast(_activeBossTransform.position + Vector3.up * 2.5f, 16f, 0.9f);
            }
        }

        private void DamageHero(float dmg)
        {
            if (IsDefeat || IsVictory) return;
            _shieldDelayTimer = ShieldRegenDelay;
            ScreenDamageFlash = 0.72f;

            if (HeroShield > 0f)
            {
                float absorbed = Mathf.Min(HeroShield, dmg);
                HeroShield -= absorbed;
                dmg -= absorbed;
            }
            if (dmg > 0f)
            {
                HeroHp = Mathf.Max(0f, HeroHp - dmg);
            }
            if (HeroHp <= 0f)
            {
                IsDefeat = true;
            }
        }

        private void UpdateBlasts(float dt)
        {
            for (int i = 0; i < _blasts.Count; i++)
            {
                PooledBlast bl = _blasts[i];
                if (!bl.go.activeSelf) continue;
                bl.timer += dt;
                float u = bl.timer / Mathf.Max(bl.duration, 0.05f);
                if (u >= 1f)
                {
                    bl.go.SetActive(false);
                }
                else
                {
                    float s = Mathf.Lerp(0.5f, bl.maxScale, 1f - (1f - u) * (1f - u));
                    bl.go.transform.localScale = Vector3.one * s;
                }
            }
        }

        private void SpawnFloatingPopup(Vector3 hitPos, string label, Color col)
        {
            if (ActivePopups.Count >= 24) return;
            ActivePopups.Add(new DamagePopup
            {
                worldPos = hitPos + new Vector3(Random.Range(-0.7f, 0.7f), Random.Range(0.2f, 0.9f), Random.Range(-0.7f, 0.7f)),
                text = label,
                color = col,
                timer = 0f,
                maxTime = 0.85f
            });
        }

        private void UpdatePopups(float dt)
        {
            for (int i = ActivePopups.Count - 1; i >= 0; i--)
            {
                DamagePopup p = ActivePopups[i];
                p.timer += dt;
                p.worldPos += Vector3.up * (2.2f * dt);
                if (p.timer >= p.maxTime) ActivePopups.RemoveAt(i);
                else ActivePopups[i] = p;
            }
        }
    }
}
