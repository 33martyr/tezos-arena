using UnityEngine;
using UnityEngine.SceneManagement;
using TezosArena.Core;
using TezosArena.Input;
using TezosArena.Player;

namespace TezosArena.RiftGate
{
    /// <summary>
    /// Modular controller for TEZOS ARENA's signature Rift Gate dimensional level-select portal.
    /// - Minecraft-style physical walk-inside portal immersion: walk directly INSIDE the glowing portal
    ///   curtain and stand inside for ~2.25s while swirling dimensional energy builds around you
    ///   (stepping back out smoothly cancels the warp!).
    /// - Once immersion reaches 100%, triggers a bespoke animated map loading transition per realm!
    /// </summary>
    public sealed class RiftGateController : MonoBehaviour
    {
        public RiftWorldCatalog catalog;
        public TezosInputMonitor inputMonitor;
        public HeroCharacterMotor heroMotor;

        [Header("Rift Gate Scene References")]
        public Transform portalCenter;
        public Renderer portalSurfaceRenderer;
        public Renderer portalBackSurfaceRenderer;
        public Renderer[] frameAccentRenderers;
        public Light portalLight;
        public ParticleSystem primaryParticles;
        public ParticleSystem sparkParticles;

        [Header("Presence & Minecraft-Style Dwell Tuning")]
        public float presenceRadius = 12.5f;
        public float interactRadius = 6.5f;
        public float portalDwellDuration = 2.25f;
        public float worldTransitionDuration = 0.65f;
        public bool isReturnToHubGate = false;
        public string hubSceneName = "TestArena";

        private static readonly int PropCoreColor = Shader.PropertyToID("_CoreColor");
        private static readonly int PropMidColor = Shader.PropertyToID("_MidColor");
        private static readonly int PropEdgeColor = Shader.PropertyToID("_EdgeColor");
        private static readonly int PropSparkColor = Shader.PropertyToID("_SparkColor");
        private static readonly int PropPatternStyle = Shader.PropertyToID("_PatternStyle");
        private static readonly int PropSwirlSpeed = Shader.PropertyToID("_SwirlSpeed");
        private static readonly int PropTurbulence = Shader.PropertyToID("_Turbulence");
        private static readonly int PropWaveScale = Shader.PropertyToID("_WaveScale");
        private static readonly int PropDistortion = Shader.PropertyToID("_DistortionStrength");
        private static readonly int PropProximity = Shader.PropertyToID("_ProximityIntensity");
        private static readonly int PropTransitionFlash = Shader.PropertyToID("_TransitionFlash");
        private static readonly int PropEnterCharge = Shader.PropertyToID("_EnterCharge");
        private static readonly int PropPreviewTex = Shader.PropertyToID("_PreviewTex");
        private static readonly int PropPreviewBlend = Shader.PropertyToID("_PreviewBlend");
        private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

        private MaterialPropertyBlock _portalMpb;
        private MaterialPropertyBlock _frameMpb;

        private int _currentIndex;
        private RiftWorldDefinition _fromWorld;
        private RiftWorldDefinition _targetWorld;
        private float _transitionTimer = 1f;
        private float _currentPatternStyle;

        private Color _blendedCore;
        private Color _blendedMid;
        private Color _blendedEdge;
        private Color _blendedSpark;
        private Color _blendedLight;
        private float _blendedLightIntensity = 6f;
        private float _blendedSwirl = 1.4f;
        private float _blendedTurbulence = 1.2f;
        private float _blendedWaveScale = 4.2f;
        private float _blendedDistortion = 0.28f;

        private float _spawnGraceTimer = 0.9f;
        private float _immersionTimer;
        private bool _isEntering;
        private float _enterTimer;
        private bool _sceneLoadAttempted;
        private string _pendingSceneToLoad = string.Empty;
        private float _statusNoticeTimer;

        public int CurrentWorldIndex => _currentIndex;
        public int WorldCount => catalog != null ? catalog.Count : 0;
        public RiftWorldDefinition CurrentWorld => _targetWorld;
        public float Proximity01 { get; private set; }
        public bool IsInPresenceRange => Proximity01 > 0.02f;
        public bool IsInInteractRange { get; private set; }
        public bool IsStandingInsidePortal { get; private set; }
        public float PortalImmersion01 => portalDwellDuration > 0.05f ? Mathf.Clamp01(_immersionTimer / portalDwellDuration) : 0f;
        public bool IsEnteringRift => _isEntering;
        public float WarpOverlayAlpha { get; private set; }
        public Color WarpOverlayColor { get; private set; }
        public Color WarpSecondaryColor { get; private set; }
        public RiftPatternStyle WarpLoadingStyle { get; private set; } = RiftPatternStyle.OceanVortex;
        public bool IsReturningToHubLoading => isReturnToHubGate;
        public float WarpAnimationTime => _enterTimer;
        public float WarpLoadingProgress01 => Mathf.Clamp01(_enterTimer / 1.55f);
        public string WarpHeadline { get; private set; } = string.Empty;
        public string WarpSubline { get; private set; } = string.Empty;
        public string StatusNotice { get; private set; } = string.Empty;
        public float StatusNoticeTimer => _statusNoticeTimer;
        public bool IsPaused { get; set; }

        private void Awake()
        {
            _portalMpb = new MaterialPropertyBlock();
            _frameMpb = new MaterialPropertyBlock();
            if (portalCenter == null) portalCenter = transform;

            if (catalog != null && catalog.Count > 0)
            {
                _currentIndex = 0;
                _targetWorld = catalog.GetWorld(0);
                _fromWorld = _targetWorld;
                _transitionTimer = 1f;
                SnapVisualsToWorld(_targetWorld);
            }
        }

        public void SelectNextWorld()
        {
            if (catalog == null || catalog.Count <= 1 || _isEntering) return;
            SelectWorld((_currentIndex + 1) % catalog.Count);
        }

        public void SelectPreviousWorld()
        {
            if (catalog == null || catalog.Count <= 1 || _isEntering) return;
            SelectWorld((_currentIndex - 1 + catalog.Count) % catalog.Count);
        }

        public void SelectWorld(int index)
        {
            if (catalog == null || catalog.Count == 0 || _isEntering) return;
            int wrapped = ((index % catalog.Count) + catalog.Count) % catalog.Count;
            if (wrapped == _currentIndex && _targetWorld != null) return;

            _fromWorld = _targetWorld ?? catalog.GetWorld(wrapped);
            _currentIndex = wrapped;
            _targetWorld = catalog.GetWorld(wrapped);
            _transitionTimer = 0f;
            _immersionTimer = 0f;

            ApplyParticleProfile(_targetWorld, emitSwitchBurst: true);
        }

        public void BeginEnterSelectedWorld()
        {
            if (_isEntering || _targetWorld == null) return;

            _isEntering = true;
            _enterTimer = 0f;
            _sceneLoadAttempted = false;

            if (isReturnToHubGate)
            {
                RiftRunContext.Clear();
                _pendingSceneToLoad = hubSceneName;
                WarpLoadingStyle = RiftPatternStyle.OceanVortex;
                WarpOverlayColor = new Color(0.10f, 0.76f, 0.96f);
                WarpSecondaryColor = new Color(1.00f, 0.80f, 0.28f);
                WarpHeadline = "RETURNING TO SANCTUARY CITADEL";
                WarpSubline = "Central Rift Plaza & Elemental Armory";
            }
            else if (_targetWorld.isRandomizedChaosMode)
            {
                ConfigureChaosRollAndScene();
            }
            else
            {
                RiftRunContext.ConfigureStandardRun(_targetWorld);
                _pendingSceneToLoad = _targetWorld.targetSceneName;
                WarpLoadingStyle = _targetWorld.patternStyle;
                WarpOverlayColor = _targetWorld.edgeColor;
                WarpSecondaryColor = _targetWorld.sparkColor;
                WarpHeadline = _targetWorld.displayName;
                WarpSubline = $"[{RiftRunContext.ActiveBossVariantCode}] {RiftRunContext.BossDisplayName} — {RiftRunContext.BossSubtitle}";
            }

            if (heroMotor != null) heroMotor.IsPaused = true;
            if (primaryParticles != null) primaryParticles.Emit(28);
            if (sparkParticles != null) sparkParticles.Emit(36);
        }

        private void ConfigureChaosRollAndScene()
        {
            var realWorlds = new System.Collections.Generic.List<RiftWorldDefinition>();
            var playableMaps = new System.Collections.Generic.List<RiftWorldDefinition>();

            if (catalog != null && catalog.worlds != null)
            {
                for (int i = 0; i < catalog.worlds.Count; i++)
                {
                    RiftWorldDefinition w = catalog.worlds[i];
                    if (w == null || w.isRandomizedChaosMode) continue;
                    realWorlds.Add(w);
                    if (!string.IsNullOrEmpty(w.targetSceneName) &&
                        Application.CanStreamedLevelBeLoaded(w.targetSceneName))
                    {
                        playableMaps.Add(w);
                    }
                }
            }

            RiftWorldDefinition chosenMap = playableMaps.Count > 0
                ? playableMaps[Random.Range(0, playableMaps.Count)]
                : (realWorlds.Count > 0 ? realWorlds[0] : _targetWorld);

            RiftWorldDefinition chosenPalette = realWorlds.Count > 0
                ? realWorlds[Random.Range(0, realWorlds.Count)]
                : _targetWorld;

            RiftWorldDefinition chosenBoss = realWorlds.Count > 0
                ? realWorlds[Random.Range(0, realWorlds.Count)]
                : _targetWorld;

            RiftRunContext.ConfigureChaosRun(chosenMap, chosenPalette, chosenBoss);
            _pendingSceneToLoad = chosenMap != null ? chosenMap.targetSceneName : "PiratesCove";
            WarpLoadingStyle = RiftPatternStyle.ChaosPrismatic;
            WarpOverlayColor = RiftRunContext.PrimaryEnergyColor;
            WarpSecondaryColor = RiftRunContext.SecondaryAccentColor;
            WarpHeadline = $"CHAOS RIFT — {RiftRunContext.ThemeSourceName}";
            WarpSubline = $"[{RiftRunContext.ActiveBossVariantCode}] {RiftRunContext.BossDisplayName}  |  {RiftRunContext.BossSubtitle}";
        }

        private void SnapVisualsToWorld(RiftWorldDefinition w)
        {
            if (w == null) return;
            _blendedCore = w.coreColor;
            _blendedMid = w.midColor;
            _blendedEdge = w.edgeColor;
            _blendedSpark = w.sparkColor;
            _blendedLight = w.lightColor;
            _blendedLightIntensity = w.lightIntensity;
            _blendedSwirl = w.swirlSpeed;
            _blendedTurbulence = w.turbulence;
            _blendedWaveScale = w.waveScale;
            _blendedDistortion = w.distortionStrength;
            _currentPatternStyle = (float)w.patternStyle;

            ApplyParticleProfile(w, emitSwitchBurst: false);
            PushVisualsToRenderers(transitionFlash: 0f, enterCharge: 0f);
        }

        private void Update()
        {
            if (_targetWorld == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_spawnGraceTimer > 0f) _spawnGraceTimer = Mathf.Max(0f, _spawnGraceTimer - dt);
            if (_statusNoticeTimer > 0f) _statusNoticeTimer = Mathf.Max(0f, _statusNoticeTimer - Time.unscaledDeltaTime);

            UpdateProximityAndImmersion(dt);

            if (!IsPaused && !_isEntering && inputMonitor != null)
            {
                HandleWorldSelectInputs(inputMonitor.Current);
            }

            float transitionFlash = UpdateWorldTransition(dt);
            float enterCharge = Mathf.Max(PortalImmersion01 * 0.85f, UpdateEnterSequence(dt));

            PushVisualsToRenderers(transitionFlash, enterCharge);
        }

        private void UpdateProximityAndImmersion(float dt)
        {
            if (heroMotor == null || portalCenter == null)
            {
                Proximity01 = 0f;
                IsInInteractRange = false;
                IsStandingInsidePortal = false;
                _immersionTimer = 0f;
                return;
            }

            Vector3 a = heroMotor.transform.position;
            Vector3 b = portalCenter.position;
            float flatDist = Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

            float targetProx = Mathf.Clamp01(1f - Mathf.InverseLerp(2.2f, presenceRadius, flatDist));
            Proximity01 = Mathf.Lerp(Proximity01, targetProx, 1f - Mathf.Exp(-7f * dt));
            IsInInteractRange = flatDist <= interactRadius;

            // Minecraft-style physical portal threshold box check: stand directly INSIDE the glowing portal curtain!
            Vector3 localHero = portalCenter.InverseTransformPoint(a);
            float halfWidth = isReturnToHubGate ? 3.15f : 3.55f;
            IsStandingInsidePortal = _spawnGraceTimer <= 0f &&
                                     Mathf.Abs(localHero.x) <= halfWidth &&
                                     Mathf.Abs(localHero.z) <= 1.70f &&
                                     localHero.y >= -0.65f && localHero.y <= 4.75f;

            if (!_isEntering && !IsPaused)
            {
                if (IsStandingInsidePortal)
                {
                    _immersionTimer += dt;
                    if (_immersionTimer >= portalDwellDuration)
                    {
                        _immersionTimer = portalDwellDuration;
                        BeginEnterSelectedWorld();
                    }
                }
                else if (_immersionTimer > 0f)
                {
                    // Stepping back out of the portal smoothly cancels the dimensional shimmer!
                    _immersionTimer = Mathf.Max(0f, _immersionTimer - dt * 2.4f);
                }
            }

            float immersionBoost = 1f + PortalImmersion01 * 1.85f;
            if (primaryParticles != null)
            {
                var em = primaryParticles.emission;
                em.rateOverTime = _targetWorld.primaryEmissionRate * (0.75f + Proximity01 * 0.9f) * immersionBoost;
            }
            if (sparkParticles != null)
            {
                var em = sparkParticles.emission;
                em.rateOverTime = _targetWorld.sparkEmissionRate * (0.7f + Proximity01 * 1.1f) * immersionBoost;
            }
        }

        private void HandleWorldSelectInputs(InputSnapshot input)
        {
            if (isReturnToHubGate) return;

            if (input.RiftDirectSlot >= 0 && input.RiftDirectSlot < WorldCount)
            {
                SelectWorld(input.RiftDirectSlot);
            }
            else if (input.RiftNextPressed)
            {
                SelectNextWorld();
            }
            else if (input.RiftPrevPressed)
            {
                SelectPreviousWorld();
            }
        }

        private float UpdateWorldTransition(float dt)
        {
            if (_transitionTimer >= 1f || _fromWorld == null)
            {
                return 0f;
            }

            _transitionTimer = Mathf.Clamp01(_transitionTimer + dt / Mathf.Max(0.1f, worldTransitionDuration));
            float ease = _transitionTimer * _transitionTimer * (3f - 2f * _transitionTimer);

            _blendedCore = Color.Lerp(_fromWorld.coreColor, _targetWorld.coreColor, ease);
            _blendedMid = Color.Lerp(_fromWorld.midColor, _targetWorld.midColor, ease);
            _blendedEdge = Color.Lerp(_fromWorld.edgeColor, _targetWorld.edgeColor, ease);
            _blendedSpark = Color.Lerp(_fromWorld.sparkColor, _targetWorld.sparkColor, ease);
            _blendedLight = Color.Lerp(_fromWorld.lightColor, _targetWorld.lightColor, ease);
            _blendedLightIntensity = Mathf.Lerp(_fromWorld.lightIntensity, _targetWorld.lightIntensity, ease);
            _blendedSwirl = Mathf.Lerp(_fromWorld.swirlSpeed, _targetWorld.swirlSpeed, ease);
            _blendedTurbulence = Mathf.Lerp(_fromWorld.turbulence, _targetWorld.turbulence, ease);
            _blendedWaveScale = Mathf.Lerp(_fromWorld.waveScale, _targetWorld.waveScale, ease);
            _blendedDistortion = Mathf.Lerp(_fromWorld.distortionStrength, _targetWorld.distortionStrength, ease);

            if (_transitionTimer >= 0.45f)
            {
                _currentPatternStyle = (float)_targetWorld.patternStyle;
            }

            return Mathf.Sin(_transitionTimer * Mathf.PI);
        }

        private float UpdateEnterSequence(float dt)
        {
            if (!_isEntering)
            {
                WarpOverlayAlpha = Mathf.MoveTowards(WarpOverlayAlpha, 0f, dt * 3.5f);
                return 0f;
            }

            _enterTimer += dt;

            // Fade into full-screen Realm Map Loading Animation (0.0s -> 0.35s) and hold while map animates (0.35s -> 1.60s)!
            WarpOverlayAlpha = Mathf.Clamp01(_enterTimer / 0.32f);

            if (_enterTimer >= 1.55f && !_sceneLoadAttempted)
            {
                _sceneLoadAttempted = true;
                if (!string.IsNullOrEmpty(_pendingSceneToLoad) &&
                    Application.CanStreamedLevelBeLoaded(_pendingSceneToLoad))
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    SceneManager.LoadSceneAsync(_pendingSceneToLoad);
                    return 1f;
                }

                if (heroMotor != null && portalCenter != null)
                {
                    CharacterController cc = heroMotor.GetComponent<CharacterController>();
                    if (cc != null) cc.enabled = false;
                    heroMotor.transform.position = new Vector3(portalCenter.position.x, 0.2f, portalCenter.position.z - 4.8f);
                    heroMotor.transform.rotation = Quaternion.identity;
                    if (cc != null) cc.enabled = true;
                }

                _immersionTimer = 0f;
                _isEntering = false;
                WarpOverlayAlpha = 0f;
                if (heroMotor != null) heroMotor.IsPaused = false;
            }

            return 1f;
        }

        private void ApplyParticleProfile(RiftWorldDefinition w, bool emitSwitchBurst)
        {
            if (w == null) return;

            if (primaryParticles != null)
            {
                var main = primaryParticles.main;
                main.startColor = new ParticleSystem.MinMaxGradient(w.primaryParticleColor, w.edgeColor);
                main.startSpeed = new ParticleSystem.MinMaxCurve(w.primarySpeed * 0.6f, w.primarySpeed * 1.4f);
                main.gravityModifier = w.primaryGravity;
                main.startSize = new ParticleSystem.MinMaxCurve(w.primarySize * 0.6f, w.primarySize * 1.4f);
                if (emitSwitchBurst) primaryParticles.Emit(18);
            }

            if (sparkParticles != null)
            {
                var main = sparkParticles.main;
                main.startColor = new ParticleSystem.MinMaxGradient(w.sparkParticleColor, Color.white);
                main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.2f);
                main.gravityModifier = w.patternStyle == RiftPatternStyle.FrozenCrystals ? 0.12f : -0.18f;
                if (emitSwitchBurst) sparkParticles.Emit(24);
            }
        }

        private void ApplyPortalBlockToSurface(Renderer surfRend, float transitionFlash, float enterCharge)
        {
            if (surfRend == null) return;
            surfRend.GetPropertyBlock(_portalMpb);
            _portalMpb.SetColor(PropCoreColor, _blendedCore);
            _portalMpb.SetColor(PropMidColor, _blendedMid);
            _portalMpb.SetColor(PropEdgeColor, _blendedEdge);
            _portalMpb.SetColor(PropSparkColor, _blendedSpark);
            _portalMpb.SetFloat(PropPatternStyle, _currentPatternStyle);
            _portalMpb.SetFloat(PropSwirlSpeed, _blendedSwirl * (1f + enterCharge * 1.4f));
            _portalMpb.SetFloat(PropTurbulence, _blendedTurbulence * (1f + enterCharge * 0.9f));
            _portalMpb.SetFloat(PropWaveScale, _blendedWaveScale);
            _portalMpb.SetFloat(PropDistortion, _blendedDistortion * (1f + enterCharge * 1.2f));
            _portalMpb.SetFloat(PropProximity, Proximity01);
            _portalMpb.SetFloat(PropTransitionFlash, transitionFlash);
            _portalMpb.SetFloat(PropEnterCharge, enterCharge);
            if (_targetWorld.optionalPreviewTexture != null)
            {
                _portalMpb.SetTexture(PropPreviewTex, _targetWorld.optionalPreviewTexture);
                _portalMpb.SetFloat(PropPreviewBlend, _targetWorld.previewBlend);
            }
            else
            {
                _portalMpb.SetFloat(PropPreviewBlend, 0f);
            }
            surfRend.SetPropertyBlock(_portalMpb);
        }

        private void PushVisualsToRenderers(float transitionFlash, float enterCharge)
        {
            float pulse = 0.92f + 0.08f * Mathf.Sin(Time.time * (3.2f + Proximity01 * 3.5f + enterCharge * 6f));

            ApplyPortalBlockToSurface(portalSurfaceRenderer, transitionFlash, enterCharge);
            ApplyPortalBlockToSurface(portalBackSurfaceRenderer, transitionFlash, enterCharge);

            if (frameAccentRenderers != null)
            {
                float glowBoost = (1.15f + Proximity01 * 0.95f + transitionFlash * 1.4f + enterCharge * 2.4f) * pulse;
                Color emission = _blendedEdge * glowBoost;
                for (int i = 0; i < frameAccentRenderers.Length; i++)
                {
                    Renderer r = frameAccentRenderers[i];
                    if (r == null) continue;
                    r.GetPropertyBlock(_frameMpb);
                    _frameMpb.SetColor(PropBaseColor, _blendedEdge);
                    _frameMpb.SetColor(PropEmissionColor, emission);
                    r.SetPropertyBlock(_frameMpb);
                }
            }

            if (portalLight != null)
            {
                portalLight.color = _blendedLight;
                portalLight.intensity = _blendedLightIntensity * (0.85f + Proximity01 * 0.65f + transitionFlash * 0.8f + enterCharge * 1.9f) * pulse;
            }
        }
    }
}
