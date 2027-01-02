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
    /// Adds batch stat allocation (+1 / +5 / +10 selector + Shift/Ctrl quick modifiers)
    /// to both RolePanelUI and LeftPointPanelUI to eliminate tedious single-click grinding in NG+.
    /// </summary>
    [HarmonyPatch]
    internal static class RolePanelQoLPatches
    {
        private const string RoleStepRowName = "JyxMod_StatStepRow";
        private const string PopupStepRowName = "JyxMod_PopupStatStepRow";

        private static readonly int[] StepPresets = { 1, 5, 10 };
        private static readonly string[] StepLabels = { "+1", "+5", "+10" };

        private static readonly FieldInfo RolePanelRoleField = AccessTools.Field(typeof(RolePanelUI), "_role");
        private static readonly FieldInfo RolePanelIsActiveField = AccessTools.Field(typeof(RolePanelUI), "_isActive");
        private static readonly FieldInfo LeftPanelRoleField = AccessTools.Field(typeof(LeftPointPanelUI), "_role");
        private static readonly FieldInfo LeftPanelUiField = AccessTools.Field(typeof(LeftPointPanelUI), "_ui");

        private static int GetEffectiveStep()
        {
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
            {
                return 10;
            }
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                return 5;
            }
            return UiDisplaySettingsService.StatAllocStep;
        }

        private static int GetStepIndex(int step)
        {
            if (step >= 10) return 2;
            if (step >= 5) return 1;
            return 0;
        }

        private static void SyncStepRow(Transform rowTf)
        {
            if (rowTf == null)
            {
                return;
            }

            int activeIndex = GetStepIndex(UiDisplaySettingsService.StatAllocStep);
            Image[] bgs = new Image[StepLabels.Length];
            Text[] txts = new Text[StepLabels.Length];
            for (int i = 0; i < StepLabels.Length; i++)
            {
                Transform optTf = rowTf.FindChild("Option_" + i);
                if (optTf != null)
                {
                    bgs[i] = optTf.GetComponent<Image>();
                    txts[i] = optTf.GetComponentInChildren<Text>();
                }
            }

            UiControlFactory.SyncSegmentedSelection(bgs, txts, activeIndex);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.Refresh))]
        private static void RolePanelRefreshStepUiPostfix(RolePanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableBatchStatAllocation.Value || __instance == null || __instance.ShuxingPanel == null)
            {
                return;
            }

            bool isActive = RolePanelIsActiveField == null || (bool)RolePanelIsActiveField.GetValue(__instance);
            Transform existing = __instance.ShuxingPanel.transform.FindChild(RoleStepRowName);
            if (existing == null)
            {
                Text sample = __instance.ShuxingPanel.GetComponentInChildren<Text>();
                Font font = sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("Arial.ttf");

                Image[] unusedBgs;
                Text[] unusedTxts;
                Transform capturedParent = __instance.ShuxingPanel.transform;
                GameObject row = UiControlFactory.CreateSegmentedRow(
                    capturedParent,
                    __instance.ShuxingPanel.layer,
                    RoleStepRowName,
                    "每次加点",
                    StepLabels,
                    font,
                    new Vector2(-42f, -212f),
                    92f,
                    168f,
                    delegate(int idx)
                    {
                        UiDisplaySettingsService.StatAllocStep = StepPresets[idx];
                        AudioManager.Instance.PlayEffect("音效.装备");
                        if (capturedParent != null)
                        {
                            SyncStepRow(capturedParent.FindChild(RoleStepRowName));
                        }
                    },
                    out unusedBgs,
                    out unusedTxts);
                existing = row.transform;
            }

            existing.gameObject.SetActive(isActive);
            SyncStepRow(existing);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.Show))]
        private static void LeftPointPanelShowStepUiPostfix(LeftPointPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableBatchStatAllocation.Value || __instance == null)
            {
                return;
            }

            // Shift vanilla "_suggest" prompt to the left half so it never collides with the step selector on the right
            Transform suggestTf = __instance.transform.FindChild("_suggest");
            if (suggestTf != null)
            {
                RectTransform srt = suggestTf as RectTransform;
                if (srt != null)
                {
                    srt.anchoredPosition = new Vector2(-190f, 54f);
                    srt.sizeDelta = new Vector2(344f, 34f);
                }

                Text st = suggestTf.GetComponent<Text>();
                if (st != null)
                {
                    st.alignment = TextAnchor.MiddleLeft;
                }
            }

            Transform existing = __instance.transform.FindChild(PopupStepRowName);
            if (existing == null)
            {
                Text sample = __instance.GetComponentInChildren<Text>();
                Font font = sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("Arial.ttf");

                Image[] unusedBgs;
                Text[] unusedTxts;
                Transform capturedPopup = __instance.transform;
                GameObject row = UiControlFactory.CreateSegmentedRow(
                    capturedPopup,
                    __instance.gameObject.layer,
                    PopupStepRowName,
                    "每次加点",
                    StepLabels,
                    font,
                    new Vector2(218f, 54f),
                    76f,
                    148f,
                    delegate(int idx)
                    {
                        UiDisplaySettingsService.StatAllocStep = StepPresets[idx];
                        AudioManager.Instance.PlayEffect("音效.装备");
                        if (capturedPopup != null)
                        {
                            SyncStepRow(capturedPopup.FindChild(PopupStepRowName));
                        }
                    },
                    out unusedBgs,
                    out unusedTxts);
                existing = row.transform;
            }
            else
            {
                RectTransform ert = existing as RectTransform;
                if (ert != null)
                {
                    ert.anchoredPosition = new Vector2(218f, 54f);
                }
            }

            SyncStepRow(existing);
        }

        private static bool ApplyRolePanelStat(RolePanelUI ui, Func<Role, int> getter, Action<Role, int> setter)
        {
            if (!Plugin.OverrideConfig.EnableBatchStatAllocation.Value || ui == null)
            {
                return true;
            }

            int step = GetEffectiveStep();
            bool isActive = RolePanelIsActiveField == null || (bool)RolePanelIsActiveField.GetValue(ui);
            Role role = RolePanelRoleField != null ? RolePanelRoleField.GetValue(ui) as Role : null;
            if (!isActive || role == null || RuntimeData.Instance.gameEngine.IsMobilePlatform)
            {
                return false;
            }

            int current = getter(role);
            int delta = StatAllocationCalculator.ComputeDelta(current, role.leftpoint, step);
            if (delta > 0)
            {
                setter(role, current + delta);
                role.leftpoint -= delta;
                AudioManager.Instance.PlayEffect("音效.加点");
                ui.Refresh();
            }

            return false;
        }

        private static bool ApplyLeftPanelStat(LeftPointPanelUI panel, Func<Role, int> getter, Action<Role, int> setter)
        {
            if (!Plugin.OverrideConfig.EnableBatchStatAllocation.Value || panel == null)
            {
                return true;
            }

            int step = GetEffectiveStep();
            Role role = LeftPanelRoleField != null ? LeftPanelRoleField.GetValue(panel) as Role : null;
            RolePanelUI ui = LeftPanelUiField != null ? LeftPanelUiField.GetValue(panel) as RolePanelUI : null;
            if (role == null)
            {
                return false;
            }

            int current = getter(role);
            int delta = StatAllocationCalculator.ComputeDelta(current, role.leftpoint, step);
            if (delta > 0)
            {
                setter(role, current + delta);
                role.leftpoint -= delta;
                AudioManager.Instance.PlayEffect("音效.加点");
                if (ui != null)
                {
                    ui.Refresh();
                }
            }

            return false;
        }

        [HarmonyPrefix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.AddBili))]
        private static bool RoleAddBiliPrefix(RolePanelUI __instance) => ApplyRolePanelStat(__instance, r => r.bili, (r, v) => r.bili = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.AddWuxing))]
        private static bool RoleAddWuxingPrefix(RolePanelUI __instance) => ApplyRolePanelStat(__instance, r => r.wuxing, (r, v) => r.wuxing = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.AddShenfa))]
        private static bool RoleAddShenfaPrefix(RolePanelUI __instance) => ApplyRolePanelStat(__instance, r => r.shenfa, (r, v) => r.shenfa = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.AddFuyuan))]
        private static bool RoleAddFuyuanPrefix(RolePanelUI __instance) => ApplyRolePanelStat(__instance, r => r.fuyuan, (r, v) => r.fuyuan = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.AddGengu))]
        private static bool RoleAddGenguPrefix(RolePanelUI __instance) => ApplyRolePanelStat(__instance, r => r.gengu, (r, v) => r.gengu = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.AddDingli))]
        private static bool RoleAddDingliPrefix(RolePanelUI __instance) => ApplyRolePanelStat(__instance, r => r.dingli, (r, v) => r.dingli = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.AddBili))]
        private static bool LeftAddBiliPrefix(LeftPointPanelUI __instance) => ApplyLeftPanelStat(__instance, r => r.bili, (r, v) => r.bili = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.AddWuxing))]
        private static bool LeftAddWuxingPrefix(LeftPointPanelUI __instance) => ApplyLeftPanelStat(__instance, r => r.wuxing, (r, v) => r.wuxing = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.AddShenfa))]
        private static bool LeftAddShenfaPrefix(LeftPointPanelUI __instance) => ApplyLeftPanelStat(__instance, r => r.shenfa, (r, v) => r.shenfa = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.AddFuyuan))]
        private static bool LeftAddFuyuanPrefix(LeftPointPanelUI __instance) => ApplyLeftPanelStat(__instance, r => r.fuyuan, (r, v) => r.fuyuan = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.AddGengu))]
        private static bool LeftAddGenguPrefix(LeftPointPanelUI __instance) => ApplyLeftPanelStat(__instance, r => r.gengu, (r, v) => r.gengu = v);

        [HarmonyPrefix] [HarmonyPatch(typeof(LeftPointPanelUI), nameof(LeftPointPanelUI.AddDingli))]
        private static bool LeftAddDingliPrefix(LeftPointPanelUI __instance) => ApplyLeftPanelStat(__instance, r => r.dingli, (r, v) => r.dingli = v);
    }
}
