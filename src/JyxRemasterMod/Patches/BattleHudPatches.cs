using System;
using System.Collections.Generic;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using JyxRemasterMod.Services;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Implements Battle HUD Plan 1 (Minimal Xuan-Paper &amp; Ink):
    /// 1. Compact 2-boost speed cycle pill right under SpeedUpToggle: 1.8x (OFF) -> 3.0x -> 4.5x -> 1.8x.
    ///    Vanilla 加速 toggle stays synced (OFF = 1.8x, ON = last chosen boost stage).
    /// 2. Non-hover overhead compact ink pill on BattleSprite (Canvas/BuffText) showing abbreviated buffs/debuffs
    ///    with remaining turns; auto-hidden when 0 buffs and nudged clear of CurrentTagArrowObj.
    /// 3. Remaining turns appended to existing hover TooltipTextObj ("攻击强化 3（剩2回）").
    /// 4. Unified Esc closing for battle sub-modals (ItemDetailPanel / BattleRoleListPanel / LogPanel).
    /// </summary>
    [HarmonyPatch]
    internal static class BattleHudPatches
    {
        private const string SpeedStagePrefKey = "jyx_mod_battle_speed_stage";
        private const string SpeedPillName = "JyxMod_BattleSpeedPill";
        private const string BuffBackdropName = "JyxMod_BuffPillBg";

        private static int _lastBoostStage = BattleHudLogic.StageFast2;
        private static int _currentStage = BattleHudLogic.StageNormal;
        private static bool _suppressToggleCallback;

        private static int LoadSavedBoostStage()
        {
            int saved = PlayerPrefs.GetInt(SpeedStagePrefKey, BattleHudLogic.StageFast2);
            return saved == BattleHudLogic.StageFast1 ? BattleHudLogic.StageFast1 : BattleHudLogic.StageFast2;
        }

        private static void SaveBoostStage(int boostStage)
        {
            if (boostStage == BattleHudLogic.StageFast1 || boostStage == BattleHudLogic.StageFast2)
            {
                _lastBoostStage = boostStage;
                PlayerPrefs.SetInt(SpeedStagePrefKey, boostStage);
            }
        }

        // 1. BattleConfigUI: sync 2-boost speed cycle + mount sleek speed pill right below SpeedUpToggle
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleConfigUI), "Start")]
        private static void BattleConfigStartHudPostfix(BattleConfigUI __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableBattleHudEnhancements.Value)
            {
                return;
            }

            _lastBoostStage = LoadSavedBoostStage();
            _currentStage = Configer.IsSpeedUp ? _lastBoostStage : BattleHudLogic.StageNormal;
            ApplyCurrentStageTimeScale();
            EnsureSpeedCyclePill(__instance);
            RefreshSpeedPillVisual(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleConfigUI), nameof(BattleConfigUI.OnSpeedUp))]
        private static void BattleConfigOnSpeedUpHudPostfix(BattleConfigUI __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableBattleHudEnhancements.Value)
            {
                return;
            }

            if (_suppressToggleCallback)
            {
                return;
            }

            _currentStage = Configer.IsSpeedUp ? _lastBoostStage : BattleHudLogic.StageNormal;
            ApplyCurrentStageTimeScale();
            RefreshSpeedPillVisual(__instance);
        }

        private static void ApplyCurrentStageTimeScale()
        {
            float fastScale = Plugin.OverrideConfig.EnableBattleSpeedBoost.Value
                ? Plugin.OverrideConfig.BattleSpeedUpScale.Value
                : BattleHudLogic.BoostStage1Scale;
            Time.timeScale = BattleHudLogic.GetTimeScaleForStage(_currentStage, fastScale);
        }

        private static void EnsureSpeedCyclePill(BattleConfigUI configUi)
        {
            Transform existing = configUi.transform.FindChild(SpeedPillName);
            if (existing != null)
            {
                return;
            }

            Transform speedToggleTr = configUi.transform.FindChild("SpeedUpToggle");
            RectTransform speedRt = speedToggleTr != null ? speedToggleTr.GetComponent<RectTransform>() : null;

            Font uiFont = FindAnyFont(configUi.transform);

            GameObject pillObj = new GameObject(SpeedPillName, typeof(RectTransform), typeof(Image), typeof(Button));
            pillObj.layer = configUi.gameObject.layer;
            pillObj.transform.SetParent(configUi.transform, false);

            RectTransform rt = pillObj.GetComponent<RectTransform>();
            if (speedRt != null)
            {
                rt.anchorMin = speedRt.anchorMin;
                rt.anchorMax = speedRt.anchorMax;
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(speedRt.anchoredPosition.x, speedRt.anchoredPosition.y - 44f);
            }
            else
            {
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-18f, -74f);
            }
            rt.sizeDelta = new Vector2(88f, 26f);

            // Plan 1: Translucent dark ink + double antique bronze-gold border blending naturally under ink calligraphy
            Image bg = pillObj.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = new Color(0.08f, 0.06f, 0.055f, 0.86f);

            Outline outerBorder = pillObj.AddComponent<Outline>();
            outerBorder.effectColor = new Color(0.77f, 0.62f, 0.36f, 0.94f);
            outerBorder.effectDistance = new Vector2(1.5f, -1.5f);

            // Subtle inner dark-bronze hairline frame
            GameObject innerFrame = new GameObject("InnerHairline", typeof(RectTransform), typeof(Image));
            innerFrame.layer = configUi.gameObject.layer;
            innerFrame.transform.SetParent(pillObj.transform, false);
            RectTransform ifRt = innerFrame.GetComponent<RectTransform>();
            ifRt.anchorMin = Vector2.zero;
            ifRt.anchorMax = Vector2.one;
            ifRt.offsetMin = new Vector2(3f, 3f);
            ifRt.offsetMax = new Vector2(-3f, -3f);
            Image ifImg = innerFrame.GetComponent<Image>();
            ifImg.sprite = ModTheme.GetSolidSprite();
            ifImg.color = new Color(0f, 0f, 0f, 0f);
            Outline innerLine = innerFrame.AddComponent<Outline>();
            innerLine.effectColor = new Color(0.47f, 0.36f, 0.19f, 0.65f);
            innerLine.effectDistance = new Vector2(1f, -1f);

            GameObject labelObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObj.layer = configUi.gameObject.layer;
            labelObj.transform.SetParent(pillObj.transform, false);
            RectTransform lrt = labelObj.GetComponent<RectTransform>();
            lrt.anchorMin = Vector2.zero;
            lrt.anchorMax = Vector2.one;
            lrt.offsetMin = Vector2.zero;
            lrt.offsetMax = Vector2.zero;

            Text txt = labelObj.GetComponent<Text>();
            if (uiFont != null) txt.font = uiFont;
            txt.fontSize = 15;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.96f, 0.85f, 0.58f, 1f);
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            Shadow txtShadow = labelObj.AddComponent<Shadow>();
            txtShadow.effectColor = new Color(0f, 0f, 0f, 0.80f);
            txtShadow.effectDistance = new Vector2(1f, -1f);

            Button btn = pillObj.GetComponent<Button>();
            btn.targetGraphic = bg;
            btn.onClick.AddListener(delegate
            {
                OnSpeedPillClicked(configUi);
            });
        }

        private static void OnSpeedPillClicked(BattleConfigUI configUi)
        {
            _currentStage = BattleHudLogic.CycleNextStage(_currentStage);
            if (_currentStage != BattleHudLogic.StageNormal)
            {
                SaveBoostStage(_currentStage);
            }

            bool shouldSpeedUp = _currentStage != BattleHudLogic.StageNormal;
            Configer.IsSpeedUp = shouldSpeedUp;

            Transform speedToggleTr = configUi != null ? configUi.transform.FindChild("SpeedUpToggle") : null;
            Toggle toggle = speedToggleTr != null ? speedToggleTr.GetComponent<Toggle>() : null;
            if (toggle != null && toggle.isOn != shouldSpeedUp)
            {
                _suppressToggleCallback = true;
                try
                {
                    toggle.isOn = shouldSpeedUp;
                }
                finally
                {
                    _suppressToggleCallback = false;
                }
            }

            ApplyCurrentStageTimeScale();
            RefreshSpeedPillVisual(configUi);
        }

        private static void RefreshSpeedPillVisual(BattleConfigUI configUi)
        {
            if (configUi == null) return;
            Transform pillTr = configUi.transform.FindChild(SpeedPillName);
            if (pillTr == null) return;

            float fastScale = Plugin.OverrideConfig.EnableBattleSpeedBoost.Value
                ? Plugin.OverrideConfig.BattleSpeedUpScale.Value
                : BattleHudLogic.BoostStage1Scale;

            Image bg = pillTr.GetComponent<Image>();
            if (bg != null)
            {
                // Plan 1: Always translucent dark ink, slightly softer opacity when normal 1.8x
                bg.color = _currentStage == BattleHudLogic.StageNormal
                    ? new Color(0.08f, 0.06f, 0.055f, 0.72f)
                    : new Color(0.08f, 0.06f, 0.055f, 0.88f);
            }

            Transform lblTr = pillTr.FindChild("Label");
            Text txt = lblTr != null ? lblTr.GetComponent<Text>() : null;
            if (txt != null)
            {
                txt.text = BattleHudLogic.FormatCompactSpeedLabel(_currentStage, fastScale);
                if (_currentStage == BattleHudLogic.StageNormal)
                {
                    txt.color = new Color(0.84f, 0.80f, 0.71f, 0.90f);
                }
                else if (_currentStage == BattleHudLogic.StageFast1)
                {
                    txt.color = new Color(0.75f, 0.91f, 0.78f, 1f);
                }
                else
                {
                    txt.color = new Color(0.97f, 0.86f, 0.58f, 1f);
                }
            }
        }

        // 2. BattleSprite.Refresh: Non-hover compact overhead buff/debuff pill + remaining turns on Hover Tooltip
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleSprite), nameof(BattleSprite.Refresh))]
        private static void BattleSpriteRefreshHudPostfix(BattleSprite __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableBattleHudEnhancements.Value)
            {
                return;
            }

            List<BuffHudSnapshot> snapshots = BuildSnapshots(__instance.Buffs);

            // A) Update existing Hover Tooltip with full names + remaining rounds
            if (__instance.TooltipTextObj != null && __instance.Role != null)
            {
                Text tooltipText = __instance.TooltipTextObj.GetComponent<Text>();
                if (tooltipText != null)
                {
                    string tooltipBuffs = BattleHudLogic.FormatTooltipBuffText(snapshots);
                    string header = string.Format(
                        "{0}\n生命{1}/{2}\n内力{3}/{4}",
                        __instance.Role.Name,
                        __instance.Hp,
                        __instance.MaxHp,
                        __instance.Mp,
                        __instance.MaxMp);
                    tooltipText.text = string.IsNullOrEmpty(tooltipBuffs)
                        ? header
                        : (header + "\n" + tooltipBuffs);
                }
            }

            // B) Non-hover compact overhead ink pill using Canvas/BuffText
            Transform canvasTr = __instance.transform.FindChild("Canvas");
            if (canvasTr == null) return;
            Transform buffTr = canvasTr.FindChild("BuffText");
            if (buffTr == null) return;

            Text buffText = buffTr.GetComponent<Text>();
            if (buffText == null) return;

            if (snapshots.Count == 0)
            {
                buffText.text = string.Empty;
                buffTr.gameObject.SetActive(false);
                Transform bgHide = canvasTr.FindChild(BuffBackdropName);
                if (bgHide != null) bgHide.gameObject.SetActive(false);
                return;
            }

            string overheadText = BattleHudLogic.FormatOverheadBuffText(snapshots, 3);
            buffText.text = overheadText;
            buffText.supportRichText = true;
            buffText.alignment = TextAnchor.MiddleCenter;
            buffText.horizontalOverflow = HorizontalWrapMode.Overflow;
            buffText.verticalOverflow = VerticalWrapMode.Overflow;
            if (buffText.fontSize > 22 || buffText.fontSize < 12)
            {
                buffText.fontSize = 15;
            }

            Outline ol = buffTr.GetComponent<Outline>();
            if (ol == null)
            {
                ol = buffTr.gameObject.AddComponent<Outline>();
            }
            ol.effectColor = new Color(0.06f, 0.04f, 0.03f, 0.92f);
            ol.effectDistance = new Vector2(1f, -1f);

            // Ensure non-blocking so tile/sprite clicks pass cleanly through
            CanvasGroup cg = buffTr.GetComponent<CanvasGroup>();
            if (cg == null) cg = buffTr.gameObject.AddComponent<CanvasGroup>();
            cg.blocksRaycasts = false;
            cg.interactable = false;

            // Position neatly above NameTextObj (nudged slightly higher when CurrentTagArrowObj is visible)
            RectTransform buffRt = buffTr.GetComponent<RectTransform>();
            RectTransform nameRt = __instance.NameTextObj != null ? __instance.NameTextObj.GetComponent<RectTransform>() : null;
            bool arrowVisible = __instance.CurrentTagArrowObj != null && __instance.CurrentTagArrowObj.activeSelf;
            if (buffRt != null && nameRt != null)
            {
                float yOffset = arrowVisible ? 54f : 24f;
                buffRt.anchoredPosition = new Vector2(nameRt.anchoredPosition.x, nameRt.anchoredPosition.y + yOffset);
            }

            buffTr.gameObject.SetActive(true);
            SyncOverheadPillBackdrop(canvasTr, buffRt, buffText, HasAnyDebuff(snapshots));
        }

        // Also reposition overhead pill whenever IsCurrent toggles CurrentTagArrowObj
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleSprite), nameof(BattleSprite.IsCurrent), MethodType.Setter)]
        private static void BattleSpriteIsCurrentSetterPostfix(BattleSprite __instance)
        {
            if (__instance != null && Plugin.OverrideConfig.EnableBattleHudEnhancements.Value && __instance.Buffs.Count > 0)
            {
                __instance.Refresh();
            }
        }

        private static void SyncOverheadPillBackdrop(Transform canvasTr, RectTransform buffRt, Text buffText, bool hasDebuff)
        {
            if (canvasTr == null || buffRt == null || buffText == null) return;

            Transform bgTr = canvasTr.FindChild(BuffBackdropName);
            Image bgImg;
            if (bgTr == null)
            {
                GameObject bgObj = new GameObject(BuffBackdropName, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                bgObj.layer = canvasTr.gameObject.layer;
                bgObj.transform.SetParent(canvasTr, false);
                CanvasGroup cg = bgObj.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;

                bgImg = bgObj.GetComponent<Image>();
                bgImg.sprite = ModTheme.GetSolidSprite();
                Outline border = bgObj.AddComponent<Outline>();
                border.effectDistance = new Vector2(1f, -1f);
                bgTr = bgObj.transform;
            }
            else
            {
                bgImg = bgTr.GetComponent<Image>();
            }

            // Keep backdrop directly behind BuffText in sibling order
            int textIdx = buffRt.GetSiblingIndex();
            bgTr.SetSiblingIndex(Math.Max(0, textIdx));
            if (bgTr.GetSiblingIndex() >= buffRt.GetSiblingIndex())
            {
                buffRt.SetAsLastSibling();
            }

            float prefW = Mathf.Clamp(buffText.preferredWidth + 14f, 56f, 230f);
            float prefH = Mathf.Clamp(buffText.preferredHeight + 6f, 20f, 34f);

            RectTransform bgRt = bgTr.GetComponent<RectTransform>();
            bgRt.anchorMin = buffRt.anchorMin;
            bgRt.anchorMax = buffRt.anchorMax;
            bgRt.pivot = buffRt.pivot;
            bgRt.anchoredPosition = buffRt.anchoredPosition;
            bgRt.sizeDelta = new Vector2(prefW, prefH);

            if (bgImg != null)
            {
                bgImg.color = new Color(0.08f, 0.06f, 0.05f, 0.78f);
            }
            Outline borderOl = bgTr.GetComponent<Outline>();
            if (borderOl != null)
            {
                borderOl.effectColor = hasDebuff ? ModTheme.CinnabarSeal : ModTheme.GoldInner;
            }

            bgTr.gameObject.SetActive(true);
        }

        // 3. Unified Esc closing for battle sub-modals (prevents accidental rollback while closing overlays)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BattleField), "Update")]
        private static bool BattleFieldEscModalPrefix(BattleField __instance)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableUnifiedEscapeClose.Value
                || !Input.GetKeyDown(KeyCode.Escape))
            {
                return true;
            }

            if (__instance.itemDetailPanelObj != null && __instance.itemDetailPanelObj.activeSelf)
            {
                __instance.itemDetailPanelObj.SetActive(false);
                return false;
            }

            if (__instance.BattleRoleListPanelObj != null && __instance.BattleRoleListPanelObj.activeSelf)
            {
                __instance.BattleRoleListPanelObj.SetActive(false);
                return false;
            }

            if (__instance.logPanelObj != null && __instance.logPanelObj.activeSelf)
            {
                __instance.logPanelObj.SetActive(false);
                return false;
            }

            return true;
        }

        private static List<BuffHudSnapshot> BuildSnapshots(List<BuffInstance> buffs)
        {
            List<BuffHudSnapshot> result = new List<BuffHudSnapshot>();
            if (buffs == null) return result;
            for (int i = 0; i < buffs.Count; i++)
            {
                BuffInstance b = buffs[i];
                if (b == null || b.buff == null) continue;
                result.Add(new BuffHudSnapshot(b.buff.Name, b.Level, b.LeftRound, b.IsDebuff));
            }
            return result;
        }

        private static bool HasAnyDebuff(List<BuffHudSnapshot> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].IsDebuff) return true;
            }
            return false;
        }

        private static Font FindAnyFont(Transform root)
        {
            if (root == null) return null;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && texts[i].font != null)
                {
                    return texts[i].font;
                }
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
