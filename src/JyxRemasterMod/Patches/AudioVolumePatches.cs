using HarmonyLib;
using JyGame;
using JyxRemasterMod.Services;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch]
    internal static class AudioVolumePatches
    {
        private const string MusicRowName = "JyxMod_MusicVolumeRow";
        private const string EffectRowName = "JyxMod_EffectVolumeRow";

        private static bool _suppressCallbacks;
        private static float _lastEffectPreviewTime = -10f;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AudioManager), "Start")]
        private static void AudioManagerStartPostfix(AudioManager __instance)
        {
            AudioVolumeService.ApplyTo(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AudioManager), nameof(AudioManager.Play))]
        private static void AudioManagerPlayPostfix(AudioManager __instance)
        {
            AudioVolumeService.ApplyTo(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AudioManager), nameof(AudioManager.PlayEffect))]
        private static void AudioManagerPlayEffectPostfix(AudioManager __instance)
        {
            AudioVolumeService.ApplyTo(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Low)]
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

            SyncRowVisual(__instance.transform.FindChild(MusicRowName), AudioVolumeService.MusicVolume, Configer.IsMusicOn);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.OnEffect))]
        private static void SystemPanelOnEffectPostfix(SystemPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableVolumeSliders.Value || __instance == null)
            {
                return;
            }

            SyncRowVisual(__instance.transform.FindChild(EffectRowName), AudioVolumeService.EffectVolume, Configer.IsEffectOn);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.CancelButtonClicked))]
        private static void SystemPanelCancelFlushPostfix()
        {
            AudioVolumeService.FlushIfDirty();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.Save))]
        private static void SystemPanelSaveFlushPostfix()
        {
            AudioVolumeService.FlushIfDirty();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.Load))]
        private static void SystemPanelLoadFlushPostfix()
        {
            AudioVolumeService.FlushIfDirty();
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
                SyncRowVisual(row, AudioVolumeService.MusicVolume, Configer.IsMusicOn);
            }

            if (effectToggleTf != null)
            {
                Transform row = panel.transform.FindChild(EffectRowName);
                if (row == null)
                {
                    row = CreateVolumeRow(panel, effectToggleTf, EffectRowName, false);
                }
                AlignRowToToggle(panel.transform, effectToggleTf, row);
                SyncRowVisual(row, AudioVolumeService.EffectVolume, Configer.IsEffectOn);
            }

            AudioVolumeService.ApplyTo(AudioManager.Instance);
        }

        private static Transform CreateVolumeRow(SystemPanelUI panel, Transform toggleTf, string rowName, bool isMusic)
        {
            Text sampleLabel = toggleTf.GetComponentInChildren<Text>();
            Font font = sampleLabel != null ? sampleLabel.font : Resources.GetBuiltinResource<Font>("Arial.ttf");
            int fontSize = sampleLabel != null ? Mathf.Clamp(sampleLabel.fontSize - 2, 16, 28) : 22;

            Slider slider;
            Text valueText;
            bool onLightSurface = Plugin.OverrideConfig.EnableWorldAUiRedesign.Value;
            GameObject rowObj = UiControlFactory.CreateLabeledSliderRow(
                panel.transform,
                panel.gameObject.layer,
                rowName,
                font,
                fontSize,
                168f,
                out slider,
                out valueText,
                onLightSurface);

            Toggle toggle = toggleTf.GetComponent<Toggle>();
            slider.onValueChanged.AddListener(delegate(float val)
            {
                if (_suppressCallbacks)
                {
                    return;
                }

                if (isMusic)
                {
                    AudioVolumeService.MusicVolume = val;
                    if (val > 0.005f && !Configer.IsMusicOn && toggle != null)
                    {
                        toggle.isOn = true;
                    }
                    SyncRowVisual(rowObj.transform, val, Configer.IsMusicOn);
                }
                else
                {
                    AudioVolumeService.EffectVolume = val;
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
                Text labelText = labelTf.GetComponent<Text>();
                float preferred = labelText != null ? Mathf.Min(labelText.preferredWidth, 120f) : 70f;
                Vector3 labelLeftLocal = panelTransform.InverseTransformPoint(labelCorners[0]);
                rowRect.localPosition = new Vector3(
                    labelLeftLocal.x + preferred + 28f,
                    panelTransform.InverseTransformPoint(new Vector3(0f, centerYWorld, 0f)).y,
                    0f);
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
                        fillImg.color = isOn ? ModTheme.FillActive : ModTheme.FillMuted;
                    }
                }

                Transform handleTf = sliderTf.FindChild("Handle Slide Area/Handle");
                if (handleTf != null)
                {
                    Image handleImg = handleTf.GetComponent<Image>();
                    if (handleImg != null)
                    {
                        handleImg.color = isOn ? ModTheme.HandleActive : ModTheme.HandleMuted;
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
                    bool onLight = Plugin.OverrideConfig.EnableWorldAUiRedesign.Value;
                    pctText.color = onLight
                        ? (isOn ? ModTheme.InkTextPrimary : ModTheme.InkTextSecondary)
                        : (isOn ? ModTheme.IvoryText : ModTheme.ParchmentMutedText);
                }
            }
        }
    }
}
