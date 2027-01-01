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
    /// - dialog_frame.png      -> DialogPanel/_dialogBoxbg
    /// - dialog_head_frame.png -> DialogPanel/_headbgKuang
    /// - panel_item_menu.png   -> ItemMenu/_bg (Chest / Inventory / Shop)
    /// - panel_detail.png      -> ItemSkillDetailPanel/_bg
    /// - panel_role.png        -> RolePanel/_bg
    /// - role_tab_plaque.png   -> RolePanel/Buttons/* tab buttons
    /// - equip_slot_wuqi/fangju/shipin/jingshu.png -> RolePanel empty equipment slots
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
    }
}
