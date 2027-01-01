using JyGame;
using UnityEngine;

namespace JyxRemasterMod.Services
{
    /// <summary>
    /// Persists and applies independent BGM and SFX volumes to AudioManager.
    /// Uses an in-memory cache + debounced PlayerPrefs flush so dragging sliders
    /// never causes per-frame Windows Registry writes.
    /// </summary>
    internal static class AudioVolumeService
    {
        private const string MusicVolumePrefKey = "config.jyx_mod_music_volume";
        private const string EffectVolumePrefKey = "config.jyx_mod_effect_volume";

        private static bool _loaded;
        private static float _musicVolume = 1.0f;
        private static float _effectVolume = 1.0f;
        private static bool _dirty;
        private static float _lastFlushTime = -10f;

        private static void EnsureLoaded()
        {
            if (_loaded)
            {
                return;
            }
            _loaded = true;
            _musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, 1.0f));
            _effectVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(EffectVolumePrefKey, 1.0f));
        }

        public static float MusicVolume
        {
            get
            {
                EnsureLoaded();
                return _musicVolume;
            }
            set
            {
                EnsureLoaded();
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Abs(_musicVolume - clamped) < 0.001f)
                {
                    return;
                }
                _musicVolume = clamped;
                PlayerPrefs.SetFloat(MusicVolumePrefKey, clamped);
                _dirty = true;
                TryDebouncedFlush();
                ApplyTo(AudioManager.Instance);
            }
        }

        public static float EffectVolume
        {
            get
            {
                EnsureLoaded();
                return _effectVolume;
            }
            set
            {
                EnsureLoaded();
                float clamped = Mathf.Clamp01(value);
                if (Mathf.Abs(_effectVolume - clamped) < 0.001f)
                {
                    return;
                }
                _effectVolume = clamped;
                PlayerPrefs.SetFloat(EffectVolumePrefKey, clamped);
                _dirty = true;
                TryDebouncedFlush();
                ApplyTo(AudioManager.Instance);
            }
        }

        private static void TryDebouncedFlush()
        {
            if (_dirty && Time.unscaledTime - _lastFlushTime >= 0.6f)
            {
                FlushIfDirty();
            }
        }

        public static void FlushIfDirty()
        {
            if (!_dirty)
            {
                return;
            }
            PlayerPrefs.Save();
            _dirty = false;
            _lastFlushTime = Time.unscaledTime;
        }

        public static void ApplyTo(AudioManager mgr)
        {
            if (mgr == null)
            {
                return;
            }

            EnsureLoaded();

            if (mgr.audioMgr != null)
            {
                mgr.audioMgr.volume = _musicVolume;
            }

            if (mgr.effectChannels != null)
            {
                for (int i = 0; i < mgr.effectChannels.Length; i++)
                {
                    if (mgr.effectChannels[i] != null)
                    {
                        mgr.effectChannels[i].volume = _effectVolume;
                    }
                }
            }
        }
    }
}
