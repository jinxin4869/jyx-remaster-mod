using System;
using System.Collections.Generic;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Upgrades AchievementPanelUI's "我的成就" tab into a World A clickable list:
    /// - Filter pills: 全部 / 未获得 / 已获得
    /// - Scrollable achievement rows (ScrollRect.scrollSensitivity = 40)
    /// - Bottom Xuan-paper detail card displaying the clicked achievement's status, description, and unlock hint.
    /// </summary>
    [HarmonyPatch]
    internal static class AchievementDetailPatches
    {
        private const string RootName = "JyxMod_ClickableAchievementsRoot";
        private const string FilterRowName = "JyxMod_AchFilterRow";
        private const string ScrollContentName = "Content";
        private const string DetailTextName = "JyxMod_AchDetailText";
        private const string DetailTitleName = "JyxMod_AchDetailTitle";

        private static AchievementFilterMode _currentFilter = AchievementFilterMode.All;
        private static string _selectedNick;

        private sealed class AchRowData
        {
            public string Nick;
            public string Desc;
            public bool Unlocked;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), "Refresh")]
        private static void AchievementPanelRefreshClickablePostfix(AchievementPanelUI __instance)
        {
            if (__instance == null
                || __instance.TabChengjiu == null
                || !Plugin.OverrideConfig.EnableClickableAchievementDetails.Value)
            {
                return;
            }

            try
            {
                BuildOrRefreshClickableTab(__instance);
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[Achievements] Failed to build clickable list: " + ex.Message);
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), nameof(AchievementPanelUI.OnChengjiuClicked))]
        private static void AchievementPanelOnChengjiuClickedPostfix(AchievementPanelUI __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableClickableAchievementDetails.Value)
            {
                return;
            }

            Transform existing = __instance.TabChengjiu != null ? __instance.TabChengjiu.transform.FindChild(RootName) : null;
            if (existing != null)
            {
                BoostScroll(__instance.TabChengjiu);
            }
        }

        private static void BuildOrRefreshClickableTab(AchievementPanelUI panel)
        {
            Transform tab = panel.TabChengjiu.transform;
            int layer = tab.gameObject.layer;
            Font uiFont = FindFont(panel);

            // Hide raw unclickable text wall & sibling scrollbar (keep object alive so vanilla Refresh writes cleanly)
            if (panel.ChengjiuTextObj != null)
            {
                panel.ChengjiuTextObj.SetActive(false);
                Transform parentScroll = panel.ChengjiuTextObj.transform.parent;
                if (parentScroll != null && parentScroll != tab)
                {
                    parentScroll.gameObject.SetActive(false);
                }
            }
            for (int i = 0; i < tab.childCount; i++)
            {
                Transform ch = tab.GetChild(i);
                if (ch.name.IndexOf("Scrollbar", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ch.gameObject.SetActive(false);
                }
            }

            Transform rootTf = tab.FindChild(RootName);
            if (rootTf == null)
            {
                GameObject rootObj = new GameObject(RootName, typeof(RectTransform));
                rootObj.layer = layer;
                rootObj.transform.SetParent(tab, false);
                RectTransform rrt = rootObj.GetComponent<RectTransform>();
                rrt.anchorMin = new Vector2(0.5f, 0.5f);
                rrt.anchorMax = new Vector2(0.5f, 0.5f);
                rrt.pivot = new Vector2(0.5f, 0.5f);
                // Shifted right clear of the vanilla left description column and inside the Xuan-paper frame
                rrt.anchoredPosition = new Vector2(148f, -22f);
                rrt.sizeDelta = new Vector2(616f, 342f);
                rootTf = rootObj.transform;

                CreateFilterRow(rootTf, layer, uiFont, panel);
                CreateScrollArea(rootTf, layer);
                CreateDetailCard(rootTf, layer, uiFont);
            }
            else
            {
                RectTransform rrt = rootTf.GetComponent<RectTransform>();
                if (rrt != null)
                {
                    rrt.anchoredPosition = new Vector2(148f, -22f);
                    rrt.sizeDelta = new Vector2(616f, 342f);
                }
            }

            List<AchRowData> allRows = CollectAchievements();
            PopulateRows(rootTf, layer, uiFont, allRows);
            SyncFilterButtons(rootTf);
            UpdateDetailCard(rootTf, allRows);
        }

        private static void CreateFilterRow(Transform rootTf, int layer, Font uiFont, AchievementPanelUI panel)
        {
            GameObject row = new GameObject(FilterRowName, typeof(RectTransform));
            row.layer = layer;
            row.transform.SetParent(rootTf, false);
            RectTransform rt = row.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(616f, 32f);

            string[] labels = { "全部", "未获得", "已获得" };
            AchievementFilterMode[] modes =
            {
                AchievementFilterMode.All,
                AchievementFilterMode.Missing,
                AchievementFilterMode.Unlocked
            };

            for (int i = 0; i < labels.Length; i++)
            {
                GameObject btnObj = new GameObject("Filter_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.layer = layer;
                btnObj.transform.SetParent(row.transform, false);
                RectTransform brt = btnObj.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0f, 0.5f);
                brt.anchorMax = new Vector2(0f, 0.5f);
                brt.pivot = new Vector2(0f, 0.5f);
                brt.anchoredPosition = new Vector2(i * 102f, 0f);
                brt.sizeDelta = new Vector2(92f, 28f);

                Image img = btnObj.GetComponent<Image>();
                img.sprite = ModTheme.GetSolidSprite();
                img.color = ModTheme.WalnutNeutral;
                Outline ol = btnObj.AddComponent<Outline>();
                ol.effectColor = ModTheme.GoldInner;
                ol.effectDistance = new Vector2(1f, -1f);

                GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtObj.layer = layer;
                txtObj.transform.SetParent(btnObj.transform, false);
                RectTransform trt = txtObj.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                Text t = txtObj.GetComponent<Text>();
                if (uiFont != null) t.font = uiFont;
                t.text = labels[i];
                t.fontSize = 15;
                t.fontStyle = FontStyle.Bold;
                t.alignment = TextAnchor.MiddleCenter;
                t.color = ModTheme.IvoryText;

                AchievementFilterMode captured = modes[i];
                AchievementPanelUI capturedPanel = panel;
                btnObj.GetComponent<Button>().onClick.AddListener(delegate
                {
                    _currentFilter = captured;
                    AudioManager.Instance.PlayEffect("音效.装备");
                    if (capturedPanel != null)
                    {
                        BuildOrRefreshClickableTab(capturedPanel);
                    }
                });
            }

            // Helpful right-aligned prompt
            GameObject tipObj = new GameObject("HintTip", typeof(RectTransform), typeof(Text));
            tipObj.layer = layer;
            tipObj.transform.SetParent(row.transform, false);
            RectTransform tipRt = tipObj.GetComponent<RectTransform>();
            tipRt.anchorMin = new Vector2(1f, 0.5f);
            tipRt.anchorMax = new Vector2(1f, 0.5f);
            tipRt.pivot = new Vector2(1f, 0.5f);
            tipRt.anchoredPosition = new Vector2(-4f, 0f);
            tipRt.sizeDelta = new Vector2(300f, 26f);
            Text tipTxt = tipObj.GetComponent<Text>();
            if (uiFont != null) tipTxt.font = uiFont;
            tipTxt.text = "点击任意成就查看达成条件";
            tipTxt.fontSize = 14;
            tipTxt.alignment = TextAnchor.MiddleRight;
            tipTxt.color = ModTheme.InkTextSecondary;
        }

        private static void CreateScrollArea(Transform rootTf, int layer)
        {
            GameObject viewport = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask), typeof(ScrollRect));
            viewport.layer = layer;
            viewport.transform.SetParent(rootTf, false);
            RectTransform vrt = viewport.GetComponent<RectTransform>();
            vrt.anchorMin = new Vector2(0.5f, 1f);
            vrt.anchorMax = new Vector2(0.5f, 1f);
            vrt.pivot = new Vector2(0.5f, 1f);
            vrt.anchoredPosition = new Vector2(0f, -38f);
            vrt.sizeDelta = new Vector2(616f, 206f);

            Image vBg = viewport.GetComponent<Image>();
            vBg.sprite = ModTheme.GetSolidSprite();
            vBg.color = new Color(ModTheme.XuanPaperSub.r, ModTheme.XuanPaperSub.g, ModTheme.XuanPaperSub.b, 0.72f);
            Outline vol = viewport.AddComponent<Outline>();
            vol.effectColor = ModTheme.BronzeOuter;
            vol.effectDistance = new Vector2(1.5f, -1.5f);

            Mask mask = viewport.GetComponent<Mask>();
            mask.showMaskGraphic = true;

            GameObject content = new GameObject(ScrollContentName, typeof(RectTransform));
            content.layer = layer;
            content.transform.SetParent(viewport.transform, false);
            RectTransform crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(0.5f, 1f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0f, 212f);

            ScrollRect sr = viewport.GetComponent<ScrollRect>();
            sr.content = crt;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 40f;
        }

        private static void CreateDetailCard(Transform rootTf, int layer, Font uiFont)
        {
            GameObject card = new GameObject("DetailCard", typeof(RectTransform), typeof(Image));
            card.layer = layer;
            card.transform.SetParent(rootTf, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0f);
            crt.anchorMax = new Vector2(0.5f, 0f);
            crt.pivot = new Vector2(0.5f, 0f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(616f, 88f);

            Image bg = card.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = new Color(ModTheme.XuanPaper.r, ModTheme.XuanPaper.g, ModTheme.XuanPaper.b, 0.96f);
            Outline ol = card.AddComponent<Outline>();
            ol.effectColor = ModTheme.BronzeOuter;
            ol.effectDistance = new Vector2(1.5f, -1.5f);

            GameObject titleObj = new GameObject(DetailTitleName, typeof(RectTransform), typeof(Text));
            titleObj.layer = layer;
            titleObj.transform.SetParent(card.transform, false);
            RectTransform trt = titleObj.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 1f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -8f);
            trt.sizeDelta = new Vector2(-28f, 24f);
            Text titleTxt = titleObj.GetComponent<Text>();
            if (uiFont != null) titleTxt.font = uiFont;
            titleTxt.fontSize = 17;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = ModTheme.CinnabarHeading;
            titleTxt.alignment = TextAnchor.MiddleLeft;
            titleTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            titleTxt.verticalOverflow = VerticalWrapMode.Overflow;

            GameObject bodyObj = new GameObject(DetailTextName, typeof(RectTransform), typeof(Text));
            bodyObj.layer = layer;
            bodyObj.transform.SetParent(card.transform, false);
            RectTransform brt = bodyObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -34f);
            brt.sizeDelta = new Vector2(-28f, 48f);
            Text bodyTxt = bodyObj.GetComponent<Text>();
            if (uiFont != null) bodyTxt.font = uiFont;
            bodyTxt.fontSize = 15;
            bodyTxt.lineSpacing = 1.2f;
            bodyTxt.color = ModTheme.InkTextPrimary;
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyTxt.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private static List<AchRowData> CollectAchievements()
        {
            List<AchRowData> list = new List<AchRowData>();
            List<string> nicks = GlobalData.Nicks;
            foreach (Resource item in ResourceManager.GetAll<Resource>())
            {
                if (item == null || string.IsNullOrEmpty(item.Key) || !item.Key.StartsWith("nick.", StringComparison.Ordinal))
                {
                    continue;
                }
                string nick = item.Key.Substring(5);
                bool unlocked = nicks != null && nicks.Contains(nick);
                list.Add(new AchRowData
                {
                    Nick = nick,
                    Desc = item.Value ?? string.Empty,
                    Unlocked = unlocked
                });
            }
            list.Sort((a, b) =>
            {
                if (a.Unlocked != b.Unlocked) return a.Unlocked ? 1 : -1; // Missing first for easy hunting
                return string.Compare(a.Nick, b.Nick, StringComparison.Ordinal);
            });
            return list;
        }

        private static void PopulateRows(Transform rootTf, int layer, Font uiFont, List<AchRowData> allRows)
        {
            Transform content = rootTf.FindChild("Viewport/" + ScrollContentName);
            if (content == null) return;

            for (int i = content.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(content.GetChild(i).gameObject);
            }

            List<AchRowData> filtered = new List<AchRowData>();
            for (int i = 0; i < allRows.Count; i++)
            {
                if (AchievementHintLogic.MatchesFilter(allRows[i].Unlocked, _currentFilter))
                {
                    filtered.Add(allRows[i]);
                }
            }

            if (string.IsNullOrEmpty(_selectedNick) && filtered.Count > 0)
            {
                _selectedNick = filtered[0].Nick;
            }

            // 2-column compact grid inside ScrollRect for easy scanning
            const int cols = 2;
            const float rowH = 30f;
            const float padX = 8f;
            const float padY = 6f;
            const float colW = 296f;
            int totalRows = (filtered.Count + cols - 1) / cols;

            RectTransform crt = content.GetComponent<RectTransform>();
            float totalH = Mathf.Max(206f, padY * 2f + totalRows * (rowH + 4f));
            crt.sizeDelta = new Vector2(0f, totalH);

            for (int i = 0; i < filtered.Count; i++)
            {
                AchRowData data = filtered[i];
                int r = i / cols;
                int c = i % cols;
                bool isSelected = string.Equals(data.Nick, _selectedNick, StringComparison.Ordinal);

                GameObject itemObj = new GameObject("Ach_" + i, typeof(RectTransform), typeof(Image), typeof(Button));
                itemObj.layer = layer;
                itemObj.transform.SetParent(content, false);
                RectTransform irt = itemObj.GetComponent<RectTransform>();
                irt.anchorMin = new Vector2(0f, 1f);
                irt.anchorMax = new Vector2(0f, 1f);
                irt.pivot = new Vector2(0f, 1f);
                irt.anchoredPosition = new Vector2(padX + c * (colW + 8f), -(padY + r * (rowH + 4f)));
                irt.sizeDelta = new Vector2(colW, rowH);

                Image bg = itemObj.GetComponent<Image>();
                bg.sprite = ModTheme.GetSolidSprite();
                bg.color = isSelected
                    ? new Color(0.84f, 0.72f, 0.50f, 0.96f)
                    : (data.Unlocked
                        ? new Color(0.83f, 0.87f, 0.80f, 0.88f)
                        : new Color(0.92f, 0.87f, 0.78f, 0.88f));

                Outline ol = itemObj.AddComponent<Outline>();
                ol.effectColor = isSelected ? ModTheme.CinnabarSeal : ModTheme.GoldInner;
                ol.effectDistance = isSelected ? new Vector2(1.6f, -1.6f) : new Vector2(0.8f, -0.8f);

                GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                tObj.layer = layer;
                tObj.transform.SetParent(itemObj.transform, false);
                RectTransform trt = tObj.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = new Vector2(10f, 0f);
                trt.offsetMax = new Vector2(-10f, 0f);

                Text txt = tObj.GetComponent<Text>();
                if (uiFont != null) txt.font = uiFont;
                txt.fontSize = 15;
                txt.alignment = TextAnchor.MiddleLeft;
                txt.supportRichText = true;
                txt.text = data.Unlocked
                    ? string.Format("<color=#225C44>■</color> {0}", data.Nick)
                    : string.Format("<color=#9E2B22>□</color> {0}", data.Nick);
                txt.color = ModTheme.InkTextPrimary;

                string capturedNick = data.Nick;
                Transform capturedRoot = rootTf;
                List<AchRowData> capturedAll = allRows;
                itemObj.GetComponent<Button>().onClick.AddListener(delegate
                {
                    _selectedNick = capturedNick;
                    AudioManager.Instance.PlayEffect("音效.装备");
                    UpdateDetailCard(capturedRoot, capturedAll);
                    PopulateRows(capturedRoot, layer, uiFont, capturedAll);
                });
            }
        }

        private static void UpdateDetailCard(Transform rootTf, List<AchRowData> allRows)
        {
            Text titleTxt = rootTf.FindChild("DetailCard/" + DetailTitleName)?.GetComponent<Text>();
            Text bodyTxt = rootTf.FindChild("DetailCard/" + DetailTextName)?.GetComponent<Text>();
            if (titleTxt == null || bodyTxt == null) return;

            AchRowData selected = null;
            for (int i = 0; i < allRows.Count; i++)
            {
                if (string.Equals(allRows[i].Nick, _selectedNick, StringComparison.Ordinal))
                {
                    selected = allRows[i];
                    break;
                }
            }

            if (selected == null)
            {
                titleTxt.text = "成就详情";
                bodyTxt.text = "点击上方任意成就，查看对应的解锁条件与推进提示。";
                return;
            }

            string status = selected.Unlocked ? "（已获得）" : "（未获得）";
            titleTxt.color = selected.Unlocked ? new Color(0.133f, 0.361f, 0.267f, 1f) : ModTheme.CinnabarHeading;
            titleTxt.text = selected.Nick + "  " + status;
            bodyTxt.text = AchievementHintLogic.GetActionableHint(selected.Nick, selected.Desc);
        }

        private static void SyncFilterButtons(Transform rootTf)
        {
            Transform row = rootTf.FindChild(FilterRowName);
            if (row == null) return;
            for (int i = 0; i < 3; i++)
            {
                Transform b = row.FindChild("Filter_" + i);
                if (b == null) continue;
                bool active = (int)_currentFilter == i;
                Image img = b.GetComponent<Image>();
                if (img != null)
                {
                    img.color = active ? ModTheme.CinnabarSeal : ModTheme.WalnutNeutral;
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), "RefreshWuxue")]
        private static void PolishWuxueMasteryCardsPostfix(AchievementPanelUI __instance)
        {
            if (__instance == null
                || __instance.TabWuxue == null
                || !Plugin.OverrideConfig.EnableWorldAUiRedesign.Value)
            {
                return;
            }

            Transform selectMenuTf = __instance.TabWuxue.transform.FindChild("SelectMenu");
            if (selectMenuTf == null) return;

            Transform contentTf = selectMenuTf.FindChild("SelectPanel/Content");
            if (contentTf == null)
            {
                contentTf = selectMenuTf.FindChild("ScrollRect/Content");
            }
            if (contentTf == null) return;

            BoostScroll(__instance.TabWuxue);

            Font uiFont = FindFont(__instance);
            for (int i = 0; i < contentTf.childCount; i++)
            {
                Transform cardTf = contentTf.GetChild(i);
                StyleWuxueMasteryCard(cardTf, uiFont);
            }
        }

        private static void StyleWuxueMasteryCard(Transform cardTf, Font uiFont)
        {
            if (cardTf == null) return;

            // 1. Frame the icon with World A antique bronze outer border (replacing stark black mobile edge)
            Transform iconTf = cardTf.FindChild("IconImage");
            if (iconTf != null)
            {
                Outline iconOl = iconTf.GetComponent<Outline>();
                if (iconOl == null) iconOl = iconTf.gameObject.AddComponent<Outline>();
                iconOl.effectColor = ModTheme.BronzeOuter;
                iconOl.effectDistance = new Vector2(1.5f, -1.5f);
            }

            // 2. Replace oversized floating white "20" with a crisp World A corner woodblock seal badge
            Transform lvTf = cardTf.FindChild("LevelText");
            if (lvTf != null)
            {
                Text lvTxt = lvTf.GetComponent<Text>();
                if (lvTxt != null)
                {
                    int lvVal = 0;
                    int.TryParse((lvTxt.text ?? string.Empty).Trim(), out lvVal);
                    bool isMaster = lvVal >= 20;

                    lvTxt.color = ModTheme.IvoryText;
                    lvTxt.fontSize = 13;
                    lvTxt.fontStyle = FontStyle.Bold;
                    lvTxt.alignment = TextAnchor.MiddleCenter;
                    if (uiFont != null) lvTxt.font = uiFont;

                    Outline[] ols = lvTf.GetComponents<Outline>();
                    for (int k = 0; k < ols.Length; k++) ols[k].enabled = false;
                    Shadow[] shs = lvTf.GetComponents<Shadow>();
                    for (int k = 0; k < shs.Length; k++) shs[k].enabled = false;

                    RectTransform lrt = lvTf as RectTransform;
                    if (lrt != null && iconTf != null)
                    {
                        Transform badgeTf = iconTf.FindChild("JyxMod_WuxueLvBadge");
                        if (badgeTf == null)
                        {
                            GameObject badge = new GameObject("JyxMod_WuxueLvBadge", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                            badge.layer = iconTf.gameObject.layer;
                            badge.transform.SetParent(iconTf, false);
                            CanvasGroup cg = badge.GetComponent<CanvasGroup>();
                            cg.blocksRaycasts = false;
                            cg.interactable = false;

                            RectTransform brt = badge.GetComponent<RectTransform>();
                            brt.anchorMin = new Vector2(1f, 1f);
                            brt.anchorMax = new Vector2(1f, 1f);
                            brt.pivot = new Vector2(1f, 1f);
                            brt.anchoredPosition = new Vector2(-2f, -2f);
                            brt.sizeDelta = new Vector2(26f, 19f);

                            Image bImg = badge.GetComponent<Image>();
                            bImg.sprite = ModTheme.GetSolidSprite();
                            bImg.color = isMaster ? ModTheme.CinnabarSeal : ModTheme.CeladonAction;

                            Outline bOl = badge.AddComponent<Outline>();
                            bOl.effectColor = isMaster ? ModTheme.GoldInner : ModTheme.IvoryText;
                            bOl.effectDistance = new Vector2(1f, -1f);

                            GameObject numObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                            numObj.layer = iconTf.gameObject.layer;
                            numObj.transform.SetParent(badge.transform, false);
                            RectTransform nrt = numObj.GetComponent<RectTransform>();
                            nrt.anchorMin = Vector2.zero;
                            nrt.anchorMax = Vector2.one;
                            nrt.offsetMin = Vector2.zero;
                            nrt.offsetMax = Vector2.zero;

                            Text nt = numObj.GetComponent<Text>();
                            if (uiFont != null) nt.font = uiFont;
                            nt.fontSize = 12;
                            nt.fontStyle = FontStyle.Bold;
                            nt.alignment = TextAnchor.MiddleCenter;
                            nt.color = ModTheme.IvoryText;
                            nt.text = lvTxt.text;
                            badgeTf = badge.transform;
                        }
                        else
                        {
                            Image bImg = badgeTf.GetComponent<Image>();
                            if (bImg != null) bImg.color = isMaster ? ModTheme.CinnabarSeal : ModTheme.CeladonAction;
                            Outline bOl = badgeTf.GetComponent<Outline>();
                            if (bOl != null) bOl.effectColor = isMaster ? ModTheme.GoldInner : ModTheme.IvoryText;
                            Text[] nts = badgeTf.GetComponentsInChildren<Text>(true);
                            if (nts.Length > 0 && nts[0] != null) nts[0].text = lvTxt.text;
                        }

                        // Hide raw floating vanilla LevelText
                        lvTxt.enabled = false;
                    }
                }
            }

            // 3. Restyle skill name label to crisp World A dark ink (strip mobile white-on-black outline)
            Transform nameTf = cardTf.FindChild("NameText");
            if (nameTf != null)
            {
                Text nameTxt = nameTf.GetComponent<Text>();
                if (nameTxt != null)
                {
                    nameTxt.color = ModTheme.InkTextPrimary;
                    nameTxt.fontSize = 13;
                    nameTxt.fontStyle = FontStyle.Bold;
                    nameTxt.alignment = TextAnchor.UpperCenter;
                    nameTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
                    nameTxt.verticalOverflow = VerticalWrapMode.Overflow;

                    Outline[] ols = nameTf.GetComponents<Outline>();
                    for (int k = 0; k < ols.Length; k++) ols[k].enabled = false;
                    Shadow[] shs = nameTf.GetComponents<Shadow>();
                    for (int k = 0; k < shs.Length; k++) shs[k].enabled = false;

                    // Nudge cleanly below icon bottom edge so it never overlaps artwork
                    RectTransform nrt = nameTf as RectTransform;
                    if (nrt != null)
                    {
                        nrt.anchoredPosition = new Vector2(0f, -44f);
                    }
                }
            }
        }

        private static void BoostScroll(GameObject tab)
        {
            if (tab == null) return;
            ScrollRect[] rects = tab.GetComponentsInChildren<ScrollRect>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                if (rects[i] != null && rects[i].scrollSensitivity < 36f)
                {
                    rects[i].scrollSensitivity = 40f;
                }
            }
        }

        private static Font FindFont(AchievementPanelUI panel)
        {
            Text[] texts = panel.GetComponentsInChildren<Text>(true);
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
