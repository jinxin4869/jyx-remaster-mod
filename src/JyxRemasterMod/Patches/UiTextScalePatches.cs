using HarmonyLib;
using JyGame;
using JyxRemasterMod.Services;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Applies the user-selected global UI text scale (标准 / 较大 / 超大) across key reading surfaces:
    /// dialogue panels, skill/Aoyi/item detail panels, character sheets, and chest/shop headers.
    /// </summary>
    [HarmonyPatch]
    internal static class UiTextScalePatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(DialogUI), nameof(DialogUI.Show), new[] { typeof(StoryAction), typeof(CommonSettings.VoidCallBack) })]
        private static void DialogShowPostfix(DialogUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || __instance == null)
            {
                return;
            }

            Transform contentTf = __instance.transform.FindChild("ContentText");
            if (contentTf != null)
            {
                UiDisplaySettingsService.ApplyToText(contentTf.GetComponent<Text>(), 34);
            }

            Transform nameTf = __instance.transform.FindChild("NameText");
            if (nameTf != null)
            {
                UiDisplaySettingsService.ApplyToText(nameTf.GetComponent<Text>(), 34);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemSkillDetailPanelUI), nameof(ItemSkillDetailPanelUI.Show), new[] { typeof(SkillBox), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack) })]
        private static void DetailSkillShowPostfix(ItemSkillDetailPanelUI __instance)
        {
            ApplyDetailPanelTextScale(__instance);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemSkillDetailPanelUI), nameof(ItemSkillDetailPanelUI.Show), new[] { typeof(ItemInstance), typeof(ItemDetailMode), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack) })]
        private static void DetailItemShowPostfix(ItemSkillDetailPanelUI __instance)
        {
            ApplyDetailPanelTextScale(__instance);
        }

        private static void ApplyDetailPanelTextScale(ItemSkillDetailPanelUI panel)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || panel == null)
            {
                return;
            }

            Transform selectPanel = panel.transform.FindChild("SelectPanel");
            if (selectPanel != null)
            {
                Transform textTf = selectPanel.FindChild("Text");
                if (textTf != null)
                {
                    UiDisplaySettingsService.ApplyToText(textTf.GetComponent<Text>(), 32);
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.Refresh))]
        private static void RolePanelRefreshPostfix(RolePanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || __instance == null)
            {
                return;
            }

            if (__instance.TianfuTextObj != null)
            {
                UiDisplaySettingsService.ApplyToText(__instance.TianfuTextObj.GetComponent<Text>(), 30);
            }

            if (__instance.LiezhuanTextObj != null)
            {
                UiDisplaySettingsService.ApplyToText(__instance.LiezhuanTextObj.GetComponent<Text>(), 30);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ShopUI), "Show", new[] { typeof(ShopStatus) })]
        private static void ShopShowPostfix(ShopUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || __instance == null)
            {
                return;
            }

            if (__instance.InfoTextObj != null)
            {
                UiDisplaySettingsService.ApplyToText(__instance.InfoTextObj.GetComponent<Text>(), 30);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LogMenu), nameof(LogMenu.Show))]
        private static void LogMenuTextScalePostfix(LogMenu __instance)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || __instance == null)
            {
                return;
            }

            Transform sp = __instance.transform.FindChild("SelectPanel");
            if (sp != null)
            {
                Transform logTf = sp.FindChild("LogText");
                if (logTf != null)
                {
                    UiDisplaySettingsService.ApplyToText(logTf.GetComponent<Text>(), 30);
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), nameof(AchievementPanelUI.Show))]
        private static void AchievementPanelTextScalePostfix(AchievementPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || __instance == null)
            {
                return;
            }

            if (__instance.TabJianghuLilian != null)
            {
                UiDisplaySettingsService.ApplyToHierarchy(__instance.TabJianghuLilian.transform, 30);
            }
            if (__instance.ChengjiuTextObj != null)
            {
                UiDisplaySettingsService.ApplyToText(__instance.ChengjiuTextObj.GetComponent<Text>(), 28);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleField), nameof(BattleField.ShowBattleResult))]
        private static void BattleResultTextScalePostfix(BattleField __instance)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || __instance == null || __instance.battleResultObj == null)
            {
                return;
            }

            Transform detailTf = __instance.battleResultObj.transform.FindChild("DetailText");
            if (detailTf != null)
            {
                UiDisplaySettingsService.ApplyToText(detailTf.GetComponent<Text>(), 30);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(TeamRoleItemUI), nameof(TeamRoleItemUI.Bind))]
        private static void TeamRoleItemTextScalePostfix(TeamRoleItemUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableGlobalTextScale.Value || __instance == null)
            {
                return;
            }

            Transform infoTf = __instance.transform.FindChild("InfoText");
            if (infoTf != null)
            {
                UiDisplaySettingsService.ApplyToText(infoTf.GetComponent<Text>(), 24);
            }
        }
    }
}
