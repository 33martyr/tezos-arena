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
    /// Premium TEZOS ARENA Gameplay HUD:
    /// - Hero HP + Energy Shield + Rift Nova Special + Dodge / 2x Jump gauges
    /// - Live 3-Phase Boss HP Bar, world-projected Damage Popups, OTS Crosshair & Boss Lock-On brackets
    /// - Co-Op Squad Live Raid & Damage Race Panel (YOU / VEX / KORA)
    /// - Hub Rift Gate Dimensional Selector with Boss A/B Alternation & Solo / 3P Co-Op Raid toggle
    /// - Victory / Defeat modal + Pause & Camera/Controller Settings menu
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
        public bool isBossArenaScene = false;
        public string sceneBannerTitle = "TEZOS ARENA — GRAND SANCTUARY";

        private GameSettings _settings;
        private bool _isPaused;
        private bool _wasPointerLocked;
        private float _pointerLockHeldTime;
        private float _suppressLockClickTimer;

        private Texture2D _panelBg;
        private Texture2D _modalBg;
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
        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _smallMutedStyle;
        private GUIStyle _okStyle;
        private GUIStyle _warnStyle;
        private GUIStyle _buttonStyle;
        private GUIStyle _activeButtonStyle;
        private GUIStyle _centerBannerStyle;
        private GUIStyle _lockLabelStyle;
        private GUIStyle _popupStyle;

        private void Awake()
        {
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
            if (!hasFocus && !_isPaused && inputMonitor != null && inputMonitor.HasUserInteracted)
                SetPaused(true);
        }

        private void SetPaused(bool paused)
        {
            _isPaused = paused;
            if (heroMotor != null) heroMotor.IsPaused = paused;
            if (cameraRig != null) cameraRig.IsPaused = paused;
            if (riftGate != null) riftGate.IsPaused = paused;
            if (combat != null) combat.IsPaused = paused;

            if (paused)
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

        private void Update()
        {
            if (inputMonitor == null) return;
            if (_suppressLockClickTimer > 0f) _suppressLockClickTimer = Mathf.Max(0f, _suppressLockClickTimer - Time.unscaledDeltaTime);

            InputSnapshot snap = inputMonitor.Current;
            if (snap.PausePressed && inputMonitor.HasUserInteracted)
            {
                SetPaused(!_isPaused);
                return;
            }

            // Unlock cursor automatically on Victory / Defeat modal
            if (combat != null && (combat.IsVictory || combat.IsDefeat))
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
                if (_wasPointerLocked && _pointerLockHeldTime > 0.25f && !_isPaused &&
                    inputMonitor.ActiveGlyphSet == InputGlyphSet.KeyboardMouse)
                {
                    SetPaused(true);
                }
                _pointerLockHeldTime = 0f;
            }
            _wasPointerLocked = isLockedNow;

            if (!_isPaused && inputMonitor.ActiveGlyphSet != InputGlyphSet.KeyboardMouse && Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            if (!_isPaused && _suppressLockClickTimer <= 0f && Application.isFocused &&
                (riftGate == null || !riftGate.IsEnteringRift) &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mPos = Mouse.current.position.ReadValue();
                float guiY = Screen.height - mPos.y;
                bool clickingTopLeftBtn = mPos.x < 410f && guiY < 145f;
                bool clickingRiftCard = riftGate != null && mPos.x > Screen.width - 400f && guiY < 330f;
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

            _panelBg = MakeTex(new Color(0.04f, 0.06f, 0.13f, 0.86f));
            _modalBg = MakeTex(new Color(0.05f, 0.08f, 0.16f, 0.96f));
            _btnBg = MakeTex(new Color(0.11f, 0.16f, 0.28f, 0.95f));
            _btnActiveBg = MakeTex(new Color(0.08f, 0.34f, 0.46f, 0.98f));
            _cyanTex = MakeTex(new Color(0.12f, 0.90f, 0.98f, 1f));
            _amberTex = MakeTex(new Color(1.00f, 0.70f, 0.14f, 1f));
            _purpleTex = MakeTex(new Color(0.68f, 0.32f, 0.98f, 1f));
            _greenTex = MakeTex(new Color(0.18f, 0.92f, 0.50f, 1f));
            _redTex = MakeTex(new Color(0.95f, 0.22f, 0.20f, 1f));
            _barBgTex = MakeTex(new Color(0.12f, 0.16f, 0.26f, 0.95f));
            _whiteTex = MakeTex(Color.white);

            _panelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            _panelStyle.normal.background = _panelBg;

            _modalStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(22, 22, 18, 18) };
            _modalStyle.normal.background = _modalBg;

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _titleStyle.normal.textColor = new Color(0.16f, 0.92f, 1.00f);

            _headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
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

            _lockLabelStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _lockLabelStyle.normal.textColor = new Color(1.00f, 0.78f, 0.20f);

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

            // Subtle damage hit vignette flash
            if (combat != null && combat.ScreenDamageFlash > 0.02f)
            {
                Color prev = GUI.color;
                GUI.color = new Color(0.95f, 0.12f, 0.12f, combat.ScreenDamageFlash * 0.28f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _whiteTex);
                GUI.color = prev;
            }

            DrawTopLeftStatus();
            if (isBossArenaScene && combat != null && combat.IsCoopActive)
            {
                DrawCoopSquadPanel();
            }
            DrawBottomLeftCombatAndControls();
            if (isBossArenaScene) DrawBossArenaBanner();
            DrawRiftGateSelectorPanel();

            if (!_isPaused)
            {
                DrawAimCrosshair();
                DrawBossLockOnMarker();
                DrawDamagePopups();
            }

            if (_settings != null && _settings.showDiagnostics) DrawDiagnosticsDrawer();

            if (riftGate != null && riftGate.StatusNoticeTimer > 0f && !string.IsNullOrEmpty(riftGate.StatusNotice))
            {
                float tw = Mathf.Min(680f, Screen.width - 40f);
                GUI.Box(new Rect((Screen.width - tw) * 0.5f, Screen.height - 86f, tw, 50f), riftGate.StatusNotice, _centerBannerStyle);
            }
            else if (inputMonitor != null && inputMonitor.ToastTimer > 0f && !string.IsNullOrEmpty(inputMonitor.LastToastMessage))
            {
                float tw = Mathf.Min(480f, Screen.width - 40f);
                GUI.Box(new Rect((Screen.width - tw) * 0.5f, Screen.height - 80f, tw, 44f), inputMonitor.LastToastMessage, _centerBannerStyle);
            }

            if (combat != null && (combat.IsVictory || combat.IsDefeat))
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
                    new Rect((Screen.width - bw) * 0.5f, Screen.height - 220f, bw, 58f),
                    "CLICK THE ARENA OR PRESS ANY CONTROLLER BUTTON TO PLAY",
                    _centerBannerStyle);
            }

            DrawRiftWarpOverlay();
        }

        private void DrawTopLeftStatus()
        {
            GUILayout.BeginArea(new Rect(14f, 14f, 400f, 128f), _panelStyle);
            GUILayout.BeginHorizontal();
            string headerLabel = isBossArenaScene && RiftRunContext.HasActiveRun ? RiftRunContext.ArenaDisplayName : sceneBannerTitle;
            GUILayout.Label(headerLabel, _titleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(_isPaused ? "Resume" : "Settings", _buttonStyle, GUILayout.Width(80f)))
                SetPaused(!_isPaused);
            GUILayout.EndHorizontal();

            if (perfMonitor != null)
            {
                GUIStyle fs = perfMonitor.CurrentFps >= 55f ? _okStyle : _warnStyle;
                GUILayout.Label($"FPS: {perfMonitor.CurrentFps:F1} ({perfMonitor.AverageFrameMs:F1} ms)  |  State: {(heroAnimator != null ? heroAnimator.CurrentState.ToString() : "-")}", fs);
            }
            GUILayout.Label($"Camera: {(cameraRig != null ? cameraRig.ActiveModeSummary : "-")}", _labelStyle);
            GUILayout.Label($"Input: {(inputMonitor != null ? inputMonitor.ActiveSourceLabel : "-")}", _smallMutedStyle);
            GUILayout.EndArea();
        }

        private void DrawCoopSquadPanel()
        {
            float w = 348f;
            float h = 152f;
            // Anchor cleanly to bottom-right above Fullscreen button so it NEVER touches the top-center Boss HP bar (HUD-004 fix)!
            float y = Mathf.Max(140f, Screen.height - h - 56f);
            GUILayout.BeginArea(new Rect(Screen.width - w - 14f, y, w, h), _panelStyle);
            string aggroTag = combat != null ? $"  |  AGGRO: {combat.ActiveAggroTargetLabel}" : "";
            GUILayout.Label($"3P CO-OP RAID (+30% DMG){aggroTag}", _titleStyle);
            GUILayout.Space(2f);
            GUILayout.Label($"YOU (Space-Raider):  {Mathf.RoundToInt(combat.PlayerDamageDealt)} DMG  (x{combat.ComboHits})", _okStyle);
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
            float w = 472f;
            float h = isBossArenaScene && combat != null ? 168f : 132f;
            GUILayout.BeginArea(new Rect(14f, Screen.height - h - 14f, w, h), _panelStyle);

            if (isBossArenaScene && combat != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label($"HP {Mathf.CeilToInt(combat.HeroHp)}/{Mathf.RoundToInt(combat.HeroMaxHp)}", _okStyle, GUILayout.Width(96f));
                Rect hpR = GUILayoutUtility.GetRect(130f, 13f);
                GUI.DrawTexture(hpR, _barBgTex);
                GUI.DrawTexture(new Rect(hpR.x, hpR.y, hpR.width * (combat.HeroHp / combat.HeroMaxHp), hpR.height), _greenTex);

                GUILayout.Space(10f);
                GUILayout.Label($"SHD {Mathf.CeilToInt(combat.HeroShield)}", _titleStyle, GUILayout.Width(68f));
                Rect shR = GUILayoutUtility.GetRect(110f, 13f);
                GUI.DrawTexture(shR, _barBgTex);
                GUI.DrawTexture(new Rect(shR.x, shR.y, shR.width * (combat.HeroShield / combat.HeroMaxShield), shR.height), _cyanTex);
                GUILayout.EndHorizontal();

                GUILayout.Space(2f);
                GUILayout.BeginHorizontal();
                GUILayout.Label(combat.NovaCooldown01 >= 0.99f ? "RIFT NOVA [Q/R1]: READY" : "RIFT NOVA: CHARGING",
                    combat.NovaCooldown01 >= 0.99f ? _warnStyle : _smallMutedStyle, GUILayout.Width(190f));
                Rect nvR = GUILayoutUtility.GetRect(245f, 11f);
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
                Rect barRect = GUILayoutUtility.GetRect(140f, 12f);
                GUI.DrawTexture(barRect, _barBgTex);
                GUI.DrawTexture(new Rect(barRect.x, barRect.y, barRect.width * heroMotor.DodgeCooldownNormalized, barRect.height),
                    heroMotor.IsInvulnerable ? _amberTex : _cyanTex);
                GUILayout.Space(10f);
                if (heroMotor.IsSlowed)
                {
                    GUILayout.Label("SNARED (ROLL!)", _warnStyle, GUILayout.Width(130f));
                }
                else
                {
                    bool airReady = heroMotor.AirJumpsRemaining > 0;
                    GUILayout.Label(airReady ? "2x JUMP: READY" : "2x JUMP: USED", airReady ? _okStyle : _smallMutedStyle, GUILayout.Width(130f));
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
            InputGlyphSet glyphs = inputMonitor != null ? inputMonitor.ActiveGlyphSet : InputGlyphSet.KeyboardMouse;
            if (glyphs == InputGlyphSet.PlayStation)
            {
                GUILayout.Label("L-Stick: Move  |  R-Stick: Camera  |  Cross: Jump / 2x Jump", _labelStyle);
                GUILayout.Label("Circle: Dodge Roll  |  Square: Rifle Bash  |  Triangle: Lock-On", _labelStyle);
                GUILayout.Label("L2: Aim  |  R2: Plasma Rifle  |  R1: Rift Nova  |  Options: Pause", _smallMutedStyle);
            }
            else if (glyphs == InputGlyphSet.Xbox)
            {
                GUILayout.Label("L-Stick: Move  |  R-Stick: Camera  |  A: Jump / 2x Jump", _labelStyle);
                GUILayout.Label("B: Dodge Roll  |  X: Rifle Bash  |  Y: Boss Lock-On", _labelStyle);
                GUILayout.Label("LT: Aim  |  RT: Plasma Rifle  |  RB: Rift Nova  |  Menu: Pause", _smallMutedStyle);
            }
            else
            {
                GUILayout.Label("WASD: Move  |  Mouse: Camera  |  Space: Jump / 2x Jump", _labelStyle);
                GUILayout.Label("Shift: Dodge Roll  |  F: Rifle Bash  |  Tab / MMB: Boss Lock-On", _labelStyle);
                GUILayout.Label("LMB: Plasma Rifle  |  RMB: OTS Aim  |  Q: Rift Nova  |  P: Settings", _smallMutedStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawBossArenaBanner()
        {
            float bw = Mathf.Min(540f, Screen.width - 760f);
            if (bw < 380f) bw = 390f;
            bool hasMod = !string.IsNullOrEmpty(RiftRunContext.ChaosModifierLabel);
            bool hasAttackCallout = combat != null && combat.BossAttackCalloutTimer > 0f && !string.IsNullOrEmpty(combat.ActiveBossAttackCallout);
            float bh = 74f + (hasMod ? 18f : 0f) + (hasAttackCallout ? 22f : 0f);
            float bx = (Screen.width - bw) * 0.5f;
            float by = Screen.width < 1220f ? 150f : 14f;

            GUILayout.BeginArea(new Rect(bx, by, bw, bh), _panelStyle);
            string bossCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossVariantCode : "1A";
            string bossName = RiftRunContext.HasActiveRun ? RiftRunContext.BossDisplayName : "CAPTAIN SCRAPBEARD";
            string bossSub = RiftRunContext.HasActiveRun ? RiftRunContext.BossSubtitle : "Dread Steampunk Pirate Captain";
            string raidBadge = (combat != null && combat.IsCoopActive) ? " [3P RAID]" : "";
            string phaseTag = combat != null ? $"  —  PHASE {combat.BossPhase}{raidBadge}" : "";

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
            string hpTxt = combat != null ? $"{bossSub}   ({Mathf.CeilToInt(combat.BossHp)} / {Mathf.RoundToInt(combat.BossMaxHp)} HP)" : bossSub;
            GUILayout.Label(hpTxt, subStyle);
            if (hasAttackCallout)
            {
                GUIStyle atkStyle = new GUIStyle(_warnStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
                atkStyle.normal.textColor = new Color(1.0f, 0.48f, 0.18f);
                GUILayout.Label(combat.ActiveBossAttackCallout, atkStyle);
            }
            if (hasMod)
            {
                GUIStyle modStyle = new GUIStyle(_okStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 11 };
                GUILayout.Label(RiftRunContext.ChaosModifierLabel, modStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawRiftGateSelectorPanel()
        {
            if (riftGate == null || riftGate.CurrentWorld == null) return;
            RiftWorldDefinition world = riftGate.CurrentWorld;
            bool inInteract = riftGate.IsInInteractRange;
            float w = 382f;

            if (riftGate.isReturnToHubGate)
            {
                float rh = inInteract ? 152f : 110f;
                GUILayout.BeginArea(new Rect(Screen.width - w - 14f, 14f, w, rh), _panelStyle);
                Color pc = GUI.color; GUI.color = world.edgeColor;
                GUI.DrawTexture(GUILayoutUtility.GetRect(w - 24f, 4f), _whiteTex);
                GUI.color = pc;
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("RETURN RIFT GATE", _titleStyle);
                GUILayout.FlexibleSpace();
                GUILayout.Label(inInteract ? "READY" : "SOUTH GATE", inInteract ? _okStyle : _smallMutedStyle);
                GUILayout.EndHorizontal();
                GUILayout.Label("Approach South Rift Gate (or Settings -> Return to Hub) to select another dimension.", _smallMutedStyle);
                if (inInteract)
                {
                    GUILayout.Space(4f);
                    if (GUILayout.Button("Return to Sanctuary Hub  (E)", _activeButtonStyle))
                        riftGate.BeginEnterSelectedWorld();
                }
                GUILayout.EndArea();
                return;
            }

            bool hasAlternating = !world.isRandomizedChaosMode && world.bossVariants != null && world.bossVariants.Count > 1;
            float h = inInteract ? 326f : 300f;
            GUILayout.BeginArea(new Rect(Screen.width - w - 14f, 14f, w, h), _panelStyle);

            Color prevCol = GUI.color; GUI.color = world.edgeColor;
            GUI.DrawTexture(GUILayoutUtility.GetRect(w - 24f, 4f), _whiteTex);
            GUI.color = prevCol;

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"RIFT GATE  [{riftGate.CurrentWorldIndex + 1}/{riftGate.WorldCount}]", _smallMutedStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(inInteract ? "PORTAL ATTUNED" : (riftGate.IsInPresenceRange ? "ENERGY REACTING" : "APPROACH PORTAL"),
                inInteract ? _okStyle : _smallMutedStyle);
            GUILayout.EndHorizontal();

            GUIStyle worldNameStyle = new GUIStyle(_titleStyle) { fontSize = 17 };
            worldNameStyle.normal.textColor = Color.Lerp(world.edgeColor, Color.white, 0.35f);
            GUILayout.Label(world.displayName, worldNameStyle);
            GUILayout.Label(world.biomeTag, _smallMutedStyle);

            // Alternating Boss Preview + widened Swap A/B button
            if (hasAlternating)
            {
                BossVariantEntry nextBoss = RiftRunContext.PeekNextBossVariant(world);
                GUILayout.Space(3f);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Boss [{nextBoss.variantCode}]: {nextBoss.displayName}", _warnStyle);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Swap A/B", _buttonStyle, GUILayout.Width(88f)))
                    RiftRunContext.CycleNextBossVariant(world);
                GUILayout.EndHorizontal();
            }
            else if (!world.isRandomizedChaosMode)
            {
                BossVariantEntry b = RiftRunContext.PeekNextBossVariant(world);
                if (b != null) GUILayout.Label($"Boss [{b.variantCode}]: {b.displayName}", _warnStyle);
            }

            // Solo vs 3-Player Co-Op Squad Mode Toggle (available on Chaos Rift AND all 4 main worlds!)
            GUILayout.Space(3f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Raid Squad:", _smallMutedStyle, GUILayout.Width(82f));
            if (GUILayout.Button("3P Co-Op Squad", RiftRunContext.IsCoopSquadEnabled ? _activeButtonStyle : _buttonStyle))
                RiftRunContext.IsCoopSquadEnabled = true;
            if (GUILayout.Button("Solo", !RiftRunContext.IsCoopSquadEnabled ? _activeButtonStyle : _buttonStyle, GUILayout.Width(68f)))
                RiftRunContext.IsCoopSquadEnabled = false;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label(world.description, _labelStyle);

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< Prev", _buttonStyle, GUILayout.Width(74f))) riftGate.SelectPreviousWorld();
            if (GUILayout.Button("Next >", _buttonStyle, GUILayout.Width(74f))) riftGate.SelectNextWorld();
            GUILayout.Space(6f);
            GUI.enabled = inInteract && !riftGate.IsEnteringRift;
            if (GUILayout.Button(inInteract ? "Enter Rift" : "Walk Closer", inInteract ? _activeButtonStyle : _buttonStyle))
                riftGate.BeginEnterSelectedWorld();
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.Label("1-5 or [ / ]: Switch World  |  E: Enter Rift (All 5 Portals Active!)", _smallMutedStyle);
            GUILayout.EndArea();
        }

        private void DrawAimCrosshair()
        {
            if (cameraRig == null || (inputMonitor != null && !inputMonitor.HasUserInteracted)) return;
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float gap = cameraRig.IsAiming ? 5f : 9f;
            float len = cameraRig.IsAiming ? 9f : 6f;
            GUI.DrawTexture(new Rect(cx - gap - len, cy - 1f, len, 2f), _cyanTex);
            GUI.DrawTexture(new Rect(cx + gap, cy - 1f, len, 2f), _cyanTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy - gap - len, 2f, len), _cyanTex);
            GUI.DrawTexture(new Rect(cx - 1f, cy + gap, 2f, len), _cyanTex);
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), _amberTex);
        }

        private void DrawBossLockOnMarker()
        {
            if (cameraRig == null || cameraRig.CurrentLockTarget == null || cameraRig.targetCamera == null) return;
            Vector3 screenPos = cameraRig.targetCamera.WorldToScreenPoint(cameraRig.CurrentLockTarget.AimWorldPosition);
            if (screenPos.z <= 0.1f) return;

            float sx = screenPos.x;
            float sy = Screen.height - screenPos.y;
            float r = 20f + Mathf.Sin(Time.time * 8f) * 2.2f;

            GUI.DrawTexture(new Rect(sx - r, sy - r, 11f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx - r, sy - r, 3f, 11f), _amberTex);
            GUI.DrawTexture(new Rect(sx + r - 11f, sy - r, 11f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx + r - 3f, sy - r, 3f, 11f), _amberTex);
            GUI.DrawTexture(new Rect(sx - r, sy + r - 3f, 11f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx - r, sy + r - 11f, 3f, 11f), _amberTex);
            GUI.DrawTexture(new Rect(sx + r - 11f, sy + r - 3f, 11f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx + r - 3f, sy + r - 11f, 3f, 11f), _amberTex);
            GUI.DrawTexture(new Rect(sx - 2f, sy - 2f, 4f, 4f), _cyanTex);
            GUI.Label(new Rect(sx - 180f, sy - r - 26f, 360f, 24f), cameraRig.CurrentLockTarget.displayName, _lockLabelStyle);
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
                GUI.Label(new Rect(sp.x - 50f, Screen.height - sp.y - 14f, 100f, 28f), p.text, _popupStyle);
            }
        }

        private void DrawVictoryDefeatModal()
        {
            float mw = 480f;
            float mh = combat.IsDefeat ? 315f : 285f;
            GUILayout.BeginArea(new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh), _modalStyle);
            GUILayout.Label(combat.IsVictory ? "BOSS DEFEATED — VICTORY!" : "HERO DOWN — DEFEAT", _headerStyle);
            GUILayout.Space(8f);
            GUILayout.Label($"Encounter: [{RiftRunContext.ActiveBossVariantCode}] {RiftRunContext.BossDisplayName}", _warnStyle);
            if (combat.IsDefeat && !string.IsNullOrEmpty(combat.LastDamageSourceDescription))
            {
                GUILayout.Label($"Slain By: {combat.LastDamageSourceDescription}", _labelStyle);
            }
            GUILayout.Label($"Clear Time: {combat.RunElapsedSeconds:F1}s   |   Your Damage: {Mathf.RoundToInt(combat.PlayerDamageDealt)}", _labelStyle);
            if (combat.IsCoopActive && combat.coopBots != null)
            {
                GUILayout.Space(4f);
                for (int i = 0; i < combat.coopBots.Length; i++)
                {
                    if (combat.coopBots[i] != null && combat.coopBots[i].gameObject.activeInHierarchy)
                        GUILayout.Label($"[BOT] {combat.coopBots[i].callsign}: {Mathf.RoundToInt(combat.coopBots[i].totalDamageDealt)} DMG", _smallMutedStyle);
                }
            }
            GUILayout.Space(16f);
            GUILayout.BeginHorizontal();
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
            GUILayout.BeginArea(new Rect(Screen.width - w - 14f, 326f, w, h), _panelStyle);
            GUILayout.Label("Live Input Diagnostics", _titleStyle);
            InputSnapshot s = inputMonitor.Current;
            GUILayout.Label($"Gamepad: {inputMonitor.ActiveGamepadName}", inputMonitor.HasActiveGamepad ? _okStyle : _warnStyle);
            GUILayout.Label($"Move: ({s.Move.x:F2}, {s.Move.y:F2}) | Look: ({s.LookStick.x:F2}, {s.LookStick.y:F2})", _labelStyle);
            GUILayout.Label($"Aim: {s.AimAnalog:F2} | Shoot: {s.ShootAnalog:F2} | Jump: {s.JumpHeld}", _smallMutedStyle);
            GUILayout.EndArea();
        }

        private void DrawRiftWarpOverlay()
        {
            if (riftGate == null || riftGate.WarpOverlayAlpha <= 0.01f) return;
            Color prev = GUI.color;
            Color tint = Color.Lerp(riftGate.WarpOverlayColor, Color.black, 0.35f);
            tint.a = riftGate.WarpOverlayAlpha * 0.94f;
            GUI.color = tint;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _whiteTex);

            GUI.color = new Color(1f, 1f, 1f, riftGate.WarpOverlayAlpha);
            GUIStyle warpTitle = new GUIStyle(_headerStyle) { fontSize = 30 };
            warpTitle.normal.textColor = Color.white;
            GUIStyle warpSub = new GUIStyle(_headerStyle) { fontSize = 16 };
            warpSub.normal.textColor = Color.Lerp(riftGate.WarpOverlayColor, Color.white, 0.65f);
            GUI.Label(new Rect(0f, Screen.height * 0.42f, Screen.width, 46f), riftGate.WarpHeadline, warpTitle);
            GUI.Label(new Rect(0f, Screen.height * 0.42f + 46f, Screen.width, 30f), riftGate.WarpSubline, warpSub);
            GUI.color = prev;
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
