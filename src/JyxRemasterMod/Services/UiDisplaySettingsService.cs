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
        public int MaxFontSize;
        public bool Initialized;
    }

    /// <summary>
    /// Persists and applies the global UI text scale mode (标准 / 较大 / 超大).
    /// </summary>
    internal static class UiDisplaySettingsService
    {
        private const string TextScalePrefKey = "config.jyx_mod_text_scale";
        private const string ItemSortModePrefKey = "config.jyx_mod_item_sort_mode";
        private const string StatAllocStepPrefKey = "config.jyx_mod_stat_alloc_step";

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

        public static ItemSortMode ItemSortMode
        {
            get
            {
                int saved = PlayerPrefs.GetInt(ItemSortModePrefKey, (int)ItemSortMode.CategoryThenRarity);
                return ItemSortKey.NormalizeMode(saved);
            }
            set
            {
                PlayerPrefs.SetInt(ItemSortModePrefKey, (int)value);
                PlayerPrefs.Save();
            }
        }

        public static int StatAllocStep
        {
            get
            {
                int saved = PlayerPrefs.GetInt(StatAllocStepPrefKey, 1);
                return StatAllocationCalculator.NormalizeStep(saved);
            }
            set
            {
                int normalized = StatAllocationCalculator.NormalizeStep(value);
                PlayerPrefs.SetInt(StatAllocStepPrefKey, normalized);
                PlayerPrefs.Save();
            }
        }

        public static void ApplyToText(Text text, int maxSize = 44, bool overrideMax = false)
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
                marker.MaxFontSize = maxSize;
                marker.Initialized = true;
            }
            else if (overrideMax || maxSize < marker.MaxFontSize)
            {
                marker.MaxFontSize = maxSize;
            }

            int scaled = UiTextScaleCalculator.ComputeScaledFontSize(
                marker.BaseFontSize,
                TextScaleMode,
                12,
                marker.MaxFontSize);
            text.fontSize = scaled;
            if (text.rectTransform != null && text.rectTransform.rect.height > 0f && text.rectTransform.rect.height < scaled + 8f)
            {
                text.verticalOverflow = VerticalWrapMode.Overflow;
            }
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
                    int cap = m.MaxFontSize > 0 ? m.MaxFontSize : 44;
                    int scaled = UiTextScaleCalculator.ComputeScaledFontSize(m.BaseFontSize, mode, 12, cap);
                    t.fontSize = scaled;
                    if (t.rectTransform != null && t.rectTransform.rect.height > 0f && t.rectTransform.rect.height < scaled + 8f)
                    {
                        t.verticalOverflow = VerticalWrapMode.Overflow;
                    }
                }
            }
        }
    }
}
