using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public sealed class NewSectNpcHeadSpec
    {
        public string PicKey { get; }
        public string ResourcePath { get; }
        public string FallbackPicKey { get; }

        public NewSectNpcHeadSpec(string picKey, string resourcePath, string fallbackPicKey)
        {
            PicKey = picKey;
            ResourcePath = resourcePath;
            FallbackPicKey = fallbackPicKey;
        }
    }

    public sealed class NewSectSpec
    {
        public string Name { get; }
        public string Zhuxiu { get; }
        public string Shifu { get; }
        public string Wuxue { get; }
        public string Tedian { get; }
        public string EntryStory { get; }
        public string GraduationFlagStory { get; }
        public string RaidWinFlagStory { get; }
        public string SectMapName { get; }
        public string BigMapUnitName { get; }
        public int BigMapX { get; }
        public int BigMapY { get; }
        public string BigMapTownImage { get; }
        public string PicKey { get; }
        public string BackgroundKey { get; }
        public string ExclusiveNick { get; }
        public string[] ExclusiveTalents { get; }
        public string Info { get; }

        public NewSectSpec(
            string name,
            string zhuxiu,
            string shifu,
            string wuxue,
            string tedian,
            string entryStory,
            string graduationFlagStory,
            string raidWinFlagStory,
            string sectMapName,
            string bigMapUnitName,
            int bigMapX,
            int bigMapY,
            string bigMapTownImage,
            string picKey,
            string backgroundKey,
            string exclusiveNick,
            string[] exclusiveTalents,
            string info)
        {
            Name = name;
            Zhuxiu = zhuxiu;
            Shifu = shifu;
            Wuxue = wuxue;
            Tedian = tedian;
            EntryStory = entryStory;
            GraduationFlagStory = graduationFlagStory;
            RaidWinFlagStory = raidWinFlagStory;
            SectMapName = sectMapName;
            BigMapUnitName = bigMapUnitName;
            BigMapX = bigMapX;
            BigMapY = bigMapY;
            BigMapTownImage = bigMapTownImage;
            PicKey = picKey;
            BackgroundKey = backgroundKey;
            ExclusiveNick = exclusiveNick;
            ExclusiveTalents = exclusiveTalents ?? new string[0];
            Info = info;
        }
    }

    public sealed class NewSectRoleSpec
    {
        public string Key { get; }
        public string Name { get; }
        public string HeadKey { get; }
        public string Animation { get; }
        public int Female { get; }
        public int Level { get; }
        public int MaxHp { get; }
        public int MaxMp { get; }
        public int Bili { get; }
        public int Shenfa { get; }
        public int Gengu { get; }
        public int Dingli { get; }
        public int Wuxing { get; }
        public int Fuyuan { get; }
        public int Daofa { get; }
        public string Talent { get; }
        public string InternalSkillName { get; }
        public int InternalSkillLevel { get; }
        public string[] SkillPairs { get; } // "name:level"
        public string[] EquipItems { get; }

        public NewSectRoleSpec(
            string key,
            string name,
            string headKey,
            string animation,
            int female,
            int level,
            int maxHp,
            int maxMp,
            int bili,
            int shenfa,
            int gengu,
            int dingli,
            int wuxing,
            int fuyuan,
            int daofa,
            string talent,
            string internalSkillName,
            int internalSkillLevel,
            string[] skillPairs,
            string[] equipItems)
        {
            Key = key;
            Name = name;
            HeadKey = headKey;
            Animation = animation;
            Female = female;
            Level = level;
            MaxHp = maxHp;
            MaxMp = maxMp;
            Bili = bili;
            Shenfa = shenfa;
            Gengu = gengu;
            Dingli = dingli;
            Wuxing = wuxing;
            Fuyuan = fuyuan;
            Daofa = daofa;
            Talent = talent;
            InternalSkillName = internalSkillName;
            InternalSkillLevel = internalSkillLevel;
            SkillPairs = skillPairs ?? new string[0];
            EquipItems = equipItems ?? new string[0];
        }
    }

    /// <summary>
    /// Pure-C# catalog for v0.9.6:
    /// Adds 2 full playable Saber sects (玄火教 [Yang Saber] &amp; 六扇门 [Yin Saber]) into menpai.xml,
    /// with distinct sect-exclusive graduate titles &amp; talents, non-sect "kick-the-door" (踢馆) raid battles,
    /// and 4 custom NPC portraits with safe vanilla high-res fallbacks.
    /// </summary>
    public static class NewSectExpansionCatalog
    {
        public const string XuanhuoSectName = "玄火教";
        public const string LiusanmenSectName = "六扇门";

        public static readonly NewSectNpcHeadSpec[] CustomNpcHeads =
        {
            new NewSectNpcHeadSpec("头像.瑶姬", "Heads/mod_yaoji", "头像.任盈盈"),
            new NewSectNpcHeadSpec("头像.玄离", "Heads/mod_xuanli", "头像.任我行"),
            new NewSectNpcHeadSpec("头像.刘雄", "Heads/mod_liuxiong", "头像.左冷禅"),
            new NewSectNpcHeadSpec("头像.冷无情", "Heads/mod_lengwuqing", "头像.胡斐"),
            // Legacy save-compatibility aliases for pre-v0.9.9 saves
            new NewSectNpcHeadSpec("头像.玄火教主", "Heads/mod_xuanli", "头像.任我行"),
            new NewSectNpcHeadSpec("头像.六扇门总捕头", "Heads/mod_liuxiong", "头像.左冷禅")
        };

        public static readonly NewSectSpec[] NewSects =
        {
            new NewSectSpec(
                XuanhuoSectName,
                "刀法（至阳）",
                "瑶姬、玄离",
                "玄火刀法、玄阳离火功",
                "烈火重伤、高爆破甲",
                "门派玄火教_入门",
                "mod_sect_xuanhuo_grad_win",
                "mod_sect_xuanhuo_raid_win",
                "玄火教总坛",
                "玄火教",
                265,
                468,
                "town.waiguo4",
                "头像.瑶姬",
                "地图.大殿2",
                "玄火圣使",
                new[] { "至刚至阳", "刀法增益" },
                "盘踞南疆烈焰谷的神秘刀道大派，由教主玄离与圣女瑶姬统领，门人以火炼刀、以阳催劲，一刀既出烈焰焚空。\n\n凡拜入玄火教并完成出师试炼者，除尽得【玄火刀法】与【玄阳离火功】真传外，更可获教门专属天赋【至刚至阳】【刀法增益】；外派人士欲窥神功，唯有强闯总坛力克玄离与圣女！"),

            new NewSectSpec(
                LiusanmenSectName,
                "刀法（至阴）",
                "冷无情、刘雄",
                "圆月天刀、五虎断门刀",
                "直线贯通、高暴追魂",
                "门派六扇门_入门",
                "mod_sect_liusanmen_grad_win",
                "mod_sect_liusanmen_raid_win",
                "六扇门总衙",
                "六扇门",
                618,
                108,
                "town.chengshi",
                "头像.刘雄",
                "地图.平西王府",
                "六扇金章",
                new[] { "追魂", "鬼魅" },
                "直属朝廷、威震京畿的六扇门总衙，由总捕头刘雄坐镇、四大神捕之首冷无情执掌缉捕，专擅刚猛断门与诡谲追魂之刀法。\n\n凡拜入六扇门并通过刘雄总捕头考核出师者，除亲授【五虎断门刀】与【圆月天刀】外，更赐金章捕头专属天赋【追魂】【鬼魅】；外派武人若想染指衙门秘籍，只能硬闯总衙连破名捕大阵！")
        };

        public static readonly NewSectRoleSpec[] NewSectRoles =
        {
            // 玄火教 NPCs
            new NewSectRoleSpec(
                "瑶姬", "瑶姬", "头像.瑶姬", "heiyinv_gouzi", 1,
                16, 2600, 1800, 72, 85, 75, 75, 85, 80, 95,
                "破甲#刀法增益",
                "玄阳离火功", 10,
                new[] { "玄火刀法:10", "五虎断门刀:10" },
                new[] { "玄火断玉刀" }),

            new NewSectRoleSpec(
                "玄离", "玄离", "头像.玄离", "xuedaolaozu", 0,
                25, 6200, 3500, 110, 95, 105, 100, 95, 85, 125,
                "至刚至阳#破甲#暴躁#刀法增益",
                "玄阳离火功", 14,
                new[] { "玄火刀法:14", "燃木刀法:12", "霹雳霸刀:10" },
                new[] { "玄火断玉刀", "霸刀玄甲" }),

            new NewSectRoleSpec(
                "玄火护法", "玄火护法", "头像.玄离", "dadaoke", 0,
                20, 3800, 2200, 90, 80, 85, 85, 75, 70, 100,
                "破甲#斗魂",
                "玄阳离火功", 10,
                new[] { "玄火刀法:10", "燃木刀法:10" },
                new[] { "锯齿刀" }),

            // 六扇门 NPCs
            new NewSectRoleSpec(
                "冷无情", "冷无情", "头像.冷无情", "dadaoke", 0,
                17, 2800, 2000, 80, 92, 78, 82, 85, 78, 100,
                "追魂#刀法增益",
                "基本内功", 15,
                new[] { "圆月天刀:10", "五虎断门刀:10" },
                new[] { "圆月弯刀" }),

            new NewSectRoleSpec(
                "刘雄", "刘雄", "头像.刘雄", "dadaoke", 0,
                25, 6400, 3600, 105, 110, 98, 105, 95, 90, 128,
                "追魂#鬼魅#锐眼#刀法增益",
                "血海魔功", 12,
                new[] { "圆月天刀:14", "胡家刀法:12", "五虎断门刀:12" },
                new[] { "圆月弯刀", "刀皇玉佩" }),

            new NewSectRoleSpec(
                "六扇门神捕", "六扇门神捕", "头像.冷无情", "dadaoke", 0,
                20, 3900, 2200, 88, 95, 82, 85, 78, 72, 102,
                "追魂#锐眼",
                "基本内功", 14,
                new[] { "圆月天刀:10", "五虎断门刀:10" },
                new[] { "冷月宝刀" })
        };

        private static readonly Dictionary<string, string> HeadFallbacks = BuildHeadFallbackMap();

        private static Dictionary<string, string> BuildHeadFallbackMap()
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < CustomNpcHeads.Length; i++)
            {
                map[CustomNpcHeads[i].PicKey] = CustomNpcHeads[i].FallbackPicKey;
            }
            return map;
        }

        public static bool TryGetHeadFallback(string picKey, out string fallbackKey)
        {
            if (string.IsNullOrEmpty(picKey))
            {
                fallbackKey = null;
                return false;
            }
            return HeadFallbacks.TryGetValue(picKey, out fallbackKey);
        }

        public static bool IsCustomSectName(string sectName)
        {
            return string.Equals(sectName, XuanhuoSectName, StringComparison.Ordinal)
                || string.Equals(sectName, LiusanmenSectName, StringComparison.Ordinal);
        }

        public static string[] GetExclusiveTalents(string sectName)
        {
            for (int i = 0; i < NewSects.Length; i++)
            {
                if (string.Equals(NewSects[i].Name, sectName, StringComparison.Ordinal))
                {
                    return NewSects[i].ExclusiveTalents;
                }
            }
            return new string[0];
        }
    }
}
