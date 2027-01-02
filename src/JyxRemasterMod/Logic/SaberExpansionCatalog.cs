using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public sealed class SaberTriggerSpec
    {
        public string Name { get; }
        public string Argvs { get; }
        public int Level { get; }

        public SaberTriggerSpec(string name, string argvs, int level = 0)
        {
            Name = name;
            Argvs = argvs;
            Level = level;
        }
    }

    public sealed class SaberUniqueSpec
    {
        public string Name { get; }
        public string Info { get; }
        public string PowerAdd { get; }
        public int RequireLevel { get; }
        public int Hard { get; }
        public int CoverType { get; }
        public int CastSize { get; }
        public int CoverSize { get; }
        public int CostBall { get; }
        public int Cd { get; }
        public string Animation { get; }
        public string Audio { get; }
        public string Icon { get; }
        public string Buff { get; }

        public SaberUniqueSpec(
            string name,
            string info,
            string powerAdd,
            int requireLevel,
            int hard,
            int coverType,
            int castSize,
            int coverSize,
            int costBall,
            int cd,
            string animation,
            string audio,
            string icon,
            string buff)
        {
            Name = name;
            Info = info;
            PowerAdd = powerAdd;
            RequireLevel = requireLevel;
            Hard = hard;
            CoverType = coverType;
            CastSize = castSize;
            CoverSize = coverSize;
            CostBall = costBall;
            Cd = cd;
            Animation = animation;
            Audio = audio;
            Icon = icon;
            Buff = buff;
        }
    }

    public sealed class SaberSkillSpec
    {
        public string Name { get; }
        public string Info { get; }
        public int Hard { get; }
        public string BasePower { get; }
        public string Step { get; }
        public string Suit { get; }
        public int Tiaohe { get; }
        public int CoverType { get; }
        public string Buff { get; }
        public string Animation { get; }
        public string Audio { get; }
        public string Icon { get; }
        public SaberUniqueSpec Unique { get; }
        public SaberTriggerSpec[] Triggers { get; }

        public SaberSkillSpec(
            string name,
            string info,
            int hard,
            string basePower,
            string step,
            string suit,
            int tiaohe,
            int coverType,
            string buff,
            string animation,
            string audio,
            string icon,
            SaberUniqueSpec unique,
            SaberTriggerSpec[] triggers)
        {
            Name = name;
            Info = info;
            Hard = hard;
            BasePower = basePower;
            Step = step;
            Suit = suit;
            Tiaohe = tiaohe;
            CoverType = coverType;
            Buff = buff;
            Animation = animation;
            Audio = audio;
            Icon = icon;
            Unique = unique;
            Triggers = triggers ?? new SaberTriggerSpec[0];
        }
    }

    public sealed class SaberInternalSpec
    {
        public string Name { get; }
        public string Info { get; }
        public int Hard { get; }
        public string Attack { get; }
        public string Defence { get; }
        public string Critical { get; }
        public int Yin { get; }
        public int Yang { get; }
        public string Icon { get; }
        public SaberTriggerSpec[] Triggers { get; }

        public SaberInternalSpec(
            string name,
            string info,
            int hard,
            string attack,
            string defence,
            string critical,
            int yin,
            int yang,
            string icon,
            SaberTriggerSpec[] triggers)
        {
            Name = name;
            Info = info;
            Hard = hard;
            Attack = attack;
            Defence = defence;
            Critical = critical;
            Yin = yin;
            Yang = yang;
            Icon = icon;
            Triggers = triggers ?? new SaberTriggerSpec[0];
        }
    }

    public sealed class SaberAoyiConditionSpec
    {
        public string Type { get; }
        public string Value { get; }
        public int Level { get; }

        public SaberAoyiConditionSpec(string type, string value, int level)
        {
            Type = type;
            Value = value;
            Level = level;
        }
    }

    public sealed class SaberAoyiSpec
    {
        public string Name { get; }
        public string StartSkill { get; }
        public int StartLevel { get; }
        public string Probability { get; }
        public string Animation { get; }
        public string Buff { get; }
        public bool IsRebalanceOnly { get; }
        public SaberAoyiConditionSpec[] Conditions { get; }

        public SaberAoyiSpec(
            string name,
            string startSkill,
            int startLevel,
            string probability,
            string animation,
            string buff,
            bool isRebalanceOnly,
            SaberAoyiConditionSpec[] conditions)
        {
            Name = name;
            StartSkill = startSkill;
            StartLevel = startLevel;
            Probability = probability;
            Animation = animation;
            Buff = buff;
            IsRebalanceOnly = isRebalanceOnly;
            Conditions = conditions ?? new SaberAoyiConditionSpec[0];
        }
    }

    public sealed class SaberManualSpec
    {
        public string ItemName { get; }
        public string SkillName { get; }
        public bool IsInternalSkill { get; }
        public int TeachMaxLevel { get; }
        public int RarityLevel { get; }
        public int Price { get; }
        public string PicKey { get; }
        public string Description { get; }
        public string[] RequireSpecs { get; }

        public SaberManualSpec(
            string itemName,
            string skillName,
            bool isInternalSkill,
            int teachMaxLevel,
            int rarityLevel,
            int price,
            string picKey,
            string description,
            string[] requireSpecs)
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

    public sealed class SaberEquipItemSpec
    {
        public string Name { get; }
        public int ItemType { get; }
        public int Level { get; }
        public int Price { get; }
        public string PicKey { get; }
        public string Description { get; }
        public string Talent { get; }
        public SaberTriggerSpec[] Triggers { get; }
        public string[] RequireSpecs { get; }

        public SaberEquipItemSpec(
            string name,
            int itemType,
            int level,
            int price,
            string picKey,
            string description,
            string talent,
            SaberTriggerSpec[] triggers,
            string[] requireSpecs)
        {
            Name = name;
            ItemType = itemType;
            Level = level;
            Price = price;
            PicKey = picKey;
            Description = description;
            Talent = talent;
            Triggers = triggers ?? new SaberTriggerSpec[0];
            RequireSpecs = requireSpecs ?? new string[0];
        }
    }

    public sealed class SaberCustomIconSpec
    {
        public string PicKey { get; }
        public string ResourcePath { get; }
        public string FallbackPicKey { get; }

        public SaberCustomIconSpec(string picKey, string resourcePath, string fallbackPicKey)
        {
            PicKey = picKey;
            ResourcePath = resourcePath;
            FallbackPicKey = fallbackPicKey;
        }
    }

    public sealed class SaberCanzhangShopSpec
    {
        public string SkillName { get; }
        public int VipLevel { get; }
        public int YuanbaoCost { get; }
        public string CanzhangItemName => SkillName + "残章";

        public SaberCanzhangShopSpec(string skillName, int vipLevel, int yuanbaoCost)
        {
            SkillName = skillName;
            VipLevel = vipLevel;
            YuanbaoCost = yuanbaoCost;
        }
    }

    public sealed class SkillRebalanceSpec
    {
        public string SkillName { get; }
        public string NewBasePower { get; }
        public string NewStep { get; }
        public string BuffUniqueName { get; }
        public string BuffUniqueNewPowerAdd { get; }
        public SaberUniqueSpec AddUniqueSpec { get; }

        public SkillRebalanceSpec(
            string skillName,
            string newBasePower,
            string newStep,
            string buffUniqueName = null,
            string buffUniqueNewPowerAdd = null,
            SaberUniqueSpec addUniqueSpec = null)
        {
            SkillName = skillName;
            NewBasePower = newBasePower;
            NewStep = newStep;
            BuffUniqueName = buffUniqueName;
            BuffUniqueNewPowerAdd = buffUniqueNewPowerAdd;
            AddUniqueSpec = addUniqueSpec;
        }
    }

    /// <summary>
    /// Pure-C# data catalog and progression rules for v0.9.5:
    /// - 4 new Saber martial arts (五虎断门刀, 玄火刀法, 圆月天刀, 霹雳霸刀) + 1 Saber internal art (玄阳离火功)
    /// - 4 new Aoyis (including vanilla 鸳鸯刀法's missing 绝学.仁者无敌)
    /// - 5 new Saber equipment pieces + dedicated icon upgrade for 冷月宝刀 (with safe vanilla fallbacks)
    /// - 7 audited underperformer skill rebalances (preserving core game balance &amp; 100% save compatibility)
    /// </summary>
    public static class SaberExpansionCatalog
    {
        public const string TianguanClaimKey = "mod_saber_tianguan_claimed";
        public const string DaohuangClaimKey = "mod_saber_daohuang_claimed";
        public const string DaohuangTrialStory = "mod_saber_badao_start";
        public const int DaohuangMinRank = 10; // VIP2 (Rank 10) or better

        public static readonly string[] TianguanRewardTowers =
        {
            "血战少室山",
            "决战光明顶"
        };

        public static readonly SaberCustomIconSpec[] CustomIcons =
        {
            new SaberCustomIconSpec("物品.冷月宝刀", "Items/W_lengyuebaodao", "物品.屠龙刀"),
            new SaberCustomIconSpec("物品.青龙偃月刀", "Items/W_qinglongyanyuedao", "物品.屠龙刀"),
            new SaberCustomIconSpec("物品.圆月弯刀", "Items/W_yuanyuewandao", "物品.血刀"),
            new SaberCustomIconSpec("物品.玄火断玉刀", "Items/W_xuanhuoduanyudao", "物品.刀4"),
            new SaberCustomIconSpec("物品.霸刀玄甲", "Items/A_badaoxuanjia", "物品.盔甲"),
            new SaberCustomIconSpec("物品.刀皇玉佩", "Items/T_daohuangyupei", "物品.铁剑令")
        };

        public static readonly SaberSkillSpec[] NewSaberSkills =
        {
            // 1. 五虎断门刀 (Jin Yong & Yijian classic mid-high saber bridge)
            new SaberSkillSpec(
                "五虎断门刀",
                "江湖久负盛名的刚猛刀法，招如猛虎下山，破门裂石。",
                7, "5.0", "0.55", "0", 1, -1, string.Empty,
                "baozha", "音效.威猛利器2", "icon_waigong_060",
                new SaberUniqueSpec(
                    "五虎断门刀.猛虎下山", "大开大阖的连环劈斩，势不可挡",
                    "2.5", 8, 7, 8, 0, 2, 3, 4,
                    "baozha", "音效.威猛利器3", "icon-kuangfengdaofa", "攻击强化.3.3.100"),
                new[]
                {
                    new SaberTriggerSpec("attribute", "耍刀技巧,12", 10),
                    new SaberTriggerSpec("critical", "10", 15),
                    new SaberTriggerSpec("powerup_daofa", "10", 20)
                }),

            // 2. 玄火刀法 (Yijian Xuanhuo sect signature Yang-100% top saber)
            new SaberSkillSpec(
                "玄火刀法",
                "西域玄火一脉秘传至阳刀法，刀劲炙烈如焚，斩中则焦灼重伤。",
                9, "6.0", "0.6", "1", 0, 8, "重伤.3",
                "huozhu_hong", "音效.威猛利器3", "icon_waigong_118",
                new SaberUniqueSpec(
                    "玄火刀法.焚天烈焰", "挥洒漫天炽烈火浪，焚尽前方诸敌",
                    "3.5", 10, 9, 5, 1, 3, 4, 4,
                    "huozhu_hong", "音效.威猛利器3", "icon-jinwudaofa", "重伤.4.3.100#内伤.3.2.100"),
                new[]
                {
                    new SaberTriggerSpec("attribute", "耍刀技巧,14", 10),
                    new SaberTriggerSpec("powerup_internalskill", "玄阳离火功,15", 15),
                    new SaberTriggerSpec("powerup_aoyi", "玄火绝学.烈阳焚空,15,10", 20)
                }),

            // 3. 圆月天刀 (Yijian late-game Yin-100% top saber, LINE piercing)
            new SaberSkillSpec(
                "圆月天刀",
                "幽冷诡谲的至阴绝世刀法，刀光如寒月一线穿空，令人防不胜防。",
                10, "6.5", "0.6", "-1", 0, 3, "缓速.3",
                "qiege_blue", "音效.利器6", "icon_waigong_139",
                new SaberUniqueSpec(
                    "圆月天刀.冷月无声", "月影掠过无声无息，直取一线强敌要害",
                    "3.5", 10, 10, 3, 0, 4, 4, 4,
                    "qiege_blue", "音效.利器6", "icon-hujiadaofa", "致盲.3.3.100#缓速.4.3.100"),
                new[]
                {
                    new SaberTriggerSpec("attribute", "耍刀技巧,15", 10),
                    new SaberTriggerSpec("attribute", "身法,12", 14),
                    new SaberTriggerSpec("powerup_aoyi", "天刀绝学.残月断魂,15,10", 20)
                }),

            // 4. 霹雳霸刀 (Yijian flagship Yellow Jueshi saber, high crit & universal Aoyi)
            new SaberSkillSpec(
                "霹雳霸刀",
                "威震江湖的霸道绝式刀法，出刀如雷霆霹雳，横扫千军无往不利。",
                10, "7.0", "0.6", "0", 1, 1, "内伤.3",
                "dalei", "音效.威猛利器3", "icon_waigong_144",
                new SaberUniqueSpec(
                    "霹雳霸刀.雷霆万钧", "引动雷霆霸意连斩四周，气势如虹",
                    "4.0", 10, 10, 2, 0, 3, 4, 5,
                    "dalei", "音效.威猛利器3", "icon-yuanyangdaofa", "神速攻击.3.2.100#内伤.4.3.100"),
                new[]
                {
                    new SaberTriggerSpec("attribute", "耍刀技巧,16", 10),
                    new SaberTriggerSpec("critical", "12", 15),
                    new SaberTriggerSpec("powerup_aoyi", "霸刀绝学.霹雳惊雷,15,10", 20)
                })
        };

        public static readonly SaberInternalSpec[] NewInternalSkills =
        {
            new SaberInternalSpec(
                "玄阳离火功",
                "专为刀修锤炼的烈阳心法，运劲之时刀意暴涨、刚猛破甲。",
                8, "0.8", "0.65", "0.35", 40, 90, "icon_neigong_025",
                new[]
                {
                    new SaberTriggerSpec("eq_talent", "破甲", 10),
                    new SaberTriggerSpec("attribute", "臂力,12", 10),
                    new SaberTriggerSpec("powerup_daofa", "15", 14),
                    new SaberTriggerSpec("critical", "12", 18),
                    new SaberTriggerSpec("sp", "0.1", 20)
                })
        };

        public static readonly SaberAoyiSpec[] NewAoyis =
        {
            // Rebalance Aoyi: vanilla 鸳鸯刀法 + 夫妻刀法 -> 绝学.仁者无敌
            new SaberAoyiSpec(
                "绝学.仁者无敌", "鸳鸯刀法", 10, "0.3", "aoyi_flower",
                "防御强化.3.3.100#圣战.0.2.100", true,
                new[] { new SaberAoyiConditionSpec("skill", "夫妻刀法", 10) }),

            // 玄火刀法 Aoyi (2 routes: 玄阳离火功 or 燃木刀法)
            new SaberAoyiSpec(
                "玄火绝学.烈阳焚空", "玄火刀法", 10, "0.3", "aoyi_fire",
                "重伤.5.3.100#伤害加深.3.3.100", false,
                new[] { new SaberAoyiConditionSpec("internalskill", "玄阳离火功", 10) }),
            new SaberAoyiSpec(
                "玄火绝学.烈阳焚空", "玄火刀法", 10, "0.25", "aoyi_fire",
                "重伤.5.3.100#伤害加深.3.3.100", false,
                new[] { new SaberAoyiConditionSpec("skill", "燃木刀法", 10) }),

            // 圆月天刀 Aoyi (2 routes: 胡家刀法 or 反两仪刀法)
            new SaberAoyiSpec(
                "天刀绝学.残月断魂", "圆月天刀", 10, "0.3", "aoyi_jianguangblue",
                "致盲.4.3.100#缓速.5.3.100#飘渺.3.2.100", false,
                new[] { new SaberAoyiConditionSpec("skill", "胡家刀法", 10) }),
            new SaberAoyiSpec(
                "天刀绝学.残月断魂", "圆月天刀", 10, "0.25", "aoyi_jianguangblue",
                "致盲.4.3.100#缓速.5.3.100#飘渺.3.2.100", false,
                new[] { new SaberAoyiConditionSpec("skill", "反两仪刀法", 10) }),

            // 霹雳霸刀 Aoyi (universal protagonist-friendly top saber Aoyi)
            new SaberAoyiSpec(
                "霸刀绝学.霹雳惊雷", "霹雳霸刀", 10, "0.35", "dalei",
                "伤害加深.4.3.100#定身.2.2.100#神速攻击.3.2.100", false,
                new[]
                {
                    new SaberAoyiConditionSpec("skill", "五虎断门刀", 10),
                    new SaberAoyiConditionSpec("internalskill", "玄阳离火功", 10)
                })
        };

        public static readonly SaberManualSpec[] NewManuals =
        {
            new SaberManualSpec(
                "五虎断门刀秘籍", "五虎断门刀", false, 10, 4, 1000, "物品.刀谱",
                "记录江湖名刀【五虎断门刀】招式精要的秘籍。",
                new[] { "daofa:40", "bili:40" }),
            new SaberManualSpec(
                "玄火刀法秘籍", "玄火刀法", false, 10, 5, 1600, "物品.刀谱",
                "西域玄火一脉秘传至阳刀谱，刀气炽烈霸道。",
                new[] { "daofa:60", "gengu:55" }),
            new SaberManualSpec(
                "圆月天刀秘籍", "圆月天刀", false, 10, 6, 2000, "物品.刀谱",
                "秘藏至阴绝世刀谱，记载月华一线断魂之技。",
                new[] { "daofa:70", "shenfa:65" }),
            new SaberManualSpec(
                "霹雳霸刀秘籍", "霹雳霸刀", false, 10, 6, 2400, "物品.刀谱",
                "一代刀皇手录的霸道绝式刀谱，出刀如雷霆贯空。",
                new[] { "daofa:75", "bili:70", "wuxing:60" }),
            new SaberManualSpec(
                "玄阳离火功秘籍", "玄阳离火功", true, 10, 5, 1800, "物品.宝典",
                "专为刀修淬炼的烈阳心法典籍，可大幅激发刀法威力与会心。",
                new[] { "daofa:60", "gengu:60", "bili:55" })
        };

        public static readonly SaberEquipItemSpec[] NewEquipItems =
        {
            new SaberEquipItemSpec(
                "青龙偃月刀", 1, 7, 5000, "物品.青龙偃月刀",
                "【上古神兵】重逾八十二斤的青龙宝刀，刀锋饮血破甲，霸绝天下。",
                "破甲#刀系装备",
                new[]
                {
                    new SaberTriggerSpec("attack", "225,10"),
                    new SaberTriggerSpec("xi", "10")
                },
                new[] { "daofa:80", "bili:80" }),

            new SaberEquipItemSpec(
                "圆月弯刀", 1, 7, 4800, "物品.圆月弯刀",
                "【上古神兵】冷冽如满月的诡异弯刀，轻灵无声却招招追魂。",
                "追魂#刀系装备",
                new[]
                {
                    new SaberTriggerSpec("attack", "200,10"),
                    new SaberTriggerSpec("critical", "22")
                },
                new[] { "daofa:75", "shenfa:75" }),

            new SaberEquipItemSpec(
                "玄火断玉刀", 1, 6, 2600, "物品.玄火断玉刀",
                "以赤炎玄铁锻造的烈阳宝刀，施展玄火刀法时威力大增。",
                "刀系装备",
                new[]
                {
                    new SaberTriggerSpec("attack", "175,8"),
                    new SaberTriggerSpec("powerup_skill", "玄火刀法,25")
                },
                new[] { "daofa:65", "bili:60" }),

            new SaberEquipItemSpec(
                "霸刀玄甲", 2, 6, 3200, "物品.霸刀玄甲",
                "以黑铁玄鳞打造的刀客重甲，护体兼蓄刀意。",
                "真气护体",
                new[]
                {
                    new SaberTriggerSpec("defence", "140,8"),
                    new SaberTriggerSpec("powerup_daofa", "12")
                },
                new[] { "bili:70" }),

            new SaberEquipItemSpec(
                "刀皇玉佩", 3, 6, 3200, "物品.刀皇玉佩",
                "刻有双刀盘龙古纹的温润玉佩，佩戴后刀法威力与暴击大进。",
                "破甲",
                new[]
                {
                    new SaberTriggerSpec("powerup_daofa", "15"),
                    new SaberTriggerSpec("critical", "15")
                },
                new[] { "daofa:70" })
        };

        public static readonly SaberCanzhangShopSpec[] VipCanzhangs =
        {
            new SaberCanzhangShopSpec("五虎断门刀", 3, 1),
            new SaberCanzhangShopSpec("玄阳离火功", 2, 2),
            new SaberCanzhangShopSpec("玄火刀法", 2, 2),
            new SaberCanzhangShopSpec("圆月天刀", 1, 3),
            new SaberCanzhangShopSpec("霹雳霸刀", 1, 3)
        };

        public static readonly SkillRebalanceSpec[] UnderperformerRebalances =
        {
            // 刀法 (4)
            new SkillRebalanceSpec("南山刀法", "2.0", "0.35"),
            new SkillRebalanceSpec("雁行刀", "4.5", "0.5"),
            new SkillRebalanceSpec(
                "燃木刀法", null, null, null, null,
                new SaberUniqueSpec(
                    "燃木刀法.炽炎焚空", "少林燃木绝学真意，刀风过处如木燃火炽",
                    "3", 10, 8, 5, 1, 3, 4, 4,
                    "huozhu_hong", "音效.威猛利器3", "icon-jinwudaofa", "重伤.3.3.100")),
            new SkillRebalanceSpec("鸳鸯刀法", null, null),

            // 他系統 (3): 如来千手法, 天山剑法, 药王神掌
            new SkillRebalanceSpec("如来千手法", "4.5", "0.5"),
            new SkillRebalanceSpec("天山剑法", "5.5", "0.55", "天山剑法.白莲", "2"),
            new SkillRebalanceSpec("药王神掌", "5.5", "0.5", "药王神掌.万蛊嗜心", "2.5")
        };

        private static readonly Dictionary<string, string> IconFallbacks = BuildFallbackMap();

        private static Dictionary<string, string> BuildFallbackMap()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < CustomIcons.Length; i++)
            {
                map[CustomIcons[i].PicKey] = CustomIcons[i].FallbackPicKey;
            }
            return map;
        }

        public static bool TryGetIconFallback(string picKey, out string fallbackPicKey)
        {
            if (string.IsNullOrEmpty(picKey))
            {
                fallbackPicKey = null;
                return false;
            }
            return IconFallbacks.TryGetValue(picKey, out fallbackPicKey);
        }

        public static bool IsSaberTianguanTowerKey(string towerKey)
        {
            if (string.IsNullOrEmpty(towerKey))
            {
                return false;
            }
            for (int i = 0; i < TianguanRewardTowers.Length; i++)
            {
                if (string.Equals(TianguanRewardTowers[i], towerKey, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool CanChallengeDaohuangTrial(int rank)
        {
            return rank > 0 && rank <= DaohuangMinRank;
        }

        public static string GetOnceEverUnlockKey(string skillName)
        {
            return "jyx_mod_saber_once_unlock_" + (skillName ?? string.Empty);
        }
    }
}
