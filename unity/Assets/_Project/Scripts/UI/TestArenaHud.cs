using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TezosArena.Camera;
using TezosArena.Core;
using TezosArena.Input;
using TezosArena.Player;
using TezosArena.RiftGate;

namespace TezosArena.UI
{
    /// <summary>
    /// Premium TEZOS ARENA Gameplay, Lv.1-50 RPG Progression, Replayability & Elemental Armory HUD:
    /// - Skill-based Manual Crosshair Aiming (no Boss Lock-On; slight controller-only friction, 0% on WASD/Mouse)
    /// - Minecraft-style Walk-Inside Portal Immersion Swirl + Bespoke Animated Map Loading Transitions per Realm
    /// - Hero Level 1..50 Grindable XP Bar, Prestige Raider Titles, Win-Streak Multiplier & 3 Rotating Raid Bounties
    /// - Ascension Threat Tiers (Tier I..V) & Hardcore 14-Boss Chaos Rift (Implemented + Unreleased Raid Bosses!)
    /// - Balanced 8-Weapon Elemental Counter Shop [B] with Mk-I..Mk-V Shard Upgrade Forge & Boss Mastery Grades (S/A/B/C)
    /// </summary>
    public sealed class TestArenaHud : MonoBehaviour
    {
        public PerformanceMonitor perfMonitor;
        public TezosInputMonitor inputMonitor;
        public HeroCharacterMotor heroMotor;
        public HeroProceduralAnimator heroAnimator;
        public ThirdPersonCameraRig cameraRig;
        public RiftGateController riftGate;
        public SiegeCombatController combat;
        public Transform armoryKioskTransform;
        public Transform combatRangeTransform;
        public Transform squadBriefingTransform;
        public bool isBossArenaScene = false;
        public string sceneBannerTitle = "SANCTUARY SKY-CITADEL";

        private GameSettings _settings;
        private bool _isPaused;
        private bool _isShopOpen;
        private int _shopTabIndex; // 0 = Elemental Weapons & Mk Upgrades, 1 = Raid Bounties & Boss Mastery
        private Vector2 _shopScrollPos;
        private bool _wasPointerLocked;
        private float _pointerLockHeldTime;
        private float _suppressLockClickTimer;

        private Texture2D _panelBg;
        private Texture2D _modalBg;
        private Texture2D _cardBg;
        private Texture2D _btnBg;
        private Texture2D _btnActiveBg;
        private Texture2D _cyanTex;
        private Texture2D _amberTex;
        private Texture2D _purpleTex;
        private Texture2D _greenTex;
        private Texture2D _redTex;
        private Texture2D _barBgTex;
        private Texture2D _whiteTex;

        private GUIStyle _panelStyle;
        private GUIStyle _modalStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallMutedStyle;
        private GUIStyle _okStyle;
        private GUIStyle _warnStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _activeButtonStyle;
        private GUIStyle _centerBannerStyle;
        private GUIStyle _popupStyle;

        private void Awake()
        {
            HeroProgressionAndArmory.EnsureLoaded();
            _settings = GameSettings.Load();
            if (cameraRig != null) cameraRig.Initialize(_settings);
        }

        private void OnEnable()
        {
            if (inputMonitor != null) inputMonitor.OnBrowserFocusChanged += HandleFocusChanged;
        }

        private void OnDisable()
        {
            if (inputMonitor != null) inputMonitor.OnBrowserFocusChanged -= HandleFocusChanged;
        }

        private void HandleFocusChanged(bool hasFocus)
        {
            if (!hasFocus && !_isPaused && !_isShopOpen && inputMonitor != null && inputMonitor.HasUserInteracted)
                SetPaused(true);
        }

        private void SyncFreezeState()
        {
            bool freeze = _isPaused || _isShopOpen;
            if (heroMotor != null) heroMotor.IsPaused = freeze;
            if (cameraRig != null) cameraRig.IsPaused = freeze;
            if (riftGate != null) riftGate.IsPaused = freeze;
            if (combat != null) combat.IsPaused = freeze;

            if (freeze)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _pointerLockHeldTime = 0f;
            }
            else
            {
                _suppressLockClickTimer = 0.20f;
            }
        }

        private void SetPaused(bool paused)
        {
            _isPaused = paused;
            if (paused) _isShopOpen = false;
            SyncFreezeState();
        }

        public void SetShopOpen(bool open)
        {
            _isShopOpen = open;
            if (open) _isPaused = false;
            SyncFreezeState();
        }

        private bool IsNearArmoryKiosk =>
            armoryKioskTransform != null &&
            heroMotor != null &&
            Vector3.Distance(heroMotor.transform.position, armoryKioskTransform.position) <= 6.8f;

        private void DrawLobbyDistrictWaypoints()
        {
            UnityEngine.Camera cam = cameraRig != null && cameraRig.targetCamera != null
                ? cameraRig.targetCamera
                : (combat != null ? combat.mainCamera : UnityEngine.Camera.main);
            if (cam == null || heroMotor == null) return;

            if (riftGate != null && riftGate.portalCenter != null && !riftGate.IsStandingInsidePortal)
            {
                Color gateCol = riftGate.CurrentWorld != null ? riftGate.CurrentWorld.edgeColor : new Color(0.18f, 0.94f, 1.00f);
                DrawWorldWaypointBadge(cam, riftGate.portalCenter.position + Vector3.up * 6.85f, "RIFT GATE ALTAR", "Walk Inside Portal to Deploy", gateCol);
            }
            if (armoryKioskTransform != null)
            {
                DrawWorldWaypointBadge(cam, armoryKioskTransform.position + Vector3.up * 5.05f, "ELEMENTAL ARMORY [B]", "Weapons & Shard Upgrade Forge", new Color(1.00f, 0.74f, 0.18f));
            }
            if (combatRangeTransform != null)
            {
                DrawWorldWaypointBadge(cam, combatRangeTransform.position + Vector3.up * 5.55f, "LIVE-FIRE COMBAT RANGE", "3D Holo-Boss & Barrel Targets", new Color(0.20f, 0.96f, 0.62f));
            }
            if (squadBriefingTransform != null)
            {
                DrawWorldWaypointBadge(cam, squadBriefingTransform.position + Vector3.up * 3.85f, "CO-OP SQUAD BRIEFING", "Rangers VEX & KORA On Standby", new Color(0.76f, 0.42f, 1.00f));
            }
        }

        private void DrawWorldWaypointBadge(UnityEngine.Camera cam, Vector3 worldAnchor, string title, string subtitle, Color accent)
        {
            float dist = Vector3.Distance(heroMotor.transform.position, worldAnchor);
            if (dist < 4.2f || dist > 66f) return;

            Vector3 sp = cam.WorldToScreenPoint(worldAnchor);
            if (sp.z <= 2.0f) return;

            float sx = sp.x;
            float sy = Screen.height - sp.y;

            // Keep 3D badges cleanly clear of corner HUD panels so the viewport stays crisp
            if (sx < 490f && sy < 215f) return;
            if (sx > Screen.width - 430f && sy < 405f) return;
            if (sx < 490f && sy > Screen.height - 185f) return;
            if (sx < 95f || sx > Screen.width - 95f || sy < 30f || sy > Screen.height - 75f) return;

            float fade = Mathf.Clamp01(Mathf.InverseLerp(66f, 46f, dist));
            float bw = 204f;
            float bh = 40f;
            Rect r = new Rect(sx - bw * 0.5f, sy - bh * 0.5f, bw, bh);

            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.88f * fade);
            GUI.Box(r, GUIContent.none, _cardStyle);

            GUI.color = new Color(accent.r, accent.g, accent.b, 0.96f * fade);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3f), _whiteTex);

            GUIStyle tStyle = new GUIStyle(_labelStyle)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter,
                wordWrap = false
            };
            tStyle.normal.textColor = Color.Lerp(accent, Color.white, 0.35f);

            GUIStyle sStyle = new GUIStyle(_smallMutedStyle)
            {
                fontSize = 10,
                alignment = TextAnchor.LowerCenter,
                wordWrap = false
            };

            GUI.color = new Color(1f, 1f, 1f, 0.96f * fade);
            GUI.Label(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 17f), $"{title}  ({Mathf.RoundToInt(dist)}m)", tStyle);
            GUI.Label(new Rect(r.x + 4f, r.y + 20f, r.width - 8f, 16f), subtitle, sStyle);
            GUI.color = prev;
        }

        private void Update()
        {
            if (inputMonitor == null) return;
            if (_suppressLockClickTimer > 0f) _suppressLockClickTimer = Mathf.Max(0f, _suppressLockClickTimer - Time.unscaledDeltaTime);

            if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
            {
                inputMonitor.NotifyPointerUnlockInteraction();
                SetShopOpen(!_isShopOpen);
                return;
            }

            InputSnapshot snap = inputMonitor.Current;
            if (snap.PausePressed && inputMonitor.HasUserInteracted)
            {
                if (_isShopOpen) SetShopOpen(false);
                else SetPaused(!_isPaused);
                return;
            }

            if (combat != null && (combat.IsVictory || combat.IsDefeat) && !_isShopOpen)
            {
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                return;
            }

            bool isLockedNow = Cursor.lockState == CursorLockMode.Locked;
            if (isLockedNow)
            {
                _pointerLockHeldTime += Time.unscaledDeltaTime;
            }
            else
            {
                if (_wasPointerLocked && _pointerLockHeldTime > 0.25f && !_isPaused && !_isShopOpen &&
                    inputMonitor.ActiveGlyphSet == InputGlyphSet.KeyboardMouse)
                {
                    SetPaused(true);
                }
                _pointerLockHeldTime = 0f;
            }
            _wasPointerLocked = isLockedNow;

            if (!_isPaused && !_isShopOpen && inputMonitor.ActiveGlyphSet != InputGlyphSet.KeyboardMouse && Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (!_isPaused && !_isShopOpen && _suppressLockClickTimer <= 0f && Application.isFocused &&
                (riftGate == null || !riftGate.IsEnteringRift) &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mPos = Mouse.current.position.ReadValue();
                float guiY = Screen.height - mPos.y;
                bool clickingTopLeftBtn = mPos.x < 475f && guiY < 195f;
                bool clickingRiftCard = riftGate != null && mPos.x > Screen.width - 415f && guiY < 395f;
                if (!clickingTopLeftBtn && !clickingRiftCard)
                {
                    inputMonitor.NotifyPointerUnlockInteraction();
                    if (inputMonitor.ActiveGlyphSet == InputGlyphSet.KeyboardMouse)
                    {
                        Cursor.lockState = CursorLockMode.Locked;
                        Cursor.visible = false;
                    }
                }
            }
        }

        private void EnsureStyles()
        {
            if (_panelStyle != null) return;

            _panelBg = MakeTex(new Color(0.04f, 0.06f, 0.13f, 0.88f));
            _modalBg = MakeTex(new Color(0.05f, 0.08f, 0.16f, 0.97f));
            _cardBg = MakeTex(new Color(0.08f, 0.12f, 0.22f, 0.94f));
            _btnBg = MakeTex(new Color(0.11f, 0.16f, 0.28f, 0.95f));
            _btnActiveBg = MakeTex(new Color(0.08f, 0.36f, 0.48f, 0.98f));
            _cyanTex = MakeTex(new Color(0.12f, 0.90f, 0.98f, 1f));
            _amberTex = MakeTex(new Color(1.00f, 0.72f, 0.14f, 1f));
            _purpleTex = MakeTex(new Color(0.68f, 0.32f, 0.98f, 1f));
            _greenTex = MakeTex(new Color(0.18f, 0.92f, 0.50f, 1f));
            _redTex = MakeTex(new Color(0.95f, 0.22f, 0.20f, 1f));
            _barBgTex = MakeTex(new Color(0.12f, 0.16f, 0.26f, 0.95f));
            _whiteTex = MakeTex(Color.white);

            _panelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            _panelStyle.normal.background = _panelBg;

            _modalStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(20, 20, 16, 16) };
            _modalStyle.normal.background = _modalBg;

            _cardStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(10, 10, 8, 8), margin = new RectOffset(0, 0, 4, 4) };
            _cardStyle.normal.background = _cardBg;

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _titleStyle.normal.textColor = new Color(0.16f, 0.92f, 1.00f);

            _headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _headerStyle.normal.textColor = new Color(0.16f, 0.92f, 1.00f);

            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _labelStyle.normal.textColor = new Color(0.94f, 0.97f, 1f);

            _smallMutedStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _smallMutedStyle.normal.textColor = new Color(0.68f, 0.76f, 0.88f);

            _okStyle = new GUIStyle(_labelStyle) { fontStyle = FontStyle.Bold };
            _okStyle.normal.textColor = new Color(0.20f, 0.94f, 0.52f);

            _warnStyle = new GUIStyle(_labelStyle) { fontStyle = FontStyle.Bold };
            _warnStyle.normal.textColor = new Color(1.00f, 0.74f, 0.18f);

            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fontStyle = FontStyle.Bold, padding = new RectOffset(8, 8, 6, 6) };
            _buttonStyle.normal.background = _btnBg;
            _buttonStyle.hover.background = _btnActiveBg;
            _buttonStyle.normal.textColor = new Color(0.92f, 0.96f, 1f);
            _buttonStyle.hover.textColor = Color.white;

            _activeButtonStyle = new GUIStyle(_buttonStyle);
            _activeButtonStyle.normal.background = _btnActiveBg;
            _activeButtonStyle.normal.textColor = new Color(0.24f, 0.98f, 1.00f);

            _centerBannerStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 15,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                padding = new RectOffset(18, 18, 12, 12)
            };
            _centerBannerStyle.normal.background = _modalBg;
            _centerBannerStyle.normal.textColor = Color.white;

            _popupStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        }

        private static Texture2D MakeTex(Color c)
        {
            Texture2D t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private void OnDestroy()
        {
            if (_panelBg != null) Destroy(_panelBg);
            if (_modalBg != null) Destroy(_modalBg);
            if (_cardBg != null) Destroy(_cardBg);
            if (_btnBg != null) Destroy(_btnBg);
            if (_btnActiveBg != null) Destroy(_btnActiveBg);
            if (_cyanTex != null) Destroy(_cyanTex);
            if (_amberTex != null) Destroy(_amberTex);
            if (_purpleTex != null) Destroy(_purpleTex);
            if (_greenTex != null) Destroy(_greenTex);
            if (_redTex != null) Destroy(_redTex);
            if (_barBgTex != null) Destroy(_barBgTex);
            if (_whiteTex != null) Destroy(_whiteTex);
        }

        private void OnGUI()
        {
            EnsureStyles();

            if (combat != null && combat.ScreenDamageFlash > 0.02f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.95f, 0.12f, 0.12f, combat.ScreenDamageFlash * 0.28f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _whiteTex);
                GUI.color = prev;
            }

            // Minecraft-style swirling dimensional vortex shimmer while standing inside the portal!
            DrawMinecraftPortalSwirlOverlay();

            if (!isBossArenaScene && !_isPaused && !_isShopOpen && (riftGate == null || !riftGate.IsEnteringRift))
            {
                DrawLobbyDistrictWaypoints();
            }

            DrawTopLeftStatus();
            if (isBossArenaScene && combat != null && combat.IsCoopActive)
            {
                DrawCoopSquadPanel();
            }
            DrawBottomLeftCombatAndControls();
            if (isBossArenaScene) DrawBossArenaBanner();
            DrawRiftGateSelectorPanel();

            if (!_isPaused && !_isShopOpen)
            {
                DrawAimCrosshair();
                DrawDamagePopups();
            }

            if (_settings != null && _settings.showDiagnostics) DrawDiagnosticsDrawer();

            if (HeroProgressionAndArmory.LevelUpBannerTimer > 0f && !string.IsNullOrEmpty(HeroProgressionAndArmory.LevelUpBannerText))
            {
                float lw = Mathf.Min(600f, Screen.width - 40f);
                GUIStyle lvlBanner = new GUIStyle(_centerBannerStyle);
                lvlBanner.normal.textColor = new Color(1.0f, 0.82f, 0.20f);
                GUI.Box(new Rect((Screen.width - lw) * 0.5f, 142f, lw, 46f), HeroProgressionAndArmory.LevelUpBannerText, lvlBanner);
            }

            if (riftGate != null && riftGate.StatusNoticeTimer > 0f && !string.IsNullOrEmpty(riftGate.StatusNotice))
            {
                float tw = Mathf.Min(680f, Screen.width - 40f);
                GUI.Box(new Rect((Screen.width - tw) * 0.5f, Screen.height - 86f, tw, 50f), riftGate.StatusNotice, _centerBannerStyle);
            }
            else if (!_isShopOpen && !_isPaused && IsNearArmoryKiosk)
            {
                float tw = Mathf.Min(650f, Screen.width - 40f);
                GUI.Box(
                    new Rect((Screen.width - tw) * 0.5f, Screen.height - 86f, tw, 48f),
                    "ELEMENTAL ARMORY & BOUNTIES — PRESS [B] FOR WEAPONS, UPGRADES & RAID CONTRACTS",
                    _centerBannerStyle);
            }
            else if (inputMonitor != null && inputMonitor.ToastTimer > 0f && !string.IsNullOrEmpty(inputMonitor.LastToastMessage))
            {
                float tw = Mathf.Min(480f, Screen.width - 40f);
                GUI.Box(new Rect((Screen.width - tw) * 0.5f, Screen.height - 80f, tw, 44f), inputMonitor.LastToastMessage, _centerBannerStyle);
            }

            if (_isShopOpen)
            {
                DrawWeaponShopAndBountiesModal();
            }
            else if (combat != null && (combat.IsVictory || combat.IsDefeat))
            {
                DrawVictoryDefeatModal();
            }
            else if (_isPaused)
            {
                DrawPauseSettingsModal();
            }
            else if (inputMonitor != null && !inputMonitor.HasUserInteracted)
            {
                float bw = Mathf.Min(610f, Screen.width - 40f);
                GUI.Box(
                    new Rect((Screen.width - bw) * 0.5f, Screen.height - 230f, bw, 58f),
                    "CLICK THE ARENA OR PRESS ANY CONTROLLER BUTTON TO PLAY",
                    _centerBannerStyle);
            }

            // Full-screen Bespoke Map Loading Animation per Realm!
            DrawRiftWarpOverlay();
        }

        private void DrawTopLeftStatus()
        {
            GUILayout.BeginArea(new Rect(14f, 14f, 462f, 182f), _panelStyle);
            GUILayout.BeginHorizontal();
            string headerLabel = isBossArenaScene && RiftRunContext.HasActiveRun ? RiftRunContext.ArenaDisplayName : sceneBannerTitle;
            GUILayout.Label(headerLabel, _titleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(_isShopOpen ? "Close [B]" : "Shop [B]", _isShopOpen ? _activeButtonStyle : _buttonStyle, GUILayout.Width(82f)))
            {
                if (inputMonitor != null) inputMonitor.NotifyPointerUnlockInteraction();
                SetShopOpen(!_isShopOpen);
            }
            GUILayout.Space(4f);
            if (GUILayout.Button(_isPaused ? "Resume" : "Settings", _buttonStyle, GUILayout.Width(76f)))
                SetPaused(!_isPaused);
            GUILayout.EndHorizontal();

            // Hero Level 1..50 Grindable XP Bar, Prestige Title, Win Streak & Rift Shards!
            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            int lvl = HeroProgressionAndArmory.HeroLevel;
            GUILayout.Label($"LVL {lvl}/{HeroProgressionAndArmory.MaxHeroLevel}", _warnStyle, GUILayout.Width(76f));
            string xpLabel = lvl >= HeroProgressionAndArmory.MaxHeroLevel
                ? "MAX LEVEL"
                : $"XP {HeroProgressionAndArmory.CurrentXp}/{HeroProgressionAndArmory.XpToNextLevel}";
            GUILayout.Label(xpLabel, _labelStyle, GUILayout.Width(114f));
            Rect xpBar = GUILayoutUtility.GetRect(108f, 11f);
            GUI.DrawTexture(xpBar, _barBgTex);
            GUI.DrawTexture(new Rect(xpBar.x, xpBar.y, xpBar.width * HeroProgressionAndArmory.XpProgress01, xpBar.height), _amberTex);
            GUILayout.Space(8f);
            GUILayout.Label($"SHARDS: {HeroProgressionAndArmory.RiftShards}", _okStyle);
            GUILayout.EndHorizontal();

            int streak = HeroProgressionAndArmory.WinStreak;
            string streakTxt = streak > 0 ? $"  |  STREAK x{streak} (+{Mathf.Min(50, streak * 10)}% XP)" : "";
            GUILayout.Label($"Title: {HeroProgressionAndArmory.HeroPrestigeTitle}  |  Clears: {HeroProgressionAndArmory.TotalBossClears}{streakTxt}", _smallMutedStyle);

            if (perfMonitor != null)
            {
                GUIStyle fs = perfMonitor.CurrentFps >= 55f ? _okStyle : _warnStyle;
                GUILayout.Label($"FPS: {perfMonitor.CurrentFps:F1} ({perfMonitor.AverageFrameMs:F1} ms)  |  State: {(heroAnimator != null ? heroAnimator.CurrentState.ToString() : "-")}", fs);
            }
            GUILayout.Label($"Camera: {(cameraRig != null ? cameraRig.ActiveModeSummary : "-")}  |  Input: {(inputMonitor != null ? inputMonitor.ActiveSourceLabel : "-")}", _smallMutedStyle);
            GUILayout.EndArea();
        }

        private void DrawCoopSquadPanel()
        {
            float w = 356f;
            float h = 158f;
            float y = Mathf.Max(140f, Screen.height - h - 56f);
            GUILayout.BeginArea(new Rect(Screen.width - w - 14f, y, w, h), _panelStyle);
            string aggroTag = combat != null ? $"  |  AGGRO: {combat.ActiveAggroTargetLabel}" : "";
            GUILayout.Label($"3P CO-OP RAID (+45% XP){aggroTag}", _titleStyle);
            GUILayout.Space(2f);
            GUILayout.Label($"YOU (LVL {HeroProgressionAndArmory.HeroLevel}):  {Mathf.RoundToInt(combat.PlayerDamageDealt)} DMG  (x{combat.ComboHits})", _okStyle);
            if (combat.coopBots != null)
            {
                for (int i = 0; i < combat.coopBots.Length; i++)
                {
                    CoopSquadBot bot = combat.coopBots[i];
                    if (bot == null || !bot.gameObject.activeInHierarchy) continue;
                    if (bot.IsDowned)
                    {
                        string revTxt = bot.IsBeingFastRevived
                            ? $"[BOT] {bot.callsign}: REVIVING FAST ({bot.DownedSecondsRemaining:F1}s)!"
                            : $"[BOT] {bot.callsign}: DOWNED ({bot.DownedSecondsRemaining:F1}s) - STAND NEAR!";
                        GUILayout.Label(revTxt, bot.IsBeingFastRevived ? _okStyle : _warnStyle);
                    }
                    else
                    {
                        string stateBadge = bot.IsDodging ? " [ROLL]" : "";
                        GUILayout.Label(
                            $"[BOT] {bot.callsign}: {Mathf.CeilToInt(bot.currentHp)}/{Mathf.RoundToInt(bot.maxHp)} HP | {Mathf.RoundToInt(bot.totalDamageDealt)} DMG{stateBadge}",
                            _labelStyle);
                    }
                }
            }
            GUILayout.EndArea();
        }

        private void DrawBottomLeftCombatAndControls()
        {
            float w = 504f;
            float h = isBossArenaScene && combat != null ? 196f : 160f;
            GUILayout.BeginArea(new Rect(14f, Screen.height - h - 14f, w, h), _panelStyle);

            int eqIdx = HeroProgressionAndArmory.EquippedWeaponIndex;
            HeroWeaponDefinition wep = HeroProgressionAndArmory.EquippedWeapon;
            string rankLbl = HeroProgressionAndArmory.GetWeaponRankLabel(eqIdx);
            float mult = HeroProgressionAndArmory.LevelDamageMultiplier * HeroProgressionAndArmory.GetWeaponUpgradeMultiplier(eqIdx);

            GUILayout.BeginHorizontal();
            GUIStyle wepStyle = new GUIStyle(_titleStyle) { fontSize = 13 };
            wepStyle.normal.textColor = Color.Lerp(wep.primaryColor, Color.white, 0.32f);
            int shotDmg = Mathf.RoundToInt(wep.pelletDamage * wep.pelletCount * mult);
            GUILayout.Label($"GUN [C]: {wep.displayName} {rankLbl} ({wep.elementBadge} | {shotDmg} DMG)", wepStyle);
            GUILayout.FlexibleSpace();
            if (isBossArenaScene && combat != null && !string.IsNullOrEmpty(combat.ActiveElementalRelationTag))
            {
                bool isCounter = combat.ActiveElementalRelationTag.Contains("EFFECTIVE") || combat.ActiveElementalRelationTag.Contains("VOID");
                GUILayout.Label(isCounter ? "1.30x COUNTER!" : combat.ActiveElementalRelationTag, isCounter ? _okStyle : _warnStyle);
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(2f);

            if (isBossArenaScene && combat != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"HP {Mathf.CeilToInt(combat.HeroHp)}/{Mathf.RoundToInt(combat.HeroMaxHp)}", _okStyle, GUILayout.Width(104f));
                Rect hpR = GUILayoutUtility.GetRect(132f, 13f);
                GUI.DrawTexture(hpR, _barBgTex);
                GUI.DrawTexture(new Rect(hpR.x, hpR.y, hpR.width * (combat.HeroHp / Mathf.Max(1f, combat.HeroMaxHp)), hpR.height), _greenTex);

                GUILayout.Space(10f);
                GUILayout.Label($"SHD {Mathf.CeilToInt(combat.HeroShield)}", _titleStyle, GUILayout.Width(72f));
                Rect shR = GUILayoutUtility.GetRect(114f, 13f);
                GUI.DrawTexture(shR, _barBgTex);
                GUI.DrawTexture(new Rect(shR.x, shR.y, shR.width * (combat.HeroShield / Mathf.Max(1f, combat.HeroMaxShield)), shR.height), _cyanTex);
                GUILayout.EndHorizontal();

                GUILayout.Space(2f);
                GUILayout.BeginHorizontal();
                GUILayout.Label(combat.NovaCooldown01 >= 0.99f ? "RIFT NOVA [Q/R1]: READY" : "RIFT NOVA: CHARGING",
                    combat.NovaCooldown01 >= 0.99f ? _warnStyle : _smallMutedStyle, GUILayout.Width(190f));
                Rect nvR = GUILayoutUtility.GetRect(268f, 11f);
                GUI.DrawTexture(nvR, _barBgTex);
                GUI.DrawTexture(new Rect(nvR.x, nvR.y, nvR.width * combat.NovaCooldown01, nvR.height), _purpleTex);
                GUILayout.EndHorizontal();
                GUILayout.Space(3f);
            }

            if (heroMotor != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    heroMotor.IsInvulnerable ? "DODGE: I-FRAME" : (heroMotor.DodgeCooldownNormalized >= 0.99f ? "DODGE: READY" : "DODGE: COOL"),
                    heroMotor.IsInvulnerable ? _warnStyle : (heroMotor.DodgeCooldownNormalized >= 0.99f ? _okStyle : _smallMutedStyle),
                    GUILayout.Width(130f));
                Rect barRect = GUILayoutUtility.GetRect(148f, 12f);
                GUI.DrawTexture(barRect, _barBgTex);
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * heroMotor.DodgeCooldownNormalized, barRect.height),
                    heroMotor.IsInvulnerable ? _amberTex : _cyanTex);
                GUILayout.Space(10f);
                if (heroMotor.IsSlowed)
                {
                    GUILayout.Label("SNARED (ROLL!)", _warnStyle, GUILayout.Width(140f));
                }
                else
                {
                    bool airReady = heroMotor.AirJumpsRemaining > 0;
                    GUILayout.Label(airReady ? "2x JUMP: READY" : "2x JUMP: USED", airReady ? _okStyle : _smallMutedStyle, GUILayout.Width(140f));
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(3f);
            InputGlyphSet glyphs = inputMonitor != null ? inputMonitor.ActiveGlyphSet : InputGlyphSet.KeyboardMouse;
            if (glyphs == InputGlyphSet.PlayStation)
            {
                GUILayout.Label("L-Stick: Move  |  R-Stick: Manual Aim (Slight Pad Assist)  |  Cross: Jump", _labelStyle);
                GUILayout.Label("Circle: Dodge Roll  |  Square: Rifle Bash  |  B-Key: Shop & Bounties", _labelStyle);
                GUILayout.Label("L2: OTS Zoom  |  R2: Shoot  |  R1: Rift Nova  |  C: Swap Gun  |  Options: Pause", _smallMutedStyle);
            }
            else if (glyphs == InputGlyphSet.Xbox)
            {
                GUILayout.Label("L-Stick: Move  |  R-Stick: Manual Aim (Slight Pad Assist)  |  A: Jump", _labelStyle);
                GUILayout.Label("B: Dodge Roll  |  X: Rifle Bash  |  B-Key: Shop & Bounties", _labelStyle);
                GUILayout.Label("LT: OTS Zoom  |  RT: Shoot  |  RB: Rift Nova  |  C: Swap Gun  |  Menu: Pause", _smallMutedStyle);
            }
            else
            {
                GUILayout.Label("WASD: Move  |  Mouse: Manual Crosshair Aim (0% Aim Assist)  |  Space: Jump", _labelStyle);
                GUILayout.Label("LMB: Shoot  |  RMB: OTS Zoom  |  Shift: Dodge Roll  |  Q: Rift Nova  |  F: Bash", _labelStyle);
                GUILayout.Label("B: Shop & Bounties  |  C (or 1-8 in Arena): Swap Gun  |  Walk Into Portal to Warp!", _smallMutedStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawBossArenaBanner()
        {
            float bw = Mathf.Min(548f, Screen.width - 760f);
            if (bw < 380f) bw = 396f;
            bool hasMod = !string.IsNullOrEmpty(RiftRunContext.ChaosModifierLabel);
            bool hasAttackCallout = combat != null && combat.BossAttackCalloutTimer > 0f && !string.IsNullOrEmpty(combat.ActiveBossAttackCallout);
            float bh = 90f + (hasMod ? 18f : 0f) + (hasAttackCallout ? 22f : 0f);
            float bx = (Screen.width - bw) * 0.5f;
            float by = Screen.width < 1280f ? 202f : 14f;

            GUILayout.BeginArea(new Rect(bx, by, bw, bh), _panelStyle);
            string bossCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossVariantCode : "1A";
            string elemCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossElementCode : "1A";
            string bossName = RiftRunContext.HasActiveRun ? RiftRunContext.BossDisplayName : "CAPTAIN SCRAPBEARD";
            string bossSub = RiftRunContext.HasActiveRun ? RiftRunContext.BossSubtitle : "Dread Steampunk Pirate Captain";
            string raidBadge = (combat != null && combat.IsCoopActive) ? " [3P RAID]" : "";
            string statusTags = "";
            if (combat != null)
            {
                if (combat.IsBossBurning) statusTags += " [BURNING]";
                if (combat.IsBossChilled) statusTags += " [CHILLED]";
            }
            string phaseTag = combat != null ? $"  —  PHASE {combat.BossPhase}{raidBadge}{statusTags}" : "";

            GUIStyle bossTitle = new GUIStyle(_titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 15 };
            bossTitle.normal.textColor = RiftRunContext.HasActiveRun
                ? Color.Lerp(RiftRunContext.PrimaryEnergyColor, Color.white, 0.35f)
                : new Color(0.98f, 0.78f, 0.22f);
            GUILayout.Label($"[{bossCode}] {bossName}{phaseTag}", bossTitle);

            float pct = combat != null ? Mathf.Clamp01(combat.BossHp / Mathf.Max(combat.BossMaxHp, 1f)) : 1f;
            Rect hpRect = GUILayoutUtility.GetRect(bw - 24f, 12f);
            GUI.DrawTexture(hpRect, _barBgTex);
            Color prev = GUI.color;
            GUI.color = combat != null && combat.BossPhase == 3 ? new Color(1f, 0.25f, 0.18f) :
                (RiftRunContext.HasActiveRun ? RiftRunContext.SecondaryAccentColor : new Color(0.98f, 0.65f, 0.14f));
            GUI.DrawTexture(new Rect(hpRect.x, hpRect.y, hpRect.width * pct, hpRect.height), _whiteTex);
            GUI.color = prev;

            GUIStyle subStyle = new GUIStyle(_smallMutedStyle) { alignment = TextAnchor.MiddleCenter };
            string hpTxt = combat != null
                ? $"{bossSub}   ({Mathf.CeilToInt(combat.BossHp)} / {Mathf.RoundToInt(combat.BossMaxHp)} HP)"
                : bossSub;
            GUILayout.Label(hpTxt, subStyle);

            GUIStyle weakStyle = new GUIStyle(_okStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
            GUILayout.Label($"{HeroProgressionAndArmory.GetBossWeaknessHint(elemCode)}   |   Manual Crosshair Aim Active", weakStyle);

            if (hasAttackCallout)
            {
                GUIStyle atkStyle = new GUIStyle(_warnStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
                atkStyle.normal.textColor = new Color(1.0f, 0.48f, 0.18f);
                GUILayout.Label(combat.ActiveBossAttackCallout, atkStyle);
            }
            if (hasMod)
            {
                GUIStyle modStyle = new GUIStyle(_smallMutedStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
                GUILayout.Label(RiftRunContext.ChaosModifierLabel, modStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawRiftGateSelectorPanel()
        {
            if (riftGate == null || riftGate.CurrentWorld == null) return;
            RiftWorldDefinition world = riftGate.CurrentWorld;
            bool inside = riftGate.IsStandingInsidePortal;
            float imm = riftGate.PortalImmersion01;
            float w = 402f;

            if (riftGate.isReturnToHubGate)
            {
                float rh = 132f;
                GUILayout.BeginArea(new Rect(Screen.width - w - 14f, 14f, w, rh), _panelStyle);
                Color pc = GUI.color; GUI.color = world.edgeColor;
                GUI.DrawTexture(GUILayoutUtility.GetRect(w - 24f, 4f), _whiteTex);
                GUI.color = pc;
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("SOUTH RETURN RIFT GATE", _titleStyle);
                GUILayout.FlexibleSpace();
                GUILayout.Label(inside ? $"WARPING {Mathf.RoundToInt(imm * 100f)}%" : "WALK INSIDE", inside ? _okStyle : _smallMutedStyle);
                GUILayout.EndHorizontal();
                GUILayout.Label("Stand inside the glowing South Rift Portal curtain for 2.2s to warp back to the Sanctuary Hub.", _smallMutedStyle);
                Rect bar = GUILayoutUtility.GetRect(w - 24f, 10f);
                GUI.DrawTexture(bar, _barBgTex);
                GUI.DrawTexture(new Rect(bar.x, bar.y, bar.width * imm, bar.height), _cyanTex);
                GUILayout.EndArea();
                return;
            }

            bool hasAlternating = !world.isRandomizedChaosMode && world.bossVariants != null && world.bossVariants.Count > 1;
            float h = 374f;
            GUILayout.BeginArea(new Rect(Screen.width - w - 14f, 14f, w, h), _panelStyle);

            Color prevCol = GUI.color; GUI.color = world.edgeColor;
            GUI.DrawTexture(GUILayoutUtility.GetRect(w - 24f, 4f), _whiteTex);
            GUI.color = prevCol;

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"RIFT GATE  [{riftGate.CurrentWorldIndex + 1}/{riftGate.WorldCount}]", _smallMutedStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(inside ? $"IMMERSING {Mathf.RoundToInt(imm * 100f)}%" : "WALK INTO PORTAL",
                inside ? _okStyle : _warnStyle);
            GUILayout.EndHorizontal();

            GUIStyle worldNameStyle = new GUIStyle(_titleStyle) { fontSize = 17 };
            worldNameStyle.normal.textColor = Color.Lerp(world.edgeColor, Color.white, 0.35f);
            GUILayout.Label(world.displayName, worldNameStyle);

            if (hasAlternating)
            {
                BossVariantEntry nextBoss = RiftRunContext.PeekNextBossVariant(world);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Boss [{nextBoss.variantCode}]: {nextBoss.displayName}", _warnStyle);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Swap A/B", _buttonStyle, GUILayout.Width(86f)))
                    RiftRunContext.CycleNextBossVariant(world);
                GUILayout.EndHorizontal();
                string rec = HeroProgressionAndArmory.GetBossBestGrade(nextBoss.variantCode);
                int kills = HeroProgressionAndArmory.GetBossKillCount(nextBoss.variantCode);
                GUILayout.Label($"{HeroProgressionAndArmory.GetBossWeaknessHint(nextBoss.variantCode)}  |  Best: [{rec}] ({kills} Kills)", _okStyle);
            }
            else
            {
                GUILayout.Label("HARDCORE 14-BOSS POOL (8 Core + 6 Unreleased Raid Bosses!)", _warnStyle);
                GUILayout.Label("+55% Boss HP  |  +35% Boss DMG  |  1.75x XP & Shards Bonus!", _okStyle);
            }

            // Co-Op Squad Toggle + Ascension Threat Tier Selector for High Replay Value!
            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Squad:", _smallMutedStyle, GUILayout.Width(52f));
            if (GUILayout.Button("3P Co-Op (+45% XP)", RiftRunContext.IsCoopSquadEnabled ? _activeButtonStyle : _buttonStyle))
                RiftRunContext.IsCoopSquadEnabled = true;
            if (GUILayout.Button("Solo", !RiftRunContext.IsCoopSquadEnabled ? _activeButtonStyle : _buttonStyle, GUILayout.Width(62f)))
                RiftRunContext.IsCoopSquadEnabled = false;
            GUILayout.EndHorizontal();

            GUILayout.Space(2f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Threat:", _smallMutedStyle, GUILayout.Width(52f));
            if (GUILayout.Button($"{RiftRunContext.AscensionTierName} ({RiftRunContext.AscensionRewardMultiplier:F2}x XP)", _buttonStyle))
                RiftRunContext.CycleAscensionTier();
            GUILayout.EndHorizontal();

            GUILayout.Space(3f);
            GUILayout.Label(world.description, _labelStyle);

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< Prev World", _buttonStyle, GUILayout.Width(110f))) riftGate.SelectPreviousWorld();
            if (GUILayout.Button("Next World >", _buttonStyle, GUILayout.Width(110f))) riftGate.SelectNextWorld();
            GUILayout.FlexibleSpace();
            GUILayout.Label("Keys 1-5", _smallMutedStyle);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            Rect immBar = GUILayoutUtility.GetRect(w - 24f, 12f);
            GUI.DrawTexture(immBar, _barBgTex);
            GUI.DrawTexture(new Rect(immBar.x, immBar.y, immBar.width * imm, immBar.height), _purpleTex);
            GUILayout.Label(inside
                ? "Standing inside Rift Curtain... hold position to warp!"
                : "Walk directly INSIDE the glowing Rift Portal arch to travel!", _smallMutedStyle);

            GUILayout.EndArea();
        }

        // =========================================================================
        // MINECRAFT-STYLE PORTAL SWIRL IMMERSION + BESPOKE REALM MAP LOADING SCENES
        // =========================================================================
        private void DrawMinecraftPortalSwirlOverlay()
        {
            if (riftGate == null || riftGate.IsEnteringRift) return;
            float imm = riftGate.PortalImmersion01;
            if (imm <= 0.01f) return;

            Color prev = GUI.color;
            Color pCol = riftGate.CurrentWorld != null ? riftGate.CurrentWorld.edgeColor : new Color(0.55f, 0.25f, 1.0f);
            Color sCol = riftGate.CurrentWorld != null ? riftGate.CurrentWorld.sparkColor : new Color(0.20f, 0.95f, 1.0f);

            // Soft full-screen dimensional nausea/shimmer wash growing as you stand inside the portal
            GUI.color = new Color(pCol.r * 0.45f, pCol.g * 0.35f, pCol.b * 0.65f, imm * 0.46f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _whiteTex);

            // Wobbling concentric swirling portal vortex frames (classic Minecraft Nether/End portal immersion feel!)
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float t = Time.time * (3.5f + imm * 4.5f);
            for (int r = 0; r < 7; r++)
            {
                float phase = t + r * 0.92f;
                float wobX = Mathf.Sin(phase * 1.4f) * (26f + r * 12f) * imm;
                float wobY = Mathf.Cos(phase * 1.7f) * (20f + r * 9f) * imm;
                float rw = Screen.width * (0.18f + r * 0.12f) * (1.12f - imm * 0.22f);
                float rh = Screen.height * (0.18f + r * 0.12f) * (1.12f - imm * 0.22f);
                Color ringC = (r % 2 == 0) ? pCol : sCol;
                ringC.a = imm * (0.24f - r * 0.025f);
                GUI.color = ringC;
                float x0 = cx + wobX - rw * 0.5f;
                float y0 = cy + wobY - rh * 0.5f;
                float thick = 4f + imm * 5f;
                GUI.DrawTexture(new Rect(x0, y0, rw, thick), _whiteTex);
                GUI.DrawTexture(new Rect(x0, y0 + rh - thick, rw, thick), _whiteTex);
                GUI.DrawTexture(new Rect(x0, y0, thick, rh), _whiteTex);
                GUI.DrawTexture(new Rect(x0 + rw - thick, y0, thick, rh), _whiteTex);
            }

            GUI.color = Color.white;
            float bw = 420f;
            GUI.Box(
                new Rect(cx - bw * 0.5f, cy + 125f, bw, 46f),
                $"RIFT PORTAL IMMERSION... {Mathf.RoundToInt(imm * 100f)}%  (Step Out to Cancel)",
                _centerBannerStyle);
            GUI.color = prev;
        }

        private void DrawRiftWarpOverlay()
        {
            if (riftGate == null || riftGate.WarpOverlayAlpha <= 0.01f) return;

            float a = riftGate.WarpOverlayAlpha;
            float t = riftGate.WarpAnimationTime;
            float prog = riftGate.WarpLoadingProgress01;
            float sw = Screen.width;
            float sh = Screen.height;
            Color primary = riftGate.WarpOverlayColor;
            Color accent = riftGate.WarpSecondaryColor;
            Color prev = GUI.color;

            // Deep atmospheric realm backdrop
            Color bg = Color.Lerp(primary, new Color(0.02f, 0.03f, 0.08f, 1f), 0.78f);
            bg.a = a * 0.98f;
            GUI.color = bg;
            GUI.DrawTexture(new Rect(0f, 0f, sw, sh), _whiteTex);

            // BESPOKE ANIMATED MAP LOADING SEQUENCE FOR EACH REALM!
            if (riftGate.IsReturningToHubLoading)
            {
                // SANCTUARY HUB: Rising Golden-Cyan Citadel Spire Towers & Calm Coastal Horizon
                for (int i = 0; i < 7; i++)
                {
                    float x = sw * (0.14f + i * 0.12f);
                    float spireH = (95f + (i == 3 ? 110f : (i % 2) * 45f)) * Mathf.Clamp01(prog * 1.4f);
                    GUI.color = new Color(0.16f, 0.78f, 0.96f, a * 0.45f);
                    GUI.DrawTexture(new Rect(x - 18f, sh * 0.76f - spireH, 36f, spireH), _whiteTex);
                    GUI.color = new Color(1.0f, 0.84f, 0.30f, a * 0.85f);
                    GUI.DrawTexture(new Rect(x - 7f, sh * 0.76f - spireH - 16f + Mathf.Sin(t * 6f + i) * 5f, 14f, 14f), _whiteTex);
                }
            }
            else
            {
                switch (riftGate.WarpLoadingStyle)
                {
                    case RiftPatternStyle.OceanVortex:
                        // PIRATE'S COVE MAP ANIMATION: Rolling Turquoise Ocean Waves + Rocking Armada Pirate Ship + Cannon Sparks!
                        float shipX = sw * (0.36f + prog * 0.26f);
                        float shipBob = Mathf.Sin(t * 5.2f) * 12f;
                        float shipY = sh * 0.66f + shipBob;
                        GUI.color = new Color(0.24f, 0.16f, 0.10f, a * 0.92f);
                        GUI.DrawTexture(new Rect(shipX - 75f, shipY, 150f, 34f), _whiteTex); // Hull
                        GUI.DrawTexture(new Rect(shipX - 48f, shipY - 20f, 96f, 20f), _whiteTex); // Quarterdeck
                        GUI.DrawTexture(new Rect(shipX - 4f, shipY - 88f, 8f, 88f), _whiteTex); // Main Mast
                        GUI.color = new Color(0.92f, 0.96f, 1.0f, a * 0.85f);
                        GUI.DrawTexture(new Rect(shipX + 4f, shipY - 82f, 48f + Mathf.Sin(t * 7f) * 6f, 50f), _whiteTex); // Billowing Sail
                        GUI.color = new Color(1.0f, 0.78f, 0.20f, a * 0.95f);
                        for (int p = -2; p <= 2; p++)
                            GUI.DrawTexture(new Rect(shipX + p * 22f - 4f, shipY + 10f, 8f, 8f), _whiteTex); // Glowing Brass Portholes
                        // Multi-layer rolling turquoise ocean crests
                        for (int w = 0; w < 18; w++)
                        {
                            float wx = ((w * (sw / 16f) + t * 140f) % (sw + 120f)) - 60f;
                            float wy = sh * 0.70f + Mathf.Sin(t * 6f + w * 0.7f) * 14f;
                            GUI.color = new Color(0.08f, 0.82f, 0.95f, a * 0.55f);
                            GUI.DrawTexture(new Rect(wx, wy, sw / 13f, sh * 0.32f), _whiteTex);
                        }
                        break;

                    case RiftPatternStyle.InfernalHellfire:
                        // INFERNAL REALM MAP ANIMATION: Rising Bubbling Molten Lava Tide + Obsidian Caldera + Rising Embers!
                        float lavaTop = sh * (0.82f - prog * 0.14f);
                        GUI.color = new Color(0.95f, 0.24f, 0.04f, a * 0.72f);
                        GUI.DrawTexture(new Rect(0f, lavaTop, sw, sh - lavaTop), _whiteTex);
                        for (int b = 0; b < 14; b++)
                        {
                            float bx = (b * 97f + t * 65f) % sw;
                            float by = lavaTop - 8f + Mathf.Sin(t * 8f + b) * 10f;
                            GUI.color = new Color(1.0f, 0.72f, 0.12f, a * 0.85f);
                            GUI.DrawTexture(new Rect(bx, by, 34f, 14f), _whiteTex); // Magma Blisters
                        }
                        for (int e = 0; e < 26; e++)
                        {
                            float ex = (e * 73f + Mathf.Sin(t * 3f + e) * 35f + sw) % sw;
                            float ey = sh - ((t * (160f + (e % 5) * 35f) + e * 47f) % sh);
                            GUI.color = new Color(1.0f, 0.55f + (e % 3) * 0.15f, 0.10f, a * 0.88f);
                            GUI.DrawTexture(new Rect(ex, ey, 7f, 11f), _whiteTex); // Rising Hellfire Embers
                        }
                        break;

                    case RiftPatternStyle.FrozenCrystals:
                        // FROZEN WASTES MAP ANIMATION: Erupting Glacial Ice Spires + Sweeping Arctic Blizzard Gusts!
                        for (int s = 0; s < 11; s++)
                        {
                            float sx = sw * (0.08f + s * 0.084f);
                            float grow = Mathf.Clamp01((prog * 1.4f) - (Mathf.Abs(s - 5) * 0.08f));
                            float spireH = (85f + (s % 3) * 55f) * grow;
                            GUI.color = new Color(0.36f, 0.90f, 1.0f, a * 0.55f);
                            GUI.DrawTexture(new Rect(sx - 16f, sh * 0.82f - spireH, 32f, spireH), _whiteTex);
                            GUI.color = new Color(0.85f, 0.98f, 1.0f, a * 0.80f);
                            GUI.DrawTexture(new Rect(sx - 6f, sh * 0.82f - spireH - 14f, 12f, spireH + 14f), _whiteTex);
                        }
                        for (int f = 0; f < 26; f++)
                        {
                            float fx = ((f * 89f + t * 320f) % (sw + 80f)) - 40f;
                            float fy = (f * 53f + t * 145f) % sh;
                            GUI.color = new Color(0.88f, 0.98f, 1.0f, a * 0.78f);
                            GUI.DrawTexture(new Rect(fx, fy, 26f, 4f), _whiteTex); // Blizzard Wind Streaks
                        }
                        break;

                    case RiftPatternStyle.AlienDistortion:
                        // ALIEN DIMENSION MAP ANIMATION: Orbiting Black-Hole Accretion Rings & Hyper-Warp Star Streaks!
                        float acx = sw * 0.5f;
                        float acy = sh * 0.48f;
                        for (int st = 0; st < 24; st++)
                        {
                            float ang = st * (Mathf.PI * 2f / 24f) + t * 1.6f;
                            float rad = 45f + ((t * 240f + st * 28f) % (sw * 0.48f));
                            Color sc = (st % 2 == 0) ? new Color(0.20f, 1.0f, 0.52f, a * 0.82f) : new Color(0.78f, 0.28f, 1.0f, a * 0.82f);
                            GUI.color = sc;
                            GUI.DrawTexture(new Rect(acx + Mathf.Cos(ang) * rad, acy + Mathf.Sin(ang) * rad * 0.62f, 14f, 6f), _whiteTex);
                        }
                        GUI.color = new Color(0.02f, 0.01f, 0.05f, a * 0.95f);
                        GUI.DrawTexture(new Rect(acx - 36f, acy - 36f, 72f, 72f), _whiteTex); // Event Horizon Core
                        break;

                    case RiftPatternStyle.ChaosPrismatic:
                        // HARDCORE CHAOS RIFT ANIMATION: Prismatic 4-Realm Glitch Rifts & 14-Boss Master Pool Surge!
                        Color[] realmCols =
                        {
                            new Color(0.12f, 0.92f, 1.0f),
                            new Color(1.0f, 0.34f, 0.06f),
                            new Color(0.56f, 0.96f, 1.0f),
                            new Color(0.76f, 0.24f, 1.0f)
                        };
                        for (int g = 0; g < 16; g++)
                        {
                            Color gc = realmCols[(g + Mathf.FloorToInt(t * 12f)) % 4];
                            gc.a = a * 0.36f;
                            GUI.color = gc;
                            float gy = ((g * 61f + t * 220f) % sh);
                            float gx = Mathf.Sin(t * 9f + g) * 60f;
                            GUI.DrawTexture(new Rect(gx, gy, sw, 10f), _whiteTex);
                        }
                        break;
                }
            }

            // Centered Realm Title, Rolled Boss Identity & Animated Map Loading Progress Bar
            GUI.color = new Color(1f, 1f, 1f, a);
            GUIStyle warpTitle = new GUIStyle(_headerStyle) { fontSize = 30 };
            warpTitle.normal.textColor = Color.white;
            GUIStyle warpSub = new GUIStyle(_headerStyle) { fontSize = 16 };
            warpSub.normal.textColor = Color.Lerp(accent, Color.white, 0.45f);

            GUI.Label(new Rect(0f, sh * 0.36f, sw, 46f), riftGate.WarpHeadline, warpTitle);
            GUI.Label(new Rect(0f, sh * 0.36f + 46f, sw, 32f), riftGate.WarpSubline, warpSub);

            float barW = Mathf.Min(460f, sw - 80f);
            float barX = (sw - barW) * 0.5f;
            float barY = sh * 0.36f + 94f;
            GUI.color = new Color(0.08f, 0.12f, 0.22f, a * 0.95f);
            GUI.DrawTexture(new Rect(barX, barY, barW, 14f), _whiteTex);
            GUI.color = new Color(primary.r, primary.g, primary.b, a);
            GUI.DrawTexture(new Rect(barX, barY, barW * prog, 14f), _whiteTex);

            GUIStyle loadPct = new GUIStyle(_smallMutedStyle) { alignment = TextAnchor.MiddleCenter };
            loadPct.normal.textColor = new Color(0.92f, 0.96f, 1f, a);
            GUI.Label(new Rect(0f, barY + 18f, sw, 24f), $"LOADING REALM ENCOUNTER... {Mathf.RoundToInt(prog * 100f)}%", loadPct);

            GUI.color = prev;
        }

        // =========================================================================
        // ELEMENTAL WEAPON SHOP (Mk-I..Mk-V UPGRADES) + ROTATING RAID BOUNTIES & MASTERY
        // =========================================================================
        private void DrawWeaponShopAndBountiesModal()
        {
            float mw = Mathf.Min(730f, Screen.width - 32f);
            float mh = Mathf.Min(560f, Screen.height - 32f);
            GUILayout.BeginArea(new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh), _modalStyle);

            GUILayout.Label("ELEMENTAL ARMORY, UPGRADE FORGE & CO-OP RAID BOUNTIES", _headerStyle);
            GUILayout.Space(4f);

            int lvl = HeroProgressionAndArmory.HeroLevel;
            GUILayout.BeginHorizontal();
            GUILayout.Label($"LVL {lvl}/{HeroProgressionAndArmory.MaxHeroLevel} ({HeroProgressionAndArmory.HeroPrestigeTitle})  |  XP: {HeroProgressionAndArmory.CurrentXp}/{HeroProgressionAndArmory.XpToNextLevel}", _warnStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"SHARDS: {HeroProgressionAndArmory.RiftShards}  |  STREAK: x{HeroProgressionAndArmory.WinStreak}  |  REVIVES: {HeroProgressionAndArmory.TotalCoopRevives}", _okStyle);
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Elemental Weapons & Mk Upgrades (8)", _shopTabIndex == 0 ? _activeButtonStyle : _buttonStyle, GUILayout.Height(30f)))
                _shopTabIndex = 0;
            if (GUILayout.Button("Co-Op Raid Bounties & Boss Mastery (14)", _shopTabIndex == 1 ? _activeButtonStyle : _buttonStyle, GUILayout.Height(30f)))
                _shopTabIndex = 1;
            GUILayout.EndHorizontal();
            GUILayout.Space(6f);

            _shopScrollPos = GUILayout.BeginScrollView(_shopScrollPos, GUILayout.Height(mh - 166f));

            if (_shopTabIndex == 0)
            {
                GUILayout.Label("COUNTER WHEEL (+30% DMG):  WATER > Fire (2A/2B/2C)  |  FIRE > Ice (3A/3B/3C)  |  ICE > Bio/Alien (1B/4B/X2)  |  ELECTRO > Mech/Void (1A/4A/1C/4C)", _smallMutedStyle);
                GUILayout.Space(4f);
                float lvlMult = HeroProgressionAndArmory.LevelDamageMultiplier;

                for (int i = 0; i < HeroProgressionAndArmory.Catalog.Length; i++)
                {
                    HeroWeaponDefinition def = HeroProgressionAndArmory.Catalog[i];
                    bool owned = HeroProgressionAndArmory.IsWeaponOwned(i);
                    bool equipped = HeroProgressionAndArmory.EquippedWeaponIndex == i;
                    int rank = HeroProgressionAndArmory.GetWeaponUpgradeRank(i);
                    string rankLbl = HeroProgressionAndArmory.GetWeaponRankLabel(i);
                    float wepMult = lvlMult * HeroProgressionAndArmory.GetWeaponUpgradeMultiplier(i);

                    GUILayout.BeginVertical(_cardStyle);
                    Color prev = GUI.color; GUI.color = def.primaryColor;
                    GUI.DrawTexture(GUILayoutUtility.GetRect(mw - 76f, 3f), _whiteTex);
                    GUI.color = prev;

                    GUILayout.BeginHorizontal();
                    GUILayout.BeginVertical(GUILayout.Width(mw - 250f));

                    GUIStyle wTitle = new GUIStyle(_titleStyle) { fontSize = 14 };
                    wTitle.normal.textColor = Color.Lerp(def.primaryColor, Color.white, 0.30f);
                    int totalShotDmg = Mathf.RoundToInt(def.pelletDamage * def.pelletCount * wepMult);
                    int novaDmg = Mathf.RoundToInt(def.novaDamage * wepMult);
                    string pelletNote = def.pelletCount > 1 ? $" ({def.pelletCount}x{Mathf.RoundToInt(def.pelletDamage * wepMult)})" : "";
                    GUILayout.Label($"[{i + 1}] {def.displayName} {rankLbl}  —  {def.elementBadge}  |  {totalShotDmg} DMG/Shot{pelletNote} (Nova: {novaDmg})", wTitle);
                    GUILayout.Label(def.skillsetSummary, _labelStyle);
                    GUILayout.Label(def.counterSummary, equipped || owned ? _okStyle : _warnStyle);

                    GUILayout.EndVertical();
                    GUILayout.FlexibleSpace();

                    GUILayout.BeginVertical(GUILayout.Width(172f));
                    if (equipped)
                    {
                        GUILayout.Button("EQUIPPED", _activeButtonStyle, GUILayout.Height(28f));
                    }
                    else if (owned)
                    {
                        if (GUILayout.Button("EQUIP", _buttonStyle, GUILayout.Height(28f)))
                        {
                            HeroProgressionAndArmory.EquipWeapon(i);
                            if (combat != null) combat.SyncEquippedWeaponVisuals();
                        }
                    }
                    else
                    {
                        bool canBuy = HeroProgressionAndArmory.CanPurchaseWeapon(i, out string failReason);
                        GUI.enabled = canBuy;
                        if (GUILayout.Button(canBuy ? $"BUY ({def.shardCost} Shards)" : failReason, canBuy ? _activeButtonStyle : _buttonStyle, GUILayout.Height(28f)))
                        {
                            if (HeroProgressionAndArmory.TryPurchaseAndEquipWeapon(i) && combat != null)
                                combat.SyncEquippedWeaponVisuals();
                        }
                        GUI.enabled = true;
                    }

                    if (owned)
                    {
                        if (rank < HeroProgressionAndArmory.MaxWeaponUpgradeRank)
                        {
                            int upCost = HeroProgressionAndArmory.GetWeaponNextUpgradeCost(i);
                            bool canUp = HeroProgressionAndArmory.RiftShards >= upCost;
                            GUI.enabled = canUp;
                            if (GUILayout.Button($"Forge +6% ({upCost} Shards)", _buttonStyle, GUILayout.Height(24f)))
                            {
                                HeroProgressionAndArmory.TryUpgradeWeaponRank(i);
                            }
                            GUI.enabled = true;
                        }
                        else
                        {
                            GUILayout.Label("MAX FORGE (Mk-V)", _okStyle);
                        }
                    }
                    GUILayout.EndVertical();

                    GUILayout.EndHorizontal();
                    GUILayout.EndVertical();
                }
            }
            else
            {
                GUILayout.Label("ACTIVE ROTATING RAID BOUNTIES (Auto-refresh with fresh contracts upon completion!)", _titleStyle);
                for (int b = 0; b < 3; b++)
                {
                    RaidBountyContract bc = HeroProgressionAndArmory.GetBounty(b);
                    GUILayout.BeginVertical(_cardStyle);
                    GUILayout.Label($"CONTRACT #{b + 1}:  {bc.title}", _warnStyle);
                    GUILayout.Label($"Bounty Payout:  +{bc.bonusXp} XP   |   +{bc.bonusShards} Rift Shards", _okStyle);
                    GUILayout.EndVertical();
                }

                GUILayout.Space(8f);
                GUILayout.Label("CO-OP & ENDGAME REPLAY MULTIPLIERS", _titleStyle);
                GUILayout.BeginVertical(_cardStyle);
                GUILayout.Label("• 3-Player Co-Op Raid Synergy: +45% Bonus XP & Shards + Raid MVP (+12%) + Revive Clutch XP (+25 XP/revive)", _okStyle);
                GUILayout.Label("• Hardcore Chaos Rift (14-Boss Pool incl. Unreleased Raid Bosses!): +55% Boss HP, +75% Bonus XP & Shards", _warnStyle);
                GUILayout.Label($"• Ascension Threat Tiers Unlocked: Up to Tier {HeroProgressionAndArmory.MaxUnlockedAscensionTier} (up to 3.25x XP & Shards!)", _labelStyle);
                GUILayout.Label($"• Hot-Streak Bonus: Current x{HeroProgressionAndArmory.WinStreak} (Best: x{HeroProgressionAndArmory.BestWinStreak}) — up to +50% XP/Shards!", _labelStyle);
                GUILayout.EndVertical();

                GUILayout.Space(8f);
                GUILayout.Label("14-BOSS MASTERY COMPENDIUM (8 Core + 6 Unreleased Chaos Bosses)", _titleStyle);
                for (int m = 0; m < RiftRunContext.ChaosMasterPool.Length; m++)
                {
                    ChaosBossPoolEntry bp = RiftRunContext.ChaosMasterPool[m];
                    int kills = HeroProgressionAndArmory.GetBossKillCount(bp.variantCode);
                    float bestSec = HeroProgressionAndArmory.GetBossBestTime(bp.variantCode);
                    string grade = HeroProgressionAndArmory.GetBossBestGrade(bp.variantCode);
                    string timeTxt = bestSec > 0.01f ? $"{bestSec:F1}s" : "--";
                    string tag = bp.isUnreleasedPrototype ? " [CHAOS EXCLUSIVE]" : "";
                    GUILayout.Label($"[{bp.variantCode}] {bp.displayName}{tag}  —  Grade: [{grade}]  |  Best: {timeTxt}  |  Kills: {kills}", kills > 0 ? _okStyle : _smallMutedStyle);
                }
            }

            GUILayout.EndScrollView();
            GUILayout.Space(8f);

            if (GUILayout.Button("Close Armory & Bounties  [B]", _activeButtonStyle, GUILayout.Height(34f)))
            {
                SetShopOpen(false);
            }

            GUILayout.EndArea();
        }

        private void DrawAimCrosshair()
        {
            if (cameraRig == null || (inputMonitor != null && !inputMonitor.HasUserInteracted)) return;
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float gap = cameraRig.IsAiming ? 4f : 8f;
            float len = cameraRig.IsAiming ? 10f : 7f;
            Texture2D colTex = cameraRig.IsControllerAimAssistActive ? _greenTex : _cyanTex;
            GUI.DrawTexture(new Rect(cx - gap - len, cy - 1f, len, 2f), colTex);
            GUI.DrawTexture(new Rect(cx + gap, cy - 1f, len, 2f), colTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy - gap - len, 2f, len), colTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, len), colTex);
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), _amberTex);
        }

        private void DrawDamagePopups()
        {
            if (combat == null || cameraRig == null || cameraRig.targetCamera == null) return;
            for (int i = 0; i < combat.ActivePopups.Count; i++)
            {
                DamagePopup p = combat.ActivePopups[i];
                Vector3 sp = cameraRig.targetCamera.WorldToScreenPoint(p.worldPos);
                if (sp.z <= 0.1f) continue;
                float alpha = Mathf.Clamp01(1f - p.timer / p.maxTime);
                Color col = p.color; col.a = alpha;
                _popupStyle.normal.textColor = col;
                GUI.Label(new Rect(sp.x - 80f, Screen.height - sp.y - 14f, 160f, 28f), p.text, _popupStyle);
            }
        }

        private void DrawVictoryDefeatModal()
        {
            float mw = 540f;
            float mh = combat.IsVictory ? 390f : 335f;
            GUILayout.BeginArea(new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh), _modalStyle);
            GUILayout.Label(combat.IsVictory ? "BOSS DEFEATED — VICTORY!" : "HERO DOWN — DEFEAT (STREAK RESET)", _headerStyle);
            GUILayout.Space(6f);
            GUILayout.Label($"Encounter: [{RiftRunContext.ActiveBossVariantCode}] {RiftRunContext.BossDisplayName}  ({RiftRunContext.AscensionTierName})", _warnStyle);
            if (combat.IsDefeat && !string.IsNullOrEmpty(combat.LastDamageSourceDescription))
            {
                GUILayout.Label($"Slain By: {combat.LastDamageSourceDescription}", _labelStyle);
                GUILayout.Label($"Tip: {HeroProgressionAndArmory.GetBossWeaknessHint(RiftRunContext.ActiveBossElementCode)} — Team up in 3P Co-Op for +45% XP!", _okStyle);
            }
            if (combat.IsVictory)
            {
                BossVictoryRewardSummary rw = HeroProgressionAndArmory.LastVictoryReward;
                string recBadge = rw.isNewBestTime ? "  [NEW RECORD!]" : "";
                string mvpBadge = rw.isCoopMvp ? "  [CO-OP RAID MVP!]" : "";
                GUILayout.Label($"Combat Grade: [{rw.combatGrade}]  |  Win Streak: x{rw.activeWinStreak}{recBadge}{mvpBadge}", _warnStyle);
                GUILayout.Label($"Total Earned: +{rw.xpEarned} XP   |   +{rw.shardsEarned} Rift Shards", _okStyle);
                if (rw.bountiesCompleted > 0)
                {
                    GUILayout.Label($"Raid Bounties Completed ({rw.bountiesCompleted}): +{rw.bountyBonusXp} Bonus XP & +{rw.bountyBonusShards} Shards!", _okStyle);
                }
                string lvlInfo = rw.leveledUp
                    ? $"LEVEL UP! LVL {rw.previousLevel} -> LVL {rw.newLevel}/{HeroProgressionAndArmory.MaxHeroLevel}  ({HeroProgressionAndArmory.CurrentXp}/{HeroProgressionAndArmory.XpToNextLevel} XP)"
                    : $"Hero Level {HeroProgressionAndArmory.HeroLevel}/{HeroProgressionAndArmory.MaxHeroLevel}  ({HeroProgressionAndArmory.CurrentXp}/{HeroProgressionAndArmory.XpToNextLevel} XP)  |  Shards: {HeroProgressionAndArmory.RiftShards}";
                GUILayout.Label(lvlInfo, rw.leveledUp ? _warnStyle : _labelStyle);
            }
            GUILayout.Label($"Clear Time: {combat.RunElapsedSeconds:F1}s   |   Your Damage: {Mathf.RoundToInt(combat.PlayerDamageDealt)}", _labelStyle);
            if (combat.IsCoopActive && combat.coopBots != null)
            {
                GUILayout.Space(2f);
                for (int i = 0; i < combat.coopBots.Length; i++)
                {
                    if (combat.coopBots[i] != null && combat.coopBots[i].gameObject.activeInHierarchy)
                        GUILayout.Label($"[BOT] {combat.coopBots[i].callsign}: {Mathf.RoundToInt(combat.coopBots[i].totalDamageDealt)} DMG", _smallMutedStyle);
                }
            }
            GUILayout.Space(12f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Shop & Bounties [B]", _buttonStyle, GUILayout.Height(38f)))
                SetShopOpen(true);
            if (GUILayout.Button("Rematch Boss", _activeButtonStyle, GUILayout.Height(38f)))
                combat.RestartEncounter();
            if (GUILayout.Button("Return to Hub", _buttonStyle, GUILayout.Height(38f)))
            {
                RiftRunContext.Clear();
                SceneManager.LoadSceneAsync("TestArena");
            }
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private void DrawDiagnosticsDrawer()
        {
            if (inputMonitor == null) return;
            float w = 340f; float h = 300f;
            GUILayout.BeginArea(new Rect(Screen.width - w - 14f, 396f, w, h), _panelStyle);
            GUILayout.Label("Live Input Diagnostics", _titleStyle);
            InputSnapshot s = inputMonitor.Current;
            GUILayout.Label($"Gamepad: {inputMonitor.ActiveGamepadName}", inputMonitor.HasActiveGamepad ? _okStyle : _warnStyle);
            GUILayout.Label($"Pure Pad Aim Assist Eligible: {inputMonitor.IsPureGamepadAimAssistEligible}", _labelStyle);
            GUILayout.Label($"Move: ({s.Move.x:F2}, {s.Move.y:F2}) | Look: ({s.LookStick.x:F2}, {s.LookStick.y:F2})", _labelStyle);
            GUILayout.Label($"Aim: {s.AimAnalog:F2} | Shoot: {s.ShootAnalog:F2} | Jump: {s.JumpHeld}", _smallMutedStyle);
            GUILayout.EndArea();
        }

        private void DrawPauseSettingsModal()
        {
            if (_settings == null) return;
            float mw = Mathf.Min(470f, Screen.width - 40f);
            float mh = 485f;
            GUILayout.BeginArea(new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh), _modalStyle);
            GUILayout.Label("PAUSED — CAMERA & CONTROLLER SETTINGS", _headerStyle);
            GUILayout.Space(10f);

            bool dirty = false;
            GUILayout.BeginHorizontal();
            GUILayout.Label("Camera Mode:", _labelStyle, GUILayout.Width(150f));
            if (GUILayout.Button("Free Camera", _settings.cameraMode == CameraControlMode.Free ? _activeButtonStyle : _buttonStyle))
            { _settings.cameraMode = CameraControlMode.Free; dirty = true; }
            if (GUILayout.Button("Locked Follow", _settings.cameraMode == CameraControlMode.Locked ? _activeButtonStyle : _buttonStyle))
            { _settings.cameraMode = CameraControlMode.Locked; dirty = true; }
            GUILayout.EndHorizontal();

            GUILayout.Space(8f);
            dirty |= DrawSliderRow("Horizontal Sensitivity", ref _settings.horizontalSensitivity, 0.2f, 3.0f, "x");
            dirty |= DrawSliderRow("Vertical Sensitivity", ref _settings.verticalSensitivity, 0.2f, 3.0f, "x");
            dirty |= DrawSliderRow("Camera Distance", ref _settings.cameraDistance, 4.0f, 11.0f, "m");
            dirty |= DrawSliderRow("Mouse Sensitivity", ref _settings.mouseSensitivity, 0.2f, 3.0f, "x");
            dirty |= DrawSliderRow("Stick Dead Zone", ref _settings.stickDeadZone, 0.0f, 0.35f, "");

            GUILayout.Space(6f);
            bool newInvert = GUILayout.Toggle(_settings.invertY, "  Invert Vertical Look (Y-Axis)", _labelStyle);
            if (newInvert != _settings.invertY) { _settings.invertY = newInvert; dirty = true; }
            bool newDiag = GUILayout.Toggle(_settings.showDiagnostics, "  Show Live Input Diagnostics Overlay", _labelStyle);
            if (newDiag != _settings.showDiagnostics) { _settings.showDiagnostics = newDiag; dirty = true; }

            if (dirty) { _settings.Save(); _settings.NotifyChanged(); }

            GUILayout.Space(16f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Resume Game", _activeButtonStyle, GUILayout.Height(36f))) SetPaused(false);
            if (isBossArenaScene)
            {
                if (GUILayout.Button("Return to Hub", _buttonStyle, GUILayout.Height(36f)))
                {
                    RiftRunContext.Clear();
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    SceneManager.LoadSceneAsync("TestArena");
                }
            }
            else if (GUILayout.Button("Reset Position", _buttonStyle, GUILayout.Height(36f)))
            {
                if (heroMotor != null) heroMotor.ResetToSpawn();
                if (cameraRig != null) cameraRig.SnapBehindHero();
                SetPaused(false);
            }
            if (GUILayout.Button("Reset Defaults", _buttonStyle, GUILayout.Height(36f))) _settings.ResetToDefaults();
            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        private bool DrawSliderRow(string label, ref float value, float min, float max, string suffix)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle, GUILayout.Width(175f));
            float next = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label($"{next:F2}{suffix}", _okStyle, GUILayout.Width(58f));
            GUILayout.EndHorizontal();
            if (!Mathf.Approximately(next, value)) { value = next; return true; }
            return false;
        }
    }
}
