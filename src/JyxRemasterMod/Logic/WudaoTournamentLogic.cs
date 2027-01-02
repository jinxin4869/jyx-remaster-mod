using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public sealed class WudaoTierSpec
    {
        public readonly int TierNumber;
        public readonly int VipLevel;
        public readonly int TargetRank;
        public readonly string Title;
        public readonly string FormatSummary;
        public readonly int SilverReward;
        public readonly int YuanbaoReward;

        public WudaoTierSpec(
            int tierNumber,
            int vipLevel,
            int targetRank,
            string title,
            string formatSummary,
            int silverReward,
            int yuanbaoReward)
        {
            TierNumber = tierNumber;
            VipLevel = vipLevel;
            TargetRank = targetRank;
            Title = title;
            FormatSummary = formatSummary;
            SilverReward = silverReward;
            YuanbaoReward = yuanbaoReward;
        }
    }

    /// <summary>
    /// Pure, Unity-independent progression &amp; unlock calculator for the Offline Wudao Tournament:
    /// - 5 promotion tiers (VIP5 -> VIP1), each requiring a 3-battle no-mid-save gauntlet.
    /// - Once cleared, all unlocked VIP shops up to the player's rank are selectable.
    /// - Training items unlock earlier in Crazy mode or permanently after any prior Crazy-mode clear.
    /// </summary>
    public static class WudaoTournamentLogic
    {
        public static readonly WudaoTierSpec[] Tiers =
        {
            new WudaoTierSpec(1, 5, 500, "江湖五百强", "3v3×3连战", 2000, 1),
            new WudaoTierSpec(2, 4, 100, "武林百强", "3v3×3连战", 4000, 2),
            new WudaoTierSpec(3, 3, 50,  "十大高手", "3v3×2 + 5v5决战", 6000, 3),
            new WudaoTierSpec(4, 2, 10,  "五绝争锋", "3v3×2 + 5v5决战", 10000, 4),
            new WudaoTierSpec(5, 1, 1,   "天下第一", "3v3×2 + 5v5决战", 15000, 6)
        };

        /// <summary>
        /// Returns the next promotion tier spec the player should challenge,
        /// or null if the player has already reached Rank 1 (VIP1).
        /// </summary>
        public static WudaoTierSpec GetNextPromotionTier(int currentRank)
        {
            if (currentRank <= 0 || currentRank > 500) return Tiers[0];
            if (currentRank > 100) return Tiers[1];
            if (currentRank > 50) return Tiers[2];
            if (currentRank > 10) return Tiers[3];
            if (currentRank > 1) return Tiers[4];
            return null;
        }

        /// <summary>
        /// Computes the new Rank after clearing a tier, never downgrading an already-better rank.
        /// </summary>
        public static int ComputeImprovedRank(int currentRank, int achievedRank)
        {
            if (achievedRank <= 0)
            {
                return currentRank;
            }
            if (currentRank <= 0)
            {
                return achievedRank;
            }
            return Math.Min(currentRank, achievedRank);
        }

        /// <summary>
        /// Returns all unlocked VIP shop numbers (1 = highest VIP1 .. 5 = VIP5), ordered highest first.
        /// </summary>
        public static int[] GetUnlockedVipLevels(int currentRank)
        {
            if (currentRank <= 0 || currentRank > 500)
            {
                return new int[0];
            }

            List<int> list = new List<int>();
            for (int i = Tiers.Length - 1; i >= 0; i--)
            {
                if (currentRank <= Tiers[i].TargetRank)
                {
                    list.Add(Tiers[i].VipLevel);
                }
            }
            return list.ToArray();
        }

        /// <summary>
        /// Wudao Enlightenment Pill (武学悟道丹):
        /// Unlocks at Round 2+ in Crazy mode (or after any prior Crazy-mode clear), else Round 3+.
        /// </summary>
        public static bool IsWudaoDanUnlocked(
            int round,
            string gameMode,
            bool hasClearedCrazy,
            int crazyMinRound = 2,
            int normalMinRound = 3)
        {
            bool crazyBenefit = string.Equals(gameMode, "crazy", StringComparison.OrdinalIgnoreCase) || hasClearedCrazy;
            int requiredRound = crazyBenefit ? Math.Max(1, crazyMinRound) : Math.Max(1, normalMinRound);
            return round >= requiredRound;
        }

        /// <summary>
        /// Grandmaster Heritage Scroll (大宗师传承录):
        /// Unlocks at Round 4+ in Crazy mode (or after any prior Crazy-mode clear), else Round 6+.
        /// </summary>
        public static bool IsMasterScrollUnlocked(
            int round,
            string gameMode,
            bool hasClearedCrazy,
            int crazyMinRound = 4,
            int normalMinRound = 6)
        {
            bool crazyBenefit = string.Equals(gameMode, "crazy", StringComparison.OrdinalIgnoreCase) || hasClearedCrazy;
            int requiredRound = crazyBenefit ? Math.Max(1, crazyMinRound) : Math.Max(1, normalMinRound);
            return round >= requiredRound;
        }

        /// <summary>
        /// Identifies whether a battle key belongs to a 3-battle Wudao promotion gauntlet (wudao_t1_1 .. wudao_t5_3).
        /// </summary>
        public static bool IsWudaoGauntletBattleKey(string battleKey)
        {
            return !string.IsNullOrEmpty(battleKey)
                && battleKey.StartsWith("wudao_t", StringComparison.Ordinal);
        }

        /// <summary>
        /// Extracts stage index (1, 2, or 3) from a gauntlet battle key like "wudao_t3_2".
        /// Returns 0 if not a valid gauntlet battle key.
        /// </summary>
        public static int GetGauntletStageNumber(string battleKey)
        {
            if (!IsWudaoGauntletBattleKey(battleKey))
            {
                return 0;
            }

            if (battleKey.EndsWith("_1", StringComparison.Ordinal)) return 1;
            if (battleKey.EndsWith("_2", StringComparison.Ordinal)) return 2;
            if (battleKey.EndsWith("_3", StringComparison.Ordinal)) return 3;
            return 0;
        }

        public static int GetRemainingBattlesAfterStage(int stageNumber)
        {
            if (stageNumber <= 0 || stageNumber >= 3)
            {
                return 0;
            }
            return 3 - stageNumber;
        }

        /// <summary>
        /// Computes the maximum characters allowed to deploy on the current gauntlet stage
        /// while guaranteeing at least 1 unused teammate remains for every subsequent battle (preventing soft-locks).
        /// </summary>
        public static int GetMaxAllowedSelectionsForStage(int battleSlotLimit, int eligibleRosterCount, int remainingBattlesAfterThis)
        {
            if (battleSlotLimit <= 0 || eligibleRosterCount <= 0)
            {
                return 0;
            }

            int reserveNeeded = Math.Max(0, remainingBattlesAfterThis);
            int availableForThisStage = eligibleRosterCount - reserveNeeded;
            if (availableForThisStage <= 0)
            {
                return 0;
            }

            return Math.Min(battleSlotLimit, availableForThisStage);
        }

        public static HashSet<string> ParseUsedRoleKeys(string serialized)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(serialized))
            {
                return result;
            }

            string[] parts = serialized.Split('#');
            for (int i = 0; i < parts.Length; i++)
            {
                string key = parts[i].Trim();
                if (!string.IsNullOrEmpty(key))
                {
                    result.Add(key);
                }
            }
            return result;
        }

        public static string SerializeUsedRoleKeys(IEnumerable<string> keys)
        {
            if (keys == null)
            {
                return string.Empty;
            }

            List<string> ordered = new List<string>();
            foreach (string key in keys)
            {
                if (!string.IsNullOrEmpty(key) && !ordered.Contains(key))
                {
                    ordered.Add(key);
                }
            }
            ordered.Sort(StringComparer.Ordinal);
            return string.Join("#", ordered.ToArray());
        }
        /// <summary>
        /// Plan B Canzhang pricing rebalance for Wudao VIP shops:
        /// - 基本内功残章: 4 Yuanbao (was 1)
        /// - VIP1 top tier (was 4, or 圆月天刀/霹雳霸刀): 20 Yuanbao
        /// - VIP2 upper-mid tier (was 3, or 玄阳离火功/玄火刀法): 12 Yuanbao
        /// - VIP3 mid tier (was 1..2): 8 Yuanbao
        /// </summary>
        public static int ComputeRebalancedCanzhangPrice(int originalYuanbaoCost, string itemName)
        {
            if (string.IsNullOrEmpty(itemName))
            {
                return originalYuanbaoCost;
            }
            if (string.Equals(itemName, "基本内功残章", StringComparison.Ordinal))
            {
                return 4;
            }
            if (string.Equals(itemName, "圆月天刀残章", StringComparison.Ordinal)
                || string.Equals(itemName, "霹雳霸刀残章", StringComparison.Ordinal)
                || originalYuanbaoCost >= 4)
            {
                return 20;
            }
            if (string.Equals(itemName, "玄阳离火功残章", StringComparison.Ordinal)
                || string.Equals(itemName, "玄火刀法残章", StringComparison.Ordinal)
                || originalYuanbaoCost == 3)
            {
                return 12;
            }
            return 8;
        }
    }
}
