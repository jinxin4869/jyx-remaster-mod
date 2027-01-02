using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace JyxRemasterMod.Logic
{
    public sealed class LegacyBonusPackage
    {
        public int AchievementCount { get; }
        public int ReachedAchievementTier { get; }
        public int CurrentRound { get; }
        public int HistoricalMaxRound { get; }
        public bool IsCatchUpActive { get; }
        public float CatchUpExpMultiplier { get; }
        public int Silver { get; }
        public int FreeStatPoints { get; }
        public string[] Items { get; }

        public LegacyBonusPackage(
            int achievementCount,
            int reachedAchievementTier,
            int currentRound,
            int historicalMaxRound,
            bool isCatchUpActive,
            float catchUpExpMultiplier,
            int silver,
            int freeStatPoints,
            string[] items)
        {
            AchievementCount = achievementCount;
            ReachedAchievementTier = reachedAchievementTier;
            CurrentRound = currentRound;
            HistoricalMaxRound = historicalMaxRound;
            IsCatchUpActive = isCatchUpActive;
            CatchUpExpMultiplier = catchUpExpMultiplier;
            Silver = silver;
            FreeStatPoints = freeStatPoints;
            Items = items ?? new string[0];
        }

        public bool HasAnyReward
        {
            get { return Silver > 0 || FreeStatPoints > 0 || Items.Length > 0 || CatchUpExpMultiplier > 1.01f; }
        }
    }

    /// <summary>
    /// Pure-C# calculator for the 3-layer Achievement Legacy &amp; Round Catch-Up Opening Bonus:
    /// 1. Achievement Legacy Tiers (10 / 25 / 45 / 65 / 80 achievements, cumulative, granted every round start).
    /// 2. Historical Max-Round Catch-Up (active only while currentRound &lt; historicalMaxRound &amp;&amp; historicalMaxRound &gt;= 2):
    ///    grants 1.25x..2.0x EXP boost even from Round 1 + 1 bonus 武学悟道丹, and automatically stops once currentRound reaches historicalMaxRound.
    /// 3. Round Milestone Supply Pack (Round 2..3 / 4..6 / 7..9 / 10+ opening supplies).
    /// </summary>
    public static class AchievementLegacyBonusLogic
    {
        public const string HeirloomItemName = "百战侠名佩";
        public const int HeirloomMinRound = 3;
        public const float HeirloomExpMultiplier = 1.5f;
        public const int CompanionJoinBonusStatPoints = 10;

        public static bool IsHeirloomEffectActive(int currentRound)
        {
            return currentRound >= HeirloomMinRound;
        }

        public static int ComputeCompanionCatchUpTargetLevel(int heroLevel, int companionLevel)
        {
            int target = Math.Max(1, heroLevel - 2);
            return target > companionLevel ? target : companionLevel;
        }

        public static float ComputeCatchUpExpMultiplier(int currentRound, int historicalMaxRound, int achievementCount)
        {
            int cur = Math.Max(1, currentRound);
            int maxR = Math.Max(1, historicalMaxRound);
            if (maxR < 2 || cur >= maxR)
            {
                return 1.0f;
            }

            if (achievementCount >= 65) return 2.0f;
            if (achievementCount >= 45) return 1.75f;
            if (achievementCount >= 10) return 1.5f;
            return 1.25f;
        }

        public static LegacyBonusPackage EvaluateOpeningBonus(int achievementCount, int currentRound, int historicalMaxRound)
        {
            int nicks = Math.Max(0, achievementCount);
            int curRound = Math.Max(1, currentRound);
            int maxRound = Math.Max(curRound, historicalMaxRound);

            int silver = 0;
            int statPoints = 0;
            int reachedTier = 0;
            List<string> items = new List<string>();

            // Layer 1: Cumulative Achievement Legacy Tiers (Plan A)
            if (nicks >= 10)
            {
                reachedTier = 10;
                silver += 3000;
                statPoints += 5;
                AddRepeat(items, "大还丹", 3);
            }
            if (nicks >= 25)
            {
                reachedTier = 25;
                statPoints += 5;
                items.Add("王母蟠桃");
                items.Add("道家仙丹");
                AddRepeat(items, "洗练书", 3);
            }
            if (nicks >= 45)
            {
                reachedTier = 45;
                silver += 5000;
                statPoints += 10;
                AddRepeat(items, "生生造化丹", 2);
                AddRepeat(items, "天王保命丹", 2);
            }
            if (nicks >= 65)
            {
                reachedTier = 65;
                statPoints += 10;
                items.Add("乌蚕衣");
                AddRepeat(items, "洗练书", 5);
                items.Add("武学悟道丹");
            }
            if (nicks >= 80)
            {
                reachedTier = 80;
                statPoints += 15;
                items.Add("神行百变秘籍");
                items.Add("大宗师传承录");
            }
            if (nicks >= 100)
            {
                reachedTier = 100;
                statPoints += 15;
                items.Add(HeirloomItemName);
                AddRepeat(items, "大宗师传承录", 2);
                AddRepeat(items, "武学悟道丹", 3);
                AddRepeat(items, "洗练书", 5);
            }

            // Layer 2: Veteran Catch-Up below historical max_round (stops once currentRound >= historicalMaxRound)
            bool catchUp = maxRound >= 2 && curRound < maxRound;
            float catchUpExp = ComputeCatchUpExpMultiplier(curRound, maxRound, nicks);
            if (catchUp)
            {
                items.Add("武学悟道丹");
            }

            // Layer 3: Round Milestone Opening Supplies (Round 2+)
            if (curRound >= 10)
            {
                silver += 15000;
                AddRepeat(items, "洗练书", 8);
                AddRepeat(items, "武学悟道丹", 2);
                items.Add("大宗师传承录");
                AddRepeat(items, "元宝", 2);
            }
            else if (curRound >= 7)
            {
                silver += 10000;
                AddRepeat(items, "洗练书", 6);
                items.Add("武学悟道丹");
                items.Add("元宝");
            }
            else if (curRound >= 4)
            {
                silver += 6000;
                AddRepeat(items, "洗练书", 4);
                items.Add("王母蟠桃");
                items.Add("道家仙丹");
            }
            else if (curRound >= 2)
            {
                silver += 3000;
                AddRepeat(items, "洗练书", 2);
                AddRepeat(items, "大还丹", 2);
            }

            return new LegacyBonusPackage(
                nicks,
                reachedTier,
                curRound,
                maxRound,
                catchUp,
                catchUpExp,
                silver,
                statPoints,
                items.ToArray());
        }

        public static string BuildLogSummary(LegacyBonusPackage pkg)
        {
            if (pkg == null || !pkg.HasAnyReward)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendFormat("【成就传承奖励】第{0}周目开局", pkg.CurrentRound);
            if (pkg.ReachedAchievementTier > 0)
            {
                sb.AppendFormat("（已达成{0}项成就・{1}档）", pkg.AchievementCount, pkg.ReachedAchievementTier);
            }
            if (pkg.IsCatchUpActive)
            {
                sb.AppendFormat(
                    CultureInfo.InvariantCulture,
                    "［追赶加速中：历史最高{0}周目，经验保底×{1:0.##}］",
                    pkg.HistoricalMaxRound,
                    pkg.CatchUpExpMultiplier);
            }

            sb.Append("：获赠");
            bool anyPart = false;
            if (pkg.Silver > 0)
            {
                sb.AppendFormat(" 银两+{0}", pkg.Silver);
                anyPart = true;
            }
            if (pkg.FreeStatPoints > 0)
            {
                if (anyPart) sb.Append("、");
                sb.AppendFormat("自由属性点+{0}", pkg.FreeStatPoints);
                anyPart = true;
            }
            if (pkg.Items.Length > 0)
            {
                if (anyPart) sb.Append("、");
                sb.AppendFormat("传承物资×{0}件", pkg.Items.Length);
            }
            sb.Append("。");
            return sb.ToString();
        }

        private static void AddRepeat(List<string> list, string name, int count)
        {
            for (int i = 0; i < count; i++)
            {
                list.Add(name);
            }
        }
    }
}
