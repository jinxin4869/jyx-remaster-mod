using System;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure-C# rules for v0.9.17 internal skill accessibility:
    /// - Grants 八荒六合唯我独尊功秘籍 (manual ONLY, zero MaxLevel unlock) via a repeatable once-per-round event.
    /// - Unlocks hard 8..10 InternalSkill Canzhang drops in 珍珑棋局 starting from Round 11+,
    ///   while strictly excluding hidden-boss-exclusive internal arts (墨阳神功 / 墨阴神功 / 黑炎心法).
    /// </summary>
    public static class InternalSkillExpansionLogic
    {
        public const string BahuangSkillName = "八荒六合唯我独尊功";
        public const string BahuangManualItemName = "八荒六合唯我独尊功秘籍";
        public const string BahuangManualStoryKey = "mod_bahuang_manual_event";
        public const string BahuangManualBattleKey = "mod_bahuang_manual_battle";
        public const int ZhenlongInternalMinRound = 11;

        public static bool IsEligibleZhenlongHighInternalSkill(string skillName, float hard)
        {
            if (string.IsNullOrEmpty(skillName))
            {
                return false;
            }

            if (hard < 8.0f || hard > 10.0f)
            {
                return false;
            }

            if (string.Equals(skillName, "墨阳神功", StringComparison.Ordinal)
                || string.Equals(skillName, "墨阴神功", StringComparison.Ordinal)
                || string.Equals(skillName, "黑炎心法", StringComparison.Ordinal))
            {
                return false;
            }

            return true;
        }
    }
}
