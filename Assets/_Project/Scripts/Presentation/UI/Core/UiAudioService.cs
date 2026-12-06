using UnityEngine;
using UnityEngine.UIElements;

namespace CSManager.Presentation.UI
{
    /// <summary>
    /// Procedural low-latency UI tactile audio feedback service using synthesized AudioClips.
    /// Zero external binary assets required; obeys GameSettingsService SFX preferences.
    /// </summary>
    public static class UiAudioService
    {
        private static AudioSource _source;
        private static AudioClip _clickClip;
        private static AudioClip _hoverClip;
        private static AudioClip _successClip;
        private static AudioClip _errorClip;
        private static AudioClip _notifyClip;
        private static float _lastHoverTime;

        public static void EnsureInitialized(GameObject hostObject)
        {
            if (hostObject == null) return;
            if (_source == null)
            {
                _source = hostObject.GetComponent<AudioSource>();
                if (_source == null) _source = hostObject.AddComponent<AudioSource>();
                _source.playOnAwake = false;
                _source.spatialBlend = 0f;
                _source.ignoreListenerPause = true;
            }

            if (_clickClip == null) _clickClip = BuildToneClip("ui_click", 520f, 340f, 0.032f, 0.35f);
            if (_hoverClip == null) _hoverClip = BuildToneClip("ui_hover", 860f, 920f, 0.015f, 0.12f);
            if (_successClip == null) _successClip = BuildDualToneClip("ui_success", 523.25f, 659.25f, 0.11f, 0.32f);
            if (_errorClip == null) _errorClip = BuildDualToneClip("ui_error", 210f, 160f, 0.12f, 0.34f);
            if (_notifyClip == null) _notifyClip = BuildDualToneClip("ui_notify", 587.33f, 880f, 0.14f, 0.28f);
        }

        public static void BindGlobalUiFeedback(VisualElement root)
        {
            if (root == null) return;

            root.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                if (IsInteractiveTarget(evt.target as VisualElement))
                {
                    PlayClick();
                }
            }, TrickleDown.TrickleDown);

            root.RegisterCallback<PointerEnterEvent>(evt =>
            {
                if (IsInteractiveTarget(evt.target as VisualElement))
                {
                    PlayHover();
                }
            }, TrickleDown.TrickleDown);
        }

        public static void PlayClick() => PlayClip(_clickClip, 1.0f);

        public static void PlayHover()
        {
            float now = Time.unscaledTime;
            if (now - _lastHoverTime < 0.055f) return;
            _lastHoverTime = now;
            PlayClip(_hoverClip, 0.55f);
        }

        public static void PlaySuccess() => PlayClip(_successClip, 0.9f);
        public static void PlayError() => PlayClip(_errorClip, 0.9f);
        public static void PlayNotification() => PlayClip(_notifyClip, 0.85f);

        private static void PlayClip(AudioClip clip, float gain)
        {
            if (_source == null || clip == null) return;
            GameSettingsData settings = GameSettingsService.Current;
            if (!settings.SfxEnabled || settings.SfxVolume <= 0.001f) return;
            _source.PlayOneShot(clip, settings.SfxVolume * gain);
        }

        private static bool IsInteractiveTarget(VisualElement el)
        {
            while (el != null)
            {
                if (el is Button || el is Toggle || el is DropdownField)
                {
                    return el.enabledInHierarchy;
                }
                if (el.ClassListContains("csm-card--interactive") || el.ClassListContains("csm-cal-cell"))
                {
                    return el.enabledInHierarchy;
                }
                el = el.parent;
            }
            return false;
        }

        private static AudioClip BuildToneClip(string clipName, float freqStart, float freqEnd, float durationSec, float amp)
        {
            const int sampleRate = 44100;
            int samples = Mathf.Max(64, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(freqStart, freqEnd, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = Mathf.Sin(t * Mathf.PI) * (1f - t * 0.65f);
                data[i] = Mathf.Sin(phase) * env * amp;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip BuildDualToneClip(string clipName, float f1, float f2, float durationSec, float amp)
        {
            const int sampleRate = 44100;
            int samples = Mathf.Max(128, Mathf.RoundToInt(sampleRate * durationSec));
            float[] data = new float[samples];
            float phase = 0f;
            int split = samples / 2;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = i < split ? f1 : f2;
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = Mathf.Min(1f, t * 18f) * (1f - t);
                data[i] = Mathf.Sin(phase) * env * amp;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
