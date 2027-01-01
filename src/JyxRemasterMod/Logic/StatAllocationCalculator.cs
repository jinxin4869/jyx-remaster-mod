using System;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure calculation for batch character attribute allocation (+1 / +5 / +10)
    /// respecting remaining points and the standard 200-point manual allocation ceiling.
    /// </summary>
    public static class StatAllocationCalculator
    {
        public const int DefaultManualStatCap = 200;

        public static int NormalizeStep(int step)
        {
            if (step >= 10)
            {
                return 10;
            }
            if (step >= 5)
            {
                return 5;
            }
            return 1;
        }

        public static int ComputeDelta(int currentStat, int leftPoints, int requestedStep, int maxStat = DefaultManualStatCap)
        {
            if (leftPoints <= 0 || requestedStep <= 0 || currentStat >= maxStat)
            {
                return 0;
            }

            int headroom = maxStat - currentStat;
            int cappedByPoints = Math.Min(requestedStep, leftPoints);
            return Math.Min(cappedByPoints, headroom);
        }
    }
}
