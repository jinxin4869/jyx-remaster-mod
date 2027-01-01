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
                for (int i = 0; i < buttons.childCount; i++)
                {
                    Transform child = buttons.GetChild(i);
                    Image tabImg = child.GetComponent<Image>();
                    if (tabImg != null)
                    {
                        UiSkinService.TryApplySkin(tabImg, "role_tab_plaque", true, true);
                    }
                }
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
