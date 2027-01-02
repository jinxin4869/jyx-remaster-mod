using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.55 Zhenlongqiju (擂鼓山) Retry-Same-Floor Button directly on BattleResultPanel:
    /// - Claims ONLY Canzhang (残章) immediately into GlobalData on win.
    /// - Defers equipment, items, money, EXP, and Yuanbao until the player clicks "确定".
    /// - Clicking "重打本层（保留残章）" discards pending non-Canzhang rewards and re-enters the same floor.
    /// - Updates Wu Yazi intro/ask dialogue to explain the retry button cleanly.
    /// </summary>
    [HarmonyPatch]
    internal static class ZhenlongRetryPatches
    {
        private const string RetryButtonName = "JyxMod_ZhenlongRetryBtn";
        private static readonly FieldInfo BattleFieldBattleField = AccessTools.Field(typeof(BattleField), "_battle");

        private static BonusLogic _pendingZhenlongBonus;
        private static Battle _pendingZhenlongBattle;

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void PatchZhenlongDialogueXmlPostfix(string url, ref string __result)
        {
            if (string.IsNullOrEmpty(__result)
                || !string.Equals(url, "storys", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(__result);
                bool changed = false;

                XmlNode introStory = doc.SelectSingleNode("//story[@name='珍珑棋局_intro']");
                if (introStory != null)
                {
                    XmlNode suggestNode = introStory.SelectSingleNode("action[@type='SUGGEST']");
                    if (suggestNode != null && suggestNode.Attributes != null && suggestNode.Attributes["value"] != null)
                    {
                        suggestNode.Attributes["value"].Value =
                            "解锁珍珑棋局，你可以挑战BOSS关卡。通关记录全存档、全周目共享；胜利后可点选【重打本层（保留残章）】，直接保留已得残章并重刷当前层。";
                        changed = true;

                        XmlElement tipDialog = doc.CreateElement("action");
                        tipDialog.SetAttribute("type", "DIALOG");
                        tipDialog.SetAttribute("value",
                            "无崖子#对了，若你战胜某一层却对所得战利品意犹未尽，结算时可直接点选[[red:重打本层（保留残章）]]——已得残章照常保留，棋局层数也不会推进，省去你反复重开之苦！");
                        introStory.InsertBefore(tipDialog, suggestNode);
                    }
                }

                XmlNode askStory = doc.SelectSingleNode("//story[@name='珍珑棋局_ask']");
                if (askStory != null)
                {
                    XmlNode levelNode = askStory.SelectSingleNode("action[@type='DIALOG']");
                    if (levelNode != null && levelNode.Attributes != null && levelNode.Attributes["value"] != null)
                    {
                        levelNode.Attributes["value"].Value =
                            "无崖子#你当前挑战到第$ZHENLONG_LEVEL$关。胜利后点【确定】推进下一层，点【重打本层（保留残章）】可保留残章重刷本层。";
                        changed = true;
                    }
                }

                if (changed)
                {
                    __result = doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[Zhenlong] Failed to patch dialogue XML: " + ex.Message);
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BonusLogic), nameof(BonusLogic.Run))]
        private static bool DeferZhenlongBonusRunPrefix(BonusLogic __instance)
        {
            if (__instance == null
                || RuntimeData.Instance == null
                || RuntimeData.Instance.gameEngine == null
                || RuntimeData.Instance.gameEngine.battleType != BattleType.Zhenlongqiju)
            {
                return true;
            }

            // Defer equipment, items, money, EXP, and Yuanbao until "确定" is clicked.
            // Claim ONLY Canzhang immediately into GlobalData (shared across saves & rounds).
            _pendingZhenlongBonus = __instance;
            _pendingZhenlongBattle = null;

            bool claimedAnyCanzhang = false;
            if (__instance.Items != null)
            {
                for (int i = 0; i < __instance.Items.Count; i++)
                {
                    ItemInstance item = __instance.Items[i];
                    if (item != null && item.Type == ItemType.Canzhang)
                    {
                        string canzhangSkill = item.CanzhangSkill;
                        if (!string.IsNullOrEmpty(canzhangSkill))
                        {
                            GlobalData.AddSkillMaxLevel(canzhangSkill, 1, string.Empty);
                            claimedAnyCanzhang = true;
                        }
                    }
                }
            }

            if (claimedAnyCanzhang)
            {
                GlobalData.Save();
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayEffect("音效.升级");
                }
            }

            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(BattleField), nameof(BattleField.OnBattleResultConfirm))]
        private static void CommitPendingZhenlongBonusPrefix(BattleField __instance)
        {
            BonusLogic bonus = _pendingZhenlongBonus;
            Battle battle = _pendingZhenlongBattle;
            if (battle == null && __instance != null && BattleFieldBattleField != null)
            {
                battle = BattleFieldBattleField.GetValue(__instance) as Battle;
            }

            _pendingZhenlongBonus = null;
            _pendingZhenlongBattle = null;

            if (bonus == null)
            {
                return;
            }

            if (battle != null && battle.Roles != null)
            {
                int kills = 0;
                for (int i = 0; i < battle.Roles.Count; i++)
                {
                    BattleRole br = battle.Roles[i];
                    if (br == null) continue;
                    if (br.Team == 1)
                    {
                        if (br.role != null)
                        {
                            br.role.AddExp(bonus.Exp);
                        }
                    }
                    else
                    {
                        kills++;
                    }
                }
                if (kills > 0)
                {
                    GlobalData.ParamAdd("total_kill", kills);
                }
            }

            if (bonus.Items != null && RuntimeData.Instance != null)
            {
                for (int i = 0; i < bonus.Items.Count; i++)
                {
                    ItemInstance item = bonus.Items[i];
                    if (item != null && item.Type != ItemType.Canzhang)
                    {
                        RuntimeData.Instance.addItem(item);
                    }
                }
            }

            if (RuntimeData.Instance != null)
            {
                RuntimeData.Instance.Money += bonus.Money;
                RuntimeData.Instance.Yuanbao += bonus.Yuanbao;
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleField), nameof(BattleField.ShowBattleResult))]
        private static void ShowRetryButtonOnZhenlongWinPostfix(BattleField __instance, bool win)
        {
            if (__instance == null || __instance.battleResultObj == null)
            {
                return;
            }

            if (win && _pendingZhenlongBonus != null && BattleFieldBattleField != null)
            {
                _pendingZhenlongBattle = BattleFieldBattleField.GetValue(__instance) as Battle;
            }
            else if (!win)
            {
                _pendingZhenlongBonus = null;
                _pendingZhenlongBattle = null;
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

            // Find the existing "确定" button inside battleResultObj so we can clone its exact frame & style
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

            if (confirmBtn != null)
            {
                CreateStyledCloneButton(__instance.battleResultObj.transform, confirmBtn);
                return;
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
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.sizeDelta = new Vector2(260f, 68f);
            rt.anchoredPosition = new Vector2(-320f, 36f);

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
            lbl.fontSize = 22;
            lbl.fontStyle = FontStyle.Bold;
            lbl.color = ModTheme.IvoryText;
            lbl.alignment = TextAnchor.MiddleCenter;
            lbl.text = "重打本层（保留残章）";

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = outerImg;
            btn.onClick.AddListener(OnRetryClicked);
        }

        private static void CreateStyledCloneButton(Transform parent, Button confirmBtn)
        {
            GameObject clone = UnityEngine.Object.Instantiate(confirmBtn.gameObject) as GameObject;
            if (clone == null) return;

            clone.name = RetryButtonName;
            clone.SetActive(true);

            RectTransform crt = confirmBtn.GetComponent<RectTransform>();
            RectTransform rt = clone.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.SetSiblingIndex(confirmBtn.transform.GetSiblingIndex());
            rt.anchorMin = crt.anchorMin;
            rt.anchorMax = crt.anchorMax;
            rt.pivot = crt.pivot;
            rt.localRotation = crt.localRotation;
            rt.localScale = crt.localScale;
            rt.sizeDelta = crt.sizeDelta;

            const float gap = 24f;
            float confirmLeft = crt.anchoredPosition.x - (crt.sizeDelta.x * crt.pivot.x);
            float myX = confirmLeft - gap - (rt.sizeDelta.x * (1f - rt.pivot.x));
            rt.anchoredPosition = new Vector2(myX, crt.anchoredPosition.y);

            // Slightly darken/desaturate the lacquer plate so Retry is distinguishable as secondary
            // while keeping the exact same ornate gold frame and corner flourishes as "确定".
            Color secondaryTint = new Color(0.66f, 0.66f, 0.62f, 1f);
            Button btn = clone.GetComponent<Button>();
            if (btn != null)
            {
                if (btn.transition == Selectable.Transition.ColorTint)
                {
                    ColorBlock cb = btn.colors;
                    cb.normalColor = secondaryTint;
                    cb.highlightedColor = new Color(0.80f, 0.80f, 0.74f, 1f);
                    cb.pressedColor = new Color(0.50f, 0.50f, 0.46f, 1f);
                    btn.colors = cb;
                }
                if (btn.targetGraphic != null)
                {
                    btn.targetGraphic.color = secondaryTint;
                }
                btn.onClick = new Button.ButtonClickedEvent();
                btn.onClick.AddListener(OnRetryClicked);
            }
            else
            {
                Image img = clone.GetComponent<Image>();
                if (img != null) img.color = secondaryTint;
            }

            Text[] lbls = clone.GetComponentsInChildren<Text>(true);
            Text lbl = (lbls != null && lbls.Length > 0) ? lbls[0] : null;
            if (lbl != null)
            {
                lbl.text = "重打本层（保留残章）";
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.resizeTextForBestFit = true;
                lbl.resizeTextMinSize = 14;
                lbl.resizeTextMaxSize = 26;
                lbl.fontSize = 24;
                lbl.horizontalOverflow = HorizontalWrapMode.Wrap;
                lbl.verticalOverflow = VerticalWrapMode.Overflow;

                RectTransform lrt = lbl.GetComponent<RectTransform>();
                if (lrt != null && lrt.anchorMin.x <= 0.01f && lrt.anchorMax.x >= 0.99f)
                {
                    lrt.offsetMin = new Vector2(20f, lrt.offsetMin.y);
                    lrt.offsetMax = new Vector2(-20f, lrt.offsetMax.y);
                }
            }
        }

        private static void OnRetryClicked()
        {
            // Discard pending equipment, items, money, EXP, and Yuanbao (Canzhang were already saved).
            _pendingZhenlongBonus = null;
            _pendingZhenlongBattle = null;

            if (RuntimeData.Instance != null && RuntimeData.Instance.gameEngine != null)
            {
                RuntimeData.Instance.gameEngine.SwitchGameScene("zhenlongqiju", string.Empty);
            }
        }
    }
}
