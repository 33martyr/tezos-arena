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
    /// Milestone 2 Gameplay HUD, dynamic PlayStation/Xbox/KB+M glyph legend,
    /// OTS Aim reticle, screen-projected Boss Lock-On marker, Pause & Settings Menu,
    /// and browser-safe Pointer Lock / Gamepad unlock management.
    /// </summary>
    public sealed class TestArenaHud : MonoBehaviour
    {
        public PerformanceMonitor perfMonitor;
        public TezosInputMonitor inputMonitor;
        public HeroCharacterMotor heroMotor;
        public HeroProceduralAnimator heroAnimator;
        public ThirdPersonCameraRig cameraRig;
        public RiftGateController riftGate;
        public bool isBossArenaScene = false;
        public string sceneBannerTitle = "TEZOS ARENA — Hub (M2)";

        private GameSettings _settings;
        private bool _isPaused;
        private bool _wasPointerLocked;
        private float _pointerLockHeldTime;
        private float _suppressLockClickTimer;

        private Texture2D _panelBg;
        private Texture2D _modalBg;
        private Texture2D _cyanTex;
        private Texture2D _amberTex;
        private Texture2D _purpleTex;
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

        private void Awake()
        {
            _settings = GameSettings.Load();
            if (cameraRig != null)
            {
                cameraRig.Initialize(_settings);
            }
        }

        private void OnEnable()
        {
            if (inputMonitor != null)
            {
                inputMonitor.OnBrowserFocusChanged += HandleFocusChanged;
            }
        }

        private void OnDisable()
        {
            if (inputMonitor != null)
            {
                inputMonitor.OnBrowserFocusChanged -= HandleFocusChanged;
            }
        }

        private void HandleFocusChanged(bool hasFocus)
        {
            if (!hasFocus && !_isPaused && inputMonitor != null && inputMonitor.HasUserInteracted)
            {
                SetPaused(true);
            }
        }

        private void SetPaused(bool paused)
        {
            _isPaused = paused;
            if (heroMotor != null) heroMotor.IsPaused = paused;
            if (cameraRig != null) cameraRig.IsPaused = paused;
            if (riftGate != null) riftGate.IsPaused = paused;

            if (paused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                _pointerLockHeldTime = 0f;
            }
            else
            {
                // Do not call Cursor.lockState = Locked inside OnGUI; suppress same-frame click lock
                // so WebGL Pointer Lock only triggers on an intentional focused canvas click in Update().
                _suppressLockClickTimer = 0.20f;
            }
        }

        private void Update()
        {
            if (inputMonitor == null) return;

            if (_suppressLockClickTimer > 0f)
            {
                _suppressLockClickTimer = Mathf.Max(0f, _suppressLockClickTimer - Time.unscaledDeltaTime);
            }

            InputSnapshot snap = inputMonitor.Current;

            // Pause toggle via START / Options / Esc / P
            if (snap.PausePressed && inputMonitor.HasUserInteracted)
            {
                SetPaused(!_isPaused);
                return;
            }

            // Track how long Pointer Lock has actually been held so immediate browser rejections never auto-pause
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

            // Keep cursor visible when actively playing with a controller (no pointer lock needed)
            if (!_isPaused && inputMonitor.ActiveGlyphSet != InputGlyphSet.KeyboardMouse &&
                Cursor.lockState == CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }

            // Acquire Pointer Lock only on an intentional focused canvas click in KB+M mode
            if (!_isPaused && _suppressLockClickTimer <= 0f && Application.isFocused &&
                (riftGate == null || !riftGate.IsEnteringRift) &&
                Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Vector2 mPos = Mouse.current.position.ReadValue();
                float guiY = Screen.height - mPos.y;
                bool clickingTopLeftBtn = mPos.x < 410f && guiY < 145f;
                bool clickingRiftCard = riftGate != null && mPos.x > Screen.width - 395f && guiY < 300f;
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

            _panelBg = MakeTex(new Color(0.05f, 0.08f, 0.14f, 0.84f));
            _modalBg = MakeTex(new Color(0.06f, 0.09f, 0.16f, 0.96f));
            _cyanTex = MakeTex(new Color(0.14f, 0.85f, 0.94f, 1f));
            _amberTex = MakeTex(new Color(0.98f, 0.68f, 0.15f, 1f));
            _purpleTex = MakeTex(new Color(0.66f, 0.34f, 0.96f, 1f));
            _barBgTex = MakeTex(new Color(0.15f, 0.20f, 0.30f, 0.95f));
            _whiteTex = MakeTex(Color.white);

            _panelStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(12, 12, 10, 10) };
            _panelStyle.normal.background = _panelBg;

            _modalStyle = new GUIStyle(GUI.skin.box) { padding = new RectOffset(20, 20, 18, 18) };
            _modalStyle.normal.background = _modalBg;

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            _titleStyle.normal.textColor = new Color(0.14f, 0.85f, 0.94f);

            _headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 19, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _headerStyle.normal.textColor = new Color(0.14f, 0.85f, 0.94f);

            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            _labelStyle.normal.textColor = new Color(0.93f, 0.96f, 1f);

            _smallMutedStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _smallMutedStyle.normal.textColor = new Color(0.66f, 0.74f, 0.86f);

            _okStyle = new GUIStyle(_labelStyle) { fontStyle = FontStyle.Bold };
            _okStyle.normal.textColor = new Color(0.22f, 0.90f, 0.48f);

            _warnStyle = new GUIStyle(_labelStyle) { fontStyle = FontStyle.Bold };
            _warnStyle.normal.textColor = new Color(0.98f, 0.70f, 0.16f);

            _buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 13, fontStyle = FontStyle.Bold, padding = new RectOffset(10, 10, 6, 6) };
            _activeButtonStyle = new GUIStyle(_buttonStyle);
            _activeButtonStyle.normal.textColor = new Color(0.14f, 0.90f, 0.98f);

            _centerBannerStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 16,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                padding = new RectOffset(18, 18, 14, 14)
            };
            _centerBannerStyle.normal.background = _modalBg;
            _centerBannerStyle.normal.textColor = Color.white;

            _lockLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            _lockLabelStyle.normal.textColor = new Color(0.98f, 0.76f, 0.18f);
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
            if (_cyanTex != null) Destroy(_cyanTex);
            if (_amberTex != null) Destroy(_amberTex);
            if (_purpleTex != null) Destroy(_purpleTex);
            if (_barBgTex != null) Destroy(_barBgTex);
            if (_whiteTex != null) Destroy(_whiteTex);
        }

        private void OnGUI()
        {
            EnsureStyles();

            DrawTopLeftStatus();
            DrawBottomLeftMobilityAndControls();
            if (isBossArenaScene)
            {
                DrawBossArenaBanner();
            }
            DrawRiftGateSelectorPanel();

            if (!_isPaused)
            {
                DrawAimCrosshair();
                DrawBossLockOnMarker();
            }

            if (_settings != null && _settings.showDiagnostics)
            {
                DrawDiagnosticsDrawer();
            }

            // Place transient status/toast banners cleanly at bottom-center so they never overlap top HUD cards
            if (riftGate != null && riftGate.StatusNoticeTimer > 0f && !string.IsNullOrEmpty(riftGate.StatusNotice))
            {
                float tw = Mathf.Min(680f, Screen.width - 40f);
                GUI.Box(new Rect((Screen.width - tw) * 0.5f, Screen.height - 86f, tw, 54f), riftGate.StatusNotice, _centerBannerStyle);
            }
            else if (inputMonitor != null && inputMonitor.ToastTimer > 0f && !string.IsNullOrEmpty(inputMonitor.LastToastMessage))
            {
                float tw = Mathf.Min(480f, Screen.width - 40f);
                GUI.Box(new Rect((Screen.width - tw) * 0.5f, Screen.height - 80f, tw, 44f), inputMonitor.LastToastMessage, _centerBannerStyle);
            }

            if (_isPaused)
            {
                DrawPauseSettingsModal();
            }
            else if (inputMonitor != null && !inputMonitor.HasUserInteracted)
            {
                float bw = Mathf.Min(590f, Screen.width - 40f);
                GUI.Box(
                    new Rect((Screen.width - bw) * 0.5f, Screen.height - 210f, bw, 64f),
                    "CLICK THE ARENA OR PRESS ANY BUTTON ON YOUR DUALSHOCK / XBOX CONTROLLER TO PLAY",
                    _centerBannerStyle);
            }

            DrawRiftWarpOverlay();
        }

        private void DrawTopLeftStatus()
        {
            GUILayout.BeginArea(new Rect(14f, 14f, 400f, 134f), _panelStyle);
            GUILayout.BeginHorizontal();
            string headerLabel = isBossArenaScene && RiftRunContext.HasActiveRun
                ? RiftRunContext.ArenaDisplayName
                : sceneBannerTitle;
            GUILayout.Label(headerLabel, _titleStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button(_isPaused ? "Resume" : "Settings", _buttonStyle, GUILayout.Width(82f)))
            {
                SetPaused(!_isPaused);
            }
            GUILayout.EndHorizontal();

            if (perfMonitor != null)
            {
                GUIStyle fs = perfMonitor.CurrentFps >= 55f ? _okStyle : _warnStyle;
                GUILayout.Label($"FPS: {perfMonitor.CurrentFps:F1} ({perfMonitor.AverageFrameMs:F2} ms)  |  State: {(heroAnimator != null ? heroAnimator.CurrentState.ToString() : "-")}", fs);
            }

            string camLabel = cameraRig != null ? cameraRig.ActiveModeSummary : "-";
            GUILayout.Label($"Camera: {camLabel}", _labelStyle);

            string devLabel = inputMonitor != null ? inputMonitor.ActiveSourceLabel : "-";
            GUILayout.Label($"Input: {devLabel}", _smallMutedStyle);
            GUILayout.EndArea();
        }

        private void DrawBottomLeftMobilityAndControls()
        {
            float w = 460f;
            float h = 132f;
            GUILayout.BeginArea(new Rect(14f, Screen.height - h - 14f, w, h), _panelStyle);

            if (heroMotor != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(
                    heroMotor.IsInvulnerable ? "DODGE: I-FRAME ACTIVE" : (heroMotor.DodgeCooldownNormalized >= 0.99f ? "DODGE: READY" : "DODGE: COOLING"),
                    heroMotor.IsInvulnerable ? _warnStyle : (heroMotor.DodgeCooldownNormalized >= 0.99f ? _okStyle : _smallMutedStyle),
                    GUILayout.Width(170f));

                Rect barRect = GUILayoutUtility.GetRect(115f, 14f);
                GUI.DrawTexture(barRect, _barBgTex);
                GUI.DrawTexture(
                    new Rect(barRect.x, barRect.y, barRect.width * heroMotor.DodgeCooldownNormalized, barRect.height),
                    heroMotor.IsInvulnerable ? _amberTex : _cyanTex);

                GUILayout.Space(10f);
                bool airReady = heroMotor.AirJumpsRemaining > 0;
                GUILayout.Label(airReady ? "2x JUMP: READY" : "2x JUMP: USED", airReady ? _okStyle : _smallMutedStyle, GUILayout.Width(130f));
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
            InputGlyphSet glyphs = inputMonitor != null ? inputMonitor.ActiveGlyphSet : InputGlyphSet.KeyboardMouse;
            if (glyphs == InputGlyphSet.PlayStation)
            {
                GUILayout.Label("L-Stick: Move  |  R-Stick: Camera  |  Cross: Jump / 2x Jump", _labelStyle);
                GUILayout.Label("Circle: Dodge  |  Square: Wrench  |  Triangle: Boss Lock-On", _labelStyle);
                GUILayout.Label("L2: OTS Aim  |  R2: Shoot  |  R1: Special  |  Options: Settings", _smallMutedStyle);
            }
            else if (glyphs == InputGlyphSet.Xbox)
            {
                GUILayout.Label("L-Stick: Move  |  R-Stick: Camera  |  A: Jump / 2x Jump", _labelStyle);
                GUILayout.Label("B: Dodge  |  X: Wrench  |  Y: Boss Lock-On", _labelStyle);
                GUILayout.Label("LT: OTS Aim  |  RT: Shoot  |  RB: Special  |  Menu: Settings", _smallMutedStyle);
            }
            else
            {
                GUILayout.Label("WASD: Move  |  Mouse: Free Camera  |  Space: Jump / 2x Jump", _labelStyle);
                GUILayout.Label("Shift: Dodge  |  F: Wrench  |  Tab / MMB: Boss Lock-On", _labelStyle);
                GUILayout.Label("RMB: OTS Aim  |  LMB: Shoot  |  Q: Special  |  Esc / P: Settings", _smallMutedStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawAimCrosshair()
        {
            if (cameraRig == null || !cameraRig.IsAiming) return;

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            float gap = 5f;
            float len = 9f;
            float thick = 2f;

            GUI.DrawTexture(new Rect(cx - gap - len, cy - thick * 0.5f, len, thick), _cyanTex);
            GUI.DrawTexture(new Rect(cx + gap, cy - thick * 0.5f, len, thick), _cyanTex);
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - gap - len, thick, len), _cyanTex);
            GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + gap, thick, len), _cyanTex);
            GUI.DrawTexture(new Rect(cx - 1.5f, cy - 1.5f, 3f, 3f), _amberTex);
        }

        private void DrawBossLockOnMarker()
        {
            if (cameraRig == null || cameraRig.CurrentLockTarget == null || cameraRig.targetCamera == null) return;

            Vector3 worldPos = cameraRig.CurrentLockTarget.AimWorldPosition;
            Vector3 screenPos = cameraRig.targetCamera.WorldToScreenPoint(worldPos);
            if (screenPos.z <= 0.1f) return;

            float sx = screenPos.x;
            float sy = Screen.height - screenPos.y;
            float r = 18f + Mathf.Sin(Time.time * 8f) * 2f;

            // Corner lock brackets around boss target core
            GUI.DrawTexture(new Rect(sx - r, sy - r, 10f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx - r, sy - r, 3f, 10f), _amberTex);

            GUI.DrawTexture(new Rect(sx + r - 10f, sy - r, 10f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx + r - 3f, sy - r, 3f, 10f), _amberTex);

            GUI.DrawTexture(new Rect(sx - r, sy + r - 3f, 10f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx - r, sy + r - 10f, 3f, 10f), _amberTex);

            GUI.DrawTexture(new Rect(sx + r - 10f, sy + r - 3f, 10f, 3f), _amberTex);
            GUI.DrawTexture(new Rect(sx + r - 3f, sy + r - 10f, 3f, 10f), _amberTex);

            GUI.DrawTexture(new Rect(sx - 2f, sy - 2f, 4f, 4f), _cyanTex);
            GUI.Label(new Rect(sx - 180f, sy - r - 26f, 360f, 24f), cameraRig.CurrentLockTarget.displayName, _lockLabelStyle);
        }

        private void DrawDiagnosticsDrawer()
        {
            if (inputMonitor == null) return;

            float w = 340f;
            float h = 340f;
            float topY = riftGate != null ? 268f : 14f;
            GUILayout.BeginArea(new Rect(Screen.width - w - 14f, topY, w, h), _panelStyle);
            GUILayout.Label("Live Input Diagnostics", _titleStyle);
            InputSnapshot s = inputMonitor.Current;
            GUILayout.Label($"Gamepad: {inputMonitor.ActiveGamepadName}", inputMonitor.HasActiveGamepad ? _okStyle : _warnStyle);
            GUILayout.Label($"Move Stick: ({s.Move.x:F2}, {s.Move.y:F2})", _labelStyle);
            GUILayout.Label($"Look Stick: ({s.LookStick.x:F2}, {s.LookStick.y:F2})", _labelStyle);
            GUILayout.Label($"L2 Aim: {s.AimAnalog:F2}  |  R2 Shoot: {s.ShootAnalog:F2}", _labelStyle);
            GUILayout.Label($"Jump: {s.JumpHeld}  |  Melee: {s.MeleeHeld}  |  Special: {s.SpecialHeld}", _smallMutedStyle);
            GUILayout.Space(6f);
            GUILayout.Label("Device Event Log:", _titleStyle);
            var evs = inputMonitor.DeviceEvents;
            for (int i = 0; i < evs.Count && i < 6; i++)
            {
                GUILayout.Label(evs[i], _smallMutedStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawBossArenaBanner()
        {
            float bw = Mathf.Min(420f, Screen.width - 820f);
            if (bw < 240f) bw = 320f;
            float bh = RiftRunContext.IsChaosRandomized ? 88f : 68f;
            float bx = (Screen.width - bw) * 0.5f;
            float by = Screen.width < 1180f ? 156f : 14f;

            GUILayout.BeginArea(new Rect(bx, by, bw, bh), _panelStyle);
            string bossCode = RiftRunContext.HasActiveRun ? RiftRunContext.ActiveBossVariantCode : "1A";
            string bossName = RiftRunContext.HasActiveRun ? RiftRunContext.BossDisplayName : "ARACHNO-CORSAIR";
            string bossSub = RiftRunContext.HasActiveRun ? RiftRunContext.BossSubtitle : "Abyssal Jumping Spider Queen";

            GUIStyle bossTitle = new GUIStyle(_titleStyle) { alignment = TextAnchor.MiddleCenter, fontSize = 15 };
            bossTitle.normal.textColor = RiftRunContext.HasActiveRun
                ? Color.Lerp(RiftRunContext.PrimaryEnergyColor, Color.white, 0.35f)
                : new Color(0.98f, 0.76f, 0.22f);
            GUILayout.Label($"[{bossCode}] {bossName}", bossTitle);

            Rect hpRect = GUILayoutUtility.GetRect(bw - 24f, 10f);
            GUI.DrawTexture(hpRect, _barBgTex);
            Color prev = GUI.color;
            GUI.color = RiftRunContext.HasActiveRun ? RiftRunContext.SecondaryAccentColor : new Color(0.98f, 0.62f, 0.14f);
            GUI.DrawTexture(hpRect, _whiteTex);
            GUI.color = prev;

            GUIStyle subStyle = new GUIStyle(_smallMutedStyle) { alignment = TextAnchor.MiddleCenter };
            GUILayout.Label(bossSub, subStyle);
            if (RiftRunContext.IsChaosRandomized && !string.IsNullOrEmpty(RiftRunContext.ChaosModifierLabel))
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
            float w = 368f;

            // Inside a Boss Arena, show a compact Return Rift Gate card (expands cleanly when near the exit portal)
            if (riftGate.isReturnToHubGate)
            {
                float rh = inInteract ? 156f : 112f;
                GUILayout.BeginArea(new Rect(Screen.width - w - 14f, 14f, w, rh), _panelStyle);
                Color pc = GUI.color;
                GUI.color = world.edgeColor;
                GUI.DrawTexture(GUILayoutUtility.GetRect(w - 24f, 4f), _whiteTex);
                GUI.color = pc;
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                GUILayout.Label("RETURN RIFT GATE", _titleStyle);
                GUILayout.FlexibleSpace();
                GUILayout.Label(inInteract ? "READY" : "SOUTH RIM", inInteract ? _okStyle : _smallMutedStyle);
                GUILayout.EndHorizontal();
                GUILayout.Label("Step to the South Rift Gate (or press Settings -> Return to Hub) to pick another world.", _smallMutedStyle);
                if (inInteract)
                {
                    GUILayout.Space(4f);
                    if (GUILayout.Button("Return to Hub  (E / D-Pad Up)", _activeButtonStyle))
                    {
                        riftGate.BeginEnterSelectedWorld();
                    }
                }
                GUILayout.EndArea();
                return;
            }

            bool hasAlternatingBosses = !world.isRandomizedChaosMode && world.bossVariants != null && world.bossVariants.Count > 1;
            float h = inInteract ? (hasAlternatingBosses ? 276f : 248f) : (hasAlternatingBosses ? 246f : 212f);
            Rect area = new Rect(Screen.width - w - 14f, 14f, w, h);

            GUILayout.BeginArea(area, _panelStyle);

            // Top colored energy accent bar reflecting the selected world
            Color prevCol = GUI.color;
            GUI.color = world.edgeColor;
            Rect stripe = GUILayoutUtility.GetRect(w - 24f, 4f);
            GUI.DrawTexture(stripe, _whiteTex);
            GUI.color = prevCol;

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"RIFT GATE  [{riftGate.CurrentWorldIndex + 1}/{riftGate.WorldCount}]", _smallMutedStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(inInteract ? "PORTAL ATTUNED" : (riftGate.IsInPresenceRange ? "ENERGY REACTING" : "APPROACH PORTAL"),
                inInteract ? _okStyle : _smallMutedStyle);
            GUILayout.EndHorizontal();

            // World Name colored with destination palette
            GUIStyle worldNameStyle = new GUIStyle(_titleStyle) { fontSize = 17 };
            worldNameStyle.normal.textColor = Color.Lerp(world.edgeColor, Color.white, 0.35f);
            GUILayout.Label(world.displayName, worldNameStyle);
            GUILayout.Label(world.biomeTag, _smallMutedStyle);

            if (hasAlternatingBosses)
            {
                BossVariantEntry nextBoss = RiftRunContext.PeekNextBossVariant(world);
                GUILayout.Space(3f);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"Next Boss [{nextBoss.variantCode}]: {nextBoss.displayName}", _warnStyle);
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("Swap A/B", _buttonStyle, GUILayout.Width(74f)))
                {
                    RiftRunContext.CycleNextBossVariant(world);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
            GUILayout.Label(world.description, _labelStyle);

            GUILayout.Space(8f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("< Prev", _buttonStyle, GUILayout.Width(76f)))
            {
                riftGate.SelectPreviousWorld();
            }
            if (GUILayout.Button("Next >", _buttonStyle, GUILayout.Width(76f)))
            {
                riftGate.SelectNextWorld();
            }
            GUILayout.Space(6f);
            GUI.enabled = inInteract && !riftGate.IsEnteringRift;
            if (GUILayout.Button(inInteract ? "Enter Rift" : "Walk Closer", inInteract ? _activeButtonStyle : _buttonStyle))
            {
                riftGate.BeginEnterSelectedWorld();
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            InputGlyphSet g = inputMonitor != null ? inputMonitor.ActiveGlyphSet : InputGlyphSet.KeyboardMouse;
            string hint = g == InputGlyphSet.PlayStation
                ? (inInteract ? "D-Pad L/R: Switch World  |  D-Pad Up: Enter Rift" : "D-Pad L/R: Switch World  |  Approach to Enter")
                : g == InputGlyphSet.Xbox
                    ? (inInteract ? "D-Pad L/R: Switch World  |  D-Pad Up: Enter Rift" : "D-Pad L/R: Switch World  |  Approach to Enter")
                    : (inInteract ? "1-5 or [ / ]: Switch World  |  E / Enter: Enter Rift" : "1-5 or [ / ]: Switch World  |  Approach Portal to Enter");
            GUILayout.Label(hint, _smallMutedStyle);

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
            Rect modalRect = new Rect((Screen.width - mw) * 0.5f, (Screen.height - mh) * 0.5f, mw, mh);

            GUILayout.BeginArea(modalRect, _modalStyle);
            GUILayout.Label("PAUSED — CAMERA & CONTROLLER SETTINGS", _headerStyle);
            GUILayout.Space(10f);

            bool dirty = false;

            // Camera Mode Toggle
            GUILayout.BeginHorizontal();
            GUILayout.Label("Camera Mode:", _labelStyle, GUILayout.Width(150f));
            if (GUILayout.Button("Free Camera", _settings.cameraMode == CameraControlMode.Free ? _activeButtonStyle : _buttonStyle))
            {
                _settings.cameraMode = CameraControlMode.Free;
                dirty = true;
            }
            if (GUILayout.Button("Locked Follow", _settings.cameraMode == CameraControlMode.Locked ? _activeButtonStyle : _buttonStyle))
            {
                _settings.cameraMode = CameraControlMode.Locked;
                dirty = true;
            }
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

            if (dirty)
            {
                _settings.Save();
                _settings.NotifyChanged();
            }

            GUILayout.Space(16f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Resume Game", _activeButtonStyle, GUILayout.Height(36f)))
            {
                SetPaused(false);
            }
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
            if (GUILayout.Button("Reset Defaults", _buttonStyle, GUILayout.Height(36f)))
            {
                _settings.ResetToDefaults();
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(10f);
            GUILayout.Label("Tip: Press Y / Triangle / Tab to toggle Boss Lock-On onto the Training Totem, or hold L2 / LT / RMB for Over-the-Shoulder Aim.", _smallMutedStyle);
            GUILayout.EndArea();
        }

        private bool DrawSliderRow(string label, ref float value, float min, float max, string suffix)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, _labelStyle, GUILayout.Width(175f));
            float next = GUILayout.HorizontalSlider(value, min, max);
            GUILayout.Label($"{next:F2}{suffix}", _okStyle, GUILayout.Width(58f));
            GUILayout.EndHorizontal();

            if (!Mathf.Approximately(next, value))
            {
                value = next;
                return true;
            }
            return false;
        }
    }
}
