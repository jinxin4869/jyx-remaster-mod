using System;
using HarmonyLib;
using JyGame;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch]
    internal static class ProgressionPatches
    {
        // [A5] Normalize case typo "DIALog" -> "DIALOG" in storysPY.xml
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), "ExecuteAction")]
        private static void ExecuteActionPrefix(StoryAction action)
        {
            if (Plugin.OverrideConfig.FixCombatPopupAndDialogTypos.Value
                && action != null
                && string.Equals(action.type, "DIALog", StringComparison.Ordinal))
            {
                action.type = "DIALOG";
            }
        }

        // [v0.9.44 Critical Fix] Vanilla MapUI.SelectItem() handles ItemType.Canzhang by silently calling
        // RuntimeData.Instance.addItem(item, -1) and returning — it NEVER invokes OnUseItem() and NEVER
        // raises GlobalData.AddSkillMaxLevel()! Intercept SelectItem directly so clicking any Canzhang
        // actually upgrades the skill max level, plays audio feedback, shows the new cap, and refreshes the bag.
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.SelectItem))]
        private static bool SelectItemCanzhangPrefix(MapUI __instance, ItemInstance item)
        {
            if (!Plugin.OverrideConfig.FixCanzhangInventoryUse.Value
                || __instance == null
                || item == null
                || item.Type != ItemType.Canzhang)
            {
                return true;
            }

            string skillName = !string.IsNullOrEmpty(item.CanzhangSkill)
                ? item.CanzhangSkill
                : (item.Name != null ? item.Name.Replace("残章", string.Empty) : string.Empty);

            int prevMax = !string.IsNullOrEmpty(skillName) ? GlobalData.GetSkillMaxLevel(skillName) : 0;
            RuntimeData.Instance.addItem(item, -1);

            if (!string.IsNullOrEmpty(skillName))
            {
                int newStored = GlobalData.AddSkillMaxLevel(skillName, 1, string.Empty);
                int newEffective = GlobalData.GetSkillMaxLevel(skillName);

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayEffect("音效.升级");
                }

                string msg = string.Format(
                    "已研读【{0}】！《{1}》全存档等级上限永久 +1（Lv.{2} → Lv.{3}）！",
                    item.Name,
                    skillName,
                    prevMax,
                    newEffective);

                RuntimeData.Instance.AddLog(msg);
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogInfo(string.Format(
                        "[Progression] SelectItem applied Canzhang '{0}' -> stored={1}, effective={2} (was {3})",
                        skillName,
                        newStored,
                        newEffective,
                        prevMax));
                }

                if (__instance.itemMenu != null)
                {
                    __instance.itemMenu.Hide();
                }

                __instance.ShowDialog("主角", msg, null);
            }

            return false;
        }

        // Track item count before OnUseItem so we can verify whether a Canzhang scroll was actually consumed
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.OnUseItem))]
        private static void OnUseItemPrefix(ItemInstance item, out int __state)
        {
            __state = -1;
            if (!Plugin.OverrideConfig.FixCanzhangInventoryUse.Value
                || item == null
                || item.Type != ItemType.Canzhang)
            {
                return;
            }

            int count;
            if (RuntimeData.Instance.Items.TryGetValue(item, out count))
            {
                __state = count;
            }
        }

        // [Progression] Actually raise GlobalData skill max level when a Canzhang scroll is consumed from inventory
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.OnUseItem))]
        private static void OnUseItemPostfix(ItemInstance item, int __state)
        {
            if (!Plugin.OverrideConfig.FixCanzhangInventoryUse.Value
                || __state < 0
                || item == null
                || item.Type != ItemType.Canzhang)
            {
                return;
            }

            int afterCount;
            RuntimeData.Instance.Items.TryGetValue(item, out afterCount);
            if (afterCount < __state)
            {
                string skillName = item.CanzhangSkill;
                if (!string.IsNullOrEmpty(skillName))
                {
                    int newMax = GlobalData.AddSkillMaxLevel(skillName, 1, string.Empty);
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format(
                            "[Progression] Applied Canzhang '{0}' from inventory -> stored={1}, effective={2}",
                            skillName,
                            newMax,
                            GlobalData.GetSkillMaxLevel(skillName)));
                    }
                }
            }
        }

        // [Progression] Compute effective skill MaxLevel with configurable Zhoumu bonus interval
        [HarmonyPrefix]
        [HarmonyPatch(typeof(GlobalData), nameof(GlobalData.GetSkillMaxLevel))]
        private static bool GetSkillMaxLevelPrefix(string skillName, ref int __result)
        {
            int divisor = Math.Max(1, Plugin.OverrideConfig.ZhoumuPerMaxLevelBonus.Value);
            if (divisor == 2 && !Plugin.OverrideConfig.PreventZhoumuDoubleCount.Value)
            {
                return true;
            }

            int roundBonus = (divisor == 1)
                ? Math.Max(0, RuntimeData.Instance.Round - 1)
                : (RuntimeData.Instance.Round / divisor);

            int storedBase = GlobalData.SkillMaxLevels.ContainsKey(skillName)
                ? GlobalData.SkillMaxLevels[skillName]
                : 10;

            __result = Math.Min(20, storedBase + roundBonus);
            return false;
        }

        // [Progression-strict] Optional: prevent AddSkillMaxLevel from double-counting Round/2 (default OFF)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(GlobalData), nameof(GlobalData.AddSkillMaxLevel))]
        private static bool AddSkillMaxLevelPrefix(string skillName, int level, string storyKey, ref int __result)
        {
            if (!Plugin.OverrideConfig.PreventZhoumuDoubleCount.Value)
            {
                return true;
            }

            if (!string.IsNullOrEmpty(storyKey) && GlobalData.KeyValues.ContainsKey(storyKey))
            {
                __result = -1;
                return false;
            }

            int currentBase = GlobalData.SkillMaxLevels.ContainsKey(skillName)
                ? GlobalData.SkillMaxLevels[skillName]
                : 10;
            int updatedBase = Math.Min(20, currentBase + level);
            GlobalData.SkillMaxLevels[skillName] = updatedBase;

            if (!string.IsNullOrEmpty(storyKey))
            {
                GlobalData.KeyValues.Add(storyKey, "1");
            }

            GlobalData.Save();
            __result = GlobalData.GetSkillMaxLevel(skillName);
            return false;
        }

        // [Progression] Append effective NG+ cap on story MAXLEVEL dialog when higher than stored value
        [HarmonyPrefix]
        [HarmonyPatch(
            typeof(MapUI),
            nameof(MapUI.ShowDialog),
            new[] { typeof(string), typeof(string), typeof(CommonSettings.VoidCallBack) })]
        private static void ShowDialogMaxLevelPrefix(ref string msg)
        {
            if (!Plugin.OverrideConfig.ShowEffectiveCapInMaxLevelDialog.Value
                || string.IsNullOrEmpty(msg)
                || !msg.StartsWith("解锁技能精通！", StringComparison.Ordinal))
            {
                return;
            }

            const string prefix = "解锁技能精通！";
            const string marker = "的等级上限提升至";
            int markerIdx = msg.IndexOf(marker, StringComparison.Ordinal);
            if (markerIdx <= prefix.Length)
            {
                return;
            }

            string skillName = msg.Substring(prefix.Length, markerIdx - prefix.Length);
            int storedVal;
            if (int.TryParse(msg.Substring(markerIdx + marker.Length), out storedVal))
            {
                int effective = GlobalData.GetSkillMaxLevel(skillName);
                if (effective > storedVal)
                {
                    msg = string.Format("{0}（当前周目有效上限{1}）", msg, effective);
                }
            }
        }

        // [Progression] Display effective MaxLevel (including Zhoumu bonus) on the Achievements > Wuxue panel
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AchievementPanelUI), "RefreshWuxue")]
        private static void RefreshWuxuePostfix(AchievementPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.FixAchievementMaxLevelDisplay.Value || __instance == null || __instance.TabWuxue == null)
            {
                return;
            }

            Transform menuTf = __instance.TabWuxue.transform.FindChild("SelectMenu");
            if (menuTf == null)
            {
                return;
            }

            foreach (Transform child in menuTf.GetComponentsInChildren<Transform>(true))
            {
                Transform nameTf = child.FindChild("NameText");
                Transform levelTf = child.FindChild("LevelText");
                if (nameTf == null || levelTf == null)
                {
                    continue;
                }

                Text nameText = nameTf.GetComponent<Text>();
                Text levelText = levelTf.GetComponent<Text>();
                if (nameText != null && levelText != null && !string.IsNullOrEmpty(nameText.text))
                {
                    int effective = GlobalData.GetSkillMaxLevel(nameText.text);
                    levelText.text = effective.ToString();
                }
            }
        }
    }
}
