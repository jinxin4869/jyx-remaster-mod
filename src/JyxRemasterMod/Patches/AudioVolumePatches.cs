using System;
using HarmonyLib;
using JyGame;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch]
    internal static class AudioVolumePatches
    {
        private const string MusicVolumePrefKey = "config.jyx_mod_music_volume";
        private const string EffectVolumePrefKey = "config.jyx_mod_effect_volume";

        private const string MusicRowName = "JyxMod_MusicVolumeRow";
        private const string EffectRowName = "JyxMod_EffectVolumeRow";

        private static readonly Color TrackBgColor = new Color(0.08f, 0.08f, 0.10f, 0.82f);
        private static readonly Color TrackBorderColor = new Color(0.84f, 0.72f, 0.48f, 0.85f);
        private static readonly Color FillActiveColor = new Color(0.86f, 0.66f, 0.28f, 0.96f);
        private static readonly Color FillMutedColor = new Color(0.45f, 0.45f, 0.48f, 0.65f);
        private static readonly Color HandleActiveColor = new Color(0.98f, 0.94f, 0.82f, 1.0f);
        private static readonly Color HandleMutedColor = new Color(0.65f, 0.65f, 0.68f, 0.9f);

        private static Sprite _solidSprite;
        private static bool _suppressCallbacks;
        private static float _lastEffectPreviewTime = -10f;

        internal static float MusicVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefKey, 1.0f)); }
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(MusicVolumePrefKey, clamped);
                PlayerPrefs.Save();
                ApplyVolumesToAudioManager(AudioManager.Instance);
            }
        }

        internal static float EffectVolume
        {
            get { return Mathf.Clamp01(PlayerPrefs.GetFloat(EffectVolumePrefKey, 1.0f)); }
            set
            {
                float clamped = Mathf.Clamp01(value);
                PlayerPrefs.SetFloat(EffectVolumePrefKey, clamped);
                PlayerPrefs.Save();
                ApplyVolumesToAudioManager(AudioManager.Instance);
            }
        }

        private static Sprite GetSolidSprite()
        {
            if (_solidSprite == null)
            {
                Texture2D tex = new Texture2D(2, 2, TextureFormat.ARGB32, false);
                Color[] pixels = { Color.white, Color.white, Color.white, Color.white };
                tex.SetPixels(pixels);
                tex.Apply();
                _solidSprite = Sprite.Create(tex, new Rect(0f, 0f, 2f, 2f), new Vector2(0.5f, 0.5f));
            }
            return _solidSprite;
        }

        private static void ApplyVolumesToAudioManager(AudioManager mgr)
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

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AudioManager), "Start")]
        private static void AudioManagerStartPostfix(AudioManager __instance)
        {
            ApplyVolumesToAudioManager(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AudioManager), nameof(AudioManager.Play))]
        private static void AudioManagerPlayPostfix(AudioManager __instance)
        {
            ApplyVolumesToAudioManager(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AudioManager), nameof(AudioManager.PlayEffect))]
        private static void AudioManagerPlayEffectPostfix(AudioManager __instance)
        {
            ApplyVolumesToAudioManager(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.Show))]
        private static void SystemPanelShowPostfix(SystemPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableVolumeSliders.Value || __instance == null)
            {
                return;
            }

            EnsureAndSyncVolumeSliders(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.OnMusic))]
        private static void SystemPanelOnMusicPostfix(SystemPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableVolumeSliders.Value || __instance == null)
            {
                return;
            }

            SyncRowVisual(__instance.transform.FindChild(MusicRowName), MusicVolume, Configer.IsMusicOn);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.OnEffect))]
        private static void SystemPanelOnEffectPostfix(SystemPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableVolumeSliders.Value || __instance == null)
            {
                return;
            }

            SyncRowVisual(__instance.transform.FindChild(EffectRowName), EffectVolume, Configer.IsEffectOn);
        }

        private static void EnsureAndSyncVolumeSliders(SystemPanelUI panel)
        {
            Canvas.ForceUpdateCanvases();
            Transform togglesRoot = panel.transform.FindChild("Toggles");
            if (togglesRoot == null)
            {
                return;
            }

            Transform musicToggleTf = togglesRoot.FindChild("MusicToggle");
            Transform effectToggleTf = togglesRoot.FindChild("EffectToggle");

            if (musicToggleTf != null)
            {
                Transform row = panel.transform.FindChild(MusicRowName);
                if (row == null)
                {
                    row = CreateVolumeRow(panel, musicToggleTf, MusicRowName, true);
                }
                AlignRowToToggle(panel.transform, musicToggleTf, row);
                SyncRowVisual(row, MusicVolume, Configer.IsMusicOn);
            }

            if (effectToggleTf != null)
            {
                Transform row = panel.transform.FindChild(EffectRowName);
                if (row == null)
                {
                    row = CreateVolumeRow(panel, effectToggleTf, EffectRowName, false);
                }
                AlignRowToToggle(panel.transform, effectToggleTf, row);
                SyncRowVisual(row, EffectVolume, Configer.IsEffectOn);
            }

            ApplyVolumesToAudioManager(AudioManager.Instance);
        }

        private static Transform CreateVolumeRow(SystemPanelUI panel, Transform toggleTf, string rowName, bool isMusic)
        {
            Text sampleLabel = toggleTf.GetComponentInChildren<Text>();
            Font font = sampleLabel != null ? sampleLabel.font : Resources.GetBuiltinResource<Font>("Arial.ttf");
            int fontSize = sampleLabel != null ? Mathf.Clamp(sampleLabel.fontSize - 2, 16, 28) : 22;

            // Row container positioned in SystemPanelUI local space so clicking the slider never toggles the checkbox
            GameObject rowObj = new GameObject(rowName, typeof(RectTransform));
            rowObj.layer = panel.gameObject.layer;
            rowObj.transform.SetParent(panel.transform, false);

            RectTransform rowRect = rowObj.GetComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0.5f, 0.5f);
            rowRect.anchorMax = new Vector2(0.5f, 0.5f);
            rowRect.pivot = new Vector2(0f, 0.5f);
            rowRect.sizeDelta = new Vector2(265f, 36f);

            // Slider object
            GameObject sliderObj = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            sliderObj.layer = panel.gameObject.layer;
            sliderObj.transform.SetParent(rowObj.transform, false);

            RectTransform sliderRect = sliderObj.GetComponent<RectTransform>();
            sliderRect.anchorMin = new Vector2(0f, 0.5f);
            sliderRect.anchorMax = new Vector2(0f, 0.5f);
            sliderRect.pivot = new Vector2(0f, 0.5f);
            sliderRect.anchoredPosition = new Vector2(0f, 0f);
            sliderRect.sizeDelta = new Vector2(185f, 28f);

            // Background track
            GameObject bgObj = new GameObject("Background", typeof(RectTransform), typeof(Image), typeof(Outline));
            bgObj.layer = panel.gameObject.layer;
            bgObj.transform.SetParent(sliderObj.transform, false);

            RectTransform bgRect = bgObj.GetComponent<RectTransform>();
            bgRect.anchorMin = new Vector2(0f, 0.5f);
            bgRect.anchorMax = new Vector2(1f, 0.5f);
            bgRect.pivot = new Vector2(0.5f, 0.5f);
            bgRect.anchoredPosition = Vector2.zero;
            bgRect.sizeDelta = new Vector2(0f, 12f);

            Image bgImg = bgObj.GetComponent<Image>();
            bgImg.sprite = GetSolidSprite();
            bgImg.color = TrackBgColor;

            Outline bgOutline = bgObj.GetComponent<Outline>();
            bgOutline.effectColor = TrackBorderColor;
            bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

            // Fill Area + Fill
            GameObject fillAreaObj = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaObj.layer = panel.gameObject.layer;
            fillAreaObj.transform.SetParent(sliderObj.transform, false);

            RectTransform fillAreaRect = fillAreaObj.GetComponent<RectTransform>();
            fillAreaRect.anchorMin = new Vector2(0f, 0.5f);
            fillAreaRect.anchorMax = new Vector2(1f, 0.5f);
            fillAreaRect.pivot = new Vector2(0.5f, 0.5f);
            fillAreaRect.anchoredPosition = Vector2.zero;
            fillAreaRect.sizeDelta = new Vector2(-4f, 10f);

            GameObject fillObj = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillObj.layer = panel.gameObject.layer;
            fillObj.transform.SetParent(fillAreaObj.transform, false);

            RectTransform fillRect = fillObj.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, 0f);
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            Image fillImg = fillObj.GetComponent<Image>();
            fillImg.sprite = GetSolidSprite();
            fillImg.color = FillActiveColor;

            // Handle Slide Area + Handle
            GameObject handleAreaObj = new GameObject("Handle Slide Area", typeof(RectTransform));
            handleAreaObj.layer = panel.gameObject.layer;
            handleAreaObj.transform.SetParent(sliderObj.transform, false);

            RectTransform handleAreaRect = handleAreaObj.GetComponent<RectTransform>();
            handleAreaRect.anchorMin = new Vector2(0f, 0f);
            handleAreaRect.anchorMax = new Vector2(1f, 1f);
            handleAreaRect.offsetMin = new Vector2(8f, 0f);
            handleAreaRect.offsetMax = new Vector2(-8f, 0f);

            GameObject handleObj = new GameObject("Handle", typeof(RectTransform), typeof(Image), typeof(Outline));
            handleObj.layer = panel.gameObject.layer;
            handleObj.transform.SetParent(handleAreaObj.transform, false);

            RectTransform handleRect = handleObj.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(16f, 24f);

            Image handleImg = handleObj.GetComponent<Image>();
            handleImg.sprite = GetSolidSprite();
            handleImg.color = HandleActiveColor;

            Outline handleOutline = handleObj.GetComponent<Outline>();
            handleOutline.effectColor = new Color(0.10f, 0.08f, 0.05f, 0.95f);
            handleOutline.effectDistance = new Vector2(1.5f, -1.5f);

            Slider slider = sliderObj.GetComponent<Slider>();
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.direction = Slider.Direction.LeftToRight;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handleImg;

            // Percentage label right of the slider
            GameObject pctObj = new GameObject("PercentText", typeof(RectTransform), typeof(Text), typeof(Outline));
            pctObj.layer = panel.gameObject.layer;
            pctObj.transform.SetParent(rowObj.transform, false);

            RectTransform pctRect = pctObj.GetComponent<RectTransform>();
            pctRect.anchorMin = new Vector2(0f, 0.5f);
            pctRect.anchorMax = new Vector2(0f, 0.5f);
            pctRect.pivot = new Vector2(0f, 0.5f);
            pctRect.anchoredPosition = new Vector2(198f, 0f);
            pctRect.sizeDelta = new Vector2(68f, 34f);

            Text pctText = pctObj.GetComponent<Text>();
            pctText.font = font;
            pctText.fontSize = fontSize;
            pctText.alignment = TextAnchor.MiddleLeft;
            pctText.color = Color.white;
            pctText.horizontalOverflow = HorizontalWrapMode.Overflow;
            pctText.verticalOverflow = VerticalWrapMode.Overflow;

            Outline pctOutline = pctObj.GetComponent<Outline>();
            pctOutline.effectColor = new Color(0f, 0f, 0f, 0.9f);
            pctOutline.effectDistance = new Vector2(1.5f, -1.5f);

            Toggle toggle = toggleTf.GetComponent<Toggle>();
            slider.onValueChanged.AddListener(delegate(float val)
            {
                if (_suppressCallbacks)
                {
                    return;
                }

                if (isMusic)
                {
                    MusicVolume = val;
                    if (val > 0.005f && !Configer.IsMusicOn && toggle != null)
                    {
                        toggle.isOn = true;
                    }
                    SyncRowVisual(rowObj.transform, val, Configer.IsMusicOn);
                }
                else
                {
                    EffectVolume = val;
                    if (val > 0.005f && !Configer.IsEffectOn && toggle != null)
                    {
                        toggle.isOn = true;
                    }
                    SyncRowVisual(rowObj.transform, val, Configer.IsEffectOn);

                    if (Configer.IsEffectOn && Time.unscaledTime - _lastEffectPreviewTime >= 0.25f)
                    {
                        _lastEffectPreviewTime = Time.unscaledTime;
                        AudioManager.Instance.PlayEffect("音效.装备");
                    }
                }
            });

            return rowObj.transform;
        }

        private static void AlignRowToToggle(Transform panelTransform, Transform toggleTf, Transform rowTf)
        {
            if (panelTransform == null || toggleTf == null || rowTf == null)
            {
                return;
            }

            RectTransform toggleRect = toggleTf as RectTransform;
            RectTransform rowRect = rowTf as RectTransform;
            if (toggleRect == null || rowRect == null)
            {
                return;
            }

            // Use the toggle's Label text right edge if present, else fall back to toggle rect width
            Vector3[] corners = new Vector3[4];
            toggleRect.GetWorldCorners(corners);
            float centerYWorld = (corners[0].y + corners[1].y) * 0.5f;
            float rightXWorld = corners[2].x;

            Transform labelTf = toggleTf.FindChild("Label");
            RectTransform labelRect = labelTf as RectTransform;
            if (labelRect != null)
            {
                Vector3[] labelCorners = new Vector3[4];
                labelRect.GetWorldCorners(labelCorners);
                centerYWorld = (labelCorners[0].y + labelCorners[1].y) * 0.5f;
                // Place slider consistently to the right of the 2-character label ("音乐"/"音效")
                Text labelText = labelTf.GetComponent<Text>();
                float preferred = labelText != null ? Mathf.Min(labelText.preferredWidth, 120f) : 70f;
                Vector3 labelLeftLocal = panelTransform.InverseTransformPoint(labelCorners[0]);
                Vector3 targetLocal = new Vector3(
                    labelLeftLocal.x + preferred + 28f,
                    panelTransform.InverseTransformPoint(new Vector3(0f, centerYWorld, 0f)).y,
                    0f);
                rowRect.localPosition = targetLocal;
                return;
            }

            Vector3 fallbackLocal = panelTransform.InverseTransformPoint(new Vector3(rightXWorld, centerYWorld, 0f));
            rowRect.localPosition = new Vector3(fallbackLocal.x + 20f, fallbackLocal.y, 0f);
        }

        private static void SyncRowVisual(Transform rowTf, float volume, bool isOn)
        {
            if (rowTf == null)
            {
                return;
            }

            Transform sliderTf = rowTf.FindChild("Slider");
            if (sliderTf != null)
            {
                Slider slider = sliderTf.GetComponent<Slider>();
                if (slider != null)
                {
                    _suppressCallbacks = true;
                    try
                    {
                        slider.value = Mathf.Clamp01(volume);
                    }
                    finally
                    {
                        _suppressCallbacks = false;
                    }
                }

                Transform fillTf = sliderTf.FindChild("Fill Area/Fill");
                if (fillTf != null)
                {
                    Image fillImg = fillTf.GetComponent<Image>();
                    if (fillImg != null)
                    {
                        fillImg.color = isOn ? FillActiveColor : FillMutedColor;
                    }
                }

                Transform handleTf = sliderTf.FindChild("Handle Slide Area/Handle");
                if (handleTf != null)
                {
                    Image handleImg = handleTf.GetComponent<Image>();
                    if (handleImg != null)
                    {
                        handleImg.color = isOn ? HandleActiveColor : HandleMutedColor;
                    }
                }
            }

            Transform pctTf = rowTf.FindChild("PercentText");
            if (pctTf != null)
            {
                Text pctText = pctTf.GetComponent<Text>();
                if (pctText != null)
                {
                    int pct = Mathf.RoundToInt(Mathf.Clamp01(volume) * 100f);
                    pctText.text = isOn ? (pct + "%") : "静音";
                    pctText.color = isOn ? Color.white : new Color(0.75f, 0.75f, 0.78f, 0.85f);
                }
            }
        }
    }
}
