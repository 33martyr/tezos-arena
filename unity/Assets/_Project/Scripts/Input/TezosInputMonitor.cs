using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using TezosArena.Core;

namespace TezosArena.Input
{
    /// <summary>
    /// Normalized logical input snapshot matching TEZOS ARENA default controller & KB+M bindings.
    /// </summary>
    public struct InputSnapshot
    {
        public Vector2 Move;
        public Vector2 LookStick;
        public Vector2 LookMouseDelta;
        public Vector2 Look; // Combined look (used by M1 smoke rig; M2 camera scales stick & mouse separately)
        public bool JumpHeld;
        public bool JumpPressed;
        public bool JumpReleased;
        public bool DodgePressed;
        public bool MeleeHeld;
        public bool MeleePressed;
        public bool ShootHeld;
        public bool ShootPressed;
        public float ShootAnalog;
        public bool AimHeld;
        public float AimAnalog;
        public bool SpecialHeld;
        public bool SpecialPressed;
        public bool LockOnPressed;
        public bool PausePressed;
        public bool RiftPrevPressed;
        public bool RiftNextPressed;
        public bool RiftInteractPressed;
        public int RiftDirectSlot; // -1 if none, 0..4 for quick world select keys 1..5
        public bool UsedKeyboardOrMouseThisFrame;
    }

    /// <summary>
    /// Browser-safe Unity Input System wrapper tracking DualShock/DualSense, Xbox gamepads, KB+M,
    /// configurable stick dead zones, glyph-set auto-detection, browser focus unlock, and disconnect/reconnect logs.
    /// </summary>
    public sealed class TezosInputMonitor : MonoBehaviour
    {
        [Range(0f, 0.35f)]
        public float stickDeadZone = 0.12f;

        private const int MaxLogEntries = 8;
        private readonly List<string> _deviceEvents = new List<string>(MaxLogEntries);
        private float _timeSinceKeyboardOrMouseInput = 99f;

        public InputSnapshot Current { get; private set; }
        public bool HasUserInteracted { get; private set; }
        public bool HasActiveGamepad { get; private set; }
        /// <summary>
        /// True ONLY when playing exclusively on a Gamepad with zero WASD / Keyboard / Mouse input.
        /// Touching WASD, any keyboard key, or the mouse immediately blocks aim assist!
        /// </summary>
        public bool IsPureGamepadAimAssistEligible =>
            HasActiveGamepad &&
            ActiveGlyphSet != InputGlyphSet.KeyboardMouse &&
            !Current.UsedKeyboardOrMouseThisFrame &&
            _timeSinceKeyboardOrMouseInput > 1.25f;
        public string ActiveGamepadName { get; private set; } = "None detected (press a controller button)";
        public string ActiveSourceLabel { get; private set; } = "Waiting for input";
        public InputGlyphSet ActiveGlyphSet { get; private set; } = InputGlyphSet.KeyboardMouse;
        public string LastToastMessage { get; private set; } = string.Empty;
        public float ToastTimer { get; private set; }
        public IReadOnlyList<string> DeviceEvents => _deviceEvents;

        public event Action<bool> OnBrowserFocusChanged;

        private void OnEnable()
        {
            InputSystem.onDeviceChange += HandleDeviceChange;
            LogEvent("Input System active. Waiting for user click or controller press.");
            RefreshConnectedGamepadsSummary();
        }

        private void OnDisable()
        {
            InputSystem.onDeviceChange -= HandleDeviceChange;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            OnBrowserFocusChanged?.Invoke(hasFocus);
        }

        public void NotifyPointerUnlockInteraction()
        {
            if (!HasUserInteracted)
            {
                HasUserInteracted = true;
                ActiveSourceLabel = "Keyboard & Mouse";
                ActiveGlyphSet = InputGlyphSet.KeyboardMouse;
                LogEvent("Unlocked via canvas click.");
            }
            _timeSinceKeyboardOrMouseInput = 0f;
        }

        private void HandleDeviceChange(InputDevice device, InputDeviceChange change)
        {
            if (device is not Gamepad) return;

            switch (change)
            {
                case InputDeviceChange.Added:
                    LogEvent($"CONNECTED: {device.displayName}");
                    ShowToast($"Controller connected: {device.displayName}");
                    break;
                case InputDeviceChange.Removed:
                    LogEvent($"DISCONNECTED: {device.displayName}");
                    ShowToast($"Controller disconnected: {device.displayName}");
                    break;
                case InputDeviceChange.Reconnected:
                    LogEvent($"RECONNECTED: {device.displayName}");
                    ShowToast($"Controller reconnected: {device.displayName}");
                    break;
                case InputDeviceChange.Disconnected:
                    LogEvent($"LOST CONNECTION: {device.displayName}");
                    ShowToast($"Controller lost connection: {device.displayName}");
                    break;
            }

            RefreshConnectedGamepadsSummary();
        }

        private void ShowToast(string msg)
        {
            LastToastMessage = msg;
            ToastTimer = 3.5f;
        }

        private void RefreshConnectedGamepadsSummary()
        {
            Gamepad pad = Gamepad.current ?? (Gamepad.all.Count > 0 ? Gamepad.all[0] : null);
            if (pad != null)
            {
                HasActiveGamepad = true;
                ActiveGamepadName = pad.displayName;
            }
            else
            {
                HasActiveGamepad = false;
                ActiveGamepadName = "None detected (press a controller button)";
            }
        }

        private static InputGlyphSet DetectGamepadGlyphSet(Gamepad pad)
        {
            if (pad == null) return InputGlyphSet.KeyboardMouse;
            string name = (pad.displayName + " " + pad.name + " " + pad.description.manufacturer + " " + pad.description.product).ToLowerInvariant();
            if (name.Contains("dualshock") || name.Contains("dualsense") ||
                name.Contains("playstation") || name.Contains("sony") ||
                name.Contains("ps4") || name.Contains("ps5") ||
                name.Contains("054c") || name.Contains("wireless controller"))
            {
                return InputGlyphSet.PlayStation;
            }
            return InputGlyphSet.Xbox;
        }

        private void LogEvent(string message)
        {
            string entry = $"[{DateTime.Now:HH:mm:ss}] {message}";
            _deviceEvents.Insert(0, entry);
            if (_deviceEvents.Count > MaxLogEntries)
            {
                _deviceEvents.RemoveAt(_deviceEvents.Count - 1);
            }
        }

        private void Update()
        {
            if (ToastTimer > 0f)
            {
                ToastTimer = Mathf.Max(0f, ToastTimer - Time.unscaledDeltaTime);
            }

            InputSnapshot snap = default;
            snap.RiftDirectSlot = -1;

            Gamepad pad = Gamepad.current ?? (Gamepad.all.Count > 0 ? Gamepad.all[0] : null);
            Keyboard kb = Keyboard.current;
            Mouse mouse = Mouse.current;

            bool gamepadActiveThisFrame = false;
            bool kbmActiveThisFrame = false;

            if (pad != null)
            {
                HasActiveGamepad = true;
                ActiveGamepadName = pad.displayName;

                Vector2 lStick = ApplyRadialDeadZone(pad.leftStick.ReadValue(), stickDeadZone);
                Vector2 rStick = ApplyRadialDeadZone(pad.rightStick.ReadValue(), stickDeadZone);

                snap.Move = lStick;
                snap.LookStick = rStick;
                snap.Look = rStick;
                snap.JumpHeld = pad.buttonSouth.isPressed;
                snap.JumpPressed = pad.buttonSouth.wasPressedThisFrame;
                snap.JumpReleased = pad.buttonSouth.wasReleasedThisFrame;
                snap.DodgePressed = pad.buttonEast.wasPressedThisFrame;
                snap.MeleeHeld = pad.buttonWest.isPressed;
                snap.MeleePressed = pad.buttonWest.wasPressedThisFrame;
                snap.LockOnPressed = pad.buttonNorth.wasPressedThisFrame;
                snap.SpecialHeld = pad.rightShoulder.isPressed;
                snap.SpecialPressed = pad.rightShoulder.wasPressedThisFrame;
                snap.AimAnalog = pad.leftTrigger.ReadValue();
                snap.AimHeld = snap.AimAnalog > 0.15f || pad.leftTrigger.isPressed;
                snap.ShootAnalog = pad.rightTrigger.ReadValue();
                snap.ShootPressed = pad.rightTrigger.wasPressedThisFrame;
                snap.ShootHeld = snap.ShootPressed || snap.ShootAnalog > 0.15f || pad.rightTrigger.isPressed;
                snap.PausePressed = pad.startButton.wasPressedThisFrame;
                snap.RiftPrevPressed = pad.dpad.left.wasPressedThisFrame || pad.leftShoulder.wasPressedThisFrame;
                snap.RiftNextPressed = pad.dpad.right.wasPressedThisFrame;
                snap.RiftInteractPressed = pad.dpad.up.wasPressedThisFrame;

                if (lStick.sqrMagnitude > 0.001f || rStick.sqrMagnitude > 0.001f ||
                    snap.JumpHeld || snap.DodgePressed || snap.MeleeHeld || snap.LockOnPressed ||
                    snap.SpecialHeld || snap.AimHeld || snap.ShootHeld || snap.PausePressed ||
                    snap.RiftPrevPressed || snap.RiftNextPressed || snap.RiftInteractPressed)
                {
                    gamepadActiveThisFrame = true;
                }
            }
            else
            {
                HasActiveGamepad = false;
            }

            if (kb != null)
            {
                float kbX = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) -
                            (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                float kbY = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) -
                            (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                Vector2 kbMove = new Vector2(kbX, kbY);
                if (kbMove.sqrMagnitude > 1f) kbMove.Normalize();

                if (kbMove.sqrMagnitude > 0.001f)
                {
                    snap.Move = kbMove;
                    kbmActiveThisFrame = true;
                }

                if (kb.spaceKey.isPressed) { snap.JumpHeld = true; kbmActiveThisFrame = true; }
                if (kb.spaceKey.wasPressedThisFrame) { snap.JumpPressed = true; kbmActiveThisFrame = true; }
                if (kb.spaceKey.wasReleasedThisFrame) { snap.JumpReleased = true; }
                if (kb.leftShiftKey.wasPressedThisFrame) { snap.DodgePressed = true; kbmActiveThisFrame = true; }
                if (kb.fKey.isPressed) { snap.MeleeHeld = true; kbmActiveThisFrame = true; }
                if (kb.fKey.wasPressedThisFrame) { snap.MeleePressed = true; kbmActiveThisFrame = true; }
                if (kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) { snap.RiftInteractPressed = true; kbmActiveThisFrame = true; }
                if (kb.leftBracketKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame) { snap.RiftPrevPressed = true; kbmActiveThisFrame = true; }
                if (kb.rightBracketKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame) { snap.RiftNextPressed = true; kbmActiveThisFrame = true; }
                if (kb.digit1Key.wasPressedThisFrame) { snap.RiftDirectSlot = 0; kbmActiveThisFrame = true; }
                if (kb.digit2Key.wasPressedThisFrame) { snap.RiftDirectSlot = 1; kbmActiveThisFrame = true; }
                if (kb.digit3Key.wasPressedThisFrame) { snap.RiftDirectSlot = 2; kbmActiveThisFrame = true; }
                if (kb.digit4Key.wasPressedThisFrame) { snap.RiftDirectSlot = 3; kbmActiveThisFrame = true; }
                if (kb.digit5Key.wasPressedThisFrame) { snap.RiftDirectSlot = 4; kbmActiveThisFrame = true; }
                if (kb.qKey.isPressed) { snap.SpecialHeld = true; kbmActiveThisFrame = true; }
                if (kb.qKey.wasPressedThisFrame) { snap.SpecialPressed = true; kbmActiveThisFrame = true; }
                if (kb.tabKey.wasPressedThisFrame) { snap.LockOnPressed = true; kbmActiveThisFrame = true; }
                if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame) { snap.PausePressed = true; kbmActiveThisFrame = true; }
            }

            if (mouse != null)
            {
                bool clickingHudUi = false;
                if (Cursor.lockState != CursorLockMode.Locked)
                {
                    Vector2 mPos = mouse.position.ReadValue();
                    float guiY = Screen.height - mPos.y;
                    bool topLeft = mPos.x < 420f && guiY < 150f;
                    bool topRight = mPos.x > Screen.width - 410f && guiY < 345f;
                    clickingHudUi = topLeft || topRight;
                }

                if (mouse.leftButton.wasPressedThisFrame && !clickingHudUi)
                {
                    snap.ShootPressed = true;
                    snap.ShootHeld = true;
                    snap.ShootAnalog = Mathf.Max(snap.ShootAnalog, 1f);
                    kbmActiveThisFrame = true;
                }
                if (mouse.leftButton.isPressed && (Cursor.lockState == CursorLockMode.Locked || !clickingHudUi))
                {
                    snap.ShootHeld = true;
                    snap.ShootAnalog = Mathf.Max(snap.ShootAnalog, 1f);
                    kbmActiveThisFrame = true;
                }
                if (mouse.rightButton.isPressed)
                {
                    snap.AimHeld = true;
                    snap.AimAnalog = Mathf.Max(snap.AimAnalog, 1f);
                    kbmActiveThisFrame = true;
                }
                if (mouse.middleButton.wasPressedThisFrame)
                {
                    snap.LockOnPressed = true;
                    kbmActiveThisFrame = true;
                }

                Vector2 delta = mouse.delta.ReadValue();
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    snap.LookMouseDelta = delta;
                    snap.Look += delta * 0.06f;
                    if (delta.sqrMagnitude > 0.25f) kbmActiveThisFrame = true;
                }
                else if (mouse.rightButton.isPressed && delta.sqrMagnitude > 0.001f)
                {
                    snap.LookMouseDelta = delta;
                    snap.Look += delta * 0.06f;
                }
            }

            snap.UsedKeyboardOrMouseThisFrame = kbmActiveThisFrame;
            if (kbmActiveThisFrame)
            {
                _timeSinceKeyboardOrMouseInput = 0f;
                ActiveGlyphSet = InputGlyphSet.KeyboardMouse;
                if (!HasUserInteracted)
                {
                    HasUserInteracted = true;
                    LogEvent("Unlocked via Keyboard & Mouse.");
                }
                ActiveSourceLabel = "Keyboard & Mouse";
            }
            else
            {
                _timeSinceKeyboardOrMouseInput += Time.unscaledDeltaTime;
                if (gamepadActiveThisFrame)
                {
                    ActiveGlyphSet = DetectGamepadGlyphSet(pad);
                    if (!HasUserInteracted)
                    {
                        HasUserInteracted = true;
                        LogEvent($"Unlocked via Gamepad ({ActiveGamepadName}).");
                    }
                    ActiveSourceLabel = $"{ActiveGlyphSet} ({ActiveGamepadName})";
                }
            }

            Current = snap;
        }

        private static Vector2 ApplyRadialDeadZone(Vector2 raw, float deadZone)
        {
            float mag = raw.magnitude;
            if (mag < deadZone || deadZone >= 0.99f) return Vector2.zero;
            float rescaled = Mathf.Clamp01((mag - deadZone) / (1f - deadZone));
            return (raw / mag) * rescaled;
        }
    }
}
