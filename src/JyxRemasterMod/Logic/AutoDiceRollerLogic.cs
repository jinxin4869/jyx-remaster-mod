using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public enum AutoDiceMatchMode
    {
        All = 0, // AND: every configured target must be met
        Any = 1  // OR: at least one configured target must be met
    }

    public sealed class AutoDiceCandidate
    {
        public int AttemptIndex { get; }
        public int[] Stats { get; }
        public int[] Deltas { get; }
        public int MatchedCount { get; }
        public int ActiveTargetCount { get; }
        public bool ExactMatch { get; }
        public int Score { get; }

        public AutoDiceCandidate(
            int attemptIndex,
            int[] stats,
            int[] deltas,
            int matchedCount,
            int activeTargetCount,
            bool exactMatch,
            int score)
        {
            AttemptIndex = attemptIndex;
            Stats = stats;
            Deltas = deltas;
            MatchedCount = matchedCount;
            ActiveTargetCount = activeTargetCount;
            ExactMatch = exactMatch;
            Score = score;
        }
    }

    public sealed class AutoDiceSimulationResult
    {
        public int TotalAttempts { get; }
        public bool MatchedExact { get; }
        public List<AutoDiceCandidate> TopCandidates { get; }

        public AutoDiceSimulationResult(int totalAttempts, bool matchedExact, List<AutoDiceCandidate> topCandidates)
        {
            TotalAttempts = totalAttempts;
            MatchedExact = matchedExact;
            TopCandidates = topCandidates ?? new List<AutoDiceCandidate>();
        }
    }

    /// <summary>
    /// Exact mirror of vanilla RollRoleUI.MakeRandomCondition() (RollRoleUI.cs:246-259):
    /// Distributes +10 three times and +1 ten times randomly across 10 stats (total +40 bonus pool).
    /// Theoretical range per stat for the current origin quiz is [baseValue, baseValue + 40].
    /// </summary>
    public static class AutoDiceRollerLogic
    {
        public const int StatCount = 10;
        public const int TotalBonusPool = 40;
        public const int BigRollCount = 3;
        public const int BigRollValue = 10;
        public const int SmallRollCount = 10;
        public const int SmallRollValue = 1;
        public const int MaxKeptCandidates = 3;

        public static readonly string[] StatKeys =
        {
            "wuxing", "bili", "shenfa", "fuyuan", "gengu",
            "dingli", "quanzhang", "jianfa", "daofa", "qimen"
        };

        public static readonly string[] StatLabels =
        {
            "悟性", "臂力", "身法", "福缘", "根骨",
            "定力", "拳掌", "剑法", "刀法", "奇门"
        };

        public static bool IsTargetImpossible(int baseValue, int targetValue)
        {
            return targetValue >= 0 && targetValue > baseValue + TotalBonusPool;
        }

        public static bool HasAnyActiveTarget(int[] targets)
        {
            if (targets == null) return false;
            for (int i = 0; i < Math.Min(StatCount, targets.Length); i++)
            {
                if (targets[i] >= 0) return true;
            }
            return false;
        }

        public static int[] RollDeltas(Random rng)
        {
            int[] deltas = new int[StatCount];
            for (int i = 0; i < BigRollCount; i++)
            {
                deltas[rng.Next(0, StatCount)] += BigRollValue;
            }
            for (int j = 0; j < SmallRollCount; j++)
            {
                deltas[rng.Next(0, StatCount)] += SmallRollValue;
            }
            return deltas;
        }

        public static AutoDiceCandidate EvaluateRoll(int attemptIndex, int[] baseStats, int[] deltas, int[] targets, AutoDiceMatchMode mode)
        {
            int[] stats = new int[StatCount];
            int activeTargets = 0;
            int matched = 0;
            int score = 0;

            for (int i = 0; i < StatCount; i++)
            {
                int val = baseStats[i] + deltas[i];
                stats[i] = val;

                int tgt = (targets != null && i < targets.Length) ? targets[i] : -1;
                if (tgt >= 0)
                {
                    activeTargets++;
                    if (val >= tgt)
                    {
                        matched++;
                        score += 1000 + (val - tgt);
                    }
                    else
                    {
                        score -= (tgt - val) * 10;
                    }
                }
            }

            if (activeTargets == 0)
            {
                score = stats[0] + stats[2] + stats[3];
            }

            bool exact = activeTargets > 0
                && (mode == AutoDiceMatchMode.All ? matched == activeTargets : matched > 0);

            return new AutoDiceCandidate(attemptIndex, stats, deltas, matched, activeTargets, exact, score);
        }

        public static AutoDiceSimulationResult Simulate(
            int[] baseStats,
            int[] targets,
            AutoDiceMatchMode mode,
            int maxAttempts,
            Random rng)
        {
            if (baseStats == null || baseStats.Length < StatCount)
            {
                throw new ArgumentException("baseStats must contain 10 elements.");
            }
            if (rng == null)
            {
                rng = new Random();
            }

            int limit = Math.Max(1, Math.Min(50000, maxAttempts));
            List<AutoDiceCandidate> top = new List<AutoDiceCandidate>(MaxKeptCandidates + 1);
            bool exactFound = false;
            int attempts = 0;

            for (int i = 1; i <= limit; i++)
            {
                attempts = i;
                int[] deltas = RollDeltas(rng);
                AutoDiceCandidate cand = EvaluateRoll(i, baseStats, deltas, targets, mode);

                InsertTopCandidate(top, cand);

                if (cand.ExactMatch)
                {
                    exactFound = true;
                    break;
                }
            }

            return new AutoDiceSimulationResult(attempts, exactFound, top);
        }

        private static void InsertTopCandidate(List<AutoDiceCandidate> top, AutoDiceCandidate cand)
        {
            // Avoid keeping identical stat arrays twice
            for (int i = 0; i < top.Count; i++)
            {
                if (AreStatsEqual(top[i].Stats, cand.Stats))
                {
                    return;
                }
            }

            top.Add(cand);
            top.Sort(CompareCandidates);
            if (top.Count > MaxKeptCandidates)
            {
                top.RemoveAt(top.Count - 1);
            }
        }

        private static int CompareCandidates(AutoDiceCandidate a, AutoDiceCandidate b)
        {
            if (a.ExactMatch != b.ExactMatch) return a.ExactMatch ? -1 : 1;
            if (a.MatchedCount != b.MatchedCount) return b.MatchedCount.CompareTo(a.MatchedCount);
            if (a.Score != b.Score) return b.Score.CompareTo(a.Score);
            return a.AttemptIndex.CompareTo(b.AttemptIndex);
        }

        private static bool AreStatsEqual(int[] a, int[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }
    }
}
