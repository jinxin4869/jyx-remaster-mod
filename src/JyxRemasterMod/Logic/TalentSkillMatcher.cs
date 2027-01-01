using System;

namespace JyxRemasterMod.Logic
{
    public struct TalentDamageBonusRule
    {
        public readonly string TalentName;
        public readonly double MinMultiplier;
        public readonly double MaxMultiplier;
        public readonly float CastDisplayChance;
        public readonly string[] CastLines;

        public TalentDamageBonusRule(
            string talentName,
            double minMultiplier,
            double maxMultiplier,
            float castDisplayChance,
            string[] castLines)
        {
            TalentName = talentName;
            MinMultiplier = minMultiplier;
            MaxMultiplier = maxMultiplier;
            CastDisplayChance = castDisplayChance;
            CastLines = castLines;
        }
    }

    /// <summary>
    /// Repairs verified skill-name mismatches in vanilla AttackLogic.GetAttackResult talent bonuses:
    /// - 易经伐髓 checked "如来千叶手" instead of actual skill "如来千手法"
    /// - 射雕英雄 / 玲珑璇玑 checked "九阴真经" instead of actual skills "九阴神功.*" / "九阴白骨爪"
    /// </summary>
    public static class TalentSkillMatcher
    {
        private static readonly TalentDamageBonusRule ShaolinRulaiRule = new TalentDamageBonusRule(
            "易经伐髓",
            1.2,
            2.0,
            0.5f,
            new[]
            {
                "无色无相，无嗔无狂。",
                "一花一世界，一叶一菩提。",
                "扫地扫地扫心地，心地不扫空扫地。"
            });

        private static readonly TalentDamageBonusRule ShediaoJiuyinRule = new TalentDamageBonusRule(
            "射雕英雄",
            1.2,
            1.5,
            0.5f,
            new[]
            {
                "蓉儿，看我的!",
                "侠之大者，为国为民",
                "呵！！"
            });

        private static readonly TalentDamageBonusRule LinglongJiuyinRule = new TalentDamageBonusRule(
            "玲珑璇玑",
            1.2,
            1.5,
            0.35f,
            new[]
            {
                "靖哥哥，看我的!"
            });

        public static bool IsJiuyinSkill(string skillName)
        {
            if (string.IsNullOrEmpty(skillName))
            {
                return false;
            }

            // Exclude "九阴真经" itself so we never double-apply if a custom XML adds a skill containing that exact string.
            if (skillName.IndexOf("九阴真经", StringComparison.Ordinal) >= 0)
            {
                return false;
            }

            return skillName.IndexOf("九阴神功", StringComparison.Ordinal) >= 0
                || skillName.IndexOf("九阴白骨爪", StringComparison.Ordinal) >= 0;
        }

        public static bool IsShaolinRulaiQianshou(string skillName)
        {
            if (string.IsNullOrEmpty(skillName))
            {
                return false;
            }

            return skillName.IndexOf("如来千手法", StringComparison.Ordinal) >= 0
                && skillName.IndexOf("如来千叶手", StringComparison.Ordinal) < 0;
        }

        public static TalentDamageBonusRule[] GetMissingBonusRules(Func<string, bool> hasTalent, string skillName)
        {
            if (hasTalent == null || string.IsNullOrEmpty(skillName))
            {
                return new TalentDamageBonusRule[0];
            }

            int count = 0;
            bool m1 = hasTalent("易经伐髓") && IsShaolinRulaiQianshou(skillName);
            bool m2 = hasTalent("射雕英雄") && IsJiuyinSkill(skillName);
            bool m3 = hasTalent("玲珑璇玑") && IsJiuyinSkill(skillName);

            if (m1) count++;
            if (m2) count++;
            if (m3) count++;
            if (count == 0)
            {
                return new TalentDamageBonusRule[0];
            }

            TalentDamageBonusRule[] results = new TalentDamageBonusRule[count];
            int idx = 0;
            if (m1) results[idx++] = ShaolinRulaiRule;
            if (m2) results[idx++] = ShediaoJiuyinRule;
            if (m3) results[idx++] = LinglongJiuyinRule;
            return results;
        }
    }
}
