using System.Collections.Generic;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Services;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Applies optional custom UI skin PNGs from Mod/UI/Skins/ across all major Unity panels
    /// and Wave 2 shared controls without modifying any original game files:
    /// - panel_options.png       -> SystemPanelUI World A card background
    /// - dialog_frame.png        -> DialogPanel/_dialogBoxbg (+ ContentText safe wrap bounds)
    /// - dialog_head_frame.png   -> DialogPanel/_headbgKuang
    /// - panel_item_menu.png     -> ItemMenu/_bg (and default fallback for secondary parchment screens)
    /// - panel_detail.png        -> ItemSkillDetailPanel/_bg (+ Xuan-paper rich-text contrast pass)
    /// - panel_role.png          -> RolePanel/_bg
    /// - role_tab_plaque.png     -> RolePanel/Buttons/* tab buttons
    /// - equip_slot_wuqi/fangju/shipin/jingshu.png -> RolePanel empty equipment slots
    /// - ui_button_primary.png   -> Primary action buttons (确定 / 出战！ / ConfirmButton / 存档)
    /// - ui_button_secondary.png -> Secondary/tab buttons (江湖历练 / 我的成就 / 武学精通 / ConfirmButton2)
    /// - ui_close_btn.png        -> Circular bronze-cinnabar 'X' close buttons across all modal panels
    /// - panel_team_card.png     -> TeamRoleItem vertical Xuan-paper character card
    /// </summary>
    [HarmonyPatch]
    internal static class UiSkinPatches
    {
        private static void ApplyCloseButtonSkin(Transform closeBtnTf)
        {
            if (closeBtnTf == null)
            {
                return;
            }

            Image img = closeBtnTf.GetComponent<Image>();
            if (UiSkinService.TryApplySkin(img, "ui_close_btn", true, true))
            {
                RectTransform rt = closeBtnTf as RectTransform;
                if (rt != null && rt.sizeDelta.x >= 90f && rt.sizeDelta.y >= 90f)
                {
                    rt.sizeDelta = new Vector2(78f, 78f);
                }
            }
        }

        private static void ApplyStyledButtonSkin(Transform btnTf, string skinKey, bool restyleTextToIvory)
        {
            if (btnTf == null)
            {
                return;
            }

            Image img = btnTf.GetComponent<Image>();
            if (!UiSkinService.TryApplySkin(img, skinKey, false, true))
            {
                return;
            }

            if (!restyleTextToIvory)
            {
                return;
            }

            Text[] texts = btnTf.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                t.color = ModTheme.IvoryText;
                Outline[] outlines = t.GetComponents<Outline>();
                for (int j = 0; j < outlines.Length; j++)
                {
                    outlines[j].enabled = false;
                }
                Shadow[] shadows = t.GetComponents<Shadow>();
                for (int j = 0; j < shadows.Length; j++)
                {
                    shadows[j].enabled = false;
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(DialogUI), nameof(DialogUI.Show), new[] { typeof(StoryAction), typeof(CommonSettings.VoidCallBack) })]
        private static void DialogShowSkinPostfix(DialogUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            Transform boxBg = __instance.transform.FindChild("_dialogBoxbg");
            if (boxBg != null)
            {
                bool applied = UiSkinService.TryApplySkin(boxBg.GetComponent<Image>(), "dialog_frame", false, true);
                if (applied)
                {
                    Transform bgColor = __instance.transform.FindChild("_bgColor");
                    if (bgColor != null)
                    {
                        bgColor.gameObject.SetActive(false);
                    }

                    // Keep dialogue body wrapped cleanly inside dialog_frame.png's inner gold border (x: -242 .. +388)
                    Transform contentTf = __instance.transform.FindChild("ContentText");
                    if (contentTf != null)
                    {
                        RectTransform crt = contentTf as RectTransform;
                        if (crt != null)
                        {
                            crt.anchoredPosition = new Vector2(73f, -222f);
                            crt.sizeDelta = new Vector2(630f, 132f);
                        }

                        Text contentText = contentTf.GetComponent<Text>();
                        if (contentText != null)
                        {
                            contentText.horizontalOverflow = HorizontalWrapMode.Wrap;
                        }
                    }
                }
            }

            Transform headFrame = __instance.transform.FindChild("_headbgKuang");
            if (headFrame != null)
            {
                UiSkinService.TryApplySkin(headFrame.GetComponent<Image>(), "dialog_head_frame", true, true);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemMenu), "Refresh")]
        private static void ItemMenuRefreshSkinPostfix(ItemMenu __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            // BattleResultPanel hosts its own full-panel background; skip the inner loot ItemMenu's hidden _bg
            if (__instance.transform.parent != null && __instance.transform.parent.name == "BattleResultPanel")
            {
                return;
            }

            Transform bg = __instance.transform.FindChild("_bg");
            if (bg != null)
            {
                UiSkinService.TryApplySkin(bg.GetComponent<Image>(), "panel_item_menu", false, true);
            }

            Transform selectMenuTf = __instance.transform.FindChild("SelectMenu");
            if (selectMenuTf != null)
            {
                ApplyCloseButtonSkin(selectMenuTf.FindChild("CancelButton"));
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemSkillDetailPanelUI), nameof(ItemSkillDetailPanelUI.Show), new[] { typeof(SkillBox), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack) })]
        private static void DetailSkillSkinPostfix(ItemSkillDetailPanelUI __instance)
        {
            ApplyDetailPanelSkin(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemSkillDetailPanelUI), nameof(ItemSkillDetailPanelUI.Show), new[] { typeof(ItemInstance), typeof(ItemDetailMode), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack) })]
        private static void DetailItemSkinPostfix(ItemSkillDetailPanelUI __instance)
        {
            ApplyDetailPanelSkin(__instance);
        }

        private static void ApplyDetailPanelSkin(ItemSkillDetailPanelUI panel)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || panel == null)
            {
                return;
            }

            Transform bg = panel.transform.FindChild("_bg");
            if (bg != null)
            {
                UiSkinService.TryApplySkin(bg.GetComponent<Image>(), "panel_detail", false, true);
            }

            // Ensure vanilla yellow/cyan rich-text tags remain legible on bright Xuan paper
            Transform sp = panel.transform.FindChild("SelectPanel");
            if (sp != null)
            {
                Transform txtTf = sp.FindChild("Text");
                if (txtTf != null)
                {
                    Text contentText = txtTf.GetComponent<Text>();
                    if (contentText != null && !string.IsNullOrEmpty(contentText.text))
                    {
                        contentText.text = AoyiPatches.NormalizeXuanPaperRichText(contentText.text);
                    }
                }
            }

            ApplyCloseButtonSkin(panel.transform.FindChild("CancelButton"));
            ApplyStyledButtonSkin(panel.transform.FindChild("ConfirmButton"), "ui_button_primary", true);
            ApplyStyledButtonSkin(panel.transform.FindChild("ConfirmButton2"), "ui_button_secondary", true);
        }

        private static readonly string[] RoleTabButtonNames =
        {
            "ShuxingButton",
            "ZhuangbeiButton",
            "JinengButton",
            "TianfuButton",
            "LiezhuanButton"
        };

        private static readonly string[] RoleTabLabels =
        {
            "属性",
            "装备",
            "技能",
            "天赋",
            "列传"
        };

        private const string RoleTabLabelName = "JyxMod_TabLabel";

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.Refresh))]
        private static void RolePanelSkinPostfix(RolePanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            Transform bg = __instance.transform.FindChild("_bg");
            if (bg != null)
            {
                UiSkinService.TryApplySkin(bg.GetComponent<Image>(), "panel_role", false, true);
            }

            ApplyCloseButtonSkin(__instance.transform.FindChild("CancelButton"));

            Transform buttons = __instance.transform.FindChild("Buttons");
            if (buttons != null)
            {
                Font tabFont = FindRolePanelFont(__instance);
                for (int i = 0; i < buttons.childCount; i++)
                {
                    Transform child = buttons.GetChild(i);
                    Image tabImg = child.GetComponent<Image>();
                    if (tabImg != null && UiSkinService.TryApplySkin(tabImg, "role_tab_plaque", true, true))
                    {
                        string label = ResolveRoleTabLabel(child.name, i);
                        EnsureRoleTabLabel(child, label, tabFont);
                    }
                }

                SyncRoleTabHighlight(__instance);
            }

            if (__instance.WuqiButtonObj != null)
            {
                UiSkinService.TryApplySkin(__instance.WuqiButtonObj.GetComponent<Image>(), "equip_slot_wuqi", true, true);
            }
            if (__instance.FangjuButtonObj != null)
            {
                UiSkinService.TryApplySkin(__instance.FangjuButtonObj.GetComponent<Image>(), "equip_slot_fangju", true, true);
            }
            if (__instance.ShipinButtonObj != null)
            {
                UiSkinService.TryApplySkin(__instance.ShipinButtonObj.GetComponent<Image>(), "equip_slot_shipin", true, true);
            }
            if (__instance.JingshuButtonObj != null)
            {
                UiSkinService.TryApplySkin(__instance.JingshuButtonObj.GetComponent<Image>(), "equip_slot_jingshu", true, true);
            }

            BoostRolePanelScrollSensitivity(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RolePanelUI), "RefreshTalents")]
        private static void RolePanelRefreshTalentsPolishPostfix(RolePanelUI __instance)
        {
            if (__instance == null)
            {
                return;
            }

            // 1. Normalize unreadable vanilla <color='yellow'> / <color='cyan'> / <color='blue'> on Xuan paper
            if (__instance.TianfuTextObj != null)
            {
                Text tianfuText = __instance.TianfuTextObj.GetComponent<Text>();
                if (tianfuText != null && !string.IsNullOrEmpty(tianfuText.text))
                {
                    tianfuText.text = AoyiPatches.NormalizeXuanPaperRichText(tianfuText.text);

                    Outline[] outlines = __instance.TianfuTextObj.GetComponents<Outline>();
                    for (int i = 0; i < outlines.Length; i++) outlines[i].enabled = false;
                    Shadow[] shadows = __instance.TianfuTextObj.GetComponents<Shadow>();
                    for (int i = 0; i < shadows.Length; i++) shadows[i].enabled = false;

                    // Ensure scroll content height comfortably accommodates all talents without clipping bottom lines
                    RectTransform textRt = __instance.TianfuTextObj.GetComponent<RectTransform>();
                    if (textRt != null)
                    {
                        float prefH = tianfuText.preferredHeight;
                        if (prefH > 0f && textRt.sizeDelta.y < prefH + 32f)
                        {
                            textRt.sizeDelta = new Vector2(textRt.sizeDelta.x, prefH + 32f);
                        }
                    }
                }
            }

            // 2. Boost TianfuPanel ScrollRect wheel sensitivity from Unity's tiny default (1px/notch) to 40px/notch
            BoostRolePanelScrollSensitivity(__instance);
        }

        private static void BoostRolePanelScrollSensitivity(RolePanelUI panel)
        {
            if (panel == null)
            {
                return;
            }

            ScrollRect[] rects = panel.GetComponentsInChildren<ScrollRect>(true);
            for (int i = 0; i < rects.Length; i++)
            {
                ScrollRect sr = rects[i];
                if (sr != null && sr.scrollSensitivity < 36f)
                {
                    sr.scrollSensitivity = 40f;
                }
            }
        }

        [HarmonyPostfix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.SetFocusShuxing))]
        private static void RoleFocusShuxingHighlightPostfix(RolePanelUI __instance) => SyncRoleTabHighlight(__instance, 0);

        [HarmonyPostfix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.SetFocusZhuangbei))]
        private static void RoleFocusZhuangbeiHighlightPostfix(RolePanelUI __instance) => SyncRoleTabHighlight(__instance, 1);

        [HarmonyPostfix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.SetFocusJineng))]
        private static void RoleFocusJinengHighlightPostfix(RolePanelUI __instance) => SyncRoleTabHighlight(__instance, 2);

        [HarmonyPostfix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.SetFocusTianfu))]
        private static void RoleFocusTianfuHighlightPostfix(RolePanelUI __instance)
        {
            SyncRoleTabHighlight(__instance, 3);
            BoostRolePanelScrollSensitivity(__instance);
        }

        [HarmonyPostfix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.SetFocusLiezhuan))]
        private static void RoleFocusLiezhuanHighlightPostfix(RolePanelUI __instance)
        {
            SyncRoleTabHighlight(__instance, 4);
            BoostRolePanelScrollSensitivity(__instance);
        }

        private static string ResolveRoleTabLabel(string childName, int index)
        {
            for (int i = 0; i < RoleTabButtonNames.Length; i++)
            {
                if (string.Equals(childName, RoleTabButtonNames[i], System.StringComparison.OrdinalIgnoreCase))
                {
                    return RoleTabLabels[i];
                }
            }
            return (index >= 0 && index < RoleTabLabels.Length) ? RoleTabLabels[index] : string.Empty;
        }

        private static Font FindRolePanelFont(RolePanelUI panel)
        {
            if (panel != null)
            {
                Transform nameTf = panel.transform.FindChild("NameText");
                if (nameTf != null)
                {
                    Text nt = nameTf.GetComponent<Text>();
                    if (nt != null && nt.font != null) return nt.font;
                }
                Text any = panel.GetComponentInChildren<Text>();
                if (any != null && any.font != null) return any.font;
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static void EnsureRoleTabLabel(Transform tabBtn, string label, Font font)
        {
            if (tabBtn == null || string.IsNullOrEmpty(label))
            {
                return;
            }

            Transform existing = tabBtn.FindChild(RoleTabLabelName);
            Text txt;
            if (existing == null)
            {
                GameObject lblObj = new GameObject(RoleTabLabelName, typeof(RectTransform), typeof(Text));
                lblObj.layer = tabBtn.gameObject.layer;
                lblObj.transform.SetParent(tabBtn, false);

                RectTransform rt = lblObj.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(12f, 12f);
                rt.offsetMax = new Vector2(-12f, -12f);

                txt = lblObj.GetComponent<Text>();
                txt.fontSize = 30;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;

                Outline outline = lblObj.AddComponent<Outline>();
                outline.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.92f);
                outline.effectDistance = new Vector2(1.2f, -1.2f);

                Shadow shadow = lblObj.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, 0.85f);
                shadow.effectDistance = new Vector2(1.8f, -1.8f);
            }
            else
            {
                txt = existing.GetComponent<Text>();
            }

            if (txt != null)
            {
                if (font != null) txt.font = font;
                txt.text = label;
            }
        }

        private static void SyncRoleTabHighlight(RolePanelUI panel, int activeIndex = -1)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || panel == null)
            {
                return;
            }

            if (activeIndex < 0)
            {
                if (panel.ShuxingPanel != null && panel.ShuxingPanel.activeSelf) activeIndex = 0;
                else if (panel.ZhuangbeiPanel != null && panel.ZhuangbeiPanel.activeSelf) activeIndex = 1;
                else if (panel.JinengPanel != null && panel.JinengPanel.activeSelf) activeIndex = 2;
                else if (panel.TianfuPanel != null && panel.TianfuPanel.activeSelf) activeIndex = 3;
                else if (panel.LiezhuanPanel != null && panel.LiezhuanPanel.activeSelf) activeIndex = 4;
                else activeIndex = 0;
            }

            Transform buttons = panel.transform.FindChild("Buttons");
            if (buttons == null)
            {
                return;
            }

            Color activeTextColor = new Color(1.00f, 0.88f, 0.48f, 1f);
            Color inactiveTextColor = new Color(0.84f, 0.76f, 0.63f, 0.92f);
            Color inactiveFrameTint = new Color(0.76f, 0.72f, 0.68f, 1f);

            for (int i = 0; i < RoleTabButtonNames.Length; i++)
            {
                Transform btnTf = buttons.FindChild(RoleTabButtonNames[i]);
                if (btnTf == null) continue;

                bool isActive = (i == activeIndex);
                Image img = btnTf.GetComponent<Image>();
                if (img != null)
                {
                    img.color = isActive ? Color.white : inactiveFrameTint;
                }

                Transform lblTf = btnTf.FindChild(RoleTabLabelName);
                Text txt = lblTf != null ? lblTf.GetComponent<Text>() : null;
                if (txt != null)
                {
                    txt.color = isActive ? activeTextColor : inactiveTextColor;
                }
            }
        }

        // 0b. 属性点分配弹窗 (RolePanel/LeftPointPanel root Image + ButtonCancel + Xuan-paper _suggest)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.Show))]
        private static void LeftPointPanelSkinPostfix(LeftPointPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            bool applied = UiSkinService.TryApplySkinWithFallback(
                __instance.GetComponent<Image>(),
                "panel_left_point",
                "panel_item_menu",
                false,
                true);

            if (applied)
            {
                Transform suggestTf = __instance.transform.FindChild("_suggest");
                if (suggestTf != null)
                {
                    Text st = suggestTf.GetComponent<Text>();
                    if (st != null)
                    {
                        st.color = ModTheme.InkTextPrimary;
                        st.fontStyle = FontStyle.Bold;
                        Outline[] outlines = suggestTf.GetComponents<Outline>();
                        for (int i = 0; i < outlines.Length; i++) outlines[i].enabled = false;
                        Shadow[] shadows = suggestTf.GetComponents<Shadow>();
                        for (int i = 0; i < shadows.Length; i++) shadows[i].enabled = false;
                    }
                }
            }

            Transform cancelTf = __instance.transform.FindChild("ButtonCancel");
            if (cancelTf != null)
            {
                Image cImg = cancelTf.GetComponent<Image>();
                if (UiSkinService.TryApplySkin(cImg, "ui_close_btn", true, true))
                {
                    RectTransform crt = cancelTf as RectTransform;
                    if (crt != null)
                    {
                        crt.anchoredPosition = new Vector2(428f, 70f);
                        crt.sizeDelta = new Vector2(60f, 60f);
                    }
                }
            }
        }

        // 1. 出场人物选择 / 角色选择 (MapRoot/Canvas/RoleListPanel/_background)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(RoleSelectMenu), nameof(RoleSelectMenu.Show), new[] { typeof(IEnumerable<Role>), typeof(CommonSettings.StringCallBack), typeof(CommonSettings.JudgeCallback) })]
        private static void RoleSelectRolesSkinPostfix(RoleSelectMenu __instance)
        {
            ApplyRoleSelectPanelSkin(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RoleSelectMenu), nameof(RoleSelectMenu.Show), new[] { typeof(Battle), typeof(List<string>), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.JudgeCallback) })]
        private static void RoleSelectBattleSkinPostfix(RoleSelectMenu __instance)
        {
            ApplyRoleSelectPanelSkin(__instance);
        }

        private static void ApplyRoleSelectPanelSkin(RoleSelectMenu menu)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || menu == null)
            {
                return;
            }

            if (menu.transform.parent != null)
            {
                Transform bg = menu.transform.parent.FindChild("_background");
                if (bg != null)
                {
                    UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_select_role", "panel_item_menu", false, true);
                }
            }

            ApplyStyledButtonSkin(menu.transform.FindChild("ConfrmPanel"), "ui_button_primary", true);

            Transform sm = menu.transform.FindChild("SelectMenu");
            if (sm != null)
            {
                ApplyCloseButtonSkin(sm.FindChild("CancelButton"));
            }
        }

        // 2. 战斗胜利 / 战斗失败 (UICanvas/BattleResultPanel root Image)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleField), nameof(BattleField.ShowBattleResult))]
        private static void BattleResultSkinPostfix(BattleField __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null || __instance.battleResultObj == null)
            {
                return;
            }

            UiSkinService.TryApplySkinWithFallback(
                __instance.battleResultObj.GetComponent<Image>(),
                "panel_battle_result",
                "panel_item_menu",
                false,
                true);

            ApplyStyledButtonSkin(__instance.battleResultObj.transform.FindChild("ConfirmButton"), "ui_button_primary", true);
        }

        // 3. 江湖日志 (MapRoot/Canvas/LogPanel/_bg — skips narrow in-battle combat log sidebar)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LogMenu), nameof(LogMenu.Show))]
        private static void LogMenuSkinPostfix(LogMenu __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            if (__instance.transform.parent != null)
            {
                Transform bg = __instance.transform.parent.FindChild("_bg");
                if (bg != null)
                {
                    UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_log", "panel_item_menu", false, true);
                }
            }

            ApplyCloseButtonSkin(__instance.transform.FindChild("CancelButton"));
        }

        // 4. 队伍 (MapRoot/Canvas/TeamPanel/_background + vertical TeamRoleItem cards)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(TeamPanelUI), nameof(TeamPanelUI.Show))]
        private static void TeamPanelSkinPostfix(TeamPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            Transform bg = __instance.transform.FindChild("_background");
            if (bg != null)
            {
                UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_team", "panel_item_menu", false, true);
            }

            Transform sm = __instance.transform.FindChild("SelectMenu");
            if (sm != null)
            {
                ApplyCloseButtonSkin(sm.FindChild("CancelButton"));
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(TeamRoleItemUI), nameof(TeamRoleItemUI.Bind))]
        private static void TeamRoleItemSkinPostfix(TeamRoleItemUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            Transform cardBg = __instance.transform.FindChild("_bg");
            if (cardBg != null)
            {
                UiSkinService.TryApplySkin(cardBg.GetComponent<Image>(), "panel_team_card", false, true);
            }
        }

        // 5. 江湖历练 / 我的成就 / 武学精通 (MapRoot/Canvas/AchievementPanel/_bg + tab buttons + close)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), nameof(AchievementPanelUI.Show))]
        private static void AchievementPanelSkinPostfix(AchievementPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            Transform bg = __instance.transform.FindChild("_bg");
            if (bg != null)
            {
                UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_achievement", "panel_item_menu", false, true);
            }

            Transform buttons = __instance.transform.FindChild("Buttons");
            if (buttons != null)
            {
                ApplyCloseButtonSkin(buttons.FindChild("ButtonClose"));
                // Tab buttons have calligraphy Image children; preserve child Image and replace only yellow backing
                ApplyStyledButtonSkin(buttons.FindChild("ButtonJianghulilian"), "ui_button_secondary", false);
                ApplyStyledButtonSkin(buttons.FindChild("ButtonWodechengjiu"), "ui_button_secondary", false);
                ApplyStyledButtonSkin(buttons.FindChild("ButtonWuxuejingtong"), "ui_button_secondary", false);
            }
        }

        // 6. 存档 / 读档 (MapRoot/Canvas/SavePanel/_bg + close)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SavePanelUI), nameof(SavePanelUI.Show))]
        private static void SavePanelSkinPostfix(SavePanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            Transform bg = __instance.transform.FindChild("_bg");
            if (bg != null)
            {
                UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_save", "panel_item_menu", false, true);
            }

            ApplyCloseButtonSkin(__instance.transform.FindChild("CloseButton"));
        }

        // 7. 战斗人物一览 (UICanvas/RoleListPanel root Image + close)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleRoleListPanelUI), nameof(BattleRoleListPanelUI.Show))]
        private static void BattleRoleListSkinPostfix(BattleRoleListPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            UiSkinService.TryApplySkinWithFallback(
                __instance.GetComponent<Image>(),
                "panel_battle_role_list",
                "panel_item_menu",
                false,
                true);

            Transform sm = __instance.transform.FindChild("SelectMenu");
            if (sm != null)
            {
                ApplyCloseButtonSkin(sm.FindChild("CancelButton"));
            }
        }

        // 8. 对话选择面板 (MapRoot/Canvas/SelectPanel/_bg + CancelButton)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.LoadSelection), new[] { typeof(StoryAction), typeof(CommonSettings.IntCallBack) })]
        private static void MapLoadSelectionSkinPostfix(MapUI __instance)
        {
            ApplyMapSelectPanelSkin(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapUI), "ExecuteAction")]
        private static void MapExecuteSelectActionSkinPostfix(MapUI __instance, StoryAction action)
        {
            if (action != null && action.type == "SELECT")
            {
                ApplyMapSelectPanelSkin(__instance);
            }
        }

        private static void ApplyMapSelectPanelSkin(MapUI mapUi)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || mapUi == null || mapUi.SelectPanel == null)
            {
                return;
            }

            Transform sp = mapUi.SelectPanel.transform;
            Transform bg = sp.FindChild("_bg");
            if (bg != null)
            {
                UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_select", "panel_item_menu", false, true);
            }

            Transform sm = sp.FindChild("SelectMenu");
            if (sm != null)
            {
                ApplyCloseButtonSkin(sm.FindChild("CancelButton"));
            }
        }

        // 9. 门派选择界面 (level8: RootCanvas/_kuang, Pic/_headbg, _buttons/ConfirmButton, InfoText contrast)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MenpaiSelectUI), "Refresh")]
        private static void MenpaiSelectSkinPostfix(MenpaiSelectUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null)
            {
                return;
            }

            Transform rootCanvas = __instance.transform;
            Transform kuang = rootCanvas.FindChild("_kuang");
            if (kuang == null && __instance.MenpaiNameTextObj != null)
            {
                Transform textsParent = __instance.MenpaiNameTextObj.transform.parent;
                if (textsParent != null)
                {
                    kuang = textsParent.parent;
                }
            }

            if (kuang != null)
            {
                UiSkinService.TryApplySkinWithFallback(kuang.GetComponent<Image>(), "panel_menpai", "panel_item_menu", false, true);

                Transform picTf = kuang.FindChild("Pic");
                if (picTf != null)
                {
                    Transform headBg = picTf.FindChild("_headbg");
                    if (headBg != null)
                    {
                        UiSkinService.TryApplySkin(headBg.GetComponent<Image>(), "dialog_head_frame", true, true);
                    }
                }

                Transform btns = kuang.FindChild("_buttons");
                if (btns != null)
                {
                    Transform confirmBtn = btns.FindChild("ConfirmButton");
                    if (confirmBtn != null)
                    {
                        RectTransform crt = confirmBtn as RectTransform;
                        if (crt != null)
                        {
                            crt.sizeDelta = new Vector2(168f, 56f);
                        }
                        ApplyStyledButtonSkin(confirmBtn, "ui_button_primary", true);

                        // Center the vanilla Text child inside the rectangular button (vanilla offset sat below the checkmark)
                        Text[] btnTexts = confirmBtn.GetComponentsInChildren<Text>(true);
                        for (int i = 0; i < btnTexts.Length; i++)
                        {
                            Text bt = btnTexts[i];
                            bt.alignment = TextAnchor.MiddleCenter;
                            bt.fontSize = 26;
                            bt.horizontalOverflow = HorizontalWrapMode.Overflow;
                            bt.verticalOverflow = VerticalWrapMode.Overflow;
                            RectTransform trt = bt.rectTransform;
                            if (trt != null)
                            {
                                trt.anchorMin = Vector2.zero;
                                trt.anchorMax = Vector2.one;
                                trt.pivot = new Vector2(0.5f, 0.5f);
                                trt.offsetMin = Vector2.zero;
                                trt.offsetMax = Vector2.zero;
                                trt.anchoredPosition = Vector2.zero;
                            }
                        }
                    }
                }
            }

            if (__instance.MenpaiInfoTextObj != null)
            {
                Text infoText = __instance.MenpaiInfoTextObj.GetComponent<Text>();
                if (infoText != null)
                {
                    // Remove muddy dark outlines meant for white text so bright jewel-toned Xuan-paper ink renders crisply
                    Outline[] outlines = __instance.MenpaiInfoTextObj.GetComponents<Outline>();
                    for (int i = 0; i < outlines.Length; i++)
                    {
                        outlines[i].enabled = false;
                    }
                    Shadow[] shadows = __instance.MenpaiInfoTextObj.GetComponents<Shadow>();
                    for (int i = 0; i < shadows.Length; i++)
                    {
                        shadows[i].enabled = false;
                    }

                    infoText.color = ModTheme.InkTextPrimary;
                    if (!string.IsNullOrEmpty(infoText.text))
                    {
                        infoText.text = AoyiPatches.NormalizeXuanPaperRichText(infoText.text);
                    }

                    // Move InfoText left edge +56px right while keeping right edge fixed so lines clear the circular ring equator
                    if (__instance.MenpaiInfoTextObj.transform.FindChild("JyxMod_MarginFixed") == null)
                    {
                        GameObject marker = new GameObject("JyxMod_MarginFixed");
                        marker.transform.SetParent(__instance.MenpaiInfoTextObj.transform, false);
                        RectTransform irt = infoText.rectTransform;
                        if (irt != null)
                        {
                            irt.anchoredPosition = new Vector2(irt.anchoredPosition.x + 28f, irt.anchoredPosition.y);
                            irt.sizeDelta = new Vector2(Mathf.Max(320f, irt.sizeDelta.x - 56f), irt.sizeDelta.y);
                        }
                    }
                }
            }
        }
    }
}
