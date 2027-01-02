using System;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure-C# calculator for the NG+ Level Breakthrough system (v0.9.19):
    /// - R1..R10:  Lv20 (vanilla mastery cap)
    /// - R11..R20: Lv30 (requires Round >= 11 AND at least 1 hidden boss clear)
    /// - R21..R30: Lv35 (requires Round >= 21 AND hidden boss clear)
    /// - R31+:     Lv40 safe ceiling (prevents numeric overflow)
    /// Syncs enemy Role.addRoundSkillLevel() cap with player breakthrough cap for fair challenge.
    /// Grants milestone combat bonuses at Lv25 (+10% damage) and Lv30 (+20% damage total).
    /// </summary>
    public static class LevelBreakthroughLogic
    {
        public const int BaseCap = 20;
        public const int Tier1Round = 11;
        public const int Tier1Cap = 30;
        public const int Tier2Round = 21;
        public const int Tier2Cap = 35;
        public const int Tier3Round = 31;
        public const int MaxSafeCap = 40;

        public const int MilestoneLv25 = 25;
        public const int MilestoneLv30 = 30;

        public static int ComputeMaxSkillCap(int round, bool hasHiddenBossClear, bool breakthroughEnabled)
        {
            if (!breakthroughEnabled || !hasHiddenBossClear)
            {
                return BaseCap;
            }

            int r = Math.Max(1, round);
            if (r >= Tier3Round) return MaxSafeCap;
            if (r >= Tier2Round) return Tier2Cap;
            if (r >= Tier1Round) return Tier1Cap;
            return BaseCap;
        }

        public static int ComputeEffectiveSkillMaxLevel(int storedBase, int round, int divisor, bool hasHiddenBossClear, bool breakthroughEnabled)
        {
            int cap = ComputeMaxSkillCap(round, hasHiddenBossClear, breakthroughEnabled);
            int div = Math.Max(1, divisor);
            int roundBonus = (div == 1) ? Math.Max(0, round - 1) : (Math.Max(0, round) / div);
            int baseLv = storedBase > 0 ? storedBase : 10;
            return Math.Min(cap, baseLv + roundBonus);
        }

        public static float GetMilestoneDamageMultiplier(int skillLevel, int internalSkillLevel)
        {
            int best = Math.Max(skillLevel, internalSkillLevel);
            if (best >= MilestoneLv30) return 1.20f;
            if (best >= MilestoneLv25) return 1.10f;
            return 1.0f;
        }

        public static string GetLv30MasteryTitle(string internalSkillName)
        {
            if (string.IsNullOrEmpty(internalSkillName)) return null;
            switch (internalSkillName)
            {
                case "易筋经": return "黑级浮屠";
                case "九阴神功": return "先天神罡";
                case "九阳神功": return "三阳开泰";
                case "葵花宝典": return "天人化生";
                case "八荒六合唯我独尊功": return "唯我独尊";
                case "龙象般若功": return "九龙九象";
                case "先天功": return "生生不息";
                case "太玄神功": return "白首太玄";
                case "北冥神功": return "穷发之北";
                case "化功大法": return "神.化功大法";
                case "纯阳无极功": return "纯阳太极";
                default: return null;
            }
        }
    }
}
