using System;
using UnityEngine;

namespace TezosArena.Core
{
    public enum CameraControlMode
    {
        Free = 0,
        Locked = 1
    }

    public enum InputGlyphSet
    {
        KeyboardMouse = 0,
        PlayStation = 1,
        Xbox = 2
    }

    /// <summary>
    /// Persistent player camera & controller configuration backed by PlayerPrefs (IndexedDB on WebGL).
    /// </summary>
    [Serializable]
    public sealed class GameSettings
    {
        private const string PrefKeyMode = "TA_CamMode";
        private const string PrefKeySensX = "TA_SensX";
        private const string PrefKeySensY = "TA_SensY";
        private const string PrefKeyMouseSens = "TA_MouseSens";
        private const string PrefKeyDistance = "TA_CamDist";
        private const string PrefKeyInvertY = "TA_InvertY";
        private const string PrefKeyDeadZone = "TA_DeadZone";
        private const string PrefKeyShowDiag = "TA_ShowDiag";

        public CameraControlMode cameraMode = CameraControlMode.Free;
        public float horizontalSensitivity = 1.0f;
        public float verticalSensitivity = 1.0f;
        public float mouseSensitivity = 1.0f;
        public float cameraDistance = 6.5f;
        public bool invertY = false;
        public float stickDeadZone = 0.12f;
        public bool showDiagnostics = false;

        public event Action Changed;

        public void NotifyChanged()
        {
            ClampAll();
            Changed?.Invoke();
        }

        public void ResetToDefaults()
        {
            cameraMode = CameraControlMode.Free;
            horizontalSensitivity = 1.0f;
            verticalSensitivity = 1.0f;
            mouseSensitivity = 1.0f;
            cameraDistance = 6.5f;
            invertY = false;
            stickDeadZone = 0.12f;
            showDiagnostics = false;
            Save();
            NotifyChanged();
        }

        public void ClampAll()
        {
            horizontalSensitivity = Mathf.Clamp(horizontalSensitivity, 0.2f, 3.0f);
            verticalSensitivity = Mathf.Clamp(verticalSensitivity, 0.2f, 3.0f);
            mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.2f, 3.0f);
            cameraDistance = Mathf.Clamp(cameraDistance, 4.0f, 11.0f);
            stickDeadZone = Mathf.Clamp(stickDeadZone, 0.0f, 0.35f);
        }

        public void Save()
        {
            ClampAll();
            PlayerPrefs.SetInt(PrefKeyMode, (int)cameraMode);
            PlayerPrefs.SetFloat(PrefKeySensX, horizontalSensitivity);
            PlayerPrefs.SetFloat(PrefKeySensY, verticalSensitivity);
            PlayerPrefs.SetFloat(PrefKeyMouseSens, mouseSensitivity);
            PlayerPrefs.SetFloat(PrefKeyDistance, cameraDistance);
            PlayerPrefs.SetInt(PrefKeyInvertY, invertY ? 1 : 0);
            PlayerPrefs.SetFloat(PrefKeyDeadZone, stickDeadZone);
            PlayerPrefs.SetInt(PrefKeyShowDiag, showDiagnostics ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static GameSettings Load()
        {
            GameSettings s = new GameSettings
            {
                cameraMode = (CameraControlMode)PlayerPrefs.GetInt(PrefKeyMode, (int)CameraControlMode.Free),
                horizontalSensitivity = PlayerPrefs.GetFloat(PrefKeySensX, 1.0f),
                verticalSensitivity = PlayerPrefs.GetFloat(PrefKeySensY, 1.0f),
                mouseSensitivity = PlayerPrefs.GetFloat(PrefKeyMouseSens, 1.0f),
                cameraDistance = PlayerPrefs.GetFloat(PrefKeyDistance, 6.5f),
                invertY = PlayerPrefs.GetInt(PrefKeyInvertY, 0) == 1,
                stickDeadZone = PlayerPrefs.GetFloat(PrefKeyDeadZone, 0.12f),
                showDiagnostics = PlayerPrefs.GetInt(PrefKeyShowDiag, 0) == 1
            };
            s.ClampAll();
            return s;
        }
    }
}
