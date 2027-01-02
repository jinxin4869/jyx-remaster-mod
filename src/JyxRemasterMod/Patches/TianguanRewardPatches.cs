using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Guarantees a Tianguan token ("天关.xxx之证 / 越女剑") upon clearing all 5 stages of 天关【江湖异人】,
    /// while leaving every vanilla stage probability drop and world battle drop 100% untouched.
    /// </summary>
    [HarmonyPatch]
    internal static class TianguanRewardPatches
    {
        private static readonly FieldInfo SceneSelectBonusesField = AccessTools.Field(typeof(SceneSelectUI), "bonuses");

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SceneSelectUI), nameof(SceneSelectUI.towerGetBonusStory))]
        private static void TowerGetBonusStoryPostfix(SceneSelectUI __instance, ref Story __result)
        {
            if (__result == null
                || RuntimeData.Instance == null
                || RuntimeData.Instance.gameEngine == null)
            {
                return;
            }

            GameEngine gm = RuntimeData.Instance.gameEngine;
            if (gm.currentTower == null
                || gm.currentTower.Maps == null
                || gm.currentTower.Maps.Count == 0
                || gm.CurrentTowerIndex != gm.currentTower.Maps.Count - 1)
            {
                return;
            }

            // 1. Repair vanilla v1.0.0.4 missing <nick> tags on 4 Tianguan towers
            if (Plugin.OverrideConfig.FixTianguanMissingAchievements.Value)
            {
                string clearNick = TianguanRewardLogic.GetClearAchievementNick(gm.currentTower.Key);
                if (!string.IsNullOrEmpty(clearNick)
                    && (GlobalData.Nicks == null || !GlobalData.Nicks.Contains(clearNick)))
                {
                    GlobalData.addNick(clearNick);

                    StoryAction nickLine = new StoryAction();
                    nickLine.type = "DIALOG";
                    nickLine.value = "主角#解锁天关成就：【" + clearNick + "】！";
                    __result.Actions.Add(nickLine);

                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo("[Tianguan] Unlocked repaired Tianguan achievement: " + clearNick);
                    }
                }
            }

            // 2. Guaranteed unowned Tianguan token upon clearing all 5 stages of 江湖异人
            if (!Plugin.OverrideConfig.EnableTianguanGuaranteedToken.Value
                || !string.Equals(gm.currentTower.Key, TianguanRewardLogic.JianghuYirenTowerKey, StringComparison.Ordinal))
            {
                return;
            }

            List<string> runBonuses = SceneSelectBonusesField != null
                ? SceneSelectBonusesField.GetValue(__instance) as List<string>
                : null;

            int fallbackIdx = RuntimeData.Instance.Round + (RuntimeData.Instance.Date.Day % 5);
            string[] guaranteedTokens = TianguanRewardLogic.PickGuaranteedTokens(
                tokenName => HasTokenAnywhere(tokenName, runBonuses),
                Plugin.OverrideConfig.TianguanGrantAllUnownedTokens.Value,
                fallbackIdx);

            if (guaranteedTokens == null || guaranteedTokens.Length == 0)
            {
                return;
            }

            List<string> awardedNames = new List<string>(guaranteedTokens.Length);
            for (int i = 0; i < guaranteedTokens.Length; i++)
            {
                string tokenName = guaranteedTokens[i];
                ItemInstance generated = ItemInstance.Generate(tokenName);
                if (generated == null)
                {
                    Plugin.Log.LogWarning("[Tianguan] Failed to generate guaranteed token item: " + tokenName);
                    continue;
                }
                RuntimeData.Instance.addItem(generated, 1);
                awardedNames.Add("【" + tokenName + "】");
            }

            if (awardedNames.Count == 0)
            {
                return;
            }

            StoryAction northUglyLine = new StoryAction();
            northUglyLine.type = "DIALOG";
            northUglyLine.value = "北丑#好样的！既已贯通【江湖异人】全五关，老夫便按规矩保底再赠你一枚未持有的天关凭证！";
            __result.Actions.Add(northUglyLine);

            StoryAction heroLine = new StoryAction();
            heroLine.type = "DIALOG";
            heroLine.value = "主角#获得【江湖异人】通关保底奖励：" + string.Join("、", awardedNames.ToArray()) + "！";
            __result.Actions.Add(heroLine);

            if (Plugin.OverrideConfig.VerboseLogging.Value)
            {
                Plugin.Log.LogInfo("[Tianguan] Granted guaranteed clear token(s): " + string.Join(", ", guaranteedTokens));
            }
        }

        private static bool HasTokenAnywhere(string tokenName, List<string> runBonuses)
        {
            if (string.IsNullOrEmpty(tokenName))
            {
                return false;
            }

            if (runBonuses != null && runBonuses.Contains(tokenName))
            {
                return true;
            }

            if (RuntimeData.Instance != null)
            {
                if (RuntimeData.Instance.Items != null)
                {
                    foreach (KeyValuePair<ItemInstance, int> kv in RuntimeData.Instance.Items)
                    {
                        if (kv.Key != null && kv.Value > 0 && string.Equals(kv.Key.Name, tokenName, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }

                if (RuntimeData.Instance.Xiangzi != null)
                {
                    foreach (KeyValuePair<ItemInstance, int> kv in RuntimeData.Instance.Xiangzi)
                    {
                        if (kv.Key != null && kv.Value > 0 && string.Equals(kv.Key.Name, tokenName, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }
    }
}
