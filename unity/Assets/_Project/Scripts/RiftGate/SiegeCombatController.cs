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
    /// Full Siege-Worlds / Ratchet-inspired zero-GC Arena & 3P Co-Op Raid Combat Engine:
    /// - Hero Heavy Plasma Assault Cannon (LMB / R2), Rifle Shock-Bash (F / Square), Rift Nova Launcher (Q / R1)
    /// - True 3-Player Co-Op Raid Scaling (9,800 Raid Boss HP, +30% Raid Damage, 1.32x Attack Tempo, +18% Mobility,
    ///   Dynamic Raid Threat/Aggro Switching, Multi-Target Raid Crossfire, Vulnerable Teammates w/ 360° Dodge-Rolls & Fast-Revive!)
    /// - Expanded 4-Attack Signature Moveset (Primary + Tactical Flank/Lead + Special + Tier-3 Ultimate) for ALL 8 World Bosses!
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
        public Material ironDarkMat;
        public Material brassGoldMat;
        public Material barrelRedMat;
        public Material silkWebMat;
        public ExplosiveBarrelTarget[] barrels;
        public CoopSquadBot[] coopBots;

        // Public HUD & Raid state
        public float HeroMaxHp { get; private set; } = 100f;
        public float HeroHp { get; private set; } = 100f;
        public float HeroMaxShield { get; private set; } = 50f;
        public float HeroShield { get; private set; } = 50f;
        public float NovaCooldown01 => Mathf.Clamp01(1f - _novaCooldown / NovaCooldownDuration);
        public float PlayerDamageDealt { get; private set; }
        public int ComboHits { get; private set; }
        public float BossMaxHp { get; private set; } = 3400f;
        public float BossHp { get; private set; } = 3400f;
        public int BossPhase { get; private set; } = 1;
        public bool IsVictory { get; private set; }
        public bool IsDefeat { get; private set; }
        public bool IsCoopActive { get; private set; }
        public int ActivePlayerCount => IsCoopActive ? 3 : 1;
        public float RaidDamageMultiplier =>
            (IsCoopActive ? 1.30f : 1.0f) * RiftRunContext.ChaosDamageMultiplier * RiftRunContext.AscensionDamageMultiplier;
        public float RaidTempoMultiplier =>
            (IsCoopActive ? 1.28f : 1.0f) * RiftRunContext.ChaosTempoMultiplier;
        public float RaidHazardScale =>
            (IsCoopActive ? 1.15f : 1.0f) * (RiftRunContext.IsChaosRandomized ? 1.10f : 1.0f);
        public string ActiveAggroTargetLabel => _activeBoss != null ? _activeBoss.ActiveAggroCallsign : "YOU";
        public float RunElapsedSeconds { get; private set; }
        public float ScreenDamageFlash { get; private set; }
        public bool IsPaused { get; set; }
        public string ActiveBossAttackCallout { get; private set; } = "";
        public float BossAttackCalloutTimer { get; private set; }
        public string LastDamageSourceDescription { get; private set; } = "";
        public string ActiveElementalRelationTag => _activeElementRelationTag;
        public bool IsBossBurning => _bossBurnTimer > 0f;
        public bool IsBossChilled => _activeBoss != null && _activeBoss.IsChilled;

        public readonly List<DamagePopup> ActivePopups = new List<DamagePopup>(24);

        private const float BlasterFireRate = 0.180f;
        private const float NovaCooldownDuration = 6.5f;
        private const float ShieldRegenDelay = 3.4f;
        private const int BossSignaturePoolCount = 40;
        private const int TotalBoltPoolCount = 68;
        private const int GroundHazardPoolCount = 24;

        private float _blasterTimer;
        private float _novaCooldown;
        private float _wrenchDamageCooldown;
        private float _bossAttackTimer = 1.8f;
        private int _bossAttackCount;
        private int _lastRewardedPhase = 1;
        private int _bestComboThisRun;
        private float _bossBurnTimer;
        private float _bossBurnTickTimer;
        private float _bossBurnDps;
        private int _cachedEquippedWeaponIdx = -1;
        private Material[] _weaponElementMats;
        private string _activeElementRelationTag = string.Empty;

        // Zero-GC Fisher-Yates Shuffled Boss Attack Deck + Unpredictable Combo Chain State!
        private readonly BossAttackTier[] _attackSequenceDeck = new BossAttackTier[6];
        private int _attackDeckCursor = 6;
        private BossAttackTier _lastBossAttackTier = BossAttackTier.Ultimate;
        private bool _nextAttackIsComboChain;

        private float _pendingBossBurstDelay;
        private int _pendingBossStreamShots;
        private float _pendingStreamSweepSign = 1f;
        private BossAttackTier _pendingBossTier;
        private float _bossMeleeHitCooldown;
        private float _groundHazardDamageCooldown;
        private float _botHazardDamageCooldown;
        private float _chargeTrailDropTimer;
        private float _raidAggroSwitchTimer = 4.5f;
        private int _raidAggroSlot;
        private float _shieldDelayTimer;
        private float _comboDecayTimer;

        private BossArenaPresence _activeBoss;
        private Transform _activeBossTransform;

        private sealed class PooledBolt
        {
            public GameObject go;
            public Renderer coreRenderer;
            public TrailRenderer trail;
            public Transform spinPivot;
            public GameObject[] bossVisuals;
            public BossProjectileKind bossKind;
            public BossHazardKind spawnHazardOnFloor;
            public Vector3 spinDegPerSec;
            public float knockbackForce;
            public float slowDuration;
            public string attackSourceLabel;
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

        private sealed class PooledGroundHazard
        {
            public GameObject go;
            public GameObject[] visuals;
            public BossHazardKind kind;
            public float age;
            public float duration;
            public float radius;
            public float tickDamage;
            public float slowDuration;
            public string sourceLabel;
        }

        private struct PendingGroundEruption
        {
            public BossHazardKind kind;
            public Vector3 worldPos;
            public float delay;
            public float eruptDamage;
            public string sourceLabel;
        }

        private readonly List<PooledBolt> _bolts = new List<PooledBolt>(TotalBoltPoolCount);
        private readonly List<PooledBlast> _blasts = new List<PooledBlast>(28);
        private readonly List<PooledGroundHazard> _hazards = new List<PooledGroundHazard>(GroundHazardPoolCount);
        private readonly List<PendingGroundEruption> _pendingEruptions = new List<PendingGroundEruption>(24);

        private float ComputeScaledBossMaxHp()
        {
            float baseHp = IsCoopActive ? 8600f : 3400f;
            return Mathf.Round(baseHp * RiftRunContext.ChaosHpMultiplier * RiftRunContext.AscensionHpMultiplier);
        }

        private void Start()
        {
            HeroProgressionAndArmory.EnsureLoaded();
            IsCoopActive = !isHubSandboxMode && RiftRunContext.IsCoopSquadEnabled;
            BossMaxHp = ComputeScaledBossMaxHp();
            BossHp = BossMaxHp;
            HeroMaxHp = HeroProgressionAndArmory.ScaledMaxHp;
            HeroMaxShield = HeroProgressionAndArmory.ScaledMaxShield;
            HeroHp = HeroMaxHp;
            HeroShield = HeroMaxShield;
            _lastRewardedPhase = 1;
            _bestComboThisRun = 0;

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
                        coopBots[i].ResetBotState();
                    }
                }
            }

            BuildWeaponElementMaterials();
            CreatePools();
            ResolveActiveBoss();
            ApplyRaidScalingToBoss();
            ReshuffleBossAttackDeck(1);
            SyncEquippedWeaponVisuals();
        }

        private void BuildWeaponElementMaterials()
        {
            Material baseTemplate = playerBoltMat != null ? playerBoltMat : bossOrbMat;
            Shader sh = baseTemplate != null ? baseTemplate.shader : (Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            int count = HeroProgressionAndArmory.Catalog.Length;
            _weaponElementMats = new Material[count];
            for (int i = 0; i < count; i++)
            {
                HeroWeaponDefinition def = HeroProgressionAndArmory.Catalog[i];
                Material m = baseTemplate != null ? new Material(baseTemplate) : new Material(sh);
                m.name = $"Mat_RuntimeHeroWep_{def.weaponId}";
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", def.primaryColor);
                if (m.HasProperty("_Color")) m.SetColor("_Color", def.primaryColor);
                if (m.HasProperty("_EmissionColor"))
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor("_EmissionColor", def.hdrEmission);
                }
                _weaponElementMats[i] = m;
            }
        }

        public void SyncEquippedWeaponVisuals()
        {
            int idx = HeroProgressionAndArmory.EquippedWeaponIndex;
            _cachedEquippedWeaponIdx = idx;
            HeroWeaponDefinition wep = HeroProgressionAndArmory.EquippedWeapon;
            string bossElemCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossElementCode : "1A";
            HeroProgressionAndArmory.EvaluateElementalMultiplier(wep.element, bossElemCode, out _activeElementRelationTag);

            if (heroAnimator != null && _weaponElementMats != null && idx >= 0 && idx < _weaponElementMats.Length)
            {
                heroAnimator.ApplyWeaponElementVisuals(_weaponElementMats[idx], wep.primaryColor);
            }
        }

        private void ReshuffleBossAttackDeck(int phase)
        {
            // Every 6-attack deck contains all 4 attack tiers + 2 phase-weighted wildcards,
            // Fisher-Yates shuffled into a completely unpredictable sequence every cycle!
            _attackSequenceDeck[0] = BossAttackTier.Primary;
            _attackSequenceDeck[1] = BossAttackTier.Tactical;
            _attackSequenceDeck[2] = BossAttackTier.Special;
            _attackSequenceDeck[3] = BossAttackTier.Ultimate;
            _attackSequenceDeck[4] = phase >= 3 ? BossAttackTier.Ultimate : BossAttackTier.Primary;
            _attackSequenceDeck[5] = phase >= 2 ? BossAttackTier.Special  : BossAttackTier.Tactical;

            for (int i = _attackSequenceDeck.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                BossAttackTier tmp = _attackSequenceDeck[i];
                _attackSequenceDeck[i] = _attackSequenceDeck[j];
                _attackSequenceDeck[j] = tmp;
            }

            // Prevent unfair back-to-back Ultimates right across a deck reshuffle boundary (except Phase 3 Enrage!)
            if (phase < 3 && _attackSequenceDeck[0] == _lastBossAttackTier)
            {
                for (int s = 1; s < _attackSequenceDeck.Length; s++)
                {
                    if (_attackSequenceDeck[s] != _lastBossAttackTier)
                    {
                        BossAttackTier tmp = _attackSequenceDeck[0];
                        _attackSequenceDeck[0] = _attackSequenceDeck[s];
                        _attackSequenceDeck[s] = tmp;
                        break;
                    }
                }
            }
            _attackDeckCursor = 0;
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

        private void ApplyRaidScalingToBoss()
        {
            if (_activeBoss == null) return;
            _activeBoss.RaidMobilityMultiplier = (IsCoopActive ? 1.16f : 1.0f) * (RiftRunContext.IsChaosRandomized ? 1.16f : 1.0f);
            if (heroMotor != null) _activeBoss.SetAggroTarget(heroMotor.transform, "YOU");
        }

        private BossSignatureMaterials BuildSignatureMaterialPack()
        {
            Material fallback = bossOrbMat != null ? bossOrbMat : playerBoltMat;
            return new BossSignatureMaterials
            {
                ironDark    = ironDarkMat   != null ? ironDarkMat   : fallback,
                brassGold   = brassGoldMat  != null ? brassGoldMat  : (cannonballMat != null ? cannonballMat : fallback),
                barrelRed   = barrelRedMat  != null ? barrelRedMat  : (fireBlastMat  != null ? fireBlastMat  : fallback),
                silkWeb     = silkWebMat    != null ? silkWebMat    : (venomOrbMat   != null ? venomOrbMat   : fallback),
                lavaBright  = fireballMat   != null ? fireballMat   : fallback,
                fireBlast   = fireBlastMat  != null ? fireBlastMat  : (blastVfxMat   != null ? blastVfxMat   : fallback),
                cannonGlow  = cannonballMat != null ? cannonballMat : fallback,
                venomGreen  = venomOrbMat   != null ? venomOrbMat   : fallback,
                iceCrystal  = iceShardMat   != null ? iceShardMat   : fallback,
                voidViolet  = voidPlasmaMat != null ? voidPlasmaMat : fallback
            };
        }

        private void CreatePools()
        {
            GameObject poolRoot = new GameObject("CombatVfxPool");
            BossSignatureMaterials sigMats = BuildSignatureMaterialPack();

            for (int i = 0; i < TotalBoltPoolCount; i++)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = $"Bolt_{i}";
                g.layer = 2;
                g.transform.SetParent(poolRoot.transform, false);
                Destroy(g.GetComponent<Collider>());
                Renderer coreRend = g.GetComponent<Renderer>();

                TrailRenderer tr = g.AddComponent<TrailRenderer>();
                tr.time = 0.12f;
                tr.minVertexDistance = 0.05f;
                tr.startWidth = 0.18f;
                tr.endWidth = 0.01f;
                tr.numCornerVertices = 2;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                if (playerBoltMat != null) tr.sharedMaterial = playerBoltMat;

                Transform spinPivot = null;
                GameObject[] bossVisuals = null;
                if (!isHubSandboxMode && i < BossSignaturePoolCount)
                {
                    GameObject pivotGo = new GameObject("SignatureSpinPivot");
                    pivotGo.layer = 2;
                    pivotGo.transform.SetParent(g.transform, false);
                    spinPivot = pivotGo.transform;
                    bossVisuals = BossSignatureArsenal.BuildAllProjectileVisuals(spinPivot, sigMats);
                }

                g.SetActive(false);
                _bolts.Add(new PooledBolt
                {
                    go = g,
                    coreRenderer = coreRend,
                    trail = tr,
                    spinPivot = spinPivot,
                    bossVisuals = bossVisuals
                });
            }

            for (int i = 0; i < 28; i++)
            {
                GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                g.name = $"Blast_{i}";
                g.layer = 2;
                g.transform.SetParent(poolRoot.transform, false);
                Destroy(g.GetComponent<Collider>());
                Renderer r = g.GetComponent<Renderer>();
                if (blastVfxMat != null) r.sharedMaterial = blastVfxMat;
                g.SetActive(false);
                _blasts.Add(new PooledBlast { go = g, rend = r });
            }

            if (!isHubSandboxMode)
            {
                for (int i = 0; i < GroundHazardPoolCount; i++)
                {
                    GameObject hz = new GameObject($"BossFloorHazard_{i}");
                    hz.layer = 2;
                    hz.transform.SetParent(poolRoot.transform, false);
                    GameObject[] visuals = BossSignatureArsenal.BuildAllHazardVisuals(hz.transform, sigMats);
                    hz.SetActive(false);
                    _hazards.Add(new PooledGroundHazard
                    {
                        go = hz,
                        visuals = visuals
                    });
                }
            }
        }

        public void RestartEncounter()
        {
            IsVictory = false;
            IsDefeat = false;
            BossMaxHp = ComputeScaledBossMaxHp();
            BossHp = BossMaxHp;
            BossPhase = 1;
            _lastRewardedPhase = 1;
            _bestComboThisRun = 0;
            _bossBurnTimer = 0f;
            HeroMaxHp = HeroProgressionAndArmory.ScaledMaxHp;
            HeroMaxShield = HeroProgressionAndArmory.ScaledMaxShield;
            HeroHp = HeroMaxHp;
            HeroShield = HeroMaxShield;
            PlayerDamageDealt = 0f;
            ComboHits = 0;
            RunElapsedSeconds = 0f;
            ActiveBossAttackCallout = "";
            BossAttackCalloutTimer = 0f;
            LastDamageSourceDescription = "";
            _bossAttackTimer = Random.Range(1.25f, 1.85f);
            _bossAttackCount = 0;
            _nextAttackIsComboChain = false;
            ReshuffleBossAttackDeck(1);
            SyncEquippedWeaponVisuals();
            _pendingBossStreamShots = 0;
            _pendingBossBurstDelay = 0f;
            _bossMeleeHitCooldown = 0f;
            _groundHazardDamageCooldown = 0f;
            _botHazardDamageCooldown = 0f;
            _raidAggroSwitchTimer = 4.2f;
            _raidAggroSlot = 0;
            _pendingEruptions.Clear();

            for (int i = 0; i < _bolts.Count; i++)
                if (_bolts[i].go != null) _bolts[i].go.SetActive(false);
            for (int i = 0; i < _hazards.Count; i++)
                if (_hazards[i].go != null) _hazards[i].go.SetActive(false);

            if (_activeBoss != null)
            {
                _activeBoss.EnrageMultiplier = 1.0f;
                _activeBoss.ResetBossState();
                ApplyRaidScalingToBoss();
            }
            if (heroMotor != null) heroMotor.ResetToSpawn();
            if (coopBots != null)
            {
                for (int i = 0; i < coopBots.Length; i++)
                {
                    if (coopBots[i] != null) coopBots[i].ResetBotState();
                }
            }
        }

        private void Update()
        {
            if (_activeBoss != null) _activeBoss.IsPaused = IsPaused;
            if (IsPaused) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_activeBoss == null)
            {
                ResolveActiveBoss();
                ApplyRaidScalingToBoss();
            }

            ScreenDamageFlash = Mathf.MoveTowards(ScreenDamageFlash, 0f, dt * 2.4f);
            if (BossAttackCalloutTimer > 0f) BossAttackCalloutTimer = Mathf.Max(0f, BossAttackCalloutTimer - dt);
            if (HeroProgressionAndArmory.LevelUpBannerTimer > 0f)
                HeroProgressionAndArmory.LevelUpBannerTimer = Mathf.Max(0f, HeroProgressionAndArmory.LevelUpBannerTimer - dt);
            if (_cachedEquippedWeaponIdx != HeroProgressionAndArmory.EquippedWeaponIndex)
                SyncEquippedWeaponVisuals();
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
            _bossMeleeHitCooldown = Mathf.Max(0f, _bossMeleeHitCooldown - dt);
            _groundHazardDamageCooldown = Mathf.Max(0f, _groundHazardDamageCooldown - dt);
            _botHazardDamageCooldown = Mathf.Max(0f, _botHazardDamageCooldown - dt);
            _chargeTrailDropTimer = Mathf.Max(0f, _chargeTrailDropTimer - dt);
            _comboDecayTimer = Mathf.Max(0f, _comboDecayTimer - dt);
            if (_comboDecayTimer <= 0f) ComboHits = 0;

            if (_shieldDelayTimer > 0f) _shieldDelayTimer -= dt;
            else if (HeroShield < HeroMaxShield) HeroShield = Mathf.Min(HeroMaxShield, HeroShield + 14f * dt);

            // Tick Solar / Void Ignite Burn DoT on the Boss!
            if (_bossBurnTimer > 0f && _activeBossTransform != null && !IsVictory)
            {
                _bossBurnTimer = Mathf.Max(0f, _bossBurnTimer - dt);
                _bossBurnTickTimer -= dt;
                if (_bossBurnTickTimer <= 0f)
                {
                    _bossBurnTickTimer = 0.48f;
                    DamageBoss(_bossBurnDps * 0.48f, _activeBossTransform.position + Vector3.up * 3.1f, null, isCrit: false, customTag: "BURN", customCol: new Color(1f, 0.48f, 0.12f));
                }
            }

            HandleWeaponHotkeys();
            HandleHeroWeapons();
            UpdateCoopSquad(dt);
            UpdateRaidAggroTable(dt);
            UpdateBossAttacks(dt);
            UpdateBossMeleeHits(dt);
            UpdatePendingEruptions(dt);
            UpdateGroundHazards(dt);
            UpdateBolts(dt);
        }

        private void AnnounceBossAttack(string callout)
        {
            ActiveBossAttackCallout = callout;
            BossAttackCalloutTimer = 2.40f;
        }

        private void UpdateRaidAggroTable(float dt)
        {
            if (_activeBoss == null || heroMotor == null) return;
            if (!IsCoopActive || coopBots == null || coopBots.Length == 0)
            {
                if (_activeBoss.ActiveCombatTarget != heroMotor.transform)
                    _activeBoss.SetAggroTarget(heroMotor.transform, "YOU");
                return;
            }

            // Immediately drop aggro off a downed teammate back onto a living raider!
            bool currentTargetDowned = false;
            for (int i = 0; i < coopBots.Length; i++)
            {
                if (coopBots[i] != null && _activeBoss.ActiveCombatTarget == coopBots[i].transform && coopBots[i].IsDowned)
                {
                    currentTargetDowned = true;
                    break;
                }
            }

            _raidAggroSwitchTimer -= dt;
            if (!currentTargetDowned && _raidAggroSwitchTimer > 0f) return;

            // Unpredictable weighted-random Raid Threat switching (never fixed 0->1->2->3!)
            _raidAggroSwitchTimer = Random.Range(3.4f, 6.6f);
            float roll = Random.value;
            if (roll < 0.26f && coopBots.Length > 0 && coopBots[0] != null && coopBots[0].gameObject.activeInHierarchy && !coopBots[0].IsDowned)
            {
                _activeBoss.SetAggroTarget(coopBots[0].transform, coopBots[0].callsign);
                return;
            }
            if (roll >= 0.26f && roll < 0.52f && coopBots.Length > 1 && coopBots[1] != null && coopBots[1].gameObject.activeInHierarchy && !coopBots[1].IsDowned)
            {
                _activeBoss.SetAggroTarget(coopBots[1].transform, coopBots[1].callsign);
                return;
            }
            _activeBoss.SetAggroTarget(heroMotor.transform, "YOU");
        }

        private void HandleWeaponHotkeys()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb == null) return;

            // Press C anywhere (Hub or Boss Arena) to cycle through owned Elemental Weapons!
            if (kb.cKey.wasPressedThisFrame)
            {
                HeroProgressionAndArmory.CycleNextOwnedWeapon();
                SyncEquippedWeaponVisuals();
                return;
            }

            // Inside Boss Arenas, keys 1-8 directly equip owned Weapons 1-8 mid-fight!
            if (!isHubSandboxMode)
            {
                if (kb.digit1Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(0)) SyncEquippedWeaponVisuals();
                else if (kb.digit2Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(1)) SyncEquippedWeaponVisuals();
                else if (kb.digit3Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(2)) SyncEquippedWeaponVisuals();
                else if (kb.digit4Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(3)) SyncEquippedWeaponVisuals();
                else if (kb.digit5Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(4)) SyncEquippedWeaponVisuals();
                else if (kb.digit6Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(5)) SyncEquippedWeaponVisuals();
                else if (kb.digit7Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(6)) SyncEquippedWeaponVisuals();
                else if (kb.digit8Key.wasPressedThisFrame && HeroProgressionAndArmory.EquipWeapon(7)) SyncEquippedWeaponVisuals();
            }
        }

        private void HandleHeroWeapons()
        {
            if (inputMonitor == null || heroMotor == null || !inputMonitor.HasUserInteracted) return;
            InputSnapshot snap = inputMonitor.Current;

            HeroWeaponDefinition wep = HeroProgressionAndArmory.EquippedWeapon;
            int wepIdx = HeroProgressionAndArmory.EquippedWeaponIndex;
            Material activeWepMat = (_weaponElementMats != null && wepIdx >= 0 && wepIdx < _weaponElementMats.Length)
                ? _weaponElementMats[wepIdx]
                : playerBoltMat;
            float lvlMult = HeroProgressionAndArmory.LevelDamageMultiplier * HeroProgressionAndArmory.GetWeaponUpgradeMultiplier(wepIdx);

            Vector3 muzzle = (heroAnimator != null && heroAnimator.gunMuzzlePoint != null && !heroMotor.IsDodging)
                ? heroAnimator.gunMuzzlePoint.position
                : (heroMotor.transform.position + Vector3.up * 1.15f + heroMotor.transform.right * 0.26f + heroMotor.transform.forward * 0.72f);
            Vector3 aimPoint = GetHeroAimTargetPoint(muzzle);
            Vector3 fireDir = (aimPoint - muzzle);
            fireDir = fireDir.sqrMagnitude > 0.001f ? fireDir.normalized : heroMotor.transform.forward;

            // 1. Equipped Elemental Primary Weapon (LMB / RT / R2)
            if ((snap.ShootPressed || snap.ShootHeld || snap.ShootAnalog > 0.25f) && _blasterTimer <= 0f)
            {
                _blasterTimer = wep.fireInterval;
                if (heroAnimator != null) heroAnimator.TriggerMuzzleFlash(0.07f);
                int pellets = Mathf.Max(1, wep.pelletCount);
                for (int p = 0; p < pellets; p++)
                {
                    float frac = pellets > 1 ? ((float)p / (pellets - 1) - 0.5f) : 0f;
                    Vector3 pDir = pellets > 1 ? (Quaternion.Euler(0f, frac * wep.spreadDegrees, 0f) * fireDir) : fireDir;
                    SpawnPlayerOrBotBolt(
                        muzzle,
                        pDir * wep.projectileSpeed,
                        wep.pelletDamage * lvlMult,
                        wep.projectileRadius,
                        isExplosive: wep.splashOnEveryShot,
                        activeWepMat,
                        null);
                }
            }

            // 2. Elemental Rift Nova Special Launcher (Q / RB / R1) — inherits equipped weapon's elemental counter!
            if (snap.SpecialPressed && _novaCooldown <= 0f)
            {
                _novaCooldown = NovaCooldownDuration;
                heroMotor.TriggerNovaCast();
                if (heroAnimator != null) heroAnimator.TriggerMuzzleFlash(0.14f);
                SpawnPlayerOrBotBolt(
                    muzzle,
                    fireDir * 48f,
                    wep.novaDamage * lvlMult,
                    0.85f,
                    isExplosive: true,
                    wepIdx == 0 && novaRocketMat != null ? novaRocketMat : activeWepMat,
                    null);
            }

            // 3. Close-Quarters Elemental Rifle Shock-Bash (F / X / Square) — balanced close-range finisher
            if (snap.MeleePressed && _wrenchDamageCooldown <= 0f)
            {
                int comboStep = Mathf.Clamp(heroMotor.MeleeComboIndex, 1, 3);
                _wrenchDamageCooldown = comboStep == 3 ? 0.50f : 0.36f;
                float strikeDmg = (comboStep == 3 ? 74f : (comboStep == 2 ? 54f : 44f)) * lvlMult;
                float blastScale = comboStep == 3 ? 4.8f : 2.8f;

                Vector3 strikeCenter = heroMotor.transform.position + heroMotor.transform.forward * 2.2f + Vector3.up * 1.1f;
                SpawnBlast(strikeCenter, blastScale, comboStep == 3 ? 0.30f : 0.20f, activeWepMat);

                if (_activeBossTransform != null && Vector3.Distance(strikeCenter, _activeBossTransform.position + Vector3.up * 2.2f) <= (comboStep == 3 ? 8.2f : 7.2f))
                {
                    ApplyPlayerElementalHitToBoss(strikeDmg, _activeBossTransform.position + Vector3.up * 2.6f, isHeavyHit: true);
                }
                else if (isHubSandboxMode && hubPracticeTarget != null && Vector3.Distance(strikeCenter, hubPracticeTarget.AimWorldPosition) <= 5.5f)
                {
                    SpawnFloatingPopup(hubPracticeTarget.AimWorldPosition, $"{Mathf.RoundToInt(strikeDmg)}!", wep.primaryColor);
                }
                CheckBarrelBlastAt(strikeCenter, comboStep == 3 ? 4.8f : 3.8f);
            }
        }

        private void ApplyPlayerElementalHitToBoss(float rawScaledDmg, Vector3 hitPos, bool isHeavyHit)
        {
            HeroWeaponDefinition wep = HeroProgressionAndArmory.EquippedWeapon;
            string bossElemCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossElementCode : "1A";
            float elemMult = HeroProgressionAndArmory.EvaluateElementalMultiplier(wep.element, bossElemCode, out string relTag);
            _activeElementRelationTag = relTag;

            float finalDmg = rawScaledDmg * elemMult;

            if (wep.appliesCryoChill && _activeBoss != null)
            {
                _activeBoss.ApplyCryoChill(2.2f);
            }
            if (wep.appliesBurnDot)
            {
                _bossBurnTimer = 2.6f;
                _bossBurnDps = 14f * HeroProgressionAndArmory.LevelDamageMultiplier * elemMult;
                if (_bossBurnTickTimer <= 0f) _bossBurnTickTimer = 0.48f;
            }

            string customTag = null;
            Color? customColor = null;
            if (elemMult >= 1.25f)
            {
                customTag = $"{Mathf.RoundToInt(finalDmg)}! COUNTER";
                customColor = new Color(0.24f, 1.00f, 0.54f);
            }
            else if (elemMult <= 0.82f)
            {
                customTag = $"{Mathf.RoundToInt(finalDmg)} RESIST";
                customColor = new Color(0.70f, 0.74f, 0.84f);
            }

            DamageBoss(finalDmg, hitPos, null, isCrit: isHeavyHit || elemMult >= 1.25f, customTag: customTag, customCol: customColor);
        }

        private Vector3 GetHeroAimTargetPoint(Vector3 muzzlePos)
        {
            // Pure 1:1 skill-based crosshair aiming (NO hard lock-on, NO WASD/Mouse auto-aim magnet!).
            if (mainCamera != null)
            {
                Ray ray = mainCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                Vector3 aimPoint = ray.origin + ray.direction * 75f;
                if (Physics.Raycast(ray, out RaycastHit hit, 140f, ~(1 << 2), QueryTriggerInteraction.Ignore))
                {
                    if (Vector3.Dot(hit.point - muzzlePos, mainCamera.transform.forward) > 1.0f)
                    {
                        aimPoint = hit.point;
                    }
                }

                // Slight, subtle bullet-magnetism nudge ONLY when playing purely on a Controller (0% if WASD/Mouse touched!)
                if (inputMonitor != null && inputMonitor.IsPureGamepadAimAssistEligible && _activeBossTransform != null)
                {
                    Vector3 bossAim = _activeBossTransform.position + Vector3.up * 2.35f;
                    Vector3 toBoss = bossAim - ray.origin;
                    float dist = toBoss.magnitude;
                    if (dist > 1.5f && dist < 58f)
                    {
                        float dot = Vector3.Dot(ray.direction, toBoss / dist);
                        // Only within a very tight ~3.2 deg thumbstick grace cone right over the boss!
                        if (dot > 0.9925f)
                        {
                            Vector3 rawDir = (aimPoint - muzzlePos).normalized;
                            Vector3 bossDir = (bossAim - muzzlePos).normalized;
                            return muzzlePos + Vector3.Slerp(rawDir, bossDir, 0.24f) * dist;
                        }
                    }
                }

                return aimPoint;
            }
            return heroMotor.transform.position + heroMotor.transform.forward * 45f + Vector3.up * 1.2f;
        }

        private void UpdateCoopSquad(float dt)
        {
            if (!IsCoopActive || coopBots == null || _activeBossTransform == null) return;
            Vector3 heroPos = heroMotor != null ? heroMotor.transform.position : Vector3.zero;
            for (int i = 0; i < coopBots.Length; i++)
            {
                CoopSquadBot bot = coopBots[i];
                if (bot == null || !bot.gameObject.activeInHierarchy) continue;
                if (bot.TickAndShouldFire(_activeBossTransform, heroPos, dt, out Vector3 origin, out Vector3 dir))
                {
                    SpawnPlayerOrBotBolt(origin, dir * 52f, bot.boltDamage, 0.34f, isExplosive: false, playerBoltMat, bot);
                }
            }
        }

        private void UpdateBossAttacks(float dt)
        {
            if (_activeBoss == null || _activeBossTransform == null || heroMotor == null) return;

            float hpPct = BossHp / Mathf.Max(BossMaxHp, 1f);
            int nextPhase = hpPct > 0.60f ? 1 : (hpPct > 0.25f ? 2 : 3);
            if (nextPhase > BossPhase)
            {
                BossPhase = nextPhase;
                // Re-shuffle movement & attack decks on Phase Break + award Phase Break XP/Shards!
                _activeBoss.ReshuffleManeuverDeck();
                ReshuffleBossAttackDeck(BossPhase);
                if (BossPhase > _lastRewardedPhase)
                {
                    _lastRewardedPhase = BossPhase;
                    HeroProgressionAndArmory.AwardPhaseBreakBonus(shards: 12, xp: 15);
                    RefreshHeroMaxStatsOnLevelUp();
                }
            }
            else
            {
                BossPhase = nextPhase;
            }

            _activeBoss.EnrageMultiplier = BossPhase == 1 ? 1.0f : (BossPhase == 2 ? 1.26f : 1.56f);
            _activeBoss.RaidMobilityMultiplier = (IsCoopActive ? 1.16f : 1.0f) * (RiftRunContext.IsChaosRandomized ? 1.16f : 1.0f);

            if (_pendingBossStreamShots > 0)
            {
                _pendingBossBurstDelay -= dt;
                if (_pendingBossBurstDelay <= 0f)
                {
                    EmitBossSignatureAttack(_pendingBossTier, _pendingBossStreamShots);
                    _pendingBossStreamShots--;
                    _pendingBossBurstDelay = Random.Range(0.09f, 0.14f);
                }
            }

            _bossAttackTimer -= dt;
            if (_bossAttackTimer > 0f) return;

            _bossAttackCount++;
            if (_attackDeckCursor >= _attackSequenceDeck.Length)
            {
                ReshuffleBossAttackDeck(BossPhase);
            }

            BossAttackTier tier = _attackSequenceDeck[_attackDeckCursor++];
            bool isSurpriseCombo = _nextAttackIsComboChain;
            _nextAttackIsComboChain = false;

            // Unpredictable Rhythm: randomized timing jitter + chance to chain an instant 2-Hit Combo Attack!
            float chillSlow = _activeBoss.IsChilled ? 1.22f : 1.0f;
            float baseInterval = (BossPhase == 1 ? 2.35f : (BossPhase == 2 ? 1.82f : 1.40f)) * chillSlow;
            float comboChance = (IsCoopActive || BossPhase >= 2) ? 0.34f : 0.24f;
            if (!isSurpriseCombo && (tier == BossAttackTier.Primary || tier == BossAttackTier.Tactical) && Random.value < comboChance)
            {
                _nextAttackIsComboChain = true;
                _bossAttackTimer = Random.Range(0.76f, 0.94f) * chillSlow / RaidTempoMultiplier;
            }
            else
            {
                float postComboBreath = isSurpriseCombo ? 1.22f : 1.0f;
                _bossAttackTimer = (baseInterval * Random.Range(0.78f, 1.24f) * postComboBreath) / RaidTempoMultiplier;
            }

            _lastBossAttackTier = tier;

            // Randomized Pre-Attack Footwork Mix-Up (Left Flank-Dash, Right Flank-Dash, Backstep, or Snap-Fire!)
            if (!_activeBoss.IsDashing && tier != BossAttackTier.Ultimate)
            {
                float mixRoll = Random.value;
                if (mixRoll < 0.28f) _activeBoss.TriggerTacticalDash(isBackstep: false, forceSideSign: -1f);
                else if (mixRoll < 0.56f) _activeBoss.TriggerTacticalDash(isBackstep: false, forceSideSign: 1f);
                else if (mixRoll < 0.70f) _activeBoss.TriggerTacticalDash(isBackstep: true);
            }

            _activeBoss.TriggerAttackAnim(tier);
            _pendingBossTier = tier;
            _pendingStreamSweepSign = Random.value < 0.5f ? -1f : 1f;
            _pendingBossBurstDelay = tier == BossAttackTier.Ultimate ? 0.44f : (tier == BossAttackTier.Special ? 0.36f : (tier == BossAttackTier.Tactical ? 0.22f : 0.26f));

            BossAnimArchetype arch = _activeBoss.archetype;
            int raidBonusShots = IsCoopActive ? 1 : 0;
            if (tier == BossAttackTier.Primary && arch == BossAnimArchetype.VolcanicBeast)
                _pendingBossStreamShots = BossPhase + 2 + raidBonusShots;
            else if (tier == BossAttackTier.Primary && arch == BossAnimArchetype.EmberDemonHound)
                _pendingBossStreamShots = BossPhase + 3 + raidBonusShots;
            else
                _pendingBossStreamShots = 1;
        }

        private void RefreshHeroMaxStatsOnLevelUp()
        {
            float newMaxHp = HeroProgressionAndArmory.ScaledMaxHp;
            float newMaxShd = HeroProgressionAndArmory.ScaledMaxShield;
            if (newMaxHp > HeroMaxHp)
            {
                HeroHp = Mathf.Min(newMaxHp, HeroHp + (newMaxHp - HeroMaxHp));
                HeroMaxHp = newMaxHp;
            }
            if (newMaxShd > HeroMaxShield)
            {
                HeroShield = Mathf.Min(newMaxShd, HeroShield + (newMaxShd - HeroMaxShield));
                HeroMaxShield = newMaxShd;
            }
        }

        private Vector3 GetTargetAimPosition(bool leadVelocity)
        {
            Transform tgt = _activeBoss != null ? _activeBoss.ActiveCombatTarget : null;
            if (tgt == null && heroMotor != null) tgt = heroMotor.transform;
            if (tgt == null) return Vector3.zero;

            Vector3 pos = tgt.position + Vector3.up * 1.02f;
            if (leadVelocity && heroMotor != null && tgt == heroMotor.transform)
            {
                // Predictive target velocity leading so running in a straight line without rolling/weaving gets punished!
                pos += heroMotor.PlanarVelocity * (IsCoopActive ? 0.38f : 0.28f);
            }
            return pos;
        }

        private int CollectRaidSecondaryTargets(Transform primaryTarget, Vector3[] outPositions)
        {
            int count = 0;
            if (!IsCoopActive) return 0;

            if (heroMotor != null && heroMotor.transform != primaryTarget)
            {
                outPositions[count++] = heroMotor.transform.position + Vector3.up * 1.0f;
            }
            if (coopBots != null)
            {
                for (int i = 0; i < coopBots.Length && count < outPositions.Length; i++)
                {
                    CoopSquadBot bot = coopBots[i];
                    if (bot != null && bot.gameObject.activeInHierarchy && !bot.IsDowned && bot.transform != primaryTarget)
                    {
                        outPositions[count++] = bot.transform.position + Vector3.up * 1.0f;
                    }
                }
            }
            return count;
        }

        private readonly Vector3[] _raidExtraTargets = new Vector3[3];

        private void EmitBossSignatureAttack(BossAttackTier tier, int streamRemaining)
        {
            if (_activeBoss == null || heroMotor == null) return;

            BossAnimArchetype arch = _activeBoss.archetype;
            Vector3 muzzle = _activeBoss.AttackMuzzlePosition;
            Transform primaryTf = _activeBoss.ActiveCombatTarget;
            bool leadAim = (tier == BossAttackTier.Tactical || (IsCoopActive && BossPhase >= 2));
            Vector3 target = GetTargetAimPosition(leadAim);
            Vector3 toTarget = target - muzzle;
            float dist = Mathf.Max(toTarget.magnitude, 1.5f);
            Vector3 baseDir = toTarget / dist;
            Vector3 horizToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
            horizToTarget = horizToTarget.sqrMagnitude > 0.01f ? horizToTarget.normalized : _activeBossTransform.forward;

            int raidBonusCount = IsCoopActive ? 2 : 0;
            float dmgScale = RaidDamageMultiplier;
            int extraTargetCount = (tier == BossAttackTier.Special || tier == BossAttackTier.Ultimate)
                ? CollectRaidSecondaryTargets(primaryTf, _raidExtraTargets)
                : 0;

            // =========================================================================
            // 1A: CAPTAIN SCRAPBEARD (4 Attacks: Powder-Keg Barrage, Chain-Shot Sweep, Dread Anchors, 360° Broadside Cyclone + Armada Mortars!)
            // =========================================================================
            if (arch == BossAnimArchetype.HeavyPirateMech)
            {
                Material cMat = cannonballMat != null ? cannonballMat : bossOrbMat;
                Material fBlast = fireBlastMat != null ? fireBlastMat : blastVfxMat;

                if (tier == BossAttackTier.Ultimate)
                {
                    AnnounceBossAttack("CAPTAIN SCRAPBEARD: 360° BROADSIDE CYCLONE & ARMADA MORTARS!");
                    SpawnBlast(_activeBossTransform.position + Vector3.up * 2.2f, 3.6f, 0.22f, fBlast);
                    int ringCount = 10 + BossPhase * 2 + raidBonusCount;
                    float randSpinOffset = Random.Range(0f, 360f);
                    for (int i = 0; i < ringCount; i++)
                    {
                        float ang = randSpinOffset + (360f / ringCount) * i;
                        Vector3 dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                        bool useKeg = (i % 2 == 0);
                        SpawnBossSignatureProjectile(
                            useKeg ? BossProjectileKind.PiratePowderKeg : BossProjectileKind.PirateChainCannonball,
                            _activeBossTransform.position + Vector3.up * 2.2f + dir * 1.8f,
                            dir * (24f + BossPhase * 2f) + Vector3.up * 2.4f,
                            dmg: 21f * dmgScale,
                            radius: 1.05f,
                            isExplosive: true,
                            trailMat: cMat,
                            blastMat: fBlast,
                            sourceLabel: "Captain Scrapbeard's 360° Dreadnought Broadside Cyclone",
                            spinDegPerSec: useKeg ? new Vector3(460f, 180f, 95f) : new Vector3(0f, 760f, 0f),
                            gravityAccel: -4.8f,
                            trailWidth: 0.48f,
                            trailTime: 0.22f,
                            knockbackForce: 11.0f);
                    }
                    // Armada Warship Overhead Mortar Shells dropping onto primary target AND all Co-Op Raid teammates!
                    DropOverheadMortar(target, BossProjectileKind.PiratePowderKeg, 22f * dmgScale, cMat, fBlast,
                        "Captain Scrapbeard's Armada Warship Mortar", BossHazardKind.None);
                    for (int t = 0; t < extraTargetCount; t++)
                    {
                        DropOverheadMortar(_raidExtraTargets[t], BossProjectileKind.PiratePowderKeg, 20f * dmgScale, cMat, fBlast,
                            "Captain Scrapbeard's Armada Warship Mortar", BossHazardKind.None);
                    }
                    return;
                }

                if (tier == BossAttackTier.Tactical)
                {
                    AnnounceBossAttack("CAPTAIN SCRAPBEARD: GRAPPLING CHAIN-SHOT SWEEP!");
                    SpawnBlast(muzzle, 2.0f, 0.14f, cMat);
                    int count = 3 + raidBonusCount;
                    float spread = 28f + raidBonusCount * 6f;
                    float spd = 32f + BossPhase * 2.5f;
                    for (int i = 0; i < count; i++)
                    {
                        float frac = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                        Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * horizToTarget;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.PirateChainCannonball,
                            new Vector3(muzzle.x, 1.15f, muzzle.z),
                            dir * spd,
                            dmg: 17f * dmgScale,
                            radius: 1.16f,
                            isExplosive: false,
                            trailMat: cMat,
                            blastMat: fBlast,
                            sourceLabel: "Captain Scrapbeard's Grappling Chain-Shot",
                            spinDegPerSec: new Vector3(0f, 820f, 0f),
                            gravityAccel: 0f,
                            trailWidth: 0.54f,
                            trailTime: 0.20f,
                            knockbackForce: 10.5f,
                            slowDuration: 2.0f);
                    }
                    return;
                }

                if (tier == BossAttackTier.Special)
                {
                    AnnounceBossAttack("CAPTAIN SCRAPBEARD: HURLING DREAD PIRATE ANCHORS!");
                    Vector3 anchorOrigin = _activeBoss.SecondaryMuzzlePosition;
                    SpawnBlast(anchorOrigin, 2.3f, 0.16f, cMat);
                    Vector3 toFromAnchor = (target - anchorOrigin);
                    float aDist = Mathf.Max(toFromAnchor.magnitude, 1.5f);
                    Vector3 aDir = toFromAnchor / aDist;
                    int anchorCount = BossPhase + 2 + (IsCoopActive ? 1 : 0);
                    float spread = 46f;
                    float spd = 26f + BossPhase * 2.5f;
                    for (int i = 0; i < anchorCount; i++)
                    {
                        float frac = anchorCount > 1 ? ((float)i / (anchorCount - 1) - 0.5f) : 0f;
                        Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * aDir;
                        float flightT = aDist / spd;
                        Vector3 vel = dir * spd + Vector3.up * (0.5f * 4.5f * flightT);
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.PirateAnchor, anchorOrigin, vel,
                            dmg: 24f * dmgScale, radius: 1.22f, isExplosive: true,
                            trailMat: cMat, blastMat: fBlast,
                            sourceLabel: "Captain Scrapbeard's Hurling Dread Pirate Anchor",
                            spinDegPerSec: new Vector3(560f, 0f, 35f), gravityAccel: -4.5f,
                            trailWidth: 0.52f, trailTime: 0.24f, knockbackForce: 13.5f);
                    }
                    for (int t = 0; t < extraTargetCount; t++)
                    {
                        Vector3 d = (_raidExtraTargets[t] - anchorOrigin).normalized;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.PirateAnchor, anchorOrigin, d * spd + Vector3.up * 1.8f,
                            dmg: 22f * dmgScale, radius: 1.18f, isExplosive: true,
                            trailMat: cMat, blastMat: fBlast,
                            sourceLabel: "Captain Scrapbeard's Hurling Dread Pirate Anchor",
                            spinDegPerSec: new Vector3(560f, 0f, 35f), gravityAccel: -4.5f,
                            trailWidth: 0.50f, trailTime: 0.22f, knockbackForce: 12.5f);
                    }
                    return;
                }

                AnnounceBossAttack("CAPTAIN SCRAPBEARD: FLAMING POWDER-KEG BARRAGE!");
                SpawnBlast(muzzle, 2.2f, 0.15f, fBlast);
                int kegCount = BossPhase + 2 + raidBonusCount;
                float kegSpread = 34f + BossPhase * 6f + raidBonusCount * 5f;
                float kegSpd = 24f + BossPhase * 2.5f;
                for (int i = 0; i < kegCount; i++)
                {
                    float frac = kegCount > 1 ? ((float)i / (kegCount - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * kegSpread, 0f) * baseDir;
                    float flightT = dist / kegSpd;
                    Vector3 vel = dir * kegSpd + Vector3.up * (0.5f * 7.8f * flightT + 0.8f);
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.PiratePowderKeg, muzzle, vel,
                        dmg: 18f * dmgScale, radius: 0.98f, isExplosive: true,
                        trailMat: fireballMat != null ? fireballMat : cMat, blastMat: fBlast,
                        sourceLabel: "Captain Scrapbeard's Flaming Pirate Powder-Keg",
                        spinDegPerSec: new Vector3(460f, 180f, 95f), gravityAccel: -7.8f,
                        trailWidth: 0.46f, trailTime: 0.22f, knockbackForce: 8.5f);
                }
                return;
            }

            // =========================================================================
            // 1B: ARACHNO-CORSAIR (4 Attacks: Venom Web Snare, Twin Cross-Fang Needles, Sky-Pounce Bite, Brood-Queen Mortar Minefield!)
            // =========================================================================
            if (arch == BossAnimArchetype.JumpingSpider)
            {
                Material vMat = venomOrbMat != null ? venomOrbMat : bossOrbMat;
                SpawnBlast(muzzle, 1.8f, 0.13f, vMat);

                if (tier == BossAttackTier.Ultimate)
                {
                    AnnounceBossAttack("ARACHNO-CORSAIR: BROOD-QUEEN VENOM MORTAR MINEFIELD!");
                    int sacCount = 7 + BossPhase + raidBonusCount;
                    for (int i = 0; i < sacCount; i++)
                    {
                        float ang = ((float)i / sacCount) * 360f;
                        Vector3 hDir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                        Vector3 vel = (horizToTarget * 0.55f + hDir * 0.65f).normalized * Random.Range(14f, 24f) + Vector3.up * Random.Range(10.5f, 14.0f);
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.BioAcidMortarSac, _activeBossTransform.position + Vector3.up * 2.6f, vel,
                            dmg: 19f * dmgScale, radius: 1.05f, isExplosive: true,
                            trailMat: vMat, blastMat: vMat,
                            sourceLabel: "Arachno-Corsair's Brood-Queen Venom Mortar",
                            spinDegPerSec: new Vector3(240f, 320f, 180f), gravityAccel: -19.5f,
                            trailWidth: 0.52f, trailTime: 0.26f, slowDuration: 2.8f,
                            floorHazard: (i % 2 == 0) ? BossHazardKind.StickySpiderWeb : BossHazardKind.CorrosiveAcidPool);
                    }
                    for (int t = 0; t < extraTargetCount; t++)
                    {
                        DropOverheadMortar(_raidExtraTargets[t], BossProjectileKind.BioAcidMortarSac, 18f * dmgScale, vMat, vMat,
                            "Arachno-Corsair's Brood-Queen Venom Mortar", BossHazardKind.StickySpiderWeb);
                    }
                    return;
                }

                if (tier == BossAttackTier.Tactical)
                {
                    AnnounceBossAttack("ARACHNO-CORSAIR: CROSS-FANG VENOM SNIPER BURST!");
                    int fangShots = 4 + raidBonusCount;
                    float spd = 35f + BossPhase * 3f;
                    for (int i = 0; i < fangShots; i++)
                    {
                        float yaw = ((float)i / (fangShots - 1) - 0.5f) * 18f;
                        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * baseDir;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.SpiderWebCocoon, muzzle, dir * spd,
                            dmg: 15f * dmgScale, radius: 0.86f, isExplosive: false,
                            trailMat: vMat, blastMat: vMat,
                            sourceLabel: "Arachno-Corsair's Cross-Fang Venom Needle",
                            spinDegPerSec: new Vector3(0f, 0f, 640f), gravityAccel: 0f,
                            trailWidth: 0.34f, trailTime: 0.16f, slowDuration: 2.4f);
                    }
                    return;
                }

                AnnounceBossAttack(tier == BossAttackTier.Special
                    ? "ARACHNO-CORSAIR: ABYSSAL SKY-POUNCE & VENOM WEB RING!"
                    : "ARACHNO-CORSAIR: VENOMOUS SPIDERWEB SNARE!");

                int count = (tier == BossAttackTier.Special ? 7 : (BossPhase + 2)) + raidBonusCount;
                float spread = tier == BossAttackTier.Special ? 96f : 38f;
                float webSpd = 24f + BossPhase * 2.5f;
                for (int i = 0; i < count; i++)
                {
                    float frac = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * baseDir;
                    float flightT = dist / webSpd;
                    Vector3 vel = dir * webSpd + Vector3.up * (0.5f * 6.5f * flightT);
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.SpiderWebCocoon, muzzle, vel,
                        dmg: 14f * dmgScale, radius: 0.92f, isExplosive: false,
                        trailMat: silkWebMat != null ? silkWebMat : vMat, blastMat: vMat,
                        sourceLabel: "Arachno-Corsair's Venomous Spiderweb Spit",
                        spinDegPerSec: new Vector3(220f, 440f, 190f), gravityAccel: -6.5f,
                        trailWidth: 0.36f, trailTime: 0.20f, slowDuration: 2.6f,
                        floorHazard: BossHazardKind.StickySpiderWeb);
                }
                return;
            }

            // =========================================================================
            // 2A: CINDERFANG BEHEMOTH (4 Attacks: Spat Lava Globs, Molten Shotgun Belch, Volcanic Eruption, 3-Way Tectonic Lava Fissure!)
            // =========================================================================
            if (arch == BossAnimArchetype.VolcanicBeast)
            {
                Material fMat = fireballMat != null ? fireballMat : bossOrbMat;
                Material fBlast = fireBlastMat != null ? fireBlastMat : blastVfxMat;
                SpawnBlast(muzzle, 2.0f, 0.14f, fBlast);

                if (tier == BossAttackTier.Ultimate)
                {
                    AnnounceBossAttack("CINDERFANG BEHEMOTH: TECTONIC LAVA FISSURES & MAGMA RING!");
                    Vector3 bossFloor = new Vector3(_activeBossTransform.position.x, 0.02f, _activeBossTransform.position.z);
                    float[] branchAngles = IsCoopActive ? new[] { -36f, -12f, 12f, 36f } : new[] { -26f, 0f, 26f };
                    for (int b = 0; b < branchAngles.Length; b++)
                    {
                        Vector3 branchDir = Quaternion.Euler(0f, branchAngles[b], 0f) * horizToTarget;
                        for (int s = 1; s <= 4; s++)
                        {
                            QueueGroundEruption(
                                BossHazardKind.MoltenLavaPool,
                                bossFloor + branchDir * (s * 5.2f),
                                s * 0.13f,
                                20f * dmgScale,
                                "Cinderfang Behemoth's Tectonic Magma Fissure");
                        }
                    }
                    int ringCount = 8 + raidBonusCount;
                    for (int i = 0; i < ringCount; i++)
                    {
                        Vector3 rDir = Quaternion.Euler(0f, (360f / ringCount) * i, 0f) * Vector3.forward;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.MoltenLavaGlob, _activeBossTransform.position + Vector3.up * 1.6f,
                            rDir * 23f + Vector3.up * 4.5f,
                            dmg: 19f * dmgScale, radius: 1.02f, isExplosive: true,
                            trailMat: fMat, blastMat: fBlast,
                            sourceLabel: "Cinderfang Behemoth's Tectonic Magma Wave",
                            spinDegPerSec: new Vector3(320f, 240f, 180f), gravityAccel: -12.0f,
                            trailWidth: 0.58f, trailTime: 0.24f, knockbackForce: 9.0f,
                            floorHazard: BossHazardKind.MoltenLavaPool);
                    }
                    return;
                }

                if (tier == BossAttackTier.Tactical)
                {
                    AnnounceBossAttack("CINDERFANG BEHEMOTH: MOLTEN SHOTGUN BELCH!");
                    int count = 5 + raidBonusCount;
                    float spread = 52f;
                    float spd = 31f + BossPhase * 2.5f;
                    for (int i = 0; i < count; i++)
                    {
                        float frac = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                        Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * baseDir;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.MoltenLavaGlob, muzzle, dir * spd,
                            dmg: 16f * dmgScale, radius: 0.94f, isExplosive: true,
                            trailMat: fMat, blastMat: fBlast,
                            sourceLabel: "Cinderfang Behemoth's Molten Shotgun Belch",
                            spinDegPerSec: new Vector3(360f, 260f, 180f), gravityAccel: -3.5f,
                            trailWidth: 0.52f, trailTime: 0.20f, knockbackForce: 9.5f,
                            floorHazard: (i % 2 == 0) ? BossHazardKind.MoltenLavaPool : BossHazardKind.None);
                    }
                    return;
                }

                if (tier == BossAttackTier.Special)
                {
                    AnnounceBossAttack("CINDERFANG BEHEMOTH: VOLCANIC MOLTEN LAVA ERUPTION!");
                    int boulderCount = (BossPhase == 1 ? 6 : (BossPhase == 2 ? 8 : 10)) + raidBonusCount;
                    for (int i = 0; i < boulderCount; i++)
                    {
                        float ang = ((float)i / boulderCount - 0.5f) * 112f;
                        Vector3 hDir = Quaternion.Euler(0f, ang, 0f) * horizToTarget;
                        float spd = Random.Range(18f, 28f);
                        Vector3 vel = hDir * spd + Vector3.up * Random.Range(7.8f, 11.5f);
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.MoltenLavaGlob, muzzle, vel,
                            dmg: 19f * dmgScale, radius: 1.05f, isExplosive: true,
                            trailMat: fMat, blastMat: fBlast,
                            sourceLabel: "Cinderfang Behemoth's Volcanic Lava Eruption",
                            spinDegPerSec: new Vector3(280f, 340f, 200f), gravityAccel: -17.5f,
                            trailWidth: 0.64f, trailTime: 0.28f, knockbackForce: 7.5f,
                            floorHazard: BossHazardKind.MoltenLavaPool);
                    }
                    for (int t = 0; t < extraTargetCount; t++)
                    {
                        DropOverheadMortar(_raidExtraTargets[t], BossProjectileKind.MoltenLavaGlob, 19f * dmgScale, fMat, fBlast,
                            "Cinderfang Behemoth's Volcanic Lava Eruption", BossHazardKind.MoltenLavaPool);
                    }
                    return;
                }

                if (streamRemaining >= BossPhase + 2)
                    AnnounceBossAttack("CINDERFANG BEHEMOTH: SPITTING MOLTEN LAVA!");

                float sweepYaw = _pendingStreamSweepSign * ((streamRemaining % 3) - 1) * 11.5f + Random.Range(-5.0f, 5.0f);
                float lavaSpd = 25f + BossPhase * 3.0f;
                float lavaT = dist / lavaSpd;
                Vector3 arcVel = Quaternion.Euler(0f, sweepYaw, 0f) * (baseDir * lavaSpd) + Vector3.up * (0.5f * 9.8f * lavaT);
                SpawnBossSignatureProjectile(
                    BossProjectileKind.MoltenLavaGlob, muzzle, arcVel,
                    dmg: 16f * dmgScale, radius: 0.96f, isExplosive: true,
                    trailMat: fMat, blastMat: fBlast,
                    sourceLabel: "Cinderfang Behemoth's Spat Molten Lava",
                    spinDegPerSec: new Vector3(310f, 260f, 180f), gravityAccel: -9.8f,
                    trailWidth: 0.56f, trailTime: 0.25f, knockbackForce: 5.5f,
                    floorHazard: BossHazardKind.MoltenLavaPool);
                return;
            }

            // =========================================================================
            // 2B: EMBER HELLHOUND (4 Attacks: Searing Hellfire Breath, Flank Sniper Snaps, Horned Gore Charge, 360° Hellfire Cyclone!)
            // =========================================================================
            if (arch == BossAnimArchetype.EmberDemonHound)
            {
                Material fMat = fireballMat != null ? fireballMat : bossOrbMat;
                Material fBlast = fireBlastMat != null ? fireBlastMat : blastVfxMat;
                SpawnBlast(muzzle, 1.9f, 0.14f, fBlast);

                if (tier == BossAttackTier.Ultimate)
                {
                    AnnounceBossAttack("EMBER HELLHOUND: 360° HELLFIRE CYCLONE NOVA!");
                    Vector3 center = _activeBossTransform.position + Vector3.up * 1.6f;
                    int skullCount = 12 + BossPhase * 2 + raidBonusCount;
                    for (int i = 0; i < skullCount; i++)
                    {
                        float ang = (360f / skullCount) * i + (i % 2 == 0 ? 0f : 11f);
                        Vector3 dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                        float spd = (i % 2 == 0 ? 29f : 21f) + BossPhase * 2f;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.HellfireBrimstoneHorn, center + dir * 1.4f, dir * spd,
                            dmg: 19f * dmgScale, radius: 0.96f, isExplosive: true,
                            trailMat: fMat, blastMat: fBlast,
                            sourceLabel: "Ember Hellhound's 360° Hellfire Cyclone",
                            spinDegPerSec: Vector3.zero, gravityAccel: 0f,
                            trailWidth: 0.54f, trailTime: 0.24f, knockbackForce: 9.0f);
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 pDir = Quaternion.Euler(0f, k * 90f + 45f, 0f) * Vector3.forward;
                        SpawnGroundHazard(BossHazardKind.MoltenLavaPool, _activeBossTransform.position + pDir * 4.2f,
                            2.2f * RaidHazardScale, 4.5f, 11f * dmgScale, 0f, "Ember Hellhound's Hellfire Cyclone Lava Ring");
                    }
                    return;
                }

                if (tier == BossAttackTier.Tactical)
                {
                    AnnounceBossAttack("EMBER HELLHOUND: FLANK-LEAP BRIMSTONE SNIPER!");
                    int shots = 3 + (IsCoopActive ? 1 : 0);
                    float spd = 38f + BossPhase * 3f;
                    for (int i = 0; i < shots; i++)
                    {
                        float yaw = ((float)i / (shots - 1) - 0.5f) * 14f;
                        Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * baseDir;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.HellfireBrimstoneHorn, muzzle, dir * spd,
                            dmg: 17f * dmgScale, radius: 0.92f, isExplosive: true,
                            trailMat: fMat, blastMat: fBlast,
                            sourceLabel: "Ember Hellhound's Brimstone Sniper Skull",
                            spinDegPerSec: Vector3.zero, gravityAccel: 0f,
                            trailWidth: 0.50f, trailTime: 0.20f, knockbackForce: 8.0f);
                    }
                    return;
                }

                if (tier == BossAttackTier.Special)
                {
                    AnnounceBossAttack("EMBER HELLHOUND: BLAZING HORNED GORE CHARGE!");
                    SpawnGroundHazard(
                        BossHazardKind.MoltenLavaPool,
                        new Vector3(_activeBossTransform.position.x, 0.02f, _activeBossTransform.position.z),
                        radius: 2.15f * RaidHazardScale, duration: 4.2f, tickDamage: 10f * dmgScale, slowDuration: 0f,
                        sourceLabel: "Ember Hellhound's Scorching Hoofprint Lava");

                    int count = BossPhase + 4 + raidBonusCount;
                    float spread = 72f;
                    float spd = 30f + BossPhase * 2.5f;
                    for (int i = 0; i < count; i++)
                    {
                        float frac = count > 1 ? ((float)i / (count - 1) - 0.5f) : 0f;
                        Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * baseDir;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.HellfireBrimstoneHorn, muzzle, dir * spd,
                            dmg: 17f * dmgScale, radius: 0.92f, isExplosive: true,
                            trailMat: fMat, blastMat: fBlast,
                            sourceLabel: "Ember Hellhound's Brimstone Hellfire Skull",
                            spinDegPerSec: Vector3.zero, gravityAccel: 0f,
                            trailWidth: 0.52f, trailTime: 0.22f, knockbackForce: 7.5f);
                    }
                    return;
                }

                if (streamRemaining >= BossPhase + 3)
                    AnnounceBossAttack("EMBER HELLHOUND: SEARING HELLFIRE BREATH!");

                float hYaw = _pendingStreamSweepSign * ((streamRemaining % 4) - 1.5f) * 10.5f + Random.Range(-4.5f, 4.5f);
                float hSpd = 29f + BossPhase * 3.2f;
                SpawnBossSignatureProjectile(
                    BossProjectileKind.HellfireBrimstoneHorn, muzzle,
                    Quaternion.Euler(0f, hYaw, 0f) * baseDir * hSpd,
                    dmg: 15f * dmgScale, radius: 0.88f, isExplosive: true,
                    trailMat: fMat, blastMat: fBlast,
                    sourceLabel: "Ember Hellhound's Searing Hellfire Breath",
                    spinDegPerSec: Vector3.zero, gravityAccel: 0f,
                    trailWidth: 0.48f, trailTime: 0.22f, knockbackForce: 5.0f);
                return;
            }

            // =========================================================================
            // 3A: CRYO-LEVIATHAN (4 Attacks: Cryo-Lances, Sweeping Sub-Zero Wall, Chasing Ice-Spire Fissure, Absolute-Zero Ice-Cage + Hailstorm!)
            // =========================================================================
            if (arch == BossAnimArchetype.GlacialColossus)
            {
                Material iMat = iceShardMat != null ? iceShardMat : bossOrbMat;
                SpawnBlast(muzzle, 2.0f, 0.15f, iMat);

                if (tier == BossAttackTier.Ultimate)
                {
                    AnnounceBossAttack("CRYO-LEVIATHAN: ABSOLUTE-ZERO ICE CAGE & GLACIAL HAIL!");
                    // Erupt an 8-spire Glacial Ice-Cage ring around the target zone!
                    Vector3 cageCenter = new Vector3(target.x, 0.02f, target.z);
                    int cageSpires = IsCoopActive ? 10 : 8;
                    float cageRadius = IsCoopActive ? 6.2f : 5.4f;
                    for (int s = 0; s < cageSpires; s++)
                    {
                        Vector3 offset = Quaternion.Euler(0f, (360f / cageSpires) * s, 0f) * Vector3.forward * cageRadius;
                        QueueGroundEruption(BossHazardKind.ImpalingIceSpire, cageCenter + offset,
                            0.18f + (s % 4) * 0.06f, 20f * dmgScale, "Cryo-Leviathan's Absolute-Zero Ice Cage");
                    }
                    // Rain Falling Glacial Comet Spears from overhead onto primary target & all Co-Op teammates!
                    DropOverheadMortar(target, BossProjectileKind.GlacialIceSpear, 22f * dmgScale, iMat, iMat,
                        "Cryo-Leviathan's Glacial Hailstorm Spear", BossHazardKind.ImpalingIceSpire);
                    for (int t = 0; t < extraTargetCount; t++)
                    {
                        DropOverheadMortar(_raidExtraTargets[t], BossProjectileKind.GlacialIceSpear, 20f * dmgScale, iMat, iMat,
                            "Cryo-Leviathan's Glacial Hailstorm Spear", BossHazardKind.ImpalingIceSpire);
                    }
                    return;
                }

                if (tier == BossAttackTier.Tactical)
                {
                    AnnounceBossAttack("CRYO-LEVIATHAN: SWEEPING SUB-ZERO CRYO-WALL!");
                    int wallCount = 6 + raidBonusCount;
                    float spread = 66f;
                    float spd = 33f + BossPhase * 2.5f;
                    for (int i = 0; i < wallCount; i++)
                    {
                        float frac = ((float)i / (wallCount - 1) - 0.5f);
                        Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * horizToTarget;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.GlacialIceSpear, new Vector3(muzzle.x, 1.10f, muzzle.z), dir * spd,
                            dmg: 16f * dmgScale, radius: 0.90f, isExplosive: false,
                            trailMat: iMat, blastMat: iMat,
                            sourceLabel: "Cryo-Leviathan's Sweeping Sub-Zero Cryo-Wall",
                            spinDegPerSec: new Vector3(0f, 0f, 420f), gravityAccel: 0f,
                            trailWidth: 0.40f, trailTime: 0.18f, knockbackForce: 7.5f, slowDuration: 2.2f);
                    }
                    return;
                }

                if (tier == BossAttackTier.Special)
                {
                    AnnounceBossAttack("CRYO-LEVIATHAN: SHATTERING SUB-ZERO ICE-SPIRE FISSURE!");
                    Vector3 bossFloor = new Vector3(_activeBossTransform.position.x, 0.02f, _activeBossTransform.position.z);
                    int spireSteps = BossPhase + 4 + (IsCoopActive ? 1 : 0);
                    float stepSpacing = Mathf.Clamp((dist + 3.5f) / spireSteps, 3.1f, 4.4f);
                    for (int s = 1; s <= spireSteps; s++)
                    {
                        Vector3 spirePos = bossFloor + horizToTarget * (s * stepSpacing);
                        QueueGroundEruption(BossHazardKind.ImpalingIceSpire, spirePos, s * 0.11f, 21f * dmgScale,
                            "Cryo-Leviathan's Shattering Glacial Ice Spire");
                        if ((BossPhase >= 2 || IsCoopActive) && s >= 2 && s <= 5)
                        {
                            Vector3 side = new Vector3(horizToTarget.z, 0f, -horizToTarget.x) * 3.4f;
                            QueueGroundEruption(BossHazardKind.ImpalingIceSpire, spirePos + (s % 2 == 0 ? side : -side),
                                s * 0.11f + 0.05f, 18f * dmgScale, "Cryo-Leviathan's Shattering Glacial Ice Spire");
                        }
                    }
                    return;
                }

                AnnounceBossAttack("CRYO-LEVIATHAN: GLACIAL CRYO-LANCE VOLLEY!");
                int lanceCount = BossPhase + 2 + raidBonusCount;
                float lanceSpread = 34f + BossPhase * 5f + raidBonusCount * 5f;
                float lanceSpd = 29f + BossPhase * 3.0f;
                for (int i = 0; i < lanceCount; i++)
                {
                    float frac = lanceCount > 1 ? ((float)i / (lanceCount - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * lanceSpread, 0f) * baseDir;
                    float flightT = dist / lanceSpd;
                    Vector3 vel = dir * lanceSpd + Vector3.up * (0.5f * 4.2f * flightT);
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.GlacialIceSpear, muzzle, vel,
                        dmg: 16f * dmgScale, radius: 0.88f, isExplosive: false,
                        trailMat: iMat, blastMat: iMat,
                        sourceLabel: "Cryo-Leviathan's Glacial Cryo-Lance",
                        spinDegPerSec: new Vector3(0f, 0f, 360f), gravityAccel: -4.2f,
                        trailWidth: 0.38f, trailTime: 0.20f, knockbackForce: 7.0f, slowDuration: 2.0f,
                        floorHazard: BossHazardKind.ImpalingIceSpire);
                }
                return;
            }

            // =========================================================================
            // 3B: GLACIER STALKER (4 Attacks: Frost-Claw Slash, Predator Flank X-Combo, Polar Maul Pounce, 360° Arctic Tail-Whip Cyclone!)
            // =========================================================================
            if (arch == BossAnimArchetype.FrostApexPredator)
            {
                Material iMat = iceShardMat != null ? iceShardMat : bossOrbMat;
                SpawnBlast(muzzle, 1.8f, 0.14f, iMat);
                Vector3 slashOrigin = new Vector3(muzzle.x, 1.15f, muzzle.z);

                if (tier == BossAttackTier.Ultimate)
                {
                    AnnounceBossAttack("GLACIER STALKER: 360° ARCTIC TAIL-WHIP CYCLONE!");
                    Vector3 spinCenter = _activeBossTransform.position + Vector3.up * 1.15f;
                    int ringBlades = 10 + BossPhase * 2 + raidBonusCount;
                    for (int i = 0; i < ringBlades; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, (360f / ringBlades) * i, 0f) * Vector3.forward;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.FrostClawCrescent, spinCenter + dir * 1.4f, dir * (29f + BossPhase * 2.5f),
                            dmg: 18f * dmgScale, radius: 1.24f, isExplosive: false,
                            trailMat: iMat, blastMat: iMat,
                            sourceLabel: "Glacier Stalker's 360° Arctic Tail-Whip Cyclone",
                            spinDegPerSec: new Vector3(0f, 0f, (i % 2 == 0 ? 35f : -35f)), gravityAccel: 0f,
                            trailWidth: 0.58f, trailTime: 0.20f, knockbackForce: 9.5f, slowDuration: 2.2f);
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 sDir = Quaternion.Euler(0f, k * 90f, 0f) * horizToTarget;
                        QueueGroundEruption(BossHazardKind.ImpalingIceSpire, _activeBossTransform.position + sDir * 5.2f,
                            0.12f, 18f * dmgScale, "Glacier Stalker's Permafrost Fang Spire");
                    }
                    return;
                }

                if (tier == BossAttackTier.Tactical)
                {
                    AnnounceBossAttack("GLACIER STALKER: PREDATOR FLANK TRIPLE X-SLASH!");
                    int xShots = 3 + (IsCoopActive ? 2 : 0);
                    float spd = 38f + BossPhase * 3f;
                    for (int i = 0; i < xShots; i++)
                    {
                        float yaw = ((float)i / (xShots - 1) - 0.5f) * 20f;
                        float rollTilt = (i % 2 == 0) ? 38f : -38f;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.FrostClawCrescent, slashOrigin,
                            Quaternion.Euler(0f, yaw, 0f) * horizToTarget * spd,
                            dmg: 16f * dmgScale, radius: 1.15f, isExplosive: false,
                            trailMat: iMat, blastMat: iMat,
                            sourceLabel: "Glacier Stalker's Predator Flank X-Slash",
                            spinDegPerSec: new Vector3(0f, 0f, rollTilt * 4f), gravityAccel: 0f,
                            trailWidth: 0.52f, trailTime: 0.18f, knockbackForce: 7.5f, slowDuration: 2.0f);
                    }
                    return;
                }

                AnnounceBossAttack(tier == BossAttackTier.Special
                    ? "GLACIER STALKER: APEX POLAR FROST-CLAW MAUL!"
                    : "GLACIER STALKER: RAZOR FROST-CLAW SLASH!");

                int clawCount = (tier == BossAttackTier.Special ? (BossPhase + 5) : (BossPhase + 2)) + raidBonusCount;
                float clawSpread = tier == BossAttackTier.Special ? 88f : 40f;
                float clawSpd = 32f + BossPhase * 3.0f;
                for (int i = 0; i < clawCount; i++)
                {
                    float frac = clawCount > 1 ? ((float)i / (clawCount - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * clawSpread, 0f) * horizToTarget;
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.FrostClawCrescent, slashOrigin, dir * clawSpd,
                        dmg: 15f * dmgScale, radius: 1.18f, isExplosive: false,
                        trailMat: iMat, blastMat: iMat,
                        sourceLabel: "Glacier Stalker's Razor Frost-Claw Slash",
                        spinDegPerSec: new Vector3(0f, 0f, (i % 2 == 0 ? 18f : -18f)), gravityAccel: 0f,
                        trailWidth: 0.56f, trailTime: 0.18f, knockbackForce: 6.5f, slowDuration: 1.9f);
                }
                return;
            }

            // =========================================================================
            // 4A: ASTRAL VOIDLORD (4 Attacks: Orbital Void Beams, Singularity Pinch Trap, Black-Hole Volley, 360° Supernova & Sky-Lances!)
            // =========================================================================
            if (arch == BossAnimArchetype.FloatingVoidMonolith)
            {
                Material aMat = voidPlasmaMat != null ? voidPlasmaMat : bossOrbMat;
                SpawnBlast(muzzle, 2.0f, 0.15f, aMat);

                if (tier == BossAttackTier.Ultimate)
                {
                    AnnounceBossAttack("ASTRAL VOIDLORD: COSMIC SUPERNOVA & ORBITAL SKY-LANCES!");
                    Vector3 corePos = _activeBossTransform.position + Vector3.up * 2.8f;
                    int novaBeams = 12 + BossPhase * 2 + raidBonusCount;
                    for (int i = 0; i < novaBeams; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, (360f / novaBeams) * i, 0f) * Vector3.forward;
                        Vector3 aimDown = (dir * 26f + Vector3.down * 3.2f).normalized * (33f + BossPhase * 2f);
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.VoidLaserLance, corePos + dir * 1.4f, aimDown,
                            dmg: 18f * dmgScale, radius: 0.85f, isExplosive: false,
                            trailMat: aMat, blastMat: aMat,
                            sourceLabel: "Astral Voidlord's Cosmic Supernova Beam",
                            spinDegPerSec: new Vector3(0f, 0f, 480f), gravityAccel: 0f,
                            trailWidth: 0.42f, trailTime: 0.20f, knockbackForce: 6.5f);
                    }
                    // Plunging Vertical Orbital Sky-Lances directly over every active raider!
                    DropVerticalSkyLance(target, 23f * dmgScale, aMat, "Astral Voidlord's Orbital Sky-Lance Strike");
                    for (int t = 0; t < extraTargetCount; t++)
                    {
                        DropVerticalSkyLance(_raidExtraTargets[t], 21f * dmgScale, aMat, "Astral Voidlord's Orbital Sky-Lance Strike");
                    }
                    return;
                }

                if (tier == BossAttackTier.Tactical)
                {
                    AnnounceBossAttack("ASTRAL VOIDLORD: SINGULARITY PINCH & VOID SNIPER!");
                    // 2 Flanking Gravity Wells pulling inward + 2 hyper-velocity Void Lances straight down the middle!
                    float[] flankAngles = { -22f, 22f };
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 fDir = Quaternion.Euler(0f, flankAngles[i], 0f) * baseDir;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.VoidBlackHole, muzzle, fDir * 16.5f,
                            dmg: 20f * dmgScale, radius: 1.20f, isExplosive: true,
                            trailMat: aMat, blastMat: aMat,
                            sourceLabel: "Astral Voidlord's Singularity Pinch Trap",
                            spinDegPerSec: new Vector3(95f, 420f, 65f), gravityAccel: 0f,
                            trailWidth: 0.62f, trailTime: 0.28f, knockbackForce: -9.5f, lifeOverride: 3.6f);
                    }
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.VoidLaserLance, muzzle, baseDir * 44f,
                        dmg: 19f * dmgScale, radius: 0.90f, isExplosive: false,
                        trailMat: aMat, blastMat: aMat,
                        sourceLabel: "Astral Voidlord's Hyper-Velocity Void Lance",
                        spinDegPerSec: new Vector3(0f, 0f, 620f), gravityAccel: 0f,
                        trailWidth: 0.44f, trailTime: 0.20f, knockbackForce: 8.5f);
                    return;
                }

                if (tier == BossAttackTier.Special)
                {
                    AnnounceBossAttack("ASTRAL VOIDLORD: BLACK-HOLE GRAVITY SINGULARITY!");
                    int holeCount = (BossPhase == 3 ? 4 : 3) + (IsCoopActive ? 1 : 0);
                    float spread = 58f;
                    float spd = 13.5f + BossPhase * 1.5f;
                    for (int i = 0; i < holeCount; i++)
                    {
                        float frac = holeCount > 1 ? ((float)i / (holeCount - 1) - 0.5f) : 0f;
                        Vector3 dir = Quaternion.Euler(0f, frac * spread, 0f) * baseDir;
                        SpawnBossSignatureProjectile(
                            BossProjectileKind.VoidBlackHole, muzzle, dir * spd,
                            dmg: 24f * dmgScale, radius: 1.28f, isExplosive: true,
                            trailMat: aMat, blastMat: aMat,
                            sourceLabel: "Astral Voidlord's Black-Hole Gravity Anomaly",
                            spinDegPerSec: new Vector3(95f, 380f, 65f), gravityAccel: 0f,
                            trailWidth: 0.68f, trailTime: 0.30f, knockbackForce: -9.0f, lifeOverride: 4.1f);
                    }
                    return;
                }

                AnnounceBossAttack("ASTRAL VOIDLORD: ORBITAL VOID LASER LANCES!");
                int beamCount = BossPhase + 3 + raidBonusCount;
                float beamSpread = 32f + BossPhase * 10f + raidBonusCount * 6f;
                float beamSpd = 36f + BossPhase * 3.0f;
                for (int i = 0; i < beamCount; i++)
                {
                    float frac = beamCount > 1 ? ((float)i / (beamCount - 1) - 0.5f) : 0f;
                    Vector3 dir = Quaternion.Euler(0f, frac * beamSpread, 0f) * baseDir;
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.VoidLaserLance, muzzle, dir * beamSpd,
                        dmg: 15f * dmgScale, radius: 0.80f, isExplosive: false,
                        trailMat: aMat, blastMat: aMat,
                        sourceLabel: "Astral Voidlord's Orbital Void Laser Beam",
                        spinDegPerSec: new Vector3(0f, 0f, 420f), gravityAccel: 0f,
                        trailWidth: 0.36f, trailTime: 0.18f, knockbackForce: 5.0f);
                }
                return;
            }

            // =========================================================================
            // 4B: XENO-STALKER (4 Attacks: Bioluminescent X-Scythes, Predator Vault Ambush, 360° Scythe Rend, Hurricane Storm & Acid Mortars!)
            // =========================================================================
            Material xMat = venomOrbMat != null ? venomOrbMat : (voidPlasmaMat != null ? voidPlasmaMat : bossOrbMat);
            Material xBlast = voidPlasmaMat != null ? voidPlasmaMat : xMat;
            SpawnBlast(muzzle, 1.9f, 0.14f, xMat);

            if (tier == BossAttackTier.Ultimate)
            {
                AnnounceBossAttack("XENO-STALKER: HURRICANE SCYTHE STORM & BIO-ACID RAIN!");
                Vector3 vaultCenter = _activeBossTransform.position + Vector3.up * 2.2f;
                int stormBlades = 10 + BossPhase * 2 + raidBonusCount;
                for (int i = 0; i < stormBlades; i++)
                {
                    Vector3 dir = Quaternion.Euler(0f, (360f / stormBlades) * i, 0f) * Vector3.forward;
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.XenoAcidScythe, vaultCenter + dir * 1.4f,
                        dir * (27f + BossPhase * 2f) + Vector3.up * 1.5f,
                        dmg: 18f * dmgScale, radius: 1.12f, isExplosive: false,
                        trailMat: xMat, blastMat: xBlast,
                        sourceLabel: "Xeno-Stalker's Hurricane Scythe Storm",
                        spinDegPerSec: new Vector3(0f, 920f, 0f), gravityAccel: -4.2f,
                        trailWidth: 0.48f, trailTime: 0.22f, knockbackForce: 8.5f,
                        floorHazard: (i % 3 == 0) ? BossHazardKind.CorrosiveAcidPool : BossHazardKind.None);
                }
                DropOverheadMortar(target, BossProjectileKind.BioAcidMortarSac, 20f * dmgScale, xMat, xBlast,
                    "Xeno-Stalker's Bio-Acid Mortar Rain", BossHazardKind.CorrosiveAcidPool);
                for (int t = 0; t < extraTargetCount; t++)
                {
                    DropOverheadMortar(_raidExtraTargets[t], BossProjectileKind.BioAcidMortarSac, 19f * dmgScale, xMat, xBlast,
                        "Xeno-Stalker's Bio-Acid Mortar Rain", BossHazardKind.CorrosiveAcidPool);
                }
                return;
            }

            if (tier == BossAttackTier.Tactical)
            {
                AnnounceBossAttack("XENO-STALKER: PREDATOR VAULT AMBUSH BURST!");
                int ambushCount = 4 + raidBonusCount;
                float spd = 37f + BossPhase * 3f;
                for (int i = 0; i < ambushCount; i++)
                {
                    float yaw = ((float)i / (ambushCount - 1) - 0.5f) * 20f;
                    SpawnBossSignatureProjectile(
                        BossProjectileKind.XenoAcidScythe, muzzle,
                        Quaternion.Euler(0f, yaw, 0f) * baseDir * spd,
                        dmg: 16f * dmgScale, radius: 1.04f, isExplosive: false,
                        trailMat: xMat, blastMat: xBlast,
                        sourceLabel: "Xeno-Stalker's Predator Vault Ambush",
                        spinDegPerSec: new Vector3(0f, 900f, 0f), gravityAccel: 0f,
                        trailWidth: 0.44f, trailTime: 0.18f, knockbackForce: 7.5f);
                }
                return;
            }

            AnnounceBossAttack(tier == BossAttackTier.Special
                ? "XENO-STALKER: 360° CORKSCREW SCYTHE-CLAW REND!"
                : "XENO-STALKER: BIOLUMINESCENT X-SCYTHE SLASH!");

            int scytheCount = (tier == BossAttackTier.Special ? (BossPhase + 6) : (BossPhase + 2)) + raidBonusCount;
            float scytheSpread = tier == BossAttackTier.Special ? 114f : 44f;
            float scytheSpd = 28f + BossPhase * 3.0f;
            for (int i = 0; i < scytheCount; i++)
            {
                float frac = scytheCount > 1 ? ((float)i / (scytheCount - 1) - 0.5f) : 0f;
                Vector3 dir = Quaternion.Euler(0f, frac * scytheSpread, 0f) * baseDir;
                float flightT = dist / scytheSpd;
                Vector3 vel = dir * scytheSpd + Vector3.up * (0.5f * 4.8f * flightT);
                SpawnBossSignatureProjectile(
                    BossProjectileKind.XenoAcidScythe, muzzle, vel,
                    dmg: 15f * dmgScale, radius: 1.06f, isExplosive: false,
                    trailMat: xMat, blastMat: xBlast,
                    sourceLabel: "Xeno-Stalker's Bioluminescent X-Scythe Slash",
                    spinDegPerSec: new Vector3(0f, 780f, 0f), gravityAccel: -4.8f,
                    trailWidth: 0.44f, trailTime: 0.22f, knockbackForce: 6.5f,
                    floorHazard: BossHazardKind.CorrosiveAcidPool);
            }
        }

        private void DropOverheadMortar(
            Vector3 groundTarget,
            BossProjectileKind kind,
            float dmg,
            Material trailMat,
            Material blastMat,
            string label,
            BossHazardKind hazard)
        {
            Vector3 spawnPos = new Vector3(groundTarget.x + Random.Range(-1.8f, 1.8f), 17.5f, groundTarget.z + Random.Range(-1.8f, 1.8f));
            Vector3 toGround = (new Vector3(groundTarget.x, 0.2f, groundTarget.z) - spawnPos).normalized;
            SpawnBossSignatureProjectile(
                kind, spawnPos, toGround * 21f,
                dmg: dmg, radius: 1.15f, isExplosive: true,
                trailMat: trailMat, blastMat: blastMat,
                sourceLabel: label,
                spinDegPerSec: new Vector3(360f, 220f, 140f), gravityAccel: -12.0f,
                trailWidth: 0.56f, trailTime: 0.28f, knockbackForce: 9.0f, floorHazard: hazard);
        }

        private void DropVerticalSkyLance(Vector3 groundTarget, float dmg, Material voidMat, string label)
        {
            Vector3 spawnPos = new Vector3(groundTarget.x, 19.0f, groundTarget.z);
            SpawnBossSignatureProjectile(
                BossProjectileKind.VoidLaserLance, spawnPos, Vector3.down * 34f,
                dmg: dmg, radius: 1.15f, isExplosive: true,
                trailMat: voidMat, blastMat: voidMat,
                sourceLabel: label,
                spinDegPerSec: new Vector3(0f, 0f, 540f), gravityAccel: 0f,
                trailWidth: 0.62f, trailTime: 0.26f, knockbackForce: 8.5f);
        }

        private void UpdateBossMeleeHits(float dt)
        {
            if (_activeBoss == null || _activeBossTransform == null || heroMotor == null) return;
            if (!_activeBoss.IsLungingMeleeActive) return;

            if (_activeBoss.IsSpecialActionActive && _activeBoss.archetype == BossAnimArchetype.EmberDemonHound && _chargeTrailDropTimer <= 0f)
            {
                _chargeTrailDropTimer = 0.28f;
                SpawnGroundHazard(
                    BossHazardKind.MoltenLavaPool,
                    new Vector3(_activeBossTransform.position.x, 0.02f, _activeBossTransform.position.z),
                    radius: 2.0f * RaidHazardScale, duration: 3.8f, tickDamage: 10f * RaidDamageMultiplier, slowDuration: 0f,
                    sourceLabel: "Ember Hellhound's Scorching Charge Lava Trail");
            }

            Vector3 bossPos = _activeBossTransform.position;

            // Also check melee lunge / gore charge against Co-Op Squad Rangers!
            if (IsCoopActive && coopBots != null)
            {
                for (int i = 0; i < coopBots.Length; i++)
                {
                    CoopSquadBot bot = coopBots[i];
                    if (bot == null || !bot.gameObject.activeInHierarchy || bot.IsDowned) continue;
                    float bd = Vector2.Distance(new Vector2(bossPos.x, bossPos.z), new Vector2(bot.transform.position.x, bot.transform.position.z));
                    if (bd <= 5.8f) bot.TryReactiveDodge(bossPos);
                    if (bd <= 4.1f && !bot.IsInvulnerable && _botHazardDamageCooldown <= 0f)
                    {
                        _botHazardDamageCooldown = 0.55f;
                        if (bot.ApplyRaidDamage(24f * RaidDamageMultiplier))
                        {
                            SpawnFloatingPopup(bot.transform.position + Vector3.up * 2.1f, $"{bot.callsign} DOWNED!", new Color(1f, 0.28f, 0.22f));
                        }
                    }
                }
            }

            if (_bossMeleeHitCooldown > 0f || heroMotor.IsInvulnerable) return;

            Vector3 heroPos = heroMotor.transform.position;
            Vector3 diffPlanar = new Vector3(heroPos.x - bossPos.x, 0f, heroPos.z - bossPos.z);
            float planarDist = diffPlanar.magnitude;
            if (planarDist > 4.4f || Mathf.Abs(heroPos.y - bossPos.y) > 3.2f) return;

            _bossMeleeHitCooldown = 0.85f;
            Vector3 pushDir = planarDist > 0.1f ? (diffPlanar / planarDist) : _activeBossTransform.forward;

            float meleeDmg = 20f;
            float pushStrength = 12.5f;
            string meleeLabel = "Boss Melee Strike";
            Material hitMat = blastVfxMat;

            switch (_activeBoss.archetype)
            {
                case BossAnimArchetype.HeavyPirateMech:
                    meleeDmg = 22f; pushStrength = 14.0f; meleeLabel = "Captain Scrapbeard's Dread Anchor Cleave"; hitMat = cannonballMat; break;
                case BossAnimArchetype.JumpingSpider:
                    meleeDmg = 22f; pushStrength = 11.5f; meleeLabel = "Arachno-Corsair's Abyssal Sky-Pounce Fang Bite"; heroMotor.ApplySlowEffect(2.2f); hitMat = venomOrbMat; break;
                case BossAnimArchetype.VolcanicBeast:
                    meleeDmg = 21f; pushStrength = 13.0f; meleeLabel = "Cinderfang Behemoth's Molten Jaw Crush"; hitMat = fireBlastMat; break;
                case BossAnimArchetype.EmberDemonHound:
                    meleeDmg = 25f; pushStrength = 16.5f; meleeLabel = "Ember Hellhound's Blazing Horned Gore Charge"; hitMat = fireBlastMat; break;
                case BossAnimArchetype.GlacialColossus:
                    meleeDmg = 22f; pushStrength = 14.0f; meleeLabel = "Cryo-Leviathan's Sub-Zero Glacial Fist Slam"; heroMotor.ApplySlowEffect(2.0f); hitMat = iceShardMat; break;
                case BossAnimArchetype.FrostApexPredator:
                    meleeDmg = 23f; pushStrength = 13.5f; meleeLabel = "Glacier Stalker's Apex Frost-Claw Maul"; heroMotor.ApplySlowEffect(2.2f); hitMat = iceShardMat; break;
                case BossAnimArchetype.FloatingVoidMonolith:
                    meleeDmg = 20f; pushStrength = 12.0f; meleeLabel = "Astral Voidlord's Cosmic Wing Repulsion"; hitMat = voidPlasmaMat; break;
                case BossAnimArchetype.XenoStalker:
                    meleeDmg = 23f; pushStrength = 13.5f; meleeLabel = "Xeno-Stalker's 360° Scythe-Claw Rend"; hitMat = venomOrbMat; break;
            }

            meleeDmg *= RaidDamageMultiplier;
            heroMotor.ApplyExternalPush(pushDir * pushStrength + Vector3.up * 2.8f);
            DamageHero(meleeDmg, meleeLabel);
            SpawnBlast(heroPos + Vector3.up * 1.1f, 3.8f, 0.26f, hitMat);
            SpawnFloatingPopup(heroPos + Vector3.up * 1.8f, $"-{Mathf.RoundToInt(meleeDmg)}!", new Color(1f, 0.30f, 0.22f));
        }

        private void QueueGroundEruption(BossHazardKind kind, Vector3 pos, float delay, float eruptDamage, string label)
        {
            if (_pendingEruptions.Count >= 24) return;
            Vector2 p = new Vector2(pos.x, pos.z);
            if (p.magnitude > 44f)
            {
                p = p.normalized * 44f;
                pos.x = p.x;
                pos.z = p.y;
            }
            pos.y = 0.02f;
            _pendingEruptions.Add(new PendingGroundEruption
            {
                kind = kind,
                worldPos = pos,
                delay = delay,
                eruptDamage = eruptDamage,
                sourceLabel = label
            });
        }

        private void UpdatePendingEruptions(float dt)
        {
            for (int i = _pendingEruptions.Count - 1; i >= 0; i--)
            {
                PendingGroundEruption f = _pendingEruptions[i];
                f.delay -= dt;
                if (f.delay <= 0f)
                {
                    _pendingEruptions.RemoveAt(i);
                    bool isIce = f.kind == BossHazardKind.ImpalingIceSpire;
                    SpawnGroundHazard(
                        f.kind,
                        f.worldPos,
                        radius: (isIce ? 1.75f : 2.25f) * RaidHazardScale,
                        duration: 4.7f,
                        tickDamage: (isIce ? 10f : 11f) * RaidDamageMultiplier,
                        slowDuration: isIce ? 1.8f : 0f,
                        sourceLabel: f.sourceLabel);
                    SpawnBlast(f.worldPos + Vector3.up * 0.8f, 3.0f, 0.22f, isIce ? iceShardMat : fireBlastMat);

                    if (heroMotor != null && !heroMotor.IsInvulnerable)
                    {
                        Vector3 hPos = heroMotor.transform.position;
                        float dPlanar = Vector2.Distance(new Vector2(hPos.x, hPos.z), new Vector2(f.worldPos.x, f.worldPos.z));
                        if (dPlanar <= 2.25f * RaidHazardScale && hPos.y <= 2.6f)
                        {
                            if (isIce) heroMotor.ApplySlowEffect(2.2f);
                            heroMotor.ApplyExternalLaunch(7.5f);
                            DamageHero(f.eruptDamage, f.sourceLabel);
                            SpawnFloatingPopup(hPos + Vector3.up * 1.9f, isIce ? "ICE SPIRE!" : "MAGMA GEYSER!",
                                isIce ? new Color(0.38f, 0.96f, 1f) : new Color(1f, 0.44f, 0.08f));
                        }
                    }
                }
                else
                {
                    _pendingEruptions[i] = f;
                }
            }
        }

        private void SpawnGroundHazard(
            BossHazardKind kind,
            Vector3 floorPos,
            float radius,
            float duration,
            float tickDamage,
            float slowDuration,
            string sourceLabel)
        {
            if (kind == BossHazardKind.None || _hazards.Count == 0) return;

            Vector2 planar = new Vector2(floorPos.x, floorPos.z);
            if (planar.magnitude > 46f)
            {
                planar = planar.normalized * 46f;
                floorPos.x = planar.x;
                floorPos.z = planar.y;
            }
            floorPos.y = 0.02f;

            for (int i = 0; i < _hazards.Count; i++)
            {
                PooledGroundHazard existing = _hazards[i];
                if (existing.go.activeSelf && existing.kind == kind &&
                    Vector3.SqrMagnitude(existing.go.transform.position - floorPos) < 3.24f)
                {
                    existing.age = 0f;
                    existing.duration = duration;
                    return;
                }
            }

            PooledGroundHazard chosen = null;
            float oldestAge = -1f;
            for (int i = 0; i < _hazards.Count; i++)
            {
                if (!_hazards[i].go.activeSelf)
                {
                    chosen = _hazards[i];
                    break;
                }
                if (_hazards[i].age > oldestAge)
                {
                    oldestAge = _hazards[i].age;
                    chosen = _hazards[i];
                }
            }
            if (chosen == null) return;

            for (int v = 1; v < chosen.visuals.Length; v++)
            {
                if (chosen.visuals[v] != null)
                    chosen.visuals[v].SetActive(v == (int)kind);
            }

            chosen.kind = kind;
            chosen.age = 0f;
            chosen.duration = duration;
            chosen.radius = radius;
            chosen.tickDamage = tickDamage;
            chosen.slowDuration = slowDuration;
            chosen.sourceLabel = sourceLabel;
            chosen.go.transform.position = floorPos;
            chosen.go.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            chosen.go.transform.localScale = kind == BossHazardKind.ImpalingIceSpire
                ? new Vector3(1f, 0.05f, 1f)
                : Vector3.one * 0.25f;
            chosen.go.SetActive(true);
        }

        private void UpdateGroundHazards(float dt)
        {
            if (_hazards.Count == 0) return;
            Vector3 heroPos = heroMotor != null ? heroMotor.transform.position : Vector3.zero;

            for (int i = 0; i < _hazards.Count; i++)
            {
                PooledGroundHazard hz = _hazards[i];
                if (!hz.go.activeSelf) continue;

                hz.age += dt;
                if (hz.age >= hz.duration)
                {
                    hz.go.SetActive(false);
                    continue;
                }

                float growT = Mathf.Clamp01(hz.age / 0.16f);
                float shrinkT = Mathf.Clamp01((hz.duration - hz.age) / 0.35f) * RaidHazardScale;
                if (hz.kind == BossHazardKind.ImpalingIceSpire)
                {
                    hz.go.transform.localScale = new Vector3(shrinkT, growT * shrinkT, shrinkT);
                }
                else
                {
                    float pulse = 1.0f + Mathf.Sin(hz.age * 7.5f + i) * 0.05f;
                    hz.go.transform.localScale = Vector3.one * (growT * shrinkT * pulse);
                }

                // Co-Op Teammates also take hazard damage if standing in Lava / Ice Spires / Acid / Spiderwebs!
                if (IsCoopActive && coopBots != null && _botHazardDamageCooldown <= 0f)
                {
                    for (int bIdx = 0; bIdx < coopBots.Length; bIdx++)
                    {
                        CoopSquadBot bot = coopBots[bIdx];
                        if (bot == null || !bot.gameObject.activeInHierarchy || bot.IsDowned || bot.IsInvulnerable) continue;
                        float bd = Vector2.Distance(
                            new Vector2(bot.transform.position.x, bot.transform.position.z),
                            new Vector2(hz.go.transform.position.x, hz.go.transform.position.z));
                        if (bd <= hz.radius && bot.transform.position.y <= 0.9f)
                        {
                            _botHazardDamageCooldown = 0.55f;
                            if (!bot.TryReactiveDodge(hz.go.transform.position) && bot.ApplyRaidDamage(hz.tickDamage * 0.85f))
                            {
                                SpawnFloatingPopup(bot.transform.position + Vector3.up * 2.1f, $"{bot.callsign} DOWNED!", new Color(1f, 0.28f, 0.22f));
                            }
                        }
                    }
                }

                if (heroMotor == null || heroMotor.IsInvulnerable) continue;

                float maxHitY = hz.kind == BossHazardKind.ImpalingIceSpire ? 2.65f : 0.85f;
                if (heroPos.y > maxHitY) continue;

                float planarDist = Vector2.Distance(
                    new Vector2(heroPos.x, heroPos.z),
                    new Vector2(hz.go.transform.position.x, hz.go.transform.position.z));
                if (planarDist > hz.radius) continue;

                if (hz.slowDuration > 0f)
                {
                    heroMotor.ApplySlowEffect(hz.slowDuration);
                }

                if (_groundHazardDamageCooldown <= 0f && hz.tickDamage > 0f)
                {
                    _groundHazardDamageCooldown = 0.50f;
                    DamageHero(hz.tickDamage, hz.sourceLabel);

                    string tag = hz.kind == BossHazardKind.MoltenLavaPool ? "LAVA BURN!"
                        : (hz.kind == BossHazardKind.StickySpiderWeb ? "WEB VENOM!"
                        : (hz.kind == BossHazardKind.ImpalingIceSpire ? "FROST SPIRE!" : "ACID BURN!"));
                    Color popCol = hz.kind == BossHazardKind.MoltenLavaPool ? new Color(1f, 0.42f, 0.08f)
                        : (hz.kind == BossHazardKind.ImpalingIceSpire ? new Color(0.38f, 0.94f, 1f) : new Color(0.28f, 1f, 0.48f));
                    SpawnFloatingPopup(heroPos + Vector3.up * 1.7f, tag, popCol);
                }
            }
        }

        private void SpawnPlayerOrBotBolt(
            Vector3 pos,
            Vector3 vel,
            float dmg,
            float radius,
            bool isExplosive,
            Material mat,
            CoopSquadBot owner)
        {
            int startIdx = isHubSandboxMode ? 0 : BossSignaturePoolCount;
            for (int pass = 0; pass < 2; pass++)
            {
                int from = pass == 0 ? startIdx : 0;
                int to = pass == 0 ? _bolts.Count : startIdx;
                for (int i = from; i < to; i++)
                {
                    PooledBolt b = _bolts[i];
                    if (b.go.activeSelf) continue;

                    ActivateBoltCore(b, pos, vel, dmg, radius, isPlayerSide: true, isExplosive, mat, owner,
                        BossProjectileKind.None, BossHazardKind.None, "", Vector3.zero, 0f, 0f, 0f,
                        isExplosive ? 0.34f : 0.16f, isExplosive ? 0.16f : 0.09f, mat != null ? mat : blastVfxMat, 3.0f);
                    return;
                }
            }
        }

        private void SpawnBossSignatureProjectile(
            BossProjectileKind kind,
            Vector3 pos,
            Vector3 vel,
            float dmg,
            float radius,
            bool isExplosive,
            Material trailMat,
            Material blastMat,
            string sourceLabel,
            Vector3 spinDegPerSec,
            float gravityAccel,
            float trailWidth,
            float trailTime,
            float knockbackForce = 0f,
            float slowDuration = 0f,
            BossHazardKind floorHazard = BossHazardKind.None,
            float lifeOverride = 3.5f)
        {
            int limit = Mathf.Min(BossSignaturePoolCount, _bolts.Count);
            for (int i = 0; i < limit; i++)
            {
                PooledBolt b = _bolts[i];
                if (b.go.activeSelf) continue;

                ActivateBoltCore(b, pos, vel, dmg, radius, isPlayerSide: false, isExplosive, trailMat, null,
                    kind, floorHazard, sourceLabel, spinDegPerSec, gravityAccel, knockbackForce, slowDuration,
                    trailWidth, trailTime, blastMat, lifeOverride);
                return;
            }
        }

        private void ActivateBoltCore(
            PooledBolt b,
            Vector3 pos,
            Vector3 vel,
            float dmg,
            float radius,
            bool isPlayerSide,
            bool isExplosive,
            Material mat,
            CoopSquadBot owner,
            BossProjectileKind bossKind,
            BossHazardKind floorHazard,
            string sourceLabel,
            Vector3 spinDegPerSec,
            float gravityAccel,
            float knockbackForce,
            float slowDuration,
            float trailWidth,
            float trailTime,
            Material customBlastMat,
            float lifeSeconds)
        {
            b.go.transform.position = pos;
            if (vel.sqrMagnitude > 0.001f)
            {
                b.go.transform.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up);
            }

            bool has3DSignatureMesh = (!isPlayerSide && bossKind != BossProjectileKind.None && b.bossVisuals != null);
            if (b.bossVisuals != null)
            {
                for (int v = 1; v < b.bossVisuals.Length; v++)
                {
                    if (b.bossVisuals[v] != null)
                        b.bossVisuals[v].SetActive(has3DSignatureMesh && v == (int)bossKind);
                }
            }
            if (b.spinPivot != null)
            {
                b.spinPivot.localRotation = Quaternion.identity;
            }

            if (has3DSignatureMesh)
            {
                b.go.transform.localScale = Vector3.one;
                if (b.coreRenderer != null) b.coreRenderer.enabled = false;
            }
            else
            {
                b.go.transform.localScale = (isPlayerSide && !isExplosive)
                    ? new Vector3(radius * 0.62f, radius * 0.62f, radius * 3.5f)
                    : Vector3.one * radius;
                if (b.coreRenderer != null)
                {
                    b.coreRenderer.enabled = true;
                    if (mat != null) b.coreRenderer.sharedMaterial = mat;
                }
            }

            if (b.trail != null)
            {
                b.trail.emitting = true;
                if (mat != null) b.trail.sharedMaterial = mat;
                b.trail.time = trailTime;
                b.trail.startWidth = trailWidth;
                b.trail.Clear();
            }

            b.bossKind = bossKind;
            b.spawnHazardOnFloor = floorHazard;
            b.spinDegPerSec = spinDegPerSec;
            b.knockbackForce = knockbackForce;
            b.slowDuration = slowDuration;
            b.attackSourceLabel = sourceLabel;
            b.velocity = vel;
            b.gravityAccel = gravityAccel;
            b.life = lifeSeconds;
            b.damage = dmg;
            b.radius = radius;
            b.isPlayerSide = isPlayerSide;
            b.isExplosive = isExplosive;
            b.impactBlastMat = customBlastMat != null ? customBlastMat : blastVfxMat;
            b.ownerBot = owner;
            b.go.SetActive(true);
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

        private void SpawnHazardFromImpact(BossHazardKind hazardKind, Vector3 floorPos)
        {
            float hs = RaidHazardScale;
            float ds = RaidDamageMultiplier;
            switch (hazardKind)
            {
                case BossHazardKind.MoltenLavaPool:
                    SpawnGroundHazard(BossHazardKind.MoltenLavaPool, floorPos, 2.25f * hs, 4.8f, 11f * ds, 0f,
                        "Cinderfang Behemoth's Bubbling Molten Lava Pool");
                    break;
                case BossHazardKind.StickySpiderWeb:
                    SpawnGroundHazard(BossHazardKind.StickySpiderWeb, floorPos, 2.15f * hs, 5.2f, 7f * ds, 1.6f,
                        "Arachno-Corsair's Sticky Venom Spiderweb");
                    break;
                case BossHazardKind.ImpalingIceSpire:
                    SpawnGroundHazard(BossHazardKind.ImpalingIceSpire, floorPos, 1.65f * hs, 4.4f, 10f * ds, 1.7f,
                        "Cryo-Leviathan's Frozen Glacial Ice Spire");
                    break;
                case BossHazardKind.CorrosiveAcidPool:
                    SpawnGroundHazard(BossHazardKind.CorrosiveAcidPool, floorPos, 2.05f * hs, 4.5f, 10f * ds, 0f,
                        "Xeno-Stalker's Corrosive Bio-Acid Pool");
                    break;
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
                if (b.spinPivot != null && b.spinDegPerSec.sqrMagnitude > 0.01f)
                {
                    b.spinPivot.Rotate(b.spinDegPerSec * dt, Space.Self);
                }

                Vector3 prevPos = b.go.transform.position;
                Vector3 step = b.velocity * dt;
                Vector3 pos = prevPos + step;
                b.go.transform.position = pos;

                if (b.isPlayerSide)
                {
                    if (CheckBarrelBlastAt(pos, b.radius + 1.35f))
                    {
                        b.go.SetActive(false);
                        continue;
                    }

                    if (_activeBossTransform != null && !IsVictory && Vector3.Distance(pos, bossCenter) <= (2.95f + b.radius))
                    {
                        if (b.ownerBot == null)
                        {
                            ApplyPlayerElementalHitToBoss(b.damage, pos, isHeavyHit: b.isExplosive);
                        }
                        else
                        {
                            DamageBoss(b.damage, pos, b.ownerBot, isCrit: b.isExplosive);
                        }
                        SpawnBlast(pos, b.isExplosive ? 5.8f : 1.9f, b.isExplosive ? 0.34f : 0.16f, b.impactBlastMat);
                        b.go.SetActive(false);
                        continue;
                    }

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
                    if (b.bossKind == BossProjectileKind.VoidBlackHole && heroMotor != null && !heroMotor.IsInvulnerable && !IsVictory && !IsDefeat)
                    {
                        Vector3 toHole = pos - heroCenter;
                        toHole.y = 0f;
                        float holeDist = toHole.magnitude;
                        if (holeDist > 0.6f && holeDist < 11.5f)
                        {
                            float pullStrength = Mathf.Lerp(150f, 38f, holeDist / 11.5f);
                            heroMotor.ApplyExternalPush((toHole / holeDist) * (pullStrength * dt));
                        }
                    }

                    float hitRad = b.isExplosive ? (1.35f + b.radius * 0.55f) : (1.15f + b.radius * 0.50f);

                    // Check Boss Projectile vs Co-Op Raid Squadmates (reactive dodge-roll or real HP damage / DOWNED!)
                    if (IsCoopActive && coopBots != null)
                    {
                        bool hitSquadBot = false;
                        for (int cIdx = 0; cIdx < coopBots.Length; cIdx++)
                        {
                            CoopSquadBot bot = coopBots[cIdx];
                            if (bot == null || !bot.gameObject.activeInHierarchy || bot.IsDowned) continue;
                            Vector3 botCenter = bot.transform.position + Vector3.up * 1.0f;
                            float dBot = Vector3.Distance(pos, botCenter);
                            if (dBot <= 4.4f) bot.TryReactiveDodge(pos);
                            if (dBot <= hitRad && !bot.IsInvulnerable)
                            {
                                if (bot.ApplyRaidDamage(b.damage * 0.78f))
                                {
                                    SpawnFloatingPopup(botCenter + Vector3.up * 1.1f, $"{bot.callsign} DOWNED!", new Color(1f, 0.28f, 0.22f));
                                }
                                if (b.spawnHazardOnFloor != BossHazardKind.None)
                                {
                                    SpawnHazardFromImpact(b.spawnHazardOnFloor, new Vector3(pos.x, 0.02f, pos.z));
                                }
                                SpawnBlast(pos, b.isExplosive ? 4.0f : 2.3f, 0.24f, b.impactBlastMat);
                                b.go.SetActive(false);
                                hitSquadBot = true;
                                break;
                            }
                        }
                        if (hitSquadBot) continue;
                    }

                    if (heroMotor != null && Vector3.Distance(pos, heroCenter) <= hitRad)
                    {
                        if (!heroMotor.IsInvulnerable)
                        {
                            DamageHero(b.damage, b.attackSourceLabel);
                            if (b.slowDuration > 0f) heroMotor.ApplySlowEffect(b.slowDuration);
                            if (Mathf.Abs(b.knockbackForce) > 0.1f)
                            {
                                Vector3 pushDir = new Vector3(b.velocity.x, 0f, b.velocity.z);
                                pushDir = pushDir.sqrMagnitude > 0.01f ? pushDir.normalized : Vector3.back;
                                heroMotor.ApplyExternalPush(pushDir * b.knockbackForce);
                            }
                            if (b.spawnHazardOnFloor != BossHazardKind.None)
                            {
                                SpawnHazardFromImpact(b.spawnHazardOnFloor, new Vector3(pos.x, 0.02f, pos.z));
                            }
                            SpawnBlast(pos, b.isExplosive ? 4.4f : 2.5f, b.isExplosive ? 0.30f : 0.20f, b.impactBlastMat);
                            b.go.SetActive(false);
                            continue;
                        }
                    }

                    if (pos.y <= 0.28f)
                    {
                        Vector3 floorHit = new Vector3(pos.x, 0.12f, pos.z);
                        SpawnBlast(floorHit, b.isExplosive ? 4.6f : 2.2f, b.isExplosive ? 0.34f : 0.18f, b.impactBlastMat);
                        if (b.spawnHazardOnFloor != BossHazardKind.None)
                        {
                            SpawnHazardFromImpact(b.spawnHazardOnFloor, floorHit);
                        }
                        if (b.isExplosive && heroMotor != null && !heroMotor.IsInvulnerable &&
                            Vector3.Distance(floorHit, heroMotor.transform.position) <= 2.9f)
                        {
                            DamageHero(b.damage * 0.65f, b.attackSourceLabel);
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

        private void DamageBoss(float dmg, Vector3 hitPos, CoopSquadBot ownerBot, bool isCrit, string customTag = null, Color? customCol = null)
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
                if (ComboHits > _bestComboThisRun) _bestComboThisRun = ComboHits;
                _comboDecayTimer = 3.5f;
            }

            if (ActivePopups.Count < 24)
            {
                string lbl = !string.IsNullOrEmpty(customTag)
                    ? customTag
                    : (isCrit ? $"{Mathf.RoundToInt(dmg)}!" : Mathf.RoundToInt(dmg).ToString());
                Color col = customCol.HasValue
                    ? customCol.Value
                    : (ownerBot != null ? ownerBot.accentColor : (isCrit ? new Color(1f, 0.82f, 0.18f) : new Color(0.20f, 0.96f, 1f)));
                SpawnFloatingPopup(hitPos, lbl, col);
            }

            if (BossHp <= 0f)
            {
                IsVictory = true;
                _bossBurnTimer = 0f;
                _pendingEruptions.Clear();
                for (int i = 0; i < _hazards.Count; i++)
                    if (_hazards[i].go != null) _hazards[i].go.SetActive(false);

                // Evaluate Co-Op MVP & Teammate Revives and award progressive Lv.1-50 XP, Shards & Bounties!
                bool isMvp = true;
                int revives = 0;
                if (IsCoopActive && coopBots != null)
                {
                    for (int i = 0; i < coopBots.Length; i++)
                    {
                        if (coopBots[i] != null && coopBots[i].gameObject.activeInHierarchy)
                        {
                            if (coopBots[i].totalDamageDealt > PlayerDamageDealt) isMvp = false;
                            revives += coopBots[i].timesFastRevivedThisRun;
                        }
                    }
                }
                string vCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossVariantCode : "1A";
                string eCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossElementCode : "1A";
                float hpRatio = HeroMaxHp > 0f ? (HeroHp / HeroMaxHp) : 1f;
                HeroProgressionAndArmory.AwardBossVictory(
                    IsCoopActive,
                    RiftRunContext.IsChaosRandomized,
                    RiftRunContext.AscensionTier,
                    vCode,
                    eCode,
                    RunElapsedSeconds,
                    hpRatio,
                    isMvp,
                    revives);
                RefreshHeroMaxStatsOnLevelUp();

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

        private void DamageHero(float dmg, string damageSource = null)
        {
            if (IsDefeat || IsVictory) return;
            _shieldDelayTimer = ShieldRegenDelay;
            ScreenDamageFlash = 0.72f;
            if (!string.IsNullOrEmpty(damageSource))
            {
                LastDamageSourceDescription = damageSource;
            }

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
                HeroProgressionAndArmory.RecordBossDefeat();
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
