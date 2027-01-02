using System;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure-C# calculator for difficulty- and round-scaled Yuanbao rewards (Plan A Balanced):
    /// - Normal battles:
    ///     normal (简单): 0.5% chance, 1 Yuanbao (vanilla parity)
    ///     hard   (进阶): 1.0% chance, 1 Yuanbao (R1-R4) / 2 Yuanbao (R5+)
    ///     crazy  (炼狱): 1.5% + (Round-1)*0.2% (capped at 4.0%), 1 + Round/4 Yuanbao (capped at 4: R1-3=1, R4-7=2, R8-11=3, R12+=4)
    /// - Zhenlongqiju (珍珑棋局):
    ///     vanilla (level / 2 + 1) + difficulty bonus (normal +0 / hard +1 / crazy +2).
    /// </summary>
    public static class YuanbaoDropLogic
    {
        public static double GetNormalBattleDropRate(string gameMode, int round)
        {
            int r = Math.Max(1, round);
            if (string.Equals(gameMode, "crazy", StringComparison.OrdinalIgnoreCase))
            {
                return Math.Min(0.040, 0.015 + (r - 1) * 0.002);
            }
            if (string.Equals(gameMode, "hard", StringComparison.OrdinalIgnoreCase))
            {
                return 0.010;
            }
            return 0.005;
        }

        public static int GetNormalBattleDropAmount(string gameMode, int round)
        {
            int r = Math.Max(1, round);
            if (string.Equals(gameMode, "crazy", StringComparison.OrdinalIgnoreCase))
            {
                return Math.Min(4, 1 + r / 4);
            }
            if (string.Equals(gameMode, "hard", StringComparison.OrdinalIgnoreCase))
            {
                return r >= 5 ? 2 : 1;
            }
            return 1;
        }

        public static int ComputeZhenlongqijuYuanbao(int zhenlongLevel, string gameMode, bool includeDifficultyBonus)
        {
            int baseAmount = Math.Max(0, zhenlongLevel) / 2 + 1;
            if (!includeDifficultyBonus)
            {
                return baseAmount;
            }

            if (string.Equals(gameMode, "crazy", StringComparison.OrdinalIgnoreCase))
            {
                return baseAmount + 2;
            }
            if (string.Equals(gameMode, "hard", StringComparison.OrdinalIgnoreCase))
            {
                return baseAmount + 1;
            }
            return baseAmount;
        }
    }
}
