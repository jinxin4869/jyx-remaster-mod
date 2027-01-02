using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Grants cumulative Achievement Legacy rewards + Veteran Catch-Up bonuses + Round Milestone supplies
    /// inside RollRoleUI.MakeBeginningCondition() whenever starting a fresh Round 1 or NG+ round.
    /// </summary>
    [HarmonyPatch]
    internal static class AchievementLegacyBonusPatches
    {
        private static readonly FieldInfo MakeRoleField = AccessTools.Field(typeof(RollRoleUI), "makeRole");
        private static readonly FieldInfo MakeMoneyField = AccessTools.Field(typeof(RollRoleUI), "makeMoney");
        private static readonly FieldInfo MakeItemsField = AccessTools.Field(typeof(RollRoleUI), "makeItems");

        private static LegacyBonusPackage _pendingLogPackage;

        internal static int GetHistoricalMaxRound()
        {
            int stored = GlobalData.GetParam(GlobalData.MAX_ROUND_KEY);
            int cur = RuntimeData.Instance != null ? RuntimeData.Instance.Round : 1;
            return Math.Max(cur, Math.Max(1, stored));
        }

        internal static int GetAchievementCount()
        {
            return GlobalData.Nicks != null ? GlobalData.Nicks.Count : 0;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RollRoleUI), "MakeBeginningCondition")]
        private static void ApplyAchievementLegacyBonusPostfix(RollRoleUI __instance)
        {
            _pendingLogPackage = null;
            if (!Plugin.OverrideConfig.EnableAchievementLegacyBonus.Value
                || __instance == null
                || RuntimeData.Instance == null)
            {
                return;
            }

            int currentRound = Math.Max(1, RuntimeData.Instance.Round);
            int historicalMax = GetHistoricalMaxRound();
            int achievements = GetAchievementCount();

            LegacyBonusPackage pkg = AchievementLegacyBonusLogic.EvaluateOpeningBonus(
                achievements,
                currentRound,
                historicalMax);

            if (!pkg.HasAnyReward)
            {
                return;
            }

            _pendingLogPackage = pkg;

            // 1. Silver
            if (pkg.Silver > 0 && MakeMoneyField != null)
            {
                int curMoney = (int)MakeMoneyField.GetValue(__instance);
                MakeMoneyField.SetValue(__instance, curMoney + pkg.Silver);
            }

            // 2. Free stat points on Hero
            if (pkg.FreeStatPoints > 0 && MakeRoleField != null)
            {
                Role role = MakeRoleField.GetValue(__instance) as Role;
                if (role != null)
                {
                    role.leftpoint += pkg.FreeStatPoints;
                }
            }

            // 3. Items (safely skip any null item if an expansion feature is toggled off)
            if (pkg.Items.Length > 0 && MakeItemsField != null)
            {
                List<Item> makeItems = MakeItemsField.GetValue(__instance) as List<Item>;
                if (makeItems != null)
                {
                    for (int i = 0; i < pkg.Items.Length; i++)
                    {
                        Item it = Item.GetItem(pkg.Items[i]);
                        if (it != null)
                        {
                            makeItems.Add(it);
                        }
                    }
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RollRoleUI), "JumpSelectCallback")]
        private static void LogAchievementLegacyBonusOnStartPostfix()
        {
            if (_pendingLogPackage == null || RuntimeData.Instance == null)
            {
                return;
            }

            string summary = AchievementLegacyBonusLogic.BuildLogSummary(_pendingLogPackage);
            _pendingLogPackage = null;
            if (!string.IsNullOrEmpty(summary))
            {
                RuntimeData.Instance.AddLog(summary);
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogInfo("[LegacyBonus] " + summary);
                }
            }
        }
    }
}
