using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Repairs and upgrades Pilitang TrialRoles NG+ opening rewards:
    /// 1. Fixes vanilla RuntimeData.NextZhoumuClear() forgetting to restore TrialRoles after Clear(),
    ///    which previously wiped TrialRoles before RollRoleUI could even read it!
    /// 2. Makes TrialRoles tier rewards (3, 6, 9, 12, 15, 20+) cumulative instead of vanilla's
    ///    single-tier else-if branch, while accurately counting unique non-empty role keys.
    /// </summary>
    [HarmonyPatch]
    internal static class TrialRolesRewardPatches
    {
        private static readonly FieldInfo RollRoleMakeItemsField = AccessTools.Field(typeof(RollRoleUI), "makeItems");

        // 1. Preserve TrialRoles across NextZhoumuClear() so RollRoleUI can grant the rewards on NG+
        [HarmonyPrefix]
        [HarmonyPatch(typeof(RuntimeData), nameof(RuntimeData.NextZhoumuClear))]
        private static void NextZhoumuClearPrefix(RuntimeData __instance, out string __state)
        {
            __state = (__instance != null && Plugin.OverrideConfig.EnableCumulativeTrialRoleRewards.Value)
                ? __instance.TrialRoles
                : string.Empty;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RuntimeData), nameof(RuntimeData.NextZhoumuClear))]
        private static void NextZhoumuClearPostfix(RuntimeData __instance, string __state)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableCumulativeTrialRoleRewards.Value
                || string.IsNullOrEmpty(__state))
            {
                return;
            }

            __instance.TrialRoles = __state;
            if (Plugin.OverrideConfig.VerboseLogging.Value)
            {
                int count = TrialRolesRewardLogic.CountCompletedTrialRoles(__state);
                Plugin.Log.LogInfo(string.Format("[TrialRoles] Preserved {0} completed Pilitang trial role(s) across NextZhoumuClear.", count));
            }
        }

        // 2. Replace vanilla single-tier else-if rewards with cumulative rewards across all reached tiers
        [HarmonyPostfix]
        [HarmonyPatch(typeof(RollRoleUI), "MakeBeginningCondition")]
        private static void MakeBeginningConditionPostfix(RollRoleUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableCumulativeTrialRoleRewards.Value
                || __instance == null
                || RuntimeData.Instance == null
                || RollRoleMakeItemsField == null)
            {
                return;
            }

            List<Item> makeItems = RollRoleMakeItemsField.GetValue(__instance) as List<Item>;
            if (makeItems == null)
            {
                return;
            }

            string rawTrialRoles = RuntimeData.Instance.TrialRoles;
            string[] vanillaAdded = TrialRolesRewardLogic.GetVanillaSingleTierItems(rawTrialRoles);
            int completedCount = TrialRolesRewardLogic.CountCompletedTrialRoles(rawTrialRoles);
            string[] cumulativeItems = TrialRolesRewardLogic.GetCumulativeRewardItems(completedCount);

            // Subtract only the exact items vanilla's TrialRoles block appended (from the tail of makeItems)
            for (int i = vanillaAdded.Length - 1; i >= 0; i--)
            {
                string nameToRemove = vanillaAdded[i];
                for (int idx = makeItems.Count - 1; idx >= 0; idx--)
                {
                    if (makeItems[idx] != null && string.Equals(makeItems[idx].Name, nameToRemove, StringComparison.Ordinal))
                    {
                        makeItems.RemoveAt(idx);
                        break;
                    }
                }
            }

            // Add all cumulative items across every reached tier (3, 6, 9, 12, 15, 20+)
            for (int i = 0; i < cumulativeItems.Length; i++)
            {
                Item item = Item.GetItem(cumulativeItems[i]);
                if (item != null)
                {
                    makeItems.Add(item);
                }
                else
                {
                    Plugin.Log.LogWarning("[TrialRoles] Failed to resolve item: " + cumulativeItems[i]);
                }
            }

            if (Plugin.OverrideConfig.VerboseLogging.Value && cumulativeItems.Length > 0)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[TrialRoles] Granted {0} cumulative opening reward item(s) for {1} completed trial role(s).",
                    cumulativeItems.Length,
                    completedCount));
            }
        }
    }
}
