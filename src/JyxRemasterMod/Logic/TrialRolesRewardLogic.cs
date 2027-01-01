using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public sealed class TrialRoleTierSpec
    {
        public int MinCount { get; }
        public string[] ItemNames { get; }

        public TrialRoleTierSpec(int minCount, string[] itemNames)
        {
            MinCount = minCount;
            ItemNames = itemNames ?? new string[0];
        }
    }

    /// <summary>
    /// Pure-C# logic for cumulative Pilitang TrialRoles NG+ opening rewards:
    /// - Counts unique non-empty role keys in TrialRoles (fixing vanilla's leading '#' off-by-1 bug).
    /// - Computes cumulative rewards across all reached tiers (3, 6, 9, 12, 15, 20+).
    /// - Computes vanilla's single-tier items so the Harmony postfix can replace them cleanly without
    ///   touching unrelated Round 2-4+ random gift items.
    /// </summary>
    public static class TrialRolesRewardLogic
    {
        public static readonly TrialRoleTierSpec[] Tiers =
        {
            new TrialRoleTierSpec(3, new[] { "王母蟠桃", "道家仙丹" }),
            new TrialRoleTierSpec(6, new[] { "灵心慧质", "妙手仁心" }),
            new TrialRoleTierSpec(9, new[] { "素心神剑心得", "太极心得手抄本", "乾坤大挪移心法" }),
            new TrialRoleTierSpec(12, new[] { "沾衣十八跌", "易筋经", "厚黑学" }),
            new TrialRoleTierSpec(15, new[] { "武穆遗书", "笑傲江湖曲" }),
            new TrialRoleTierSpec(20, new[] { "真葵花宝典" })
        };

        /// <summary>
        /// Counts distinct non-empty role keys stored in a '#'-separated TrialRoles string.
        /// </summary>
        public static int CountCompletedTrialRoles(string rawTrialRoles)
        {
            if (string.IsNullOrEmpty(rawTrialRoles))
            {
                return 0;
            }

            HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
            string[] parts = rawTrialRoles.Split('#');
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (!string.IsNullOrEmpty(trimmed))
                {
                    unique.Add(trimmed);
                }
            }
            return unique.Count;
        }

        /// <summary>
        /// Returns ALL reward items accumulated across every tier where completedCount >= tier.MinCount.
        /// </summary>
        public static string[] GetCumulativeRewardItems(int completedCount)
        {
            List<string> result = new List<string>();
            for (int i = 0; i < Tiers.Length; i++)
            {
                if (completedCount >= Tiers[i].MinCount)
                {
                    for (int j = 0; j < Tiers[i].ItemNames.Length; j++)
                    {
                        result.Add(Tiers[i].ItemNames[j]);
                    }
                }
            }
            return result.ToArray();
        }

        /// <summary>
        /// Mirrors vanilla RollRoleUI.MakeBeginningCondition's raw Split('#').Length else-if tier
        /// so the patch can subtract only what vanilla actually added before adding cumulative items.
        /// </summary>
        public static string[] GetVanillaSingleTierItems(string rawTrialRoles)
        {
            if (string.IsNullOrEmpty(rawTrialRoles))
            {
                return new string[0];
            }

            int rawLen = rawTrialRoles.Split('#').Length;
            if (rawLen >= 3 && rawLen < 6) return Tiers[0].ItemNames;
            if (rawLen >= 6 && rawLen < 9) return Tiers[1].ItemNames;
            if (rawLen >= 9 && rawLen < 12) return Tiers[2].ItemNames;
            if (rawLen >= 12 && rawLen < 15) return Tiers[3].ItemNames;
            if (rawLen >= 15 && rawLen < 20) return Tiers[4].ItemNames;
            if (rawLen >= 20) return Tiers[5].ItemNames;
            return new string[0];
        }
    }
}
