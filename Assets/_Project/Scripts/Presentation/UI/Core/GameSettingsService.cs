using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace CSManager.Presentation.UI
{
    [Serializable]
    public sealed class GameSettingsData
    {
        public int FullScreenModeIndex; // 0 = Borderless Fullscreen, 1 = Exclusive Fullscreen, 2 = Windowed
        public int ResolutionWidth;     // 0 = Native
        public int ResolutionHeight;    // 0 = Native
        public int UiScalePercent;      // 0 = Auto, otherwise 80..140
        public int VSyncCount = 1;      // 0 or 1
        public int TargetFps = 60;      // 30, 60, 120, 144, 0 = Unlimited
        public int MsaaLevel = 4;       // 0, 2, 4
        public bool TooltipsEnabled = true;
        public int TooltipDelayMs = 180;
        public bool UiAnimationsEnabled = true;
        public bool SfxEnabled = true;
        public float SfxVolume = 0.45f;
        public int AutoSaveMode;        // 0 = Smart (Events/Matches), 1 = Every Day, 2 = Manual Only
        public int DefaultViewerSpeed = 1; // 1, 2, 4
        public bool ConfirmDialogsEnabled = true;

        public GameSettingsData Clone()
        {
            return (GameSettingsData)MemberwiseClone();
        }
    }

    /// <summary>
    /// Manages persistent user graphics, display, UI scale, audio, tooltip, and simulation settings.
    /// </summary>
    public static class GameSettingsService
    {
        private const string PrefsKey = "csm_user_settings_v1";

        private static GameSettingsData _current;
        private static PanelSettings _boundPanelSettings;
        private static int _lastObservedScreenW;
        private static int _lastObservedScreenH;

        public static GameSettingsData Current
        {
            get
            {
                EnsureLoaded();
                return _current;
            }
        }

        public static event Action SettingsChanged;

        public static void EnsureLoaded()
        {
            if (_current != null) return;

            string json = PlayerPrefs.GetString(PrefsKey, string.Empty);
            if (!string.IsNullOrEmpty(json))
            {
                try
                {
                    _current = JsonUtility.FromJson<GameSettingsData>(json);
                }
                catch
                {
                    _current = null;
                }
            }

            if (_current == null)
            {
                _current = CreateDefaults();
            }
        }

        public static GameSettingsData CreateDefaults()
        {
            return new GameSettingsData
            {
                FullScreenModeIndex = 0,
                ResolutionWidth = 0,
                ResolutionHeight = 0,
                UiScalePercent = 0,
                VSyncCount = 1,
                TargetFps = 60,
                MsaaLevel = 4,
                TooltipsEnabled = true,
                TooltipDelayMs = 180,
                UiAnimationsEnabled = true,
                SfxEnabled = true,
                SfxVolume = 0.45f,
                AutoSaveMode = 0,
                DefaultViewerSpeed = 1,
                ConfirmDialogsEnabled = true
            };
        }

        public static void BindPanelSettings(PanelSettings panelSettings)
        {
            _boundPanelSettings = panelSettings;
            ApplyToRuntime(applyScreenMode: false);
        }

        public static void SaveAndApply(GameSettingsData updated, bool applyScreenMode = true)
        {
            if (updated == null) return;
            _current = updated.Clone();
            _current.SfxVolume = Mathf.Clamp01(_current.SfxVolume);
            _current.TooltipDelayMs = Mathf.Clamp(_current.TooltipDelayMs, 0, 1000);

            string json = JsonUtility.ToJson(_current);
            PlayerPrefs.SetString(PrefsKey, json);
            PlayerPrefs.Save();

            ApplyToRuntime(applyScreenMode);
            SettingsChanged?.Invoke();
        }

        public static void ResetToDefaults()
        {
            SaveAndApply(CreateDefaults(), applyScreenMode: true);
        }

        public static void RefreshAutoScaleIfScreenChanged()
        {
            if (_boundPanelSettings == null) return;
            if (Screen.width == _lastObservedScreenW && Screen.height == _lastObservedScreenH) return;

            _lastObservedScreenW = Screen.width;
            _lastObservedScreenH = Screen.height;
            ApplyPanelScaleOnly();
        }

        public static float ComputeEffectivePanelScale()
        {
            EnsureLoaded();
            if (_current.UiScalePercent > 0)
            {
                return Mathf.Clamp(_current.UiScalePercent / 100f, 0.75f, 1.6f);
            }

            int h = Screen.height > 0 ? Screen.height : 1080;
            if (h >= 2000) return 1.5f;
            if (h >= 1360) return 1.2f;
            if (h >= 920) return 1.0f;
            if (h >= 680) return 0.9f;
            return 0.8f;
        }

        public static IReadOnlyList<(int Width, int Height, string Label)> GetAvailableResolutions()
        {
            var list = new List<(int, int, string)>
            {
                (0, 0, "Native / Auto")
            };

            var seen = new HashSet<long>();
            Resolution[] sys = Screen.resolutions;
            if (sys != null)
            {
                for (int i = sys.Length - 1; i >= 0; i--)
                {
                    int w = sys[i].width;
                    int h = sys[i].height;
                    if (w < 1024 || h < 600) continue;
                    long key = ((long)w << 16) | (uint)h;
                    if (seen.Add(key))
                    {
                        list.Add((w, h, $"{w} x {h}"));
                    }
                }
            }

            if (list.Count <= 1)
            {
                (int w, int h)[] fallback =
                {
                    (2560, 1440),
                    (1920, 1080),
                    (1600, 900),
                    (1366, 768),
                    (1280, 720)
                };
                for (int i = 0; i < fallback.Length; i++)
                {
                    list.Add((fallback[i].w, fallback[i].h, $"{fallback[i].w} x {fallback[i].h}"));
                }
            }

            return list;
        }

        public static void ApplyToRuntime(bool applyScreenMode)
        {
            EnsureLoaded();

            QualitySettings.vSyncCount = _current.VSyncCount > 0 ? 1 : 0;
            Application.targetFrameRate = _current.VSyncCount > 0 ? -1 : (_current.TargetFps > 0 ? _current.TargetFps : -1);
            QualitySettings.antiAliasing = _current.MsaaLevel;

            if (applyScreenMode)
            {
                FullScreenMode mode = _current.FullScreenModeIndex == 1
                    ? FullScreenMode.ExclusiveFullScreen
                    : (_current.FullScreenModeIndex == 2 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);

#if !UNITY_EDITOR
                int w = _current.ResolutionWidth > 0 ? _current.ResolutionWidth : Display.main.systemWidth;
                int h = _current.ResolutionHeight > 0 ? _current.ResolutionHeight : Display.main.systemHeight;
                if (w > 0 && h > 0)
                {
                    Screen.SetResolution(w, h, mode);
                }
                else
                {
                    Screen.fullScreenMode = mode;
                }
#else
                Screen.fullScreenMode = mode;
#endif
            }

            _lastObservedScreenW = Screen.width;
            _lastObservedScreenH = Screen.height;
            ApplyPanelScaleOnly();
        }

        private static void ApplyPanelScaleOnly()
        {
            if (_boundPanelSettings == null) return;
            _boundPanelSettings.scaleMode = PanelScaleMode.ConstantPixelSize;
            _boundPanelSettings.scale = ComputeEffectivePanelScale();
        }
    }
}
