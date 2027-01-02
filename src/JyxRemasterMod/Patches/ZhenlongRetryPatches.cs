using System;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.48 Zhenlongqiju (擂鼓山) Retry-Same-Floor Button directly on BattleResultPanel:
    /// - Shows a World A button "重打本层（保留残章）" right next to "确定" after winning a Zhenlongqiju battle.
    /// - Clicking it re-enters the exact same floor immediately without calling GlobalData.ZhenlongqijuLevel++
    ///   (bonusLogic.Run() has already saved Canzhang max-level boosts into GlobalData).
    /// - Clicking "确定" continues normal progression to the next floor.
    /// </summary>
    [HarmonyPatch]
    internal static class ZhenlongRetryPatches
    {
        private const string RetryButtonName = "JyxMod_ZhenlongRetryBtn";
        private const string OneTimeRollbackKey = "mod_zl_rollback_once_v0949";

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GlobalData), nameof(GlobalData.Load))]
        private static void OneTimeRollbackFloorPostfix()
        {
            if (GlobalData.GetParam(OneTimeRollbackKey) > 0)
            {
                return;
            }

            GlobalData.SetParam(OneTimeRollbackKey, 1);
            int cur = GlobalData.ZhenlongqijuLevel;
            if (cur > 0)
            {
                GlobalData.ZhenlongqijuLevel = cur - 1;
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogInfo(string.Format(
                        "[Zhenlong] One-time floor rollback applied: {0} -> {1}",
                        cur,
                        cur - 1));
                }
            }
            GlobalData.Save();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleField), nameof(BattleField.ShowBattleResult))]
        private static void ShowRetryButtonOnZhenlongWinPostfix(BattleField __instance, bool win)
        {
            if (__instance == null || __instance.battleResultObj == null)
            {
                return;
            }

            Transform existing = __instance.battleResultObj.transform.FindChild(RetryButtonName);
            bool isZhenlongWin = win
                && RuntimeData.Instance != null
                && RuntimeData.Instance.gameEngine != null
                && RuntimeData.Instance.gameEngine.battleType == BattleType.Zhenlongqiju;

            if (!isZhenlongWin)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            if (existing != null)
            {
                existing.gameObject.SetActive(true);
                return;
            }

            // Find the existing "确定" button inside battleResultObj so we align cleanly to its left
            Button confirmBtn = null;
            Button[] buttons = __instance.battleResultObj.GetComponentsInChildren<Button>(true);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].name != RetryButtonName)
                {
                    confirmBtn = buttons[i];
                    break;
                }
            }

            Font uiFont = null;
            Text[] texts = __instance.battleResultObj.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && texts[i].font != null)
                {
                    uiFont = texts[i].font;
                    break;
                }
            }
            if (uiFont == null) uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject go = new GameObject(RetryButtonName);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(__instance.battleResultObj.transform, false);

            if (confirmBtn != null)
            {
                RectTransform crt = confirmBtn.GetComponent<RectTransform>();
                rt.anchorMin = crt.anchorMin;
                rt.anchorMax = crt.anchorMax;
                rt.pivot = crt.pivot;
                rt.sizeDelta = new Vector2(228f, crt.sizeDelta.y > 10f ? crt.sizeDelta.y : 64f);
                rt.anchoredPosition = new Vector2(crt.anchoredPosition.x - (crt.sizeDelta.x * 0.5f + rt.sizeDelta.x * 0.5f + 24f), crt.anchoredPosition.y);
            }
            else
            {
                rt.anchorMin = new Vector2(1f, 0f);
                rt.anchorMax = new Vector2(1f, 0f);
                rt.pivot = new Vector2(1f, 0f);
                rt.sizeDelta = new Vector2(228f, 64f);
                rt.anchoredPosition = new Vector2(-280f, 36f);
            }

            Image outerImg = go.AddComponent<Image>();
            outerImg.sprite = ModTheme.GetSolidSprite();
            outerImg.color = ModTheme.BronzeOuter;

            GameObject innerGo = new GameObject("Inner");
            RectTransform innerRt = innerGo.AddComponent<RectTransform>();
            innerRt.SetParent(rt, false);
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(2f, 2f);
            innerRt.offsetMax = new Vector2(-2f, -2f);
            Image innerImg = innerGo.AddComponent<Image>();
            innerImg.sprite = ModTheme.GetSolidSprite();
            innerImg.color = ModTheme.CeladonAction;

            GameObject lblGo = new GameObject("Text");
            RectTransform lblRt = lblGo.AddComponent<RectTransform>();
            lblRt.SetParent(innerRt, false);
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(8f, 4f);
            lblRt.offsetMax = new Vector2(-8f, -4f);
            Text lbl = lblGo.AddComponent<Text>();
            lbl.font = uiFont;
            lbl.fontSize = 20;
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = ModTheme.IvoryText;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.text = "重打本层（保留残章）";

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = outerImg;
            btn.onClick.AddListener(delegate
            {
                if (RuntimeData.Instance != null && RuntimeData.Instance.gameEngine != null)
                {
                    RuntimeData.Instance.gameEngine.SwitchGameScene("zhenlongqiju", string.Empty);
                }
            });
        }
    }
}
