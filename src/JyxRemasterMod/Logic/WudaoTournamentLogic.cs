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
    }
}
