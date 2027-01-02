using System;
using System.Reflection;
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
    /// Integrates "江湖备忘" cleanly as the 4th tab inside AchievementPanelUI
    /// (江湖历练 / 我的成就 / 武学精通 / 江湖备忘) so nothing floats over the map or close buttons,
    /// fixes AchievementPanel completion-rate contrast on Xuan paper,
    /// and provides unified Esc closing for ShopUI (stores &amp; Squirrel Inn chest).
    /// </summary>
    [HarmonyPatch]
    internal static class WorldMapHudPatches
    {
        private const string MemoTabButtonName = "JyxMod_ButtonJianghubeiwang";
        private const string MemoTabBadgeName = "JyxMod_MemoCountBadge";
        private const string MemoTabPanelName = "JyxMod_TabJianghuBeiwang";
        private const string MemoBodyName = "JyxMod_MemoTwoColumnBody";

        private static readonly MethodInfo AchievementHideAllMethod =
            AccessTools.Method(typeof(AchievementPanelUI), "HideAll");

        // 1. Add 4th tab "江湖备忘" inside AchievementPanelUI + evenly align all 4 tabs
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), nameof(AchievementPanelUI.Show))]
        private static void AchievementPanelShowMemoTabPostfix(AchievementPanelUI __instance)
        {
            if (__instance == null)
            {
                return;
            }

            FixCompletionRateContrast(__instance);

            if (!Plugin.OverrideConfig.EnableWorldMapMemoHud.Value)
            {
                return;
            }

            EnsureMemoTab(__instance);
            RefreshMemoTabButtonLabel(__instance);

            Transform memoPanel = __instance.transform.FindChild(MemoTabPanelName);
            if (memoPanel != null)
            {
                memoPanel.gameObject.SetActive(false);
            }
        }

        // Automatically hide our 4th tab whenever the user switches to any of the 3 vanilla tabs
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), "HideAll")]
        private static void AchievementPanelHideAllPostfix(AchievementPanelUI __instance)
        {
            if (__instance == null)
            {
                return;
            }

            Transform memoPanel = __instance.transform.FindChild(MemoTabPanelName);
            if (memoPanel != null)
            {
                memoPanel.gameObject.SetActive(false);
            }
        }

        // Unified Esc closing for ShopUI (MessageBox -> ItemDetail -> Exit Shop back to map)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShopUI), "Update")]
        private static void ShopUiEscClosePostfix(ShopUI __instance)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableUnifiedEscapeClose.Value
                || !Input.GetKeyDown(KeyCode.Escape))
            {
                return;
            }

            if (__instance.MessageBoxObj != null && __instance.MessageBoxObj.activeSelf)
            {
                __instance.MessageBoxObj.SetActive(false);
                return;
            }

            if (__instance.ItemDetailPanelObj != null && __instance.ItemDetailPanelObj.activeSelf)
            {
                __instance.ItemDetailPanelObj.SetActive(false);
                return;
            }

            if (RuntimeData.Instance != null && RuntimeData.Instance.gameEngine != null)
            {
                RuntimeData.Instance.gameEngine.SwitchGameScene("map", RuntimeData.Instance.CurrentBigMap);
            }
        }

        private static void FixCompletionRateContrast(AchievementPanelUI panel)
        {
            if (panel == null || panel.ChengjiuWanchengTextObj == null)
            {
                return;
            }

            Text txt = panel.ChengjiuWanchengTextObj.GetComponent<Text>();
            if (txt != null)
            {
                txt.color = ModTheme.CinnabarHeading;
                txt.fontStyle = FontStyle.Bold;
            }
        }

        private static void EnsureMemoTab(AchievementPanelUI panel)
        {
            Transform buttonsTf = panel.transform.FindChild("Buttons");
            if (buttonsTf == null)
            {
                return;
            }

            // Re-space the 3 vanilla tabs cleanly to make room for the 4th tab before ButtonClose (x = 489)
            SetTabButtonRect(buttonsTf.FindChild("ButtonJianghulilian"), -345f, 227f, 176f, 50f);
            SetTabButtonRect(buttonsTf.FindChild("ButtonWodechengjiu"), -135f, 227f, 176f, 50f);
            SetTabButtonRect(buttonsTf.FindChild("ButtonWuxuejingtong"), 75f, 227f, 176f, 50f);

            int layer = panel.gameObject.layer;
            Font uiFont = FindPanelFont(panel);

            // Create 4th tab button if absent
            Transform memoBtnTf = buttonsTf.FindChild(MemoTabButtonName);
            if (memoBtnTf == null)
            {
                GameObject btnObj = new GameObject(MemoTabButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.layer = layer;
                btnObj.transform.SetParent(buttonsTf, false);

                RectTransform brt = btnObj.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.5f, 0.5f);
                brt.anchorMax = new Vector2(0.5f, 0.5f);
                brt.pivot = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = new Vector2(285f, 227f);
                brt.sizeDelta = new Vector2(176f, 50f);

                Image btnImg = btnObj.GetComponent<Image>();
                if (!UiSkinService.TryApplySkin(btnImg, "ui_button_secondary", false, true))
                {
                    btnImg.sprite = ModTheme.GetSolidSprite();
                    btnImg.color = new Color(0.16f, 0.11f, 0.08f, 0.96f);
                    Outline border = btnObj.AddComponent<Outline>();
                    border.effectColor = ModTheme.GoldInner;
                    border.effectDistance = new Vector2(1.5f, -1.5f);
                }

                // Use matching brush-calligraphy sprite (ui_tab_jianghubeiwang.png) identically to the 3 vanilla tabs
                Sprite tabCalligraphy;
                if (UiSkinService.TryGetSkinSprite("ui_tab_jianghubeiwang", out tabCalligraphy))
                {
                    GameObject imgObj = new GameObject("Image", typeof(RectTransform), typeof(Image));
                    imgObj.layer = layer;
                    imgObj.transform.SetParent(btnObj.transform, false);
                    RectTransform irt = imgObj.GetComponent<RectTransform>();
                    irt.anchorMin = new Vector2(0.5f, 0.5f);
                    irt.anchorMax = new Vector2(0.5f, 0.5f);
                    irt.pivot = new Vector2(0.5f, 0.5f);
                    irt.anchoredPosition = Vector2.zero;
                    irt.sizeDelta = new Vector2(147f, 38f);

                    Image cImg = imgObj.GetComponent<Image>();
                    cImg.sprite = tabCalligraphy;
                    cImg.preserveAspect = true;
                    cImg.color = Color.white;
                }
                else
                {
                    GameObject lblObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
                    lblObj.layer = layer;
                    lblObj.transform.SetParent(btnObj.transform, false);
                    RectTransform lrt = lblObj.GetComponent<RectTransform>();
                    lrt.anchorMin = Vector2.zero;
                    lrt.anchorMax = Vector2.one;
                    lrt.offsetMin = new Vector2(6f, 0f);
                    lrt.offsetMax = new Vector2(-6f, 0f);

                    Text lblTxt = lblObj.GetComponent<Text>();
                    if (uiFont != null) lblTxt.font = uiFont;
                    lblTxt.text = "江湖备忘";
                    lblTxt.fontSize = 22;
                    lblTxt.fontStyle = FontStyle.Bold;
                    lblTxt.alignment = TextAnchor.MiddleCenter;
                    lblTxt.color = new Color(0.95f, 0.77f, 0.44f, 1f);

                    Outline lblOutline = lblObj.AddComponent<Outline>();
                    lblOutline.effectColor = new Color(0.10f, 0.05f, 0.02f, 0.95f);
                    lblOutline.effectDistance = new Vector2(1.2f, -1.2f);
                }

                // Compact top-right cinnabar badge for actionable count (hidden when 0)
                GameObject badgeObj = new GameObject(MemoTabBadgeName, typeof(RectTransform), typeof(Image));
                badgeObj.layer = layer;
                badgeObj.transform.SetParent(btnObj.transform, false);
                RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
                badgeRt.anchorMin = new Vector2(1f, 1f);
                badgeRt.anchorMax = new Vector2(1f, 1f);
                badgeRt.pivot = new Vector2(0.5f, 0.5f);
                badgeRt.anchoredPosition = new Vector2(-4f, -4f);
                badgeRt.sizeDelta = new Vector2(24f, 24f);

                Image badgeImg = badgeObj.GetComponent<Image>();
                badgeImg.sprite = ModTheme.GetSolidSprite();
                badgeImg.color = ModTheme.CinnabarSeal;
                Outline badgeOl = badgeObj.AddComponent<Outline>();
                badgeOl.effectColor = ModTheme.GoldInner;
                badgeOl.effectDistance = new Vector2(1.2f, -1.2f);

                GameObject badgeTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                badgeTxtObj.layer = layer;
                badgeTxtObj.transform.SetParent(badgeObj.transform, false);
                RectTransform btrt = badgeTxtObj.GetComponent<RectTransform>();
                btrt.anchorMin = Vector2.zero;
                btrt.anchorMax = Vector2.one;
                btrt.offsetMin = Vector2.zero;
                btrt.offsetMax = Vector2.zero;
                Text bTxt = badgeTxtObj.GetComponent<Text>();
                if (uiFont != null) bTxt.font = uiFont;
                bTxt.fontSize = 14;
                bTxt.fontStyle = FontStyle.Bold;
                bTxt.alignment = TextAnchor.MiddleCenter;
                bTxt.color = ModTheme.IvoryText;
                badgeObj.SetActive(false);

                Button btn = btnObj.GetComponent<Button>();
                btn.targetGraphic = btnImg;
                AchievementPanelUI capturedPanel = panel;
                btn.onClick.AddListener(delegate
                {
                    OnMemoTabClicked(capturedPanel);
                });
            }
            else
            {
                SetTabButtonRect(memoBtnTf, 285f, 227f, 176f, 50f);
                Image btnImg = memoBtnTf.GetComponent<Image>();
                if (btnImg != null)
                {
                    UiSkinService.TryApplySkin(btnImg, "ui_button_secondary", false, true);
                }
            }

            // Create 4th tab content container if absent
            Transform memoPanelTf = panel.transform.FindChild(MemoTabPanelName);
            if (memoPanelTf == null)
            {
                GameObject tabObj = new GameObject(MemoTabPanelName, typeof(RectTransform));
                tabObj.layer = layer;
                tabObj.transform.SetParent(panel.transform, false);

                // Place cleanly below the top divider (y = +166.9) with generous 920x380 Xuan-paper canvas
                RectTransform trt = tabObj.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.5f, 0.5f);
                trt.anchorMax = new Vector2(0.5f, 0.5f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(-10f, -45f);
                trt.sizeDelta = new Vector2(920f, 380f);

                GameObject bodyObj = new GameObject(MemoBodyName, typeof(RectTransform));
                bodyObj.layer = layer;
                bodyObj.transform.SetParent(tabObj.transform, false);
                RectTransform bodyRt = bodyObj.GetComponent<RectTransform>();
                bodyRt.anchorMin = Vector2.zero;
                bodyRt.anchorMax = Vector2.one;
                bodyRt.offsetMin = Vector2.zero;
                bodyRt.offsetMax = Vector2.zero;

                tabObj.SetActive(false);
            }
        }

        private static void SetTabButtonRect(Transform tf, float x, float y, float w, float h)
        {
            RectTransform rt = tf as RectTransform;
            if (rt == null) return;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
        }

        private static void OnMemoTabClicked(AchievementPanelUI panel)
        {
            if (panel == null) return;

            AudioManager.Instance.PlayEffect("音效.装备");

            if (AchievementHideAllMethod != null)
            {
                AchievementHideAllMethod.Invoke(panel, null);
            }
            else
            {
                if (panel.TabJianghuLilian != null) panel.TabJianghuLilian.SetActive(false);
                if (panel.TabChengjiu != null) panel.TabChengjiu.SetActive(false);
                if (panel.TabWuxue != null) panel.TabWuxue.SetActive(false);
            }

            Transform memoPanel = panel.transform.FindChild(MemoTabPanelName);
            if (memoPanel != null)
            {
                RefreshMemoTabContent(panel, memoPanel);
                memoPanel.gameObject.SetActive(true);
            }
        }

        private static MemoEntry[] BuildCurrentEntries()
        {
            if (RuntimeData.Instance == null)
            {
                return new MemoEntry[0];
            }

            int round = RuntimeData.Instance.Round;
            int rank = RuntimeData.Instance.Rank;
            bool mojiaClaimed = HiddenBossSkillPatches.HasClaimedGroupThisRound(BossSkillGroup.Mojia);
            bool heiyanClaimed = HiddenBossSkillPatches.HasClaimedGroupThisRound(BossSkillGroup.Heiyan);

            return WorldMapMemoLogic.BuildEntries(
                round,
                rank,
                storyKey => RuntimeData.Instance.KeyValues != null && RuntimeData.Instance.KeyValues.ContainsKey(storyKey),
                mojiaClaimed,
                heiyanClaimed);
        }

        private static void RefreshMemoTabButtonLabel(AchievementPanelUI panel)
        {
            Transform buttonsTf = panel.transform.FindChild("Buttons");
            if (buttonsTf == null) return;

            Transform btnTf = buttonsTf.FindChild(MemoTabButtonName);
            if (btnTf == null) return;

            MemoEntry[] entries = BuildCurrentEntries();
            int actionable = WorldMapMemoLogic.CountActionable(entries);

            Transform badgeTf = btnTf.FindChild(MemoTabBadgeName);
            if (badgeTf != null)
            {
                badgeTf.gameObject.SetActive(actionable > 0);
                Text bt = badgeTf.GetComponentInChildren<Text>();
                if (bt != null) bt.text = actionable.ToString();
            }

            // Fallback text label (only exists when ui_tab_jianghubeiwang.png is absent)
            Transform lblTf = btnTf.FindChild("Label");
            Text txt = lblTf != null ? lblTf.GetComponent<Text>() : null;
            if (txt != null)
            {
                txt.text = "江湖备忘";
            }
        }

        private static void RefreshMemoTabContent(AchievementPanelUI panel, Transform memoPanel)
        {
            Transform bodyTr = memoPanel.FindChild(MemoBodyName);
            if (bodyTr == null || RuntimeData.Instance == null) return;

            for (int i = bodyTr.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(bodyTr.GetChild(i).gameObject);
            }

            MemoEntry[] entries = BuildCurrentEntries();
            RefreshMemoTabButtonLabel(panel);

            int layer = memoPanel.gameObject.layer;
            Font uiFont = FindPanelFont(panel);
            int scaleMode = Plugin.OverrideConfig.EnableGlobalTextScale.Value
                ? UiDisplaySettingsService.TextScaleMode
                : UiTextScaleCalculator.ModeStandard;

            int headSize = UiTextScaleCalculator.ComputeScaledFontSize(20, scaleMode, 18, 24);
            int titleSize = UiTextScaleCalculator.ComputeScaledFontSize(17, scaleMode, 16, 21);
            int detailSize = UiTextScaleCalculator.ComputeScaledFontSize(14, scaleMode, 13, 18);
            int badgeSize = UiTextScaleCalculator.ComputeScaledFontSize(13, scaleMode, 12, 16);

            // Left column: 剧情与武道进度 (x = 0 .. 442) with scrollable storyline list + pinned Shaolin/Wudang checklist
            Transform leftCol = CreateColumnContainer(bodyTr, layer, "LeftCol", 0f, 442f);
            float leftY = 0f;
            CreateSectionHeader(leftCol, layer, uiFont, "剧情与武道进度（可滚动）", headSize, ModTheme.InkTextPrimary, leftY);
            leftY -= 36f;

            // Scrollable viewport (236px tall so 3.2 cards show clearly and mouse wheel scrolls smoothly)
            const float scrollHeight = 236f;
            GameObject scrollObj = new GameObject("StoryScrollView", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            scrollObj.layer = layer;
            scrollObj.transform.SetParent(leftCol, false);
            RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
            scrollRt.anchorMin = new Vector2(0f, 1f);
            scrollRt.anchorMax = new Vector2(1f, 1f);
            scrollRt.pivot = new Vector2(0.5f, 1f);
            scrollRt.anchoredPosition = new Vector2(0f, leftY);
            scrollRt.sizeDelta = new Vector2(0f, scrollHeight);

            Image scrollMaskImg = scrollObj.GetComponent<Image>();
            scrollMaskImg.sprite = ModTheme.GetSolidSprite();
            scrollMaskImg.color = new Color(1f, 1f, 1f, 0.01f);
            Mask mask = scrollObj.GetComponent<Mask>();
            mask.showMaskGraphic = false;

            GameObject contentObj = new GameObject("Content", typeof(RectTransform));
            contentObj.layer = layer;
            contentObj.transform.SetParent(scrollObj.transform, false);
            RectTransform contentRt = contentObj.GetComponent<RectTransform>();
            contentRt.anchorMin = new Vector2(0f, 1f);
            contentRt.anchorMax = new Vector2(1f, 1f);
            contentRt.pivot = new Vector2(0.5f, 1f);
            contentRt.anchoredPosition = Vector2.zero;

            float innerY = 0f;
            for (int i = 0; i < entries.Length; i++)
            {
                if (!entries[i].IsHiddenBossSection)
                {
                    CreateEntryCard(contentObj.transform, layer, uiFont, entries[i], titleSize, detailSize, badgeSize, innerY);
                    innerY -= 72f;
                }
            }
            contentRt.sizeDelta = new Vector2(0f, Mathf.Max(scrollHeight, Mathf.Abs(innerY)));

            ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
            sr.content = contentRt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;

            // Classic vanilla Shaolin / Wudang per-round stat-up & challenge checklist pinned below scroll list
            leftY -= (scrollHeight + 8f);
            CreateHorizontalRule(leftCol, layer, leftY);
            leftY -= 10f;
            CreateVanillaSectChecklistCard(leftCol, layer, uiFont, detailSize, leftY);

            // Subtle vertical gold divider at center (x = 460)
            GameObject vDiv = new GameObject("VerticalDivider", typeof(RectTransform), typeof(Image));
            vDiv.layer = layer;
            vDiv.transform.SetParent(bodyTr, false);
            RectTransform vRt = vDiv.GetComponent<RectTransform>();
            vRt.anchorMin = new Vector2(0f, 0f);
            vRt.anchorMax = new Vector2(0f, 1f);
            vRt.pivot = new Vector2(0.5f, 0.5f);
            vRt.anchoredPosition = new Vector2(460f, 0f);
            vRt.sizeDelta = new Vector2(1.5f, -12f);
            Image vImg = vDiv.GetComponent<Image>();
            vImg.sprite = ModTheme.GetSolidSprite();
            vImg.color = new Color(ModTheme.GoldInner.r, ModTheme.GoldInner.g, ModTheme.GoldInner.b, 0.65f);

            // Right column: 本周目隐藏强敌（各限1次） + 当前周目概览 (x = 478 .. 920)
            Transform rightCol = CreateColumnContainer(bodyTr, layer, "RightCol", 478f, 442f);
            float rightY = 0f;
            CreateSectionHeader(rightCol, layer, uiFont, "本周目隐藏强敌（各限1次）", headSize, ModTheme.CinnabarSeal, rightY);
            rightY -= 36f;

            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].IsHiddenBossSection)
                {
                    CreateEntryCard(rightCol, layer, uiFont, entries[i], titleSize, detailSize, badgeSize, rightY);
                    rightY -= 72f;
                }
            }

            // Current-round quick overview card at bottom-right (fits cleanly inside 380px panel height)
            rightY -= 2f;
            CreateHorizontalRule(rightCol, layer, rightY);
            rightY -= 10f;
            CreatePerRoundChecklistCard(rightCol, layer, uiFont, detailSize, rightY);
            rightY -= 68f;
            CreateRoundSummaryCard(rightCol, layer, uiFont, titleSize, detailSize, rightY);
        }

        private static void CreatePerRoundChecklistCard(Transform parent, int layer, Font uiFont, int fontSize, float y)
        {
            bool daohuangDone = SaberExpansionPatches.HasClaimedDaohuangThisRound();
            WorldMapMemoLogic.RoundChallengeItem[] items = WorldMapMemoLogic.BuildPerRoundChecklist(
                daohuangDone,
                key => RuntimeData.Instance != null
                    && RuntimeData.Instance.KeyValues != null
                    && RuntimeData.Instance.KeyValues.ContainsKey(key));

            GameObject card = new GameObject("PerRoundChecklistCard", typeof(RectTransform), typeof(Image));
            card.layer = layer;
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(0f, 62f);

            Image bg = card.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = new Color(ModTheme.XuanPaperSub.r, ModTheme.XuanPaperSub.g, ModTheme.XuanPaperSub.b, 0.90f);
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = ModTheme.GoldInner;
            ol.effectDistance = new Vector2(1f, -1f);

            GameObject hdrObj = new GameObject("Header", typeof(RectTransform), typeof(Text));
            hdrObj.layer = layer;
            hdrObj.transform.SetParent(card.transform, false);
            RectTransform hrt = hdrObj.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0f, 1f);
            hrt.offsetMin = new Vector2(10f, -22f);
            hrt.offsetMax = new Vector2(-10f, -4f);
            Text ht = hdrObj.GetComponent<Text>();
            if (uiFont != null) ht.font = uiFont;
            ht.text = "本周目可重复挑战记录";
            ht.fontSize = Math.Max(13, fontSize - 1);
            ht.fontStyle = FontStyle.Bold;
            ht.color = ModTheme.CinnabarHeading;

            // Compact 3x2 grid of crisp seal markers
            for (int i = 0; i < items.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                WorldMapMemoLogic.RoundChallengeItem it = items[i];

                GameObject cell = new GameObject("Item_" + i, typeof(RectTransform), typeof(Text));
                cell.layer = layer;
                cell.transform.SetParent(card.transform, false);
                RectTransform crt = cell.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0f, 1f);
                crt.anchorMax = new Vector2(0f, 1f);
                crt.pivot = new Vector2(0f, 1f);
                crt.anchoredPosition = new Vector2(10f + col * 142f, -25f - row * 21f);
                crt.sizeDelta = new Vector2(138f, 19f);

                Text ct = cell.GetComponent<Text>();
                if (uiFont != null) ct.font = uiFont;
                ct.supportRichText = true;
                ct.fontSize = Math.Max(12, fontSize - 1);
                ct.color = ModTheme.InkTextPrimary;
                ct.text = it.Completed
                    ? string.Format("<color=#225C44>■</color> {0}", it.Label)
                    : string.Format("<color=#9E2B22>□</color> {0}", it.Label);
            }
        }

        private static void CreateVanillaSectChecklistCard(Transform parent, int layer, Font uiFont, int fontSize, float y)
        {
            WorldMapMemoLogic.RoundChallengeItem[] items = WorldMapMemoLogic.BuildVanillaSectChecklist(
                key => RuntimeData.Instance != null
                    && RuntimeData.Instance.KeyValues != null
                    && RuntimeData.Instance.KeyValues.ContainsKey(key));

            GameObject card = new GameObject("VanillaSectChecklistCard", typeof(RectTransform), typeof(Image));
            card.layer = layer;
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(0f, 62f);

            Image bg = card.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = new Color(ModTheme.XuanPaperSub.r, ModTheme.XuanPaperSub.g, ModTheme.XuanPaperSub.b, 0.90f);
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = ModTheme.GoldInner;
            ol.effectDistance = new Vector2(1f, -1f);

            GameObject hdrObj = new GameObject("Header", typeof(RectTransform), typeof(Text));
            hdrObj.layer = layer;
            hdrObj.transform.SetParent(card.transform, false);
            RectTransform hrt = hdrObj.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0f, 1f);
            hrt.offsetMin = new Vector2(10f, -22f);
            hrt.offsetMax = new Vector2(-10f, -4f);
            Text ht = hdrObj.GetComponent<Text>();
            if (uiFont != null) ht.font = uiFont;
            ht.text = "经典门派试炼（少林 / 武当）";
            ht.fontSize = Math.Max(13, fontSize - 1);
            ht.fontStyle = FontStyle.Bold;
            ht.color = ModTheme.InkTextPrimary;

            for (int i = 0; i < items.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                WorldMapMemoLogic.RoundChallengeItem it = items[i];

                GameObject cell = new GameObject("SectItem_" + i, typeof(RectTransform), typeof(Text));
                cell.layer = layer;
                cell.transform.SetParent(card.transform, false);
                RectTransform crt = cell.GetComponent<RectTransform>();
                crt.anchorMin = new Vector2(0f, 1f);
                crt.anchorMax = new Vector2(0f, 1f);
                crt.pivot = new Vector2(0f, 1f);
                crt.anchoredPosition = new Vector2(12f + col * 212f, -26f - row * 21f);
                crt.sizeDelta = new Vector2(204f, 19f);

                Text ct = cell.GetComponent<Text>();
                if (uiFont != null) ct.font = uiFont;
                ct.supportRichText = true;
                ct.fontSize = Math.Max(12, fontSize - 1);
                ct.color = ModTheme.InkTextPrimary;
                ct.text = it.Completed
                    ? string.Format("<color=#225C44>■</color> {0}", it.Label)
                    : string.Format("<color=#9E2B22>□</color> {0}", it.Label);
            }
        }

        private static Transform CreateColumnContainer(Transform parent, int layer, string name, float xOffset, float width)
        {
            GameObject col = new GameObject(name, typeof(RectTransform));
            col.layer = layer;
            col.transform.SetParent(parent, false);
            RectTransform rt = col.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(xOffset, 0f);
            rt.sizeDelta = new Vector2(width, 0f);
            return col.transform;
        }

        private static void CreateSectionHeader(Transform parent, int layer, Font uiFont, string text, int fontSize, Color color, float y)
        {
            GameObject go = new GameObject("SecHeader", typeof(RectTransform), typeof(Text));
            go.layer = layer;
            go.transform.SetParent(parent, false);

            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(4f, y);
            rt.sizeDelta = new Vector2(-8f, 28f);

            Text t = go.GetComponent<Text>();
            if (uiFont != null) t.font = uiFont;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;

            CreateHorizontalRule(parent, layer, y - 30f);
        }

        private static void CreateEntryCard(
            Transform parent,
            int layer,
            Font uiFont,
            MemoEntry entry,
            int titleSize,
            int detailSize,
            int badgeSize,
            float y)
        {
            GameObject row = new GameObject("Row_" + entry.Title, typeof(RectTransform), typeof(Image));
            row.layer = layer;
            row.transform.SetParent(parent, false);

            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(0f, 62f);

            Image bg = row.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = new Color(ModTheme.XuanPaperSub.r, ModTheme.XuanPaperSub.g, ModTheme.XuanPaperSub.b, 0.85f);

            Outline cardBorder = row.AddComponent<Outline>();
            cardBorder.effectColor = new Color(ModTheme.BronzeOuter.r, ModTheme.BronzeOuter.g, ModTheme.BronzeOuter.b, 0.35f);
            cardBorder.effectDistance = new Vector2(1f, -1f);

            // Title (top-left)
            GameObject tObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            tObj.layer = layer;
            tObj.transform.SetParent(row.transform, false);
            RectTransform trt = tObj.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.52f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(12f, 0f);
            trt.offsetMax = new Vector2(-102f, -4f);

            Text titleTxt = tObj.GetComponent<Text>();
            if (uiFont != null) titleTxt.font = uiFont;
            titleTxt.text = entry.Title;
            titleTxt.fontSize = titleSize;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = ModTheme.InkTextPrimary;
            titleTxt.alignment = TextAnchor.MiddleLeft;

            // Status Badge (top-right pill)
            GameObject bObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            bObj.layer = layer;
            bObj.transform.SetParent(row.transform, false);
            RectTransform brt = bObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(-10f, -8f);
            brt.sizeDelta = new Vector2(84f, 24f);

            Image bImg = bObj.GetComponent<Image>();
            bImg.sprite = ModTheme.GetSolidSprite();
            bImg.color = GetBadgeColor(entry.BadgeKind);

            GameObject blObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
            blObj.layer = layer;
            blObj.transform.SetParent(bObj.transform, false);
            RectTransform blrt = blObj.GetComponent<RectTransform>();
            blrt.anchorMin = Vector2.zero;
            blrt.anchorMax = Vector2.one;
            blrt.offsetMin = Vector2.zero;
            blrt.offsetMax = Vector2.zero;

            Text bTxt = blObj.GetComponent<Text>();
            if (uiFont != null) bTxt.font = uiFont;
            bTxt.text = entry.BadgeText;
            bTxt.fontSize = badgeSize;
            bTxt.fontStyle = FontStyle.Bold;
            bTxt.color = ModTheme.IvoryText;
            bTxt.alignment = TextAnchor.MiddleCenter;

            // Detail / Next step (bottom line)
            GameObject dObj = new GameObject("Detail", typeof(RectTransform), typeof(Text));
            dObj.layer = layer;
            dObj.transform.SetParent(row.transform, false);
            RectTransform drt = dObj.GetComponent<RectTransform>();
            drt.anchorMin = new Vector2(0f, 0f);
            drt.anchorMax = new Vector2(1f, 0.52f);
            drt.offsetMin = new Vector2(12f, 4f);
            drt.offsetMax = new Vector2(-10f, 0f);

            Text detTxt = dObj.GetComponent<Text>();
            if (uiFont != null) detTxt.font = uiFont;
            detTxt.text = entry.DetailText;
            detTxt.fontSize = detailSize;
            detTxt.color = entry.BadgeKind == MemoBadgeKind.Actionable ? ModTheme.CinnabarSeal : ModTheme.InkTextSecondary;
            detTxt.alignment = TextAnchor.MiddleLeft;
            detTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
        }

        private static void CreateRoundSummaryCard(
            Transform parent,
            int layer,
            Font uiFont,
            int titleSize,
            int detailSize,
            float y)
        {
            GameObject card = new GameObject("RoundSummary", typeof(RectTransform), typeof(Image));
            card.layer = layer;
            card.transform.SetParent(parent, false);
            RectTransform rt = card.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(0f, 98f);

            Image bg = card.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = new Color(ModTheme.XuanPaperSub.r, ModTheme.XuanPaperSub.g, ModTheme.XuanPaperSub.b, 0.72f);

            Outline border = card.AddComponent<Outline>();
            border.effectColor = new Color(ModTheme.GoldInner.r, ModTheme.GoldInner.g, ModTheme.GoldInner.b, 0.55f);
            border.effectDistance = new Vector2(1f, -1f);

            int round = RuntimeData.Instance.Round;
            string mode = RuntimeData.Instance.GameMode ?? "normal";
            string modeLabel = mode == "crazy" ? "炼狱" : (mode == "hard" ? "进阶" : "简单");
            int rank = RuntimeData.Instance.Rank;
            int[] unlockedVips = WudaoTournamentLogic.GetUnlockedVipLevels(rank);
            string vipLabel = unlockedVips.Length > 0 ? ("VIP" + unlockedVips[0]) : "未解锁";
            float expMult = QualityOfLifePatches.GetNgPlusExpMultiplier();

            GameObject headObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            headObj.layer = layer;
            headObj.transform.SetParent(card.transform, false);
            RectTransform hrt = headObj.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0f, 1f);
            hrt.anchoredPosition = new Vector2(12f, -8f);
            hrt.sizeDelta = new Vector2(-24f, 26f);

            Text ht = headObj.GetComponent<Text>();
            if (uiFont != null) ht.font = uiFont;
            ht.text = "当前周目概览";
            ht.fontSize = titleSize;
            ht.fontStyle = FontStyle.Bold;
            ht.color = ModTheme.InkTextPrimary;
            ht.alignment = TextAnchor.MiddleLeft;

            GameObject bodyObj = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyObj.layer = layer;
            bodyObj.transform.SetParent(card.transform, false);
            RectTransform brt = bodyObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.offsetMin = new Vector2(12f, 8f);
            brt.offsetMax = new Vector2(-12f, -36f);

            Text bt = bodyObj.GetComponent<Text>();
            if (uiFont != null) bt.font = uiFont;
            bt.fontSize = detailSize;
            bt.color = ModTheme.InkTextSecondary;
            bt.alignment = TextAnchor.UpperLeft;
            bt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bt.lineSpacing = 1.25f;
            bt.text = string.Format(
                "周目进度：第 {0} 周目（{1}模式）　周回经验倍率：{2:0.0}x\n"
                + "武道大会：当前排名 {3}　离线商店权限 {4}\n"
                + "以上各项进度均随当前存档实时同步",
                round,
                modeLabel,
                expMult,
                rank > 0 ? rank.ToString() : "未入榜",
                vipLabel);
        }

        private static Color GetBadgeColor(MemoBadgeKind kind)
        {
            switch (kind)
            {
                case MemoBadgeKind.Actionable: return ModTheme.CinnabarSeal;
                case MemoBadgeKind.Progress: return ModTheme.CeladonAction;
                case MemoBadgeKind.Done: return new Color(0.18f, 0.45f, 0.28f, 0.96f);
                default: return ModTheme.WalnutNeutral;
            }
        }

        private static void CreateHorizontalRule(Transform parent, int layer, float y)
        {
            GameObject line = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            line.layer = layer;
            line.transform.SetParent(parent, false);
            RectTransform rt = line.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, y);
            rt.sizeDelta = new Vector2(0f, 1.5f);
            Image img = line.GetComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = ModTheme.GoldInner;
        }

        private static Font FindPanelFont(AchievementPanelUI panel)
        {
            if (panel != null)
            {
                if (panel.ChengjiuTextObj != null)
                {
                    Text t = panel.ChengjiuTextObj.GetComponent<Text>();
                    if (t != null && t.font != null) return t.font;
                }
                Text[] all = panel.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].font != null) return all[i].font;
                }
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
