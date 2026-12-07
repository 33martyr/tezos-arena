using UnityEngine;
using TezosArena.Core;
using TezosArena.Input;

namespace TezosArena.UI
{
    /// <summary>
    /// Self-contained Milestone 1 WebGL telemetry and DualShock/Xbox input verification HUD.
    /// Uses IMGUI intentionally so the first WebGL smoke build has zero font/asset dependencies.
    /// </summary>
    public sealed class SmokeTestHud : MonoBehaviour
    {
        public PerformanceMonitor perfMonitor;
        public TezosInputMonitor inputMonitor;

        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _labelStyle;
        private GUIStyle _okStyle;
        private GUIStyle _warnStyle;
        private GUIStyle _bannerStyle;
        private Texture2D _panelTex;
        private Texture2D _bannerTex;

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            _panelTex = MakeSolidTexture(new Color(0.06f, 0.08f, 0.14f, 0.86f));
            _bannerTex = MakeSolidTexture(new Color(0.05f, 0.07f, 0.13f, 0.92f));

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(12, 12, 10, 10)
            };
            _boxStyle.normal.background = _panelTex;

            _titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                fontStyle = FontStyle.Bold
            };
            _titleStyle.normal.textColor = new Color(0.14f, 0.85f, 0.94f);

            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true
            };
            _labelStyle.normal.textColor = new Color(0.92f, 0.95f, 1f);

            _okStyle = new GUIStyle(_labelStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _okStyle.normal.textColor = new Color(0.20f, 0.88f, 0.45f);

            _warnStyle = new GUIStyle(_labelStyle)
            {
                fontStyle = FontStyle.Bold
            };
            _warnStyle.normal.textColor = new Color(0.98f, 0.68f, 0.15f);

            _bannerStyle = new GUIStyle(GUI.skin.box)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 18,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                padding = new RectOffset(20, 20, 16, 16)
            };
            _bannerStyle.normal.background = _bannerTex;
            _bannerStyle.normal.textColor = Color.white;
        }

        private static Texture2D MakeSolidTexture(Color c)
        {
            Texture2D tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, c);
            tex.Apply();
            return tex;
        }

        private void OnDestroy()
        {
            if (_panelTex != null) Destroy(_panelTex);
            if (_bannerTex != null) Destroy(_bannerTex);
        }

        private void OnGUI()
        {
            EnsureStyles();

            // Left panel: Engine, GPU & Performance Telemetry
            GUILayout.BeginArea(new Rect(14, 14, 380, 275), _boxStyle);
            GUILayout.Label("TEZOS ARENA — M1 WebGL Smoke Test", _titleStyle);
            GUILayout.Space(4);
            GUILayout.Label($"Unity: {Application.unityVersion} | Platform: {Application.platform}", _labelStyle);
            GUILayout.Label($"Graphics API: {SystemInfo.graphicsDeviceType}", _labelStyle);
            GUILayout.Label($"GPU: {SystemInfo.graphicsDeviceName}", _labelStyle);

            if (perfMonitor != null)
            {
                GUIStyle fpsStyle = perfMonitor.CurrentFps >= 55f ? _okStyle : _warnStyle;
                GUILayout.Label(
                    $"FPS: {perfMonitor.CurrentFps:F1} ({perfMonitor.AverageFrameMs:F2} ms avg | {perfMonitor.WorstFrameMs:F1} ms worst)",
                    fpsStyle);
            }

            if (inputMonitor != null)
            {
                GUILayout.Space(4);
                GUILayout.Label($"Active Source: {inputMonitor.ActiveSourceLabel}", _labelStyle);
                GUILayout.Label(
                    $"Gamepad: {inputMonitor.ActiveGamepadName}",
                    inputMonitor.HasActiveGamepad ? _okStyle : _warnStyle);
                GUILayout.Label("Move: Left Stick / WASD | Orbit: Right Stick / RMB Drag", _labelStyle);
                GUILayout.Label("Jump: Cross/A/Space | Dodge: Circle/B/Shift", _labelStyle);
            }
            GUILayout.EndArea();

            // Right panel: Live Unity Input System DualShock / Xbox Diagnostics
            if (inputMonitor != null)
            {
                float panelW = 360f;
                GUILayout.BeginArea(new Rect(Screen.width - panelW - 14f, 14f, panelW, 430f), _boxStyle);
                GUILayout.Label("Unity Input System Diagnostics", _titleStyle);
                GUILayout.Space(4);

                InputSnapshot s = inputMonitor.Current;
                GUILayout.Label($"Left Stick (Move):  ({s.Move.x:F2}, {s.Move.y:F2})", _labelStyle);
                GUILayout.Label($"Right Stick (Look): ({s.Look.x:F2}, {s.Look.y:F2})", _labelStyle);

                GUILayout.BeginHorizontal();
                GUILayout.Label($"Dead Zone: {inputMonitor.stickDeadZone:F2}", _labelStyle, GUILayout.Width(115));
                inputMonitor.stickDeadZone = GUILayout.HorizontalSlider(inputMonitor.stickDeadZone, 0f, 0.35f);
                GUILayout.EndHorizontal();

                GUILayout.Space(4);
                DrawActionRow("Jump (Cross / A / Space)", s.JumpHeld ? 1f : 0f);
                DrawActionRow("Dodge (Circle / B / Shift)", s.DodgePressed ? 1f : 0f);
                DrawActionRow("Melee (Square / X / F)", s.MeleeHeld ? 1f : 0f);
                DrawActionRow("Lock-On (Triangle / Y / Tab)", s.LockOnPressed ? 1f : 0f);
                DrawActionRow("Special (R1 / RB / Q)", s.SpecialHeld ? 1f : 0f);
                DrawActionRow("Aim OTS (L2 / LT / RMB)", s.AimAnalog);
                DrawActionRow("Shoot (R2 / RT / LMB)", s.ShootAnalog);
                DrawActionRow("Pause (Options / Start / Esc)", s.PausePressed ? 1f : 0f);

                GUILayout.Space(6);
                GUILayout.Label("Controller Device Log:", _titleStyle);
                var events = inputMonitor.DeviceEvents;
                for (int i = 0; i < events.Count && i < 4; i++)
                {
                    GUILayout.Label(events[i], _labelStyle);
                }
                GUILayout.EndArea();

                // Browser focus / Gamepad anti-fingerprinting unlock prompt
                if (!inputMonitor.HasUserInteracted)
                {
                    float bw = Mathf.Min(560f, Screen.width - 40f);
                    float bh = 74f;
                    GUI.Box(
                        new Rect((Screen.width - bw) * 0.5f, Screen.height - bh - 28f, bw, bh),
                        "PRESS ANY BUTTON ON YOUR DUALSHOCK / XBOX CONTROLLER OR CLICK TO UNLOCK BROWSER INPUT",
                        _bannerStyle);
                }
            }
        }

        private void DrawActionRow(string label, float value)
        {
            bool active = value > 0.1f;
            GUILayout.BeginHorizontal();
            GUILayout.Label(label, active ? _okStyle : _labelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label(active ? $"ACTIVE ({value:F2})" : $"{value:F2}", active ? _okStyle : _labelStyle);
            GUILayout.EndHorizontal();
        }
    }
}
