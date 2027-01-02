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
    /// Adds a universal Portrait Variant Switcher ("立绘切换"):
    /// 1. Options screen (SystemPanelUI): adds a "立绘切换" button next to "返回游戏" that opens
    ///    a Song-dynasty preview gallery for ALL characters (NPCs, heroes, companions) with 2+
    ///    portrait files in Mod/Heads/ (&lt;key&gt;.png, &lt;key&gt;_v2.png, ...), plus 1-click batch toggles.
    /// 2. Character sheet (RolePanelUI): displays a compact "换立绘 1/2" button below the portrait
    ///    ring whenever the viewed party character has multiple variants, refreshing live on click.
    /// </summary>
    [HarmonyPatch]
    internal static class PortraitVariantPatches
    {
        private const string OptionsOpenBtnName = "JyxMod_PortraitGalleryBtn";
        private const string GalleryModalName = "JyxMod_PortraitGalleryModal";
        private const string GalleryGridName = "JyxMod_GalleryGrid";
        private const string GalleryPageLabelName = "JyxMod_GalleryPageLabel";
        private const string RoleCycleBtnName = "JyxMod_RolePortraitCycleBtn";

        private const int CardsPerPage = 8;

        private static readonly FieldInfo RolePanelRoleField = AccessTools.Field(typeof(RolePanelUI), "_role");

        private static int _galleryPage;

        // ==================== 1. Options Screen Button & Gallery Modal ====================

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Low)]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.Show))]
        private static void SystemPanelPortraitBtnPostfix(SystemPanelUI __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableGraphicOverrides.Value)
            {
                return;
            }

            PortraitVariantGroup[] groups = PortraitVariantService.GetMultiVariantGroups(true);
            Transform root = __instance.transform;
            Transform existingBtn = root.FindChild(OptionsOpenBtnName);

            if (groups.Length == 0)
            {
                if (existingBtn != null) existingBtn.gameObject.SetActive(false);
                return;
            }

            int layer = __instance.gameObject.layer;
            Font uiFont = FindSystemFont(__instance);

            if (existingBtn == null)
            {
                GameObject btnObj = new GameObject(OptionsOpenBtnName, typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.layer = layer;
                btnObj.transform.SetParent(root, false);

                RectTransform brt = btnObj.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.5f, 0.5f);
                brt.anchorMax = new Vector2(0.5f, 0.5f);
                brt.pivot = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = new Vector2(224f, 236f);
                brt.sizeDelta = new Vector2(174f, 52f);

                Image bImg = btnObj.GetComponent<Image>();
                if (!UiSkinService.TryApplySkin(bImg, "ui_button_secondary", false, true))
                {
                    bImg.sprite = ModTheme.GetSolidSprite();
                    bImg.color = ModTheme.CeladonAction;
                    Outline ob = btnObj.AddComponent<Outline>();
                    ob.effectColor = ModTheme.GoldInner;
                    ob.effectDistance = new Vector2(1.5f, -1.5f);
                }

                GameObject lblObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                lblObj.layer = layer;
                lblObj.transform.SetParent(btnObj.transform, false);
                RectTransform lrt = lblObj.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = new Vector2(6f, 0f);
                lrt.offsetMax = new Vector2(-6f, 0f);

                Text lbl = lblObj.GetComponent<Text>();
                if (uiFont != null) lbl.font = uiFont;
                lbl.fontSize = 20;
                lbl.fontStyle = FontStyle.Bold;
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.color = ModTheme.IvoryText;

                Button btn = btnObj.GetComponent<Button>();
                btn.targetGraphic = bImg;
                SystemPanelUI capturedPanel = __instance;
                btn.onClick.AddListener(delegate
                {
                    AudioManager.Instance.PlayEffect("音效.装备");
                    _galleryPage = 0;
                    OpenGalleryModal(capturedPanel);
                });

                existingBtn = btnObj.transform;
            }

            existingBtn.gameObject.SetActive(true);
            Text btnTxt = existingBtn.GetComponentInChildren<Text>();
            if (btnTxt != null)
            {
                btnTxt.text = string.Format("立绘切换 ({0})", groups.Length);
            }

            // Ensure ConfirmPanel remains on top, and close any stale gallery when reopening options
            Transform staleModal = root.FindChild(GalleryModalName);
            if (staleModal != null)
            {
                staleModal.gameObject.SetActive(false);
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SystemPanelUI), "Update")]
        private static void SystemPanelEscCloseGalleryPrefix(SystemPanelUI __instance)
        {
            if (__instance == null || !Input.GetKeyDown(KeyCode.Escape)) return;
            Transform modal = __instance.transform.FindChild(GalleryModalName);
            if (modal != null && modal.gameObject.activeSelf)
            {
                modal.gameObject.SetActive(false);
            }
        }

        private static void OpenGalleryModal(SystemPanelUI panel)
        {
            if (panel == null) return;
            Transform root = panel.transform;
            int layer = panel.gameObject.layer;
            Font uiFont = FindSystemFont(panel);

            Transform modalTf = root.FindChild(GalleryModalName);
            if (modalTf == null)
            {
                modalTf = BuildGalleryModal(panel, root, layer, uiFont);
            }

            modalTf.gameObject.SetActive(true);
            modalTf.SetAsLastSibling();
            RefreshGalleryModal(panel, modalTf);
        }

        private static Transform BuildGalleryModal(SystemPanelUI panel, Transform root, int layer, Font uiFont)
        {
            // Fullscreen scrim catching clicks behind the modal
            GameObject modal = new GameObject(GalleryModalName, typeof(RectTransform), typeof(Image));
            modal.layer = layer;
            modal.transform.SetParent(root, false);
            RectTransform mrt = modal.GetComponent<RectTransform>();
            mrt.anchorMin = Vector2.zero;
            mrt.anchorMax = Vector2.one;
            mrt.offsetMin = Vector2.zero;
            mrt.offsetMax = Vector2.zero;
            Image scrimImg = modal.GetComponent<Image>();
            scrimImg.sprite = ModTheme.GetSolidSprite();
            scrimImg.color = new Color(0.04f, 0.03f, 0.02f, 0.72f);

            // Centered World A Xuan-paper card (920x530)
            GameObject card = new GameObject("Card", typeof(RectTransform), typeof(Image));
            card.layer = layer;
            card.transform.SetParent(modal.transform, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(920f, 530f);

            Image cardImg = card.GetComponent<Image>();
            if (!UiSkinService.TryApplySkin(cardImg, "panel_item_menu", false, true))
            {
                cardImg.sprite = ModTheme.GetSolidSprite();
                cardImg.color = ModTheme.XuanPaper;
                Outline border = card.AddComponent<Outline>();
                border.effectColor = ModTheme.BronzeOuter;
                border.effectDistance = new Vector2(2f, -2f);
            }

            // Title & subtitle
            CreateText(card.transform, layer, "Title", uiFont, "角色立绘切换", 26, FontStyle.Bold, ModTheme.CinnabarHeading,
                TextAnchor.MiddleLeft, new Vector2(-410f, 224f), new Vector2(360f, 38f), new Vector2(0f, 0.5f));
            CreateText(card.transform, layer, "Subtitle", uiFont, "支持多版本立绘的角色可在此单独切换（即时生效，自动保存）", 15, FontStyle.Normal, ModTheme.InkTextSecondary,
                TextAnchor.MiddleLeft, new Vector2(-410f, 192f), new Vector2(680f, 26f), new Vector2(0f, 0.5f));

            // Top-right close button
            GameObject closeObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeObj.layer = layer;
            closeObj.transform.SetParent(card.transform, false);
            RectTransform xrt = closeObj.GetComponent<RectTransform>();
            xrt.anchorMin = new Vector2(0.5f, 0.5f);
            xrt.anchorMax = new Vector2(0.5f, 0.5f);
            xrt.pivot = new Vector2(0.5f, 0.5f);
            xrt.anchoredPosition = new Vector2(416f, 224f);
            xrt.sizeDelta = new Vector2(60f, 60f);

            Image xImg = closeObj.GetComponent<Image>();
            if (!UiSkinService.TryApplySkin(xImg, "ui_close_btn", true, true))
            {
                xImg.sprite = ModTheme.GetSolidSprite();
                xImg.color = ModTheme.CinnabarSeal;
                CreateText(closeObj.transform, layer, "X", uiFont, "×", 28, FontStyle.Bold, ModTheme.IvoryText,
                    TextAnchor.MiddleCenter, Vector2.zero, new Vector2(48f, 48f), new Vector2(0.5f, 0.5f));
            }
            Button xBtn = closeObj.GetComponent<Button>();
            xBtn.targetGraphic = xImg;
            xBtn.onClick.AddListener(delegate
            {
                AudioManager.Instance.PlayEffect("音效.装备");
                modal.SetActive(false);
            });

            // Grid container for up to 8 cards (4 cols x 2 rows)
            GameObject grid = new GameObject(GalleryGridName, typeof(RectTransform));
            grid.layer = layer;
            grid.transform.SetParent(card.transform, false);
            RectTransform grt = grid.GetComponent<RectTransform>();
            grt.anchorMin = new Vector2(0.5f, 0.5f);
            grt.anchorMax = new Vector2(0.5f, 0.5f);
            grt.pivot = new Vector2(0.5f, 0.5f);
            grt.anchoredPosition = new Vector2(0f, -10f);
            grt.sizeDelta = new Vector2(840f, 360f);

            // Bottom toolbar: batch v1 / batch v2 / pagination
            SystemPanelUI capturedPanel = panel;
            Transform capturedModal = modal.transform;

            CreateActionPill(card.transform, layer, uiFont, "BatchV1Btn", "全部设为 版1（工笔）",
                new Vector2(-280f, -224f), new Vector2(210f, 38f), ModTheme.WalnutNeutral, delegate
                {
                    AudioManager.Instance.PlayEffect("音效.装备");
                    PortraitVariantService.SetAllToVariantIndex(0);
                    RefreshGalleryModal(capturedPanel, capturedModal);
                });

            CreateActionPill(card.transform, layer, uiFont, "BatchV2Btn", "全部设为 版2（鲜明）",
                new Vector2(-50f, -224f), new Vector2(210f, 38f), ModTheme.CeladonAction, delegate
                {
                    AudioManager.Instance.PlayEffect("音效.装备");
                    PortraitVariantService.SetAllToVariantIndex(1);
                    RefreshGalleryModal(capturedPanel, capturedModal);
                });

            CreateActionPill(card.transform, layer, uiFont, "PrevPageBtn", "◀ 上一页",
                new Vector2(200f, -224f), new Vector2(96f, 36f), ModTheme.ChromeInk, delegate
                {
                    if (_galleryPage > 0)
                    {
                        _galleryPage--;
                        AudioManager.Instance.PlayEffect("音效.装备");
                        RefreshGalleryModal(capturedPanel, capturedModal);
                    }
                });

            CreateText(card.transform, layer, GalleryPageLabelName, uiFont, "1 / 1", 16, FontStyle.Bold, ModTheme.InkTextPrimary,
                TextAnchor.MiddleCenter, new Vector2(290f, -224f), new Vector2(74f, 34f), new Vector2(0.5f, 0.5f));

            CreateActionPill(card.transform, layer, uiFont, "NextPageBtn", "下一页 ▶",
                new Vector2(380f, -224f), new Vector2(96f, 36f), ModTheme.ChromeInk, delegate
                {
                    PortraitVariantGroup[] gs = PortraitVariantService.GetMultiVariantGroups();
                    int totalPages = Math.Max(1, (gs.Length + CardsPerPage - 1) / CardsPerPage);
                    if (_galleryPage + 1 < totalPages)
                    {
                        _galleryPage++;
                        AudioManager.Instance.PlayEffect("音效.装备");
                        RefreshGalleryModal(capturedPanel, capturedModal);
                    }
                });

            return modal.transform;
        }

        private static void RefreshGalleryModal(SystemPanelUI panel, Transform modalTf)
        {
            if (modalTf == null) return;
            Transform cardTf = modalTf.FindChild("Card");
            if (cardTf == null) return;

            Transform gridTf = cardTf.FindChild(GalleryGridName);
            if (gridTf == null) return;

            for (int i = gridTf.childCount - 1; i >= 0; i--)
            {
                UnityEngine.Object.Destroy(gridTf.GetChild(i).gameObject);
            }

            PortraitVariantGroup[] groups = PortraitVariantService.GetMultiVariantGroups(true);
            int totalPages = Math.Max(1, (groups.Length + CardsPerPage - 1) / CardsPerPage);
            if (_galleryPage >= totalPages) _galleryPage = totalPages - 1;
            if (_galleryPage < 0) _galleryPage = 0;

            Transform pageLblTf = cardTf.FindChild(GalleryPageLabelName);
            if (pageLblTf != null)
            {
                Text pt = pageLblTf.GetComponent<Text>();
                if (pt != null) pt.text = string.Format("{0} / {1}", _galleryPage + 1, totalPages);
            }

            int layer = modalTf.gameObject.layer;
            Font uiFont = FindSystemFont(panel);
            int start = _galleryPage * CardsPerPage;
            int end = Math.Min(groups.Length, start + CardsPerPage);

            // Center vertically when only 1 row (<= 4 cards)
            int visibleCount = end - start;
            bool singleRow = visibleCount <= 4;

            for (int idx = start; idx < end; idx++)
            {
                int local = idx - start;
                int col = local % 4;
                int row = local / 4;

                float x = -309f + col * 206f;
                float y = singleRow ? 10f : (92f - row * 184f);

                BuildPortraitCard(panel, modalTf, gridTf, layer, uiFont, groups[idx], new Vector2(x, y));
            }
        }

        private static void BuildPortraitCard(
            SystemPanelUI panel,
            Transform modalTf,
            Transform parent,
            int layer,
            Font uiFont,
            PortraitVariantGroup group,
            Vector2 pos)
        {
            GameObject card = new GameObject("PortraitCard_" + group.BaseKey, typeof(RectTransform), typeof(Image));
            card.layer = layer;
            card.transform.SetParent(parent, false);
            RectTransform crt = card.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0.5f, 0.5f);
            crt.anchorMax = new Vector2(0.5f, 0.5f);
            crt.pivot = new Vector2(0.5f, 0.5f);
            crt.anchoredPosition = pos;
            crt.sizeDelta = new Vector2(194f, 174f);

            Image cBg = card.GetComponent<Image>();
            cBg.sprite = ModTheme.GetSolidSprite();
            cBg.color = ModTheme.XuanPaperSub;
            Outline border = card.AddComponent<Outline>();
            border.effectColor = new Color(ModTheme.BronzeOuter.r, ModTheme.BronzeOuter.g, ModTheme.BronzeOuter.b, 0.65f);
            border.effectDistance = new Vector2(1.5f, -1.5f);

            // Dark portrait backing frame (108x108)
            GameObject frame = new GameObject("PortraitFrame", typeof(RectTransform), typeof(Image));
            frame.layer = layer;
            frame.transform.SetParent(card.transform, false);
            RectTransform frt = frame.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0.5f, 0.5f);
            frt.anchorMax = new Vector2(0.5f, 0.5f);
            frt.pivot = new Vector2(0.5f, 0.5f);
            frt.anchoredPosition = new Vector2(0f, 24f);
            frt.sizeDelta = new Vector2(108f, 108f);
            Image fImg = frame.GetComponent<Image>();
            fImg.sprite = ModTheme.GetSolidSprite();
            fImg.color = new Color(0.20f, 0.16f, 0.13f, 1f);
            Outline fBorder = frame.AddComponent<Outline>();
            fBorder.effectColor = ModTheme.GoldInner;
            fBorder.effectDistance = new Vector2(1.2f, -1.2f);

            // Live portrait sprite of the currently selected variant
            int curIdx = PortraitVariantService.GetSelectedIndex(group.BaseKey);
            string activeRelPath = group.VariantRelativePaths[curIdx];
            GameObject imgObj = new GameObject("PortraitImg", typeof(RectTransform), typeof(Image), typeof(Button));
            imgObj.layer = layer;
            imgObj.transform.SetParent(frame.transform, false);
            RectTransform irt = imgObj.GetComponent<RectTransform>();
            irt.anchorMin = Vector2.zero;
            irt.anchorMax = Vector2.one;
            irt.offsetMin = new Vector2(2f, 2f);
            irt.offsetMax = new Vector2(-2f, -2f);

            Image pImg = imgObj.GetComponent<Image>();
            pImg.preserveAspect = true;
            Sprite previewSprite;
            if (Plugin.SpriteStore != null && Plugin.SpriteStore.TryGetSprite(activeRelPath, out previewSprite))
            {
                pImg.sprite = previewSprite;
                pImg.color = Color.white;
            }
            else
            {
                pImg.color = new Color(0.35f, 0.30f, 0.25f, 1f);
            }

            // Clicking the portrait itself also cycles to the next variant
            string capturedKey = group.BaseKey;
            SystemPanelUI capturedPanel = panel;
            Transform capturedModal = modalTf;
            Button pBtn = imgObj.GetComponent<Button>();
            pBtn.targetGraphic = pImg;
            pBtn.onClick.AddListener(delegate
            {
                AudioManager.Instance.PlayEffect("音效.装备");
                PortraitVariantService.CycleVariant(capturedKey, 1);
                RefreshGalleryModal(capturedPanel, capturedModal);
            });

            // Character name
            string displayName = PortraitVariantService.ResolveDisplayName(group.BaseKey);
            CreateText(card.transform, layer, "CharName", uiFont, displayName, 15, FontStyle.Bold, ModTheme.InkTextPrimary,
                TextAnchor.MiddleCenter, new Vector2(0f, -42f), new Vector2(184f, 22f), new Vector2(0.5f, 0.5f));

            // Variant switcher bar: ◀ [版1（工笔） 1/2] ▶
            CreateActionPill(card.transform, layer, uiFont, "PrevBtn", "◀",
                new Vector2(-74f, -68f), new Vector2(30f, 26f), ModTheme.WalnutNeutral, delegate
                {
                    AudioManager.Instance.PlayEffect("音效.装备");
                    PortraitVariantService.CycleVariant(capturedKey, -1);
                    RefreshGalleryModal(capturedPanel, capturedModal);
                });

            string badgeText = PortraitVariantCatalog.FormatVariantBadge(curIdx, group.VariantCount);
            Color badgeColor = (curIdx == 0) ? ModTheme.CinnabarSeal : ModTheme.CeladonAction;
            CreateActionPill(card.transform, layer, uiFont, "ToggleBtn", badgeText,
                new Vector2(0f, -68f), new Vector2(114f, 26f), badgeColor, delegate
                {
                    AudioManager.Instance.PlayEffect("音效.装备");
                    PortraitVariantService.CycleVariant(capturedKey, 1);
                    RefreshGalleryModal(capturedPanel, capturedModal);
                });

            CreateActionPill(card.transform, layer, uiFont, "NextBtn", "▶",
                new Vector2(74f, -68f), new Vector2(30f, 26f), ModTheme.WalnutNeutral, delegate
                {
                    AudioManager.Instance.PlayEffect("音效.装备");
                    PortraitVariantService.CycleVariant(capturedKey, 1);
                    RefreshGalleryModal(capturedPanel, capturedModal);
                });
        }

        // ==================== 2. Character Sheet (RolePanelUI) Quick Switch ====================

        [HarmonyPostfix]
        [HarmonyPriority(Priority.Low)]
        [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.Refresh))]
        private static void RolePanelPortraitSwitchPostfix(RolePanelUI __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableGraphicOverrides.Value)
            {
                return;
            }

            Role role = RolePanelRoleField != null ? RolePanelRoleField.GetValue(__instance) as Role : null;
            Transform existing = __instance.transform.FindChild(RoleCycleBtnName);

            string baseKey;
            PortraitVariantGroup group;
            if (role == null
                || !PortraitVariantService.TryExtractHeadBaseKeyFromRole(role, out baseKey)
                || !PortraitVariantService.TryGetGroup(baseKey, out group))
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            if (existing == null)
            {
                Font uiFont = FindRoleFont(__instance);
                GameObject btnObj = new GameObject(RoleCycleBtnName, typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.layer = __instance.gameObject.layer;
                btnObj.transform.SetParent(__instance.transform, false);

                // Compact button seated neatly above the character name below the portrait ring
                RectTransform brt = btnObj.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0.5f, 0.5f);
                brt.anchorMax = new Vector2(0.5f, 0.5f);
                brt.pivot = new Vector2(0.5f, 0.5f);
                brt.anchoredPosition = new Vector2(-352f, 250f);
                brt.sizeDelta = new Vector2(126f, 28f);

                Image img = btnObj.GetComponent<Image>();
                img.sprite = ModTheme.GetSolidSprite();
                img.color = ModTheme.CeladonAction;
                Outline border = btnObj.AddComponent<Outline>();
                border.effectColor = ModTheme.GoldInner;
                border.effectDistance = new Vector2(1.2f, -1.2f);

                CreateText(btnObj.transform, btnObj.layer, "Text", uiFont, "换立绘", 14, FontStyle.Bold, ModTheme.IvoryText,
                    TextAnchor.MiddleCenter, Vector2.zero, new Vector2(118f, 26f), new Vector2(0.5f, 0.5f));

                RolePanelUI capturedRolePanel = __instance;
                Button btn = btnObj.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(delegate
                {
                    Role currentRole = RolePanelRoleField != null ? RolePanelRoleField.GetValue(capturedRolePanel) as Role : null;
                    string key;
                    if (currentRole != null && PortraitVariantService.TryExtractHeadBaseKeyFromRole(currentRole, out key))
                    {
                        AudioManager.Instance.PlayEffect("音效.装备");
                        PortraitVariantService.CycleVariant(key, 1);
                        capturedRolePanel.Refresh();
                    }
                });

                existing = btnObj.transform;
            }

            existing.gameObject.SetActive(true);
            int curIdx = PortraitVariantService.GetSelectedIndex(baseKey);
            Text t = existing.GetComponentInChildren<Text>();
            if (t != null)
            {
                t.text = string.Format("换立绘 {0}/{1}", curIdx + 1, group.VariantCount);
            }
        }

        // ==================== Helpers ====================

        private static void CreateText(
            Transform parent,
            int layer,
            string name,
            Font font,
            string content,
            int fontSize,
            FontStyle style,
            Color color,
            TextAnchor align,
            Vector2 pos,
            Vector2 size,
            Vector2 pivot)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Text t = go.GetComponent<Text>();
            if (font != null) t.font = font;
            t.text = content;
            t.fontSize = fontSize;
            t.fontStyle = style;
            t.color = color;
            t.alignment = align;
        }

        private static void CreateActionPill(
            Transform parent,
            int layer,
            Font font,
            string name,
            string label,
            Vector2 pos,
            Vector2 size,
            Color bgColor,
            Action onClick)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.layer = layer;
            go.transform.SetParent(parent, false);
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;

            Image img = go.GetComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = bgColor;
            Outline ob = go.AddComponent<Outline>();
            ob.effectColor = new Color(ModTheme.GoldInner.r, ModTheme.GoldInner.g, ModTheme.GoldInner.b, 0.7f);
            ob.effectDistance = new Vector2(1f, -1f);

            int textSize = size.y <= 28f ? 13 : 16;
            CreateText(go.transform, layer, "Text", font, label, textSize, FontStyle.Bold, ModTheme.IvoryText,
                TextAnchor.MiddleCenter, Vector2.zero, new Vector2(size.x - 4f, size.y), new Vector2(0.5f, 0.5f));

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(delegate
            {
                if (onClick != null) onClick();
            });
        }

        private static Font FindSystemFont(SystemPanelUI panel)
        {
            if (panel != null)
            {
                Text t = panel.GetComponentInChildren<Text>();
                if (t != null && t.font != null) return t.font;
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static Font FindRoleFont(RolePanelUI panel)
        {
            if (panel != null)
            {
                Text t = panel.GetComponentInChildren<Text>();
                if (t != null && t.font != null) return t.font;
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
