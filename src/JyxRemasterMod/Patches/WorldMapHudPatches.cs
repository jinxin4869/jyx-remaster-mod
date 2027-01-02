using System;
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
    /// Implements World Map HUD "江湖备忘" (Plan 1 Minimal visual x Plan 3 structured badges &amp; next-step info)
    /// plus unified Esc closing for ShopUI (stores &amp; Squirrel Inn chest).
    /// - Single compact cinnabar seal button at top-left below the portrait ring (collapsed by default).
    /// - Opens a slim single-sheet Xuan-paper drawer displaying:
    ///   1. Major storyline &amp; Wudao Tournament progress (鹿鼎记, 碧血剑・铁剑门, 离线武道大会).
    ///   2. Current-round Hidden Boss claim status (墨家・魔君残影 &amp; 黑炎・黑木崖密洞).
    /// - Auto-hides during dialogues/cutscenes/selections via MapUI.SetMapUIElementVisiable.
    /// </summary>
    [HarmonyPatch]
    internal static class WorldMapHudPatches
    {
        private const string MemoRootName = "JyxMod_WorldMapMemoRoot";
        private const string MemoButtonName = "JyxMod_MemoToggleBtn";
        private const string MemoDrawerName = "JyxMod_MemoDrawer";
        private const string MemoBodyName = "JyxMod_MemoRows";

        private static bool _isDrawerExpanded;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapUI), "SetMapUIElementVisiable", new[] { typeof(bool) })]
        private static void MapUiSetVisiblePostfix(MapUI __instance, bool isVisiable)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableWorldMapMemoHud.Value)
            {
                return;
            }

            HideVanillaCameraButton(__instance);

            Transform root = EnsureMemoHud(__instance);
            if (root == null) return;

            root.gameObject.SetActive(isVisiable);
            if (isVisiable)
            {
                RefreshMemoHud(__instance, root);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.LoadMap), new[] { typeof(string) })]
        private static void MapUiLoadMapPostfix(MapUI __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableWorldMapMemoHud.Value)
            {
                return;
            }

            HideVanillaCameraButton(__instance);

            Transform root = EnsureMemoHud(__instance);
            if (root != null && root.gameObject.activeSelf)
            {
                RefreshMemoHud(__instance, root);
            }
        }

        private static void HideVanillaCameraButton(MapUI mapUi)
        {
            Transform host = FindMemoHostCanvas(mapUi);
            if (host == null) return;

            Transform[] all = host.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform tr = all[i];
                if (tr != null && string.Equals(tr.name, "CameraButton", StringComparison.Ordinal))
                {
                    if (tr.gameObject.activeSelf)
                    {
                        tr.gameObject.SetActive(false);
                    }
                }
            }
        }

        // Esc closes the World Map Memo drawer smoothly when open
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), "Update")]
        private static void MapUiEscCloseMemoPrefix(MapUI __instance)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableWorldMapMemoHud.Value
                || !_isDrawerExpanded
                || !Input.GetKeyDown(KeyCode.Escape))
            {
                return;
            }

            Transform root = FindMemoRoot(__instance);
            if (root == null || !root.gameObject.activeSelf) return;

            _isDrawerExpanded = false;
            RefreshMemoHud(__instance, root);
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

        private static Transform FindMemoHostCanvas(MapUI mapUi)
        {
            if (mapUi == null) return null;
            if (mapUi.RoleStatePanelObj != null && mapUi.RoleStatePanelObj.transform.parent != null)
            {
                return mapUi.RoleStatePanelObj.transform.parent;
            }
            if (mapUi.ButtonPanel != null && mapUi.ButtonPanel.transform.parent != null)
            {
                return mapUi.ButtonPanel.transform.parent;
            }
            return mapUi.transform;
        }

        private static Transform FindMemoRoot(MapUI mapUi)
        {
            Transform host = FindMemoHostCanvas(mapUi);
            return host != null ? host.FindChild(MemoRootName) : null;
        }

        private static Transform EnsureMemoHud(MapUI mapUi)
        {
            Transform host = FindMemoHostCanvas(mapUi);
            if (host == null) return null;

            Transform existing = host.FindChild(MemoRootName);
            if (existing != null)
            {
                return existing;
            }

            int layer = host.gameObject.layer;
            Font uiFont = FindMapFont(mapUi);

            GameObject rootObj = new GameObject(MemoRootName, typeof(RectTransform));
            rootObj.layer = layer;
            rootObj.transform.SetParent(host, false);

            // Place neatly in the top-right corner where the hidden CameraButton originally sat
            RectTransform rootRt = rootObj.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(1f, 1f);
            rootRt.anchorMax = new Vector2(1f, 1f);
            rootRt.pivot = new Vector2(1f, 1f);
            rootRt.anchoredPosition = new Vector2(-18f, -54f);
            rootRt.sizeDelta = new Vector2(360f, 420f);

            // 1. World A Rosewood Octagonal Plaque Toggle Button (zero overlap with hero portrait!)
            GameObject btnObj = new GameObject(MemoButtonName, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.layer = layer;
            btnObj.transform.SetParent(rootObj.transform, false);

            RectTransform btnRt = btnObj.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(1f, 1f);
            btnRt.anchorMax = new Vector2(1f, 1f);
            btnRt.pivot = new Vector2(1f, 1f);
            btnRt.anchoredPosition = Vector2.zero;
            btnRt.sizeDelta = new Vector2(178f, 40f);

            Image btnImg = btnObj.GetComponent<Image>();
            if (!UiSkinService.TryApplySkin(btnImg, "role_tab_plaque", false, true))
            {
                btnImg.sprite = ModTheme.GetSolidSprite();
                btnImg.color = new Color(0.10f, 0.08f, 0.065f, 0.88f);
                Outline btnBorder = btnObj.AddComponent<Outline>();
                btnBorder.effectColor = ModTheme.GoldInner;
                btnBorder.effectDistance = new Vector2(1.5f, -1.5f);
            }

            GameObject btnLblObj = new GameObject("Label", typeof(RectTransform), typeof(Text));
            btnLblObj.layer = layer;
            btnLblObj.transform.SetParent(btnObj.transform, false);
            RectTransform lblRt = btnLblObj.GetComponent<RectTransform>();
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(8f, 0f);
            lblRt.offsetMax = new Vector2(-8f, 0f);

            Text btnTxt = btnLblObj.GetComponent<Text>();
            if (uiFont != null) btnTxt.font = uiFont;
            btnTxt.fontSize = 15;
            btnTxt.fontStyle = FontStyle.Bold;
            btnTxt.alignment = TextAnchor.MiddleCenter;
            btnTxt.color = new Color(0.97f, 0.92f, 0.80f, 1f);
            Shadow lblShadow = btnLblObj.AddComponent<Shadow>();
            lblShadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            lblShadow.effectDistance = new Vector2(1f, -1f);

            Button toggleBtn = btnObj.GetComponent<Button>();
            toggleBtn.targetGraphic = btnImg;
            toggleBtn.onClick.AddListener(delegate
            {
                _isDrawerExpanded = !_isDrawerExpanded;
                AudioManager.Instance.PlayEffect("音效.装备");
                RefreshMemoHud(mapUi, rootObj.transform);
            });

            // 2. Slim Single-Sheet Xuan-Paper Drawer anchored top-right (unfurls cleanly downward-left)
            GameObject drawer = new GameObject(MemoDrawerName, typeof(RectTransform), typeof(Image));
            drawer.layer = layer;
            drawer.transform.SetParent(rootObj.transform, false);

            RectTransform drRt = drawer.GetComponent<RectTransform>();
            drRt.anchorMin = new Vector2(1f, 1f);
            drRt.anchorMax = new Vector2(1f, 1f);
            drRt.pivot = new Vector2(1f, 1f);
            drRt.anchoredPosition = new Vector2(0f, -46f);
            drRt.sizeDelta = new Vector2(360f, 362f);

            Image drBg = drawer.GetComponent<Image>();
            drBg.sprite = ModTheme.GetSolidSprite();
            drBg.color = ModTheme.XuanPaper;

            Outline drOuter = drawer.AddComponent<Outline>();
            drOuter.effectColor = ModTheme.BronzeOuter;
            drOuter.effectDistance = new Vector2(2f, -2f);

            // Inner gold hairline border
            CreateThinLine(drawer.transform, layer, "TopGold", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(5f, -6f), new Vector2(-5f, -5f), ModTheme.GoldInner);
            CreateThinLine(drawer.transform, layer, "BotGold", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(5f, 5f), new Vector2(-5f, 6f), ModTheme.GoldInner);
            CreateThinLine(drawer.transform, layer, "LeftGold", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(5f, 5f), new Vector2(6f, -5f), ModTheme.GoldInner);
            CreateThinLine(drawer.transform, layer, "RightGold", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(-6f, 5f), new Vector2(-5f, -5f), ModTheme.GoldInner);

            GameObject rowsHolder = new GameObject(MemoBodyName, typeof(RectTransform));
            rowsHolder.layer = layer;
            rowsHolder.transform.SetParent(drawer.transform, false);
            RectTransform rowsRt = rowsHolder.GetComponent<RectTransform>();
            rowsRt.anchorMin = Vector2.zero;
            rowsRt.anchorMax = Vector2.one;
            rowsRt.offsetMin = new Vector2(12f, 10f);
            rowsRt.offsetMax = new Vector2(-12f, -10f);

            drawer.SetActive(_isDrawerExpanded);
            return rootObj.transform;
        }

        private static void RefreshMemoHud(MapUI mapUi, Transform root)
        {
            if (root == null || RuntimeData.Instance == null) return;

            int round = RuntimeData.Instance.Round;
            int rank = RuntimeData.Instance.Rank;
            bool mojiaClaimed = HiddenBossSkillPatches.HasClaimedGroupThisRound(BossSkillGroup.Mojia);
            bool heiyanClaimed = HiddenBossSkillPatches.HasClaimedGroupThisRound(BossSkillGroup.Heiyan);

            MemoEntry[] entries = WorldMapMemoLogic.BuildEntries(
                round,
                rank,
                storyKey => RuntimeData.Instance.KeyValues != null && RuntimeData.Instance.KeyValues.ContainsKey(storyKey),
                mojiaClaimed,
                heiyanClaimed);

            int actionableCount = WorldMapMemoLogic.CountActionable(entries);

            // Update seal toggle label
            Transform btnTr = root.FindChild(MemoButtonName);
            if (btnTr != null)
            {
                Transform lblTr = btnTr.FindChild("Label");
                Text txt = lblTr != null ? lblTr.GetComponent<Text>() : null;
                if (txt != null)
                {
                    string arrow = _isDrawerExpanded ? "▲" : "▼";
                    txt.text = actionableCount > 0
                        ? string.Format("江湖备忘 [{0}] {1}", actionableCount, arrow)
                        : string.Format("江湖备忘 {0}", arrow);
                }
            }

            Transform drawerTr = root.FindChild(MemoDrawerName);
            if (drawerTr == null) return;

            drawerTr.gameObject.SetActive(_isDrawerExpanded);
            if (!_isDrawerExpanded) return;

            Transform bodyTr = drawerTr.FindChild(MemoBodyName);
            if (bodyTr == null) return;

            // Clear old dynamic children
            for (int i = bodyTr.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(bodyTr.GetChild(i).gameObject);
            }

            int layer = root.gameObject.layer;
            Font uiFont = FindMapFont(mapUi);
            int scaleMode = Plugin.OverrideConfig.EnableGlobalTextScale.Value
                ? UiDisplaySettingsService.TextScaleMode
                : UiTextScaleCalculator.ModeStandard;

            int headSize = UiTextScaleCalculator.ComputeScaledFontSize(14, scaleMode, 13, 18);
            int titleSize = UiTextScaleCalculator.ComputeScaledFontSize(14, scaleMode, 13, 18);
            int detailSize = UiTextScaleCalculator.ComputeScaledFontSize(12, scaleMode, 11, 16);
            int badgeSize = UiTextScaleCalculator.ComputeScaledFontSize(11, scaleMode, 11, 15);

            float y = 0f;

            // Section 1 header: 剧情与武道进度
            CreateSectionHeader(bodyTr, layer, uiFont, "剧情与武道进度", headSize, ModTheme.InkTextPrimary, y);
            y -= 26f;

            for (int i = 0; i < entries.Length; i++)
            {
                if (!entries[i].IsHiddenBossSection)
                {
                    CreateEntryRow(bodyTr, layer, uiFont, entries[i], titleSize, detailSize, badgeSize, y);
                    y -= 50f;
                }
            }

            // Divider line
            y -= 4f;
            CreateHorizontalRule(bodyTr, layer, y);
            y -= 10f;

            // Section 2 header: 本周目隐藏强敌（各限1次）
            CreateSectionHeader(bodyTr, layer, uiFont, "本周目隐藏强敌（各限1次）", headSize, ModTheme.CinnabarSeal, y);
            y -= 26f;

            for (int i = 0; i < entries.Length; i++)
            {
                if (entries[i].IsHiddenBossSection)
                {
                    CreateEntryRow(bodyTr, layer, uiFont, entries[i], titleSize, detailSize, badgeSize, y);
                    y -= 50f;
                }
            }

            // Fit drawer height tightly to rendered rows
            float totalH = Math.Abs(y) + 24f;
            RectTransform drRt = drawerTr.GetComponent<RectTransform>();
            if (drRt != null)
            {
                drRt.sizeDelta = new Vector2(360f, totalH);
            }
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
            rt.anchoredPosition = new Vector2(2f, y);
            rt.sizeDelta = new Vector2(-4f, 22f);

            Text t = go.GetComponent<Text>();
            if (uiFont != null) t.font = uiFont;
            t.text = text;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = TextAnchor.MiddleLeft;
        }

        private static void CreateEntryRow(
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
            rt.sizeDelta = new Vector2(0f, 44f);

            Image bg = row.GetComponent<Image>();
            bg.sprite = ModTheme.GetSolidSprite();
            bg.color = ModTheme.XuanPaperSub;

            // Title (top-left)
            GameObject tObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
            tObj.layer = layer;
            tObj.transform.SetParent(row.transform, false);
            RectTransform trt = tObj.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0f, 0.5f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(8f, 0f);
            trt.offsetMax = new Vector2(-84f, -2f);

            Text titleTxt = tObj.GetComponent<Text>();
            if (uiFont != null) titleTxt.font = uiFont;
            titleTxt.text = entry.Title;
            titleTxt.fontSize = titleSize;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.color = ModTheme.InkTextPrimary;
            titleTxt.alignment = TextAnchor.MiddleLeft;

            // Status Badge (top-right compact pill)
            GameObject bObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
            bObj.layer = layer;
            bObj.transform.SetParent(row.transform, false);
            RectTransform brt = bObj.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(1f, 1f);
            brt.anchorMax = new Vector2(1f, 1f);
            brt.pivot = new Vector2(1f, 1f);
            brt.anchoredPosition = new Vector2(-6f, -4f);
            brt.sizeDelta = new Vector2(74f, 18f);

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
            drt.anchorMax = new Vector2(1f, 0.5f);
            drt.offsetMin = new Vector2(8f, 2f);
            drt.offsetMax = new Vector2(-6f, 0f);

            Text detTxt = dObj.GetComponent<Text>();
            if (uiFont != null) detTxt.font = uiFont;
            detTxt.text = entry.DetailText;
            detTxt.fontSize = detailSize;
            detTxt.color = entry.BadgeKind == MemoBadgeKind.Actionable ? ModTheme.CinnabarSeal : ModTheme.InkTextSecondary;
            detTxt.alignment = TextAnchor.MiddleLeft;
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

        private static void CreateThinLine(
            Transform parent,
            int layer,
            string name,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 offsetMin,
            Vector2 offsetMax,
            Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            Image img = go.GetComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = color;
        }

        private static Font FindMapFont(MapUI mapUi)
        {
            if (mapUi != null)
            {
                if (mapUi.LocationInfoText != null)
                {
                    Text t = mapUi.LocationInfoText.GetComponent<Text>();
                    if (t != null && t.font != null) return t.font;
                }
                Text[] all = mapUi.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    if (all[i] != null && all[i].font != null) return all[i].font;
                }
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
