using System;

namespace JyxRemasterMod.Logic
{
    public sealed class NpcManualSpec
    {
        public readonly string ItemName;
        public readonly string SkillName;
        public readonly bool IsInternalSkill;
        public readonly int TeachMaxLevel;
        public readonly int RarityLevel;
        public readonly int Price;
        public readonly string PicKey;
        public readonly string Description;
        public readonly string[] RequireSpecs; // "attr:value" pairs

        public NpcManualSpec(
            string itemName,
            string skillName,
            bool isInternalSkill,
            int teachMaxLevel,
            int rarityLevel,
            int price,
            string picKey,
            string description,
            params string[] requireSpecs)
        {
            ItemName = itemName;
            SkillName = skillName;
            IsInternalSkill = isInternalSkill;
            TeachMaxLevel = teachMaxLevel;
            RarityLevel = rarityLevel;
            Price = price;
            PicKey = picKey;
            Description = description;
            RequireSpecs = requireSpecs ?? new string[0];
        }
    }

    public sealed class NpcCanzhangShopSpec
    {
        public readonly string SkillName;
        public readonly int VipLevel;
        public readonly int YuanbaoCost;

        public NpcCanzhangShopSpec(string skillName, int vipLevel, int yuanbaoCost)
        {
            SkillName = skillName;
            VipLevel = vipLevel;
            YuanbaoCost = yuanbaoCost;
        }

        public string CanzhangItemName
        {
            get { return SkillName + "残章"; }
        }
    }

    /// <summary>
    /// Pure, Unity-independent catalog of the 17 restored NPC skills (18 manuals incl. symmetric
    /// Good/Evil Hanbing True Manuals, plus 17 Wudao VIP Canzhang shop listings) and unlock helpers.
    /// </summary>
    public static class NpcSkillCatalog
    {
        public const int ZhouBotongSecondFightMinLevel = 20;

        public static readonly NpcManualSpec[] Manuals =
        {
            // Symmetric Good/Evil 寒冰 Manuals + True Manuals (真本)
            new NpcManualSpec(
                "寒冰真气秘籍", "寒冰真气", true, 10, 5, 12000, "物品.宝典",
                "嵩山派掌门左冷禅独门阴寒内功秘籍，可与嵩山剑法、寒冰神掌共鸣触发奥义。",
                "gengu:70", "dingli:70", "wuxing:65"),
            new NpcManualSpec(
                "寒冰真气真本", "寒冰真气", true, 13, 7, 20000, "物品.宝典",
                "左冷禅亲传【寒冰真气】至高真本（邪线五岳并派特赐），可直修至13级并大幅强化寒冰奥义。",
                "gengu:85", "dingli:85", "wuxing:75"),
            new NpcManualSpec(
                "寒冰神掌秘籍", "寒冰神掌", false, 10, 5, 12000, "物品.拳谱",
                "左冷禅以寒冰真气催动的凛冽掌法秘籍，配合寒冰真气可施展奥义【寒冰玄煞】。",
                "quanzhang:70", "bili:65", "gengu:65"),
            new NpcManualSpec(
                "寒冰神掌真本", "寒冰神掌", false, 13, 7, 20000, "物品.拳谱",
                "嵩山派镇派寒冰掌法【真本】（正线破嵩山战利品），掌劲极寒，可直修至13级。",
                "quanzhang:85", "bili:80", "gengu:75"),

            // Core Group A + South Shaolin / Rulai Shenzhang completion
            new NpcManualSpec(
                "小洪拳秘籍", "小洪拳", false, 10, 3, 4000, "物品.拳谱",
                "福建南少林入门绝技秘籍，与大洪拳同修至高深境界乃发动【如来神掌.万佛朝宗】之基石。",
                "quanzhang:40", "bili:40"),
            new NpcManualSpec(
                "大洪拳秘籍", "大洪拳", false, 10, 4, 8000, "物品.拳谱",
                "南少林刚猛拳法秘籍，与小洪拳合参可唤醒佛门至高奥义【如来神掌.万佛朝宗】。",
                "quanzhang:60", "bili:60", "gengu:55"),
            new NpcManualSpec(
                "空明拳秘籍", "空明拳", false, 10, 6, 15000, "物品.拳谱",
                "老顽童周伯通所创天下至柔拳法，以空明化刚劲，配合【左右互搏】可发动奥义【空明神拳】。",
                "quanzhang:75", "wuxing:70", "fuyuan:70"),
            new NpcManualSpec(
                "七伤拳秘籍", "七伤拳", false, 10, 7, 18000, "物品.拳谱",
                "崆峒派镇派绝学，一拳七劲，金毛狮王谢逊皈依佛门前亲手相托的珍本。",
                "quanzhang:85", "bili:85", "gengu:80"),
            new NpcManualSpec(
                "玄冥神掌秘籍", "玄冥神掌", false, 10, 7, 20000, "物品.拳谱",
                "玄冥二老赖以威震天下的极寒毒掌秘籍，掌力阴毒刺骨，连张三丰亦忌惮三分。",
                "quanzhang:90", "gengu:85", "dingli:75"),
            new NpcManualSpec(
                "控鹤功秘籍", "控鹤功", true, 10, 5, 14000, "物品.宝典",
                "摩天居士谢烟客独门心法，攻伐凌厉且极易触发暴击，乃难得一见的进攻型内功。",
                "gengu:70", "bili:70", "fuyuan:65"),
            new NpcManualSpec(
                "无妄神功秘籍", "无妄神功", true, 10, 5, 12000, "物品.宝典",
                "依易经无妄卦象所创奇门内功，攻守兼备、心境澄明，长安城郊奇人所赠。",
                "gengu:65", "dingli:70", "wuxing:70"),

            // Extended Dead-Aoyi & Iconic Sect Manuals
            new NpcManualSpec(
                "夺命连环三仙剑秘籍", "夺命连环三仙剑", false, 10, 5, 14000, "物品.剑谱",
                "华山剑宗压箱底绝技，一连三剑快逾闪电，可触发【华山剑宗】与【华山一剑】奥义。",
                "jianfa:75", "shenfa:75", "wuxing:65"),
            new NpcManualSpec(
                "日月神鞭秘籍", "日月神鞭", false, 10, 6, 16000, "物品.奇门谱",
                "少林三渡镇守金刚伏魔圈所修奇门神鞭，配合易筋经与金刚伏魔圈天赋可触发阵法奥义。",
                "qimen:80", "dingli:75", "gengu:70"),
            new NpcManualSpec(
                "青莲掌法秘籍", "青莲掌法", false, 10, 5, 12000, "物品.拳谱",
                "诗仙李白遗韵所化飘逸掌法，与罗汉伏魔功同修可触发【绝学.罗汉伏魔拳】奥义。",
                "quanzhang:70", "wuxing:75", "fuyuan:70"),
            new NpcManualSpec(
                "天竺佛指秘籍", "天竺佛指", false, 10, 5, 14000, "物品.拳谱",
                "少林七十二绝技之一，指力刚猛炽烈，与燃木刀法、如来千手法共鸣可发动【达摩焚天】。",
                "quanzhang:75", "gengu:70", "dingli:70"),
            new NpcManualSpec(
                "须弥山掌秘籍", "须弥山掌", false, 10, 5, 12000, "物品.拳谱",
                "须弥芥子、一叶一菩提，搭配光明圣火阵可触发【明教.大光明圣火】奥义。",
                "qimen:65", "gengu:65", "wuxing:65"),
            new NpcManualSpec(
                "日月神掌秘籍", "日月神掌", false, 10, 6, 16000, "物品.拳谱",
                "日月神教教主一脉相传的霸道掌法，黑木崖决战后所得密藏秘籍。",
                "quanzhang:80", "bili:75", "gengu:70"),
            new NpcManualSpec(
                "日月心经秘籍", "日月心经", true, 10, 5, 14000, "物品.宝典",
                "日月神教代代相传的镇教心法，攻防均衡、灵动凌厉。",
                "gengu:70", "wuxing:70", "dingli:65"),
            new NpcManualSpec(
                "天山剑法秘籍", "天山剑法", false, 10, 7, 18000, "物品.剑谱",
                "逍遥与天山一脉秘传的绝顶剑学，剑势如雪岭飞虹，玄妙莫测。",
                "jianfa:90", "shenfa:85", "wuxing:80")
        };

        // Wudao VIP Shop Canzhang listings for raising caps from Lv10/11 -> Lv20
        // (Note: 如来神掌残章 already exists in vanilla 武道大会.VIP1)
        public static readonly NpcCanzhangShopSpec[] VipCanzhangs =
        {
            // VIP1 (4 Yuanbao - Hard 10 top-tier)
            new NpcCanzhangShopSpec("七伤拳", 1, 4),
            new NpcCanzhangShopSpec("玄冥神掌", 1, 4),
            new NpcCanzhangShopSpec("天山剑法", 1, 4),

            // VIP2 (3 Yuanbao - Hard 7-8 elite & Aoyi enablers)
            new NpcCanzhangShopSpec("空明拳", 2, 3),
            new NpcCanzhangShopSpec("寒冰真气", 2, 3),
            new NpcCanzhangShopSpec("寒冰神掌", 2, 3),
            new NpcCanzhangShopSpec("控鹤功", 2, 3),
            new NpcCanzhangShopSpec("夺命连环三仙剑", 2, 3),
            new NpcCanzhangShopSpec("日月神鞭", 2, 3),
            new NpcCanzhangShopSpec("天竺佛指", 2, 3),
            new NpcCanzhangShopSpec("日月神掌", 2, 3),
            new NpcCanzhangShopSpec("日月心经", 2, 3),

            // VIP3 (2 Yuanbao - Hard 3-7 foundation & Aoyi enablers)
            new NpcCanzhangShopSpec("无妄神功", 3, 2),
            new NpcCanzhangShopSpec("青莲掌法", 3, 2),
            new NpcCanzhangShopSpec("须弥山掌", 3, 2),
            new NpcCanzhangShopSpec("小洪拳", 3, 2),
            new NpcCanzhangShopSpec("大洪拳", 3, 2)
        };

        /// <summary>
        /// Produces the single shared GlobalData key ensuring a restored skill receives
        /// its story MAXLEVEL unlock strictly ONCE across all routes and playthroughs.
        /// </summary>
        public static string GetOnceEverStoryUnlockKey(string skillName)
        {
            return "jyx_mod_story_unlock_" + (skillName ?? string.Empty).Trim();
        }

        public static bool CanChallengeSeriousZhouBotong(bool beatFirstSpar, int protagonistLevel)
        {
            return beatFirstSpar && protagonistLevel >= ZhouBotongSecondFightMinLevel;
        }
    }
}
