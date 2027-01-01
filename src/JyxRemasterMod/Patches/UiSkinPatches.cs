using System.Collections.Generic;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Applies optional custom UI skin PNGs from Mod/UI/Skins/ across major Unity panels
    /// without modifying any original game files:
    /// - panel_options.png     -> SystemPanelUI World A card background
    /// - dialog_frame.png      -> DialogPanel/_dialogBoxbg (+ ContentText safe wrap bounds)
    /// - dialog_head_frame.png -> DialogPanel/_headbgKuang
    /// - panel_item_menu.png   -> ItemMenu/_bg (and default fallback for secondary parchment screens)
    /// - panel_detail.png      -> ItemSkillDetailPanel/_bg
    /// - panel_role.png        -> RolePanel/_bg
    /// - role_tab_plaque.png   -> RolePanel/Buttons/* tab buttons
    /// - equip_slot_wuqi/fangju/shipin/jingshu.png -> RolePanel empty equipment slots
    /// - Secondary screens (each supports a dedicated PNG or falls back to panel_item_menu.png):
    ///   panel_select_role, panel_battle_result, panel_log, panel_team,
    ///   panel_achievement, panel_save, panel_battle_role_list
    /// </summary>
    [HarmonyPatch]
    internal static class UiSkinPatches
    {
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

            Transform buttons = __instance.transform.FindChild("Buttons");
            if (buttons != null)
            {
                for (int i = 0; i < buttons.childCount; i++)
                {
                    Transform child = buttons.GetChild(i);
                    Image tabImg = child.GetComponent<Image>();
                    if (tabImg != null)
                    {
                        UiSkinService.TryApplySkin(tabImg, "role_tab_plaque", false, true);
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
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || menu == null || menu.transform.parent == null)
            {
                return;
            }

            Transform bg = menu.transform.parent.FindChild("_background");
            if (bg != null)
            {
                UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_select_role", "panel_item_menu", false, true);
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
        }

        // 3. 江湖日志 (MapRoot/Canvas/LogPanel/_bg — skips narrow in-battle combat log sidebar)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(LogMenu), nameof(LogMenu.Show))]
        private static void LogMenuSkinPostfix(LogMenu __instance)
        {
            if (!Plugin.OverrideConfig.EnableCustomUiSkins.Value || __instance == null || __instance.transform.parent == null)
            {
                return;
            }

            Transform parent = __instance.transform.parent;
            Transform bg = parent.FindChild("_bg");
            if (bg != null)
            {
                UiSkinService.TryApplySkinWithFallback(bg.GetComponent<Image>(), "panel_log", "panel_item_menu", false, true);
            }
        }

        // 4. 队伍 (MapRoot/Canvas/TeamPanel/_background)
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
        }

        // 5. 江湖历练 / 我的成就 / 武学精通 (MapRoot/Canvas/AchievementPanel/_bg)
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
        }

        // 6. 存档 / 读档 (MapRoot/Canvas/SavePanel/_bg)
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
        }

        // 7. 战斗人物一览 (UICanvas/RoleListPanel root Image)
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
        }
    }
}
