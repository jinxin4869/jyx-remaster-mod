using JyGame;
using UnityEngine;

namespace JyxRemasterMod.Services
{
    /// <summary>
    /// Persists and applies independent BGM and SFX volumes to AudioManager.
    /// </summary>
    internal static class AudioVolumeService
    {
        private const string MusicVolumePrefKey = "config.jyx_mod_music_volume";
        private const string EffectVolumePrefKey = "config.jyx_mod_effect_volume";

        public static float MusicVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, 1.0f)); }
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumePrefKey, clamped);
                PlayerPrefs.Save();
                ApplyTo(AudioManager.Instance);
            }
        }

        public static float EffectVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(EffectVolumePrefKey, 1.0f)); }
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(EffectVolumePrefKey, clamped);
                PlayerPrefs.Save();
                ApplyTo(AudioManager.Instance);
            }
        }

        public static void ApplyTo(AudioManager mgr)
        {
            if (mgr == null)
            {
                return;
            }

            float bgmVol = MusicVolume;
            float sfxVol = EffectVolume;

            if (mgr.audioMgr != null)
            {
                mgr.audioMgr.volume = bgmVol;
            }

            if (mgr.effectChannels != null)
            {
                for (int i = 0; i < mgr.effectChannels.Length; i++)
                {
                    if (mgr.effectChannels[i] != null)
                    {
                        mgr.effectChannels[i].volume = sfxVol;
                    }
                }
            }
        }
    }
}
