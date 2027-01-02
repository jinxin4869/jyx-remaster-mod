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
        private const string SealTallyContainerName = "JyxMod_SealTallyContainer";
        private const int MaxVisibleSealStamps = 3;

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

        // 2. BattleSprite.Refresh: Mix 1+3 Seal-Stamp vertical strip beside HP/MP bar + Xuan-paper hover tooltip with effect hints
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleSprite), nameof(BattleSprite.Refresh))]
        private static void BattleSpriteRefreshHudPostfix(BattleSprite __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableBattleHudEnhancements.Value)
            {
                return;
            }

            List<BuffHudSnapshot> snapshots = BuildSnapshots(__instance.Buffs);
            List<BuffHudSnapshot> ordered = BattleHudLogic.OrderBuffsForDisplay(snapshots);

            // A) Update Hover Tooltip with opaque World A Xuan-paper card + full buff name, turns & effect explanation
            if (__instance.TooltipTextObj != null && __instance.Role != null)
            {
                StyleHoverTooltipAsXuanPaper(__instance.TooltipTextObj);
                Text tooltipText = __instance.TooltipTextObj.GetComponent<Text>();
                if (tooltipText != null)
                {
                    string tooltipBuffs = BattleHudLogic.FormatXuanPaperTooltipBuffText(ordered);
                    string header = string.Format(
                        "<b>{0}</b>\n<color=#5E4E3C>生命 {1}/{2}　内力 {3}/{4}</color>",
                        __instance.Role.Name,
                        __instance.Hp,
                        __instance.MaxHp,
                        __instance.Mp,
                        __instance.MaxMp);
                    tooltipText.supportRichText = true;
                    tooltipText.text = string.IsNullOrEmpty(tooltipBuffs)
                        ? header
                        : (header + "\n" + tooltipBuffs);

                    FitTooltipPanelHeight(__instance.TooltipTextObj, tooltipText, ordered.Count);
                }
            }

            // B) Suppress oversized vanilla Canvas/BuffText and legacy pill backdrop completely
            Transform canvasTr = __instance.transform.FindChild("Canvas");
            if (canvasTr == null) return;

            Transform oldBuffTr = canvasTr.FindChild("BuffText");
            if (oldBuffTr != null && oldBuffTr.gameObject.activeSelf)
            {
                oldBuffTr.gameObject.SetActive(false);
            }
            Transform oldBgTr = canvasTr.FindChild(BuffBackdropName);
            if (oldBgTr != null && oldBgTr.gameObject.activeSelf)
            {
                oldBgTr.gameObject.SetActive(false);
            }

            // C) Mount Mix 1+3 Seal-Stamp vertical strip inside _bg (same coordinate space as HpSlider/MpSlider!)
            Transform bgTr = canvasTr.FindChild("_bg");
            if (bgTr == null) return;

            RenderSealTallyStrip(bgTr, ordered);
        }

        private static void StyleHoverTooltipAsXuanPaper(GameObject tooltipTextObj)
        {
            if (tooltipTextObj == null || tooltipTextObj.transform.parent == null) return;

            Transform tooltipRoot = tooltipTextObj.transform.parent;
            Image bg = tooltipRoot.GetComponent<Image>();
            if (bg != null)
            {
                bg.sprite = ModTheme.GetSolidSprite();
                // High-opacity Xuan paper so background unit HP bars and seal stamps never bleed through
                bg.color = new Color(ModTheme.XuanPaper.r, ModTheme.XuanPaper.g, ModTheme.XuanPaper.b, 0.97f);
            }

            Outline outer = tooltipRoot.GetComponent<Outline>();
            if (outer == null) outer = tooltipRoot.gameObject.AddComponent<Outline>();
            outer.effectColor = ModTheme.BronzeOuter;
            outer.effectDistance = new Vector2(2f, -2f);

            // Elevate hovered tooltip above every other BattleSprite's world canvas to eliminate Z-order collisions
            Canvas tipCanvas = tooltipRoot.GetComponent<Canvas>();
            if (tipCanvas == null)
            {
                tipCanvas = tooltipRoot.gameObject.AddComponent<Canvas>();
                tipCanvas.overrideSorting = true;
                tipCanvas.sortingOrder = 50;
            }
            else if (!tipCanvas.overrideSorting || tipCanvas.sortingOrder < 50)
            {
                tipCanvas.overrideSorting = true;
                tipCanvas.sortingOrder = 50;
            }

            Text txt = tooltipTextObj.GetComponent<Text>();
            if (txt != null)
            {
                txt.color = ModTheme.InkTextPrimary;
                txt.fontSize = 15;
                txt.lineSpacing = 1.18f;
                txt.alignment = TextAnchor.UpperLeft;
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                txt.verticalOverflow = VerticalWrapMode.Overflow;

                Outline[] outlines = tooltipTextObj.GetComponents<Outline>();
                for (int i = 0; i < outlines.Length; i++) outlines[i].enabled = false;
                Shadow[] shadows = tooltipTextObj.GetComponents<Shadow>();
                for (int i = 0; i < shadows.Length; i++) shadows[i].enabled = false;

                RectTransform trt = tooltipTextObj.GetComponent<RectTransform>();
                if (trt != null)
                {
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = new Vector2(16f, 14f);
                    trt.offsetMax = new Vector2(-16f, -14f);
                }
            }
        }

        private static void FitTooltipPanelHeight(GameObject tooltipTextObj, Text tooltipText, int buffCount)
        {
            if (tooltipTextObj == null || tooltipTextObj.transform.parent == null || tooltipText == null) return;
            RectTransform rootRt = tooltipTextObj.transform.parent.GetComponent<RectTransform>();
            if (rootRt == null) return;

            // Keep single-line "生命 xxxx/xxxx　内力 xxxx/xxxx" from ever wrapping onto a second line
            float minWidth = buffCount > 0 ? 344f : 296f;
            float measuredWidth = minWidth;
            try
            {
                string[] lines = tooltipText.text != null ? tooltipText.text.Split('\n') : null;
                if (lines != null && lines.Length >= 2)
                {
                    TextGenerationSettings settings = tooltipText.GetGenerationSettings(new Vector2(600f, 120f));
                    settings.horizontalOverflow = HorizontalWrapMode.Overflow;
                    TextGenerator gen = tooltipText.cachedTextGeneratorForLayout;
                    float headerLineW = gen.GetPreferredWidth(lines[1], settings) / Mathf.Max(1f, tooltipText.pixelsPerUnit);
                    float titleLineW = gen.GetPreferredWidth(lines[0], settings) / Mathf.Max(1f, tooltipText.pixelsPerUnit);
                    float needed = Mathf.Max(headerLineW, titleLineW) + 40f;
                    measuredWidth = Mathf.Clamp(Mathf.Max(minWidth, needed), minWidth, 420f);
                }
            }
            catch
            {
                measuredWidth = minWidth;
            }

            // Apply width first so preferredHeight reflects actual wrapped line count cleanly
            rootRt.sizeDelta = new Vector2(measuredWidth, 320f);
            float minHeight = buffCount == 0 ? 88f : (82f + buffCount * 24f);
            float contentHeight = minHeight;
            try
            {
                float prefH = tooltipText.preferredHeight;
                if (prefH > 0f)
                {
                    contentHeight = Mathf.Max(minHeight, prefH + 30f);
                }
            }
            catch
            {
                contentHeight = minHeight;
            }

            float finalHeight = Mathf.Clamp(contentHeight, 88f, 300f);
            rootRt.sizeDelta = new Vector2(measuredWidth, finalHeight);
        }

        private static void RenderSealTallyStrip(Transform bgTr, List<BuffHudSnapshot> ordered)
        {
            Transform existing = bgTr.FindChild(SealTallyContainerName);
            if (ordered == null || ordered.Count == 0)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            int layer = bgTr.gameObject.layer;
            Font uiFont = FindAnyFont(bgTr);

            if (existing == null)
            {
                GameObject holder = new GameObject(SealTallyContainerName, typeof(RectTransform), typeof(CanvasGroup));
                holder.layer = layer;
                holder.transform.SetParent(bgTr, false);
                CanvasGroup cg = holder.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;

                RectTransform hrt = holder.GetComponent<RectTransform>();
                hrt.anchorMin = new Vector2(0.5f, 0.5f);
                hrt.anchorMax = new Vector2(0.5f, 0.5f);
                hrt.pivot = new Vector2(0f, 1f);
                // Dock neatly 5px to the right of the 60px HP/MP bar (right edge at x = +29.4, top at y = +12)
                hrt.anchoredPosition = new Vector2(34f, 12f);
                hrt.sizeDelta = new Vector2(24f, 84f);
                existing = holder.transform;
            }

            for (int i = existing.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(existing.GetChild(i).gameObject);
            }

            int showCount = Math.Min(ordered.Count, MaxVisibleSealStamps);
            float y = 0f;
            for (int i = 0; i < showCount; i++)
            {
                BuffHudSnapshot b = ordered[i];
                string glyph = BattleHudLogic.GetSingleCharSealGlyph(b.Name);
                string turnText = b.LeftRound > 0 ? b.LeftRound.ToString() : string.Empty;
                CreateSingleSealStamp(existing, layer, uiFont, glyph, turnText, b.IsDebuff, y);
                y -= 20f;
            }

            if (ordered.Count > MaxVisibleSealStamps)
            {
                int extra = ordered.Count - MaxVisibleSealStamps;
                CreateOverflowSealStamp(existing, layer, uiFont, "+" + extra, y);
            }

            existing.gameObject.SetActive(true);
        }

        private static void CreateSingleSealStamp(
            Transform parent,
            int layer,
            Font uiFont,
            string glyph,
            string turnText,
            bool isDebuff,
            float y)
        {
            GameObject stamp = new GameObject("Seal_" + glyph, typeof(RectTransform), typeof(Image));
            stamp.layer = layer;
            stamp.transform.SetParent(parent, false);

            RectTransform rt = stamp.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(20f, 18f);

            Image bg = stamp.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = isDebuff
                ? new Color(0.620f, 0.204f, 0.165f, 0.94f)   // World A Cinnabar Seal (#9E342A)
                : new Color(0.212f, 0.361f, 0.306f, 0.94f);  // World A Celadon Seal (#365C4E)

            Outline border = stamp.AddComponent<Outline>();
            border.effectColor = isDebuff
                ? new Color(0.949f, 0.729f, 0.659f, 0.95f)   // Pale warm rose hairline
                : ModTheme.GoldInner;                        // Antique gold hairline
            border.effectDistance = new Vector2(1f, -1f);

            // 1-char ivory seal monogram
            GameObject glyphObj = new GameObject("Glyph", typeof(RectTransform), typeof(Text));
            glyphObj.layer = layer;
            glyphObj.transform.SetParent(stamp.transform, false);
            RectTransform grt = glyphObj.GetComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(-1f, 0f);
            grt.offsetMax = new Vector2(-3f, 0f);

            Text gt = glyphObj.GetComponent<Text>();
            if (uiFont != null) gt.font = uiFont;
            gt.text = glyph;
            gt.fontSize = 12;
            gt.fontStyle = FontStyle.Bold;
            gt.alignment = TextAnchor.MiddleCenter;
            gt.color = ModTheme.IvoryText;

            // Corner turn counter pip (bottom-right)
            if (!string.IsNullOrEmpty(turnText))
            {
                GameObject pip = new GameObject("TurnPip", typeof(RectTransform), typeof(Image));
                pip.layer = layer;
                pip.transform.SetParent(stamp.transform, false);
                RectTransform prt = pip.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(1f, 0f);
                prt.anchorMax = new Vector2(1f, 0f);
                prt.pivot = new Vector2(1f, 0f);
                prt.anchoredPosition = Vector2.zero;
                prt.sizeDelta = new Vector2(9f, 10f);

                Image pImg = pip.GetComponent<Image>();
                pImg.sprite = ModTheme.GetSolidSprite();
                pImg.color = new Color(0.086f, 0.055f, 0.039f, 0.95f);

                GameObject numObj = new GameObject("Num", typeof(RectTransform), typeof(Text));
                numObj.layer = layer;
                numObj.transform.SetParent(pip.transform, false);
                RectTransform nrt = numObj.GetComponent<RectTransform>();
                nrt.anchorMin = Vector2.zero;
                nrt.anchorMax = Vector2.one;
                nrt.offsetMin = Vector2.zero;
                nrt.offsetMax = Vector2.zero;

                Text nt = numObj.GetComponent<Text>();
                if (uiFont != null) nt.font = uiFont;
                nt.text = turnText;
                nt.fontSize = 9;
                nt.fontStyle = FontStyle.Bold;
                nt.alignment = TextAnchor.MiddleCenter;
                nt.horizontalOverflow = HorizontalWrapMode.Overflow;
                nt.verticalOverflow = VerticalWrapMode.Overflow;
                nt.color = new Color(0.988f, 0.894f, 0.596f, 1f);
            }
        }

        private static void CreateOverflowSealStamp(Transform parent, int layer, Font uiFont, string label, float y)
        {
            GameObject stamp = new GameObject("Seal_Overflow", typeof(RectTransform), typeof(Image));
            stamp.layer = layer;
            stamp.transform.SetParent(parent, false);

            RectTransform rt = stamp.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(20f, 15f);

            Image bg = stamp.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = ModTheme.WalnutNeutral;
            Outline border = stamp.AddComponent<Outline>();
            border.effectColor = ModTheme.GoldInner;
            border.effectDistance = new Vector2(1f, -1f);

            GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tObj.layer = layer;
            tObj.transform.SetParent(stamp.transform, false);
            RectTransform trt = tObj.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Text t = tObj.GetComponent<Text>();
            if (uiFont != null) t.font = uiFont;
            t.text = label;
            t.fontSize = 10;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = ModTheme.IvoryText;
        }

        // Keep BattleSprite.IsCurrent hook as no-op refresh safety (vertical right strip never collides with turn arrow)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleSprite), nameof(BattleSprite.IsCurrent), MethodType.Setter)]
        private static void BattleSpriteIsCurrentSetterPostfix(BattleSprite __instance)
        {
            if (__instance != null && Plugin.OverrideConfig.EnableBattleHudEnhancements.Value && __instance.Buffs.Count > 0)
            {
                __instance.Refresh();
            }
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
