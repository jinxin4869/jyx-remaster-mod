using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public enum BossSkillGroup
    {
        Mojia = 0,
        Heiyan = 1
    }

    public enum BossGenderRule
    {
        Any = 0,
        MaleOrNeutral = 1,
        FemaleOrNeutral = 2
    }

    public sealed class HiddenBossSkillSpec
    {
        public BossSkillGroup Group { get; }
        public string SkillName { get; }
        public string ManualItemName { get; }
        public string CanzhangItemName => SkillName + "残章";
        public bool IsInternalSkill { get; }
        public int TeachMaxLevel { get; }
        public int RarityLevel { get; }
        public string PicKey { get; }
        public string Description { get; }
        public string[] RequireSpecs { get; }
        public BossGenderRule GenderRule { get; }

        public HiddenBossSkillSpec(
            BossSkillGroup group,
            string skillName,
            string manualItemName,
            bool isInternalSkill,
            int teachMaxLevel,
            int rarityLevel,
            string picKey,
            string description,
            string[] requireSpecs,
            BossGenderRule genderRule)
        {
            Group = group;
            SkillName = skillName;
            ManualItemName = manualItemName;
            IsInternalSkill = isInternalSkill;
            TeachMaxLevel = teachMaxLevel;
            RarityLevel = rarityLevel;
            PicKey = picKey;
            Description = description;
            RequireSpecs = requireSpecs ?? new string[0];
            GenderRule = genderRule;
        }
    }

    /// <summary>
    /// Pure-C# rules and catalog for the 7 hidden-boss exclusive Mojia / Heiyan super arts:
    /// - Mojia group (5 skills): 武道大会 Rank 1 hidden boss 魔君残影 (1 reward choice per Round, never sold in VIP shops).
    /// - Heiyan group (2 skills): 黑木崖密洞 (Round 2+) hidden boss 黑炎神秘使者 (1 reward choice per Round, never sold in VIP shops).
    /// - Gender rule for 墨阴神功 / 墨阳神功: Male -> 墨阳, Female -> 墨阴, Neutral (talent 阉人) -> Both.
    /// </summary>
    public static class HiddenBossSkillLogic
    {
        public const string MojiaClaimKey = "jyx_mod_mojia_claimed";
        public const string HeiyanClaimKey = "jyx_mod_heiyan_claimed";
        public const string EunuchTalentName = "阉人";

        public const int DefaultMojunShadowBaseHp = 35000;
        public const int DefaultHeiyanBossBaseHp = 20000;
        public const int MinBossBaseHp = 5000;
        public const int MaxBossBaseHp = 200000;

        public static readonly HiddenBossSkillSpec[] AllSpecs =
        {
            // Mojia group (5)
            new HiddenBossSkillSpec(
                BossSkillGroup.Mojia,
                "墨拳",
                "墨拳秘本",
                false,
                12,
                6,
                "物品.拳谱",
                "传自战国墨家的绝世拳谱，蕴含哀歌、斗魂、追魂三境。（隐藏强敌限定，非卖品）",
                new[] { "quanzhang:140", "wuxing:115" },
                BossGenderRule.Any),

            new HiddenBossSkillSpec(
                BossSkillGroup.Mojia,
                "墨剑",
                "墨剑秘本",
                false,
                12,
                6,
                "物品.剑谱",
                "传自战国墨家的绝世剑谱，剑意暗藏破甲与琴胆剑心。（隐藏强敌限定，非卖品）",
                new[] { "jianfa:140", "wuxing:115" },
                BossGenderRule.Any),

            new HiddenBossSkillSpec(
                BossSkillGroup.Mojia,
                "缚星锁",
                "缚星锁秘本",
                false,
                12,
                6,
                "物品.奇门谱",
                "传自战国墨家的奇门锁星秘卷，攻敌必施定身，十级再增奇门兵器。（隐藏强敌限定，非卖品）",
                new[] { "qimen:140", "wuxing:115" },
                BossGenderRule.Any),

            new HiddenBossSkillSpec(
                BossSkillGroup.Mojia,
                "墨阴神功",
                "墨阴神功秘本",
                true,
                12,
                7,
                "物品.宝典",
                "传自战国墨家的至阴心法，仅限女性或【阉人】修习。十级可使墨阳神功攻防+40%，十二级集气+0.2。（隐藏强敌限定）",
                new[] { "gengu:120", "dingli:120", "wuxing:110" },
                BossGenderRule.FemaleOrNeutral),

            new HiddenBossSkillSpec(
                BossSkillGroup.Mojia,
                "墨阳神功",
                "墨阳神功秘本",
                true,
                12,
                7,
                "物品.宝典",
                "传自战国墨家的至阳心法，仅限男性或【阉人】修习。十级可使墨阴神功攻防+40%，十二级集气+0.2。（隐藏强敌限定）",
                new[] { "gengu:120", "fuyuan:120", "wuxing:110" },
                BossGenderRule.MaleOrNeutral),

            // Heiyan group (2)
            new HiddenBossSkillSpec(
                BossSkillGroup.Heiyan,
                "烈焰黑剑",
                "烈焰黑剑秘本",
                false,
                12,
                6,
                "物品.剑谱",
                "神秘的黑暗剑道绝学，附带中毒、缓速、内伤及绝技【幽垠】。（隐藏强敌限定，非卖品）",
                new[] { "jianfa:140", "wuxing:120" },
                BossGenderRule.Any),

            new HiddenBossSkillSpec(
                BossSkillGroup.Heiyan,
                "黑炎心法",
                "黑炎心法秘本",
                true,
                12,
                7,
                "物品.宝典",
                "神秘的黑暗内功心法，十级装备可获得天赋【魔神降临】。（隐藏强敌限定，非卖品）",
                new[] { "gengu:120", "dingli:110", "wuxing:120" },
                BossGenderRule.Any)
        };

        public static HiddenBossSkillSpec[] GetSpecsByGroup(BossSkillGroup group)
        {
            List<HiddenBossSkillSpec> list = new List<HiddenBossSkillSpec>();
            for (int i = 0; i < AllSpecs.Length; i++)
            {
                if (AllSpecs[i].Group == group)
                {
                    list.Add(AllSpecs[i]);
                }
            }
            return list.ToArray();
        }

        public static HiddenBossSkillSpec FindByManualName(string itemName)
        {
            if (string.IsNullOrEmpty(itemName))
            {
                return null;
            }
            for (int i = 0; i < AllSpecs.Length; i++)
            {
                if (string.Equals(AllSpecs[i].ManualItemName, itemName, StringComparison.Ordinal))
                {
                    return AllSpecs[i];
                }
            }
            return null;
        }

        public static bool CanRoleEquipManual(string itemName, bool isFemale, bool isEunuch)
        {
            HiddenBossSkillSpec spec = FindByManualName(itemName);
            if (spec == null)
            {
                return true;
            }

            switch (spec.GenderRule)
            {
                case BossGenderRule.MaleOrNeutral:
                    return !isFemale || isEunuch;
                case BossGenderRule.FemaleOrNeutral:
                    return isFemale || isEunuch;
                default:
                    return true;
            }
        }

        public static string GetGenderRequirementText(string itemName)
        {
            HiddenBossSkillSpec spec = FindByManualName(itemName);
            if (spec == null)
            {
                return string.Empty;
            }

            switch (spec.GenderRule)
            {
                case BossGenderRule.MaleOrNeutral:
                    return "男性或具有天赋【" + EunuchTalentName + "】";
                case BossGenderRule.FemaleOrNeutral:
                    return "女性或具有天赋【" + EunuchTalentName + "】";
                default:
                    return string.Empty;
            }
        }

        public static string GetRewardClaimKey(BossSkillGroup group)
        {
            return group == BossSkillGroup.Mojia ? MojiaClaimKey : HeiyanClaimKey;
        }

        public static int ClampBossHp(int configuredHp, int fallbackHp)
        {
            if (configuredHp <= 0)
            {
                return fallbackHp;
            }
            if (configuredHp < MinBossBaseHp)
            {
                return MinBossBaseHp;
            }
            if (configuredHp > MaxBossBaseHp)
            {
                return MaxBossBaseHp;
            }
            return configuredHp;
        }
    }
}
