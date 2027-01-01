using JyxRemasterMod.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Services
{
    /// <summary>
    /// Stores the original unscaled font size on a Text GameObject so repeated scale changes never compound.
    /// </summary>
    internal sealed class JyxBaseFontSizeMarker : MonoBehaviour
    {
        public int BaseFontSize;
        public bool Initialized;
    }

    /// <summary>
    /// Persists and applies the global UI text scale mode (标准 / 较大 / 超大).
    /// </summary>
    internal static class UiDisplaySettingsService
    {
        private const string TextScalePrefKey = "config.jyx_mod_text_scale";

        public static int TextScaleMode
        {
            get
            {
                int saved = PlayerPrefs.GetInt(TextScalePrefKey, UiTextScaleCalculator.ModeStandard);
                return UiTextScaleCalculator.NormalizeMode(saved);
            }
            set
            {
                int normalized = UiTextScaleCalculator.NormalizeMode(value);
                PlayerPrefs.SetInt(TextScalePrefKey, normalized);
                PlayerPrefs.Save();
                RefreshAllTrackedTextsInScene();
            }
        }

        public static void ApplyToText(Text text, int maxSize = 44)
        {
            if (text == null)
            {
                return;
            }

            JyxBaseFontSizeMarker marker = text.gameObject.GetComponent<JyxBaseFontSizeMarker>();
            if (marker == null)
            {
                marker = text.gameObject.AddComponent<JyxBaseFontSizeMarker>();
            }

            if (!marker.Initialized)
            {
                marker.BaseFontSize = text.fontSize > 0 ? text.fontSize : 18;
                marker.Initialized = true;
            }

            text.fontSize = UiTextScaleCalculator.ComputeScaledFontSize(
                marker.BaseFontSize,
                TextScaleMode,
                12,
                maxSize);
        }

        public static void ApplyToHierarchy(Transform root, int maxSize = 44)
        {
            if (root == null)
            {
                return;
            }

            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                ApplyToText(texts[i], maxSize);
            }
        }

        public static void RefreshAllTrackedTextsInScene()
        {
            JyxBaseFontSizeMarker[] markers = Object.FindObjectsOfType<JyxBaseFontSizeMarker>();
            int mode = TextScaleMode;
            for (int i = 0; i < markers.Length; i++)
            {
                JyxBaseFontSizeMarker m = markers[i];
                if (m == null || !m.Initialized)
                {
                    continue;
                }

                Text t = m.GetComponent<Text>();
                if (t != null)
                {
                    t.fontSize = UiTextScaleCalculator.ComputeScaledFontSize(m.BaseFontSize, mode, 12, 44);
                }
            }
        }
    }
}
