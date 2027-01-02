using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public enum RefiningFocus
    {
        Normal = 0,
        Growth = 1,
        Martial = 2,
        Combat = 3
    }

    /// <summary>
    /// Pure-C# logic for v0.9.57 Refining (洗练) overhaul:
    /// - Plan 1: Treats C#-generated pool triggers (attribute, powerup_aoyi/skill/internalskill/uniqueskill)
    ///   as dynamic-pool triggers so different sub-types (e.g. 剑法 + 臂力) can coexist.
    /// - Plan 2: Adds Normal (1 Yuanbao) + 3 Directed Focus modes (3 Yuanbao, 3x category weight)
    ///   so players can craft dedicated Growth gear vs. Combat gear intentionally.
    /// - Plan 3: Caps any single trigger.Name at MaxSameTriggerNamePerItem (2) slots per item.
    /// </summary>
    public static class RefiningLogic
    {
        public const int NormalCost = 1;
        public const int FocusedCost = 3;
        public const int FocusWeightMultiplier = 3;
        public const int MaxSameTriggerNamePerItem = 2;

        public static int GetFocusCost(RefiningFocus focus)
        {
            return focus == RefiningFocus.Normal ? NormalCost : FocusedCost;
        }

        public static string GetFocusLabel(RefiningFocus focus)
        {
            switch (focus)
            {
                case RefiningFocus.Growth:
                    return "定向・属性/育成（3元宝・权重×3）";
                case RefiningFocus.Martial:
                    return "定向・奥义/武学（3元宝・权重×3）";
                case RefiningFocus.Combat:
                    return "定向・战斗词条（3元宝・权重×3）";
                default:
                    return "普通洗练（1元宝・全词条随机）";
            }
        }

        public static bool IsDynamicPoolTrigger(string triggerName)
        {
            if (string.IsNullOrEmpty(triggerName)) return false;
            return triggerName == "attribute"
                || triggerName == "powerup_aoyi"
                || triggerName == "powerup_skill"
                || triggerName == "powerup_internalskill"
                || triggerName == "powerup_uniqueskill";
        }

        public static int GetWeightMultiplier(string triggerName, RefiningFocus focus)
        {
            if (focus == RefiningFocus.Normal || string.IsNullOrEmpty(triggerName))
            {
                return 1;
            }

            if (focus == RefiningFocus.Growth)
            {
                if (triggerName == "attribute" || triggerName == "talent")
                {
                    return FocusWeightMultiplier;
                }
                return 1;
            }

            if (focus == RefiningFocus.Martial)
            {
                if (triggerName == "powerup_aoyi"
                    || triggerName == "powerup_skill"
                    || triggerName == "powerup_internalskill"
                    || triggerName == "powerup_uniqueskill"
                    || triggerName == "powerup_quanzhang"
                    || triggerName == "powerup_jianfa"
                    || triggerName == "powerup_daofa"
                    || triggerName == "powerup_qimen")
                {
                    return FocusWeightMultiplier;
                }
                return 1;
            }

            if (focus == RefiningFocus.Combat)
            {
                if (triggerName == "attack"
                    || triggerName == "defence"
                    || triggerName == "critical"
                    || triggerName == "criticalp"
                    || triggerName == "mingzhong"
                    || triggerName == "xi"
                    || triggerName == "sp"
                    || triggerName == "anti_debuff")
                {
                    return FocusWeightMultiplier;
                }
                return 1;
            }

            return 1;
        }

        public static int AdjustLv7Weight(int minLevel, int maxLevel, string triggerName, int originalWeight)
        {
            if (minLevel == 7 && maxLevel == 7 && triggerName == "powerup_aoyi")
            {
                return 40;
            }
            if (minLevel == 6 && maxLevel == 7
                && (triggerName == "powerup_quanzhang"
                    || triggerName == "powerup_jianfa"
                    || triggerName == "powerup_daofa"
                    || triggerName == "powerup_qimen"))
            {
                return 12;
            }
            return originalWeight;
        }

        public static bool CanAddTrigger(
            string candidateName,
            string candidateArg0,
            bool isDynamicOrHasPool,
            IList<string> existingNames,
            IList<string> existingArg0s,
            int maxSameName = MaxSameTriggerNamePerItem)
        {
            if (string.IsNullOrEmpty(candidateName)) return false;
            if (existingNames == null || existingNames.Count == 0) return true;

            int sameNameCount = 0;
            for (int i = 0; i < existingNames.Count; i++)
            {
                if (existingNames[i] != candidateName) continue;
                sameNameCount++;

                if (!isDynamicOrHasPool)
                {
                    return false;
                }

                string exArg0 = (existingArg0s != null && i < existingArg0s.Count) ? existingArg0s[i] : string.Empty;
                if (!string.IsNullOrEmpty(candidateArg0) && string.Equals(candidateArg0, exArg0, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            return sameNameCount < Math.Max(1, maxSameName);
        }
    }
}
