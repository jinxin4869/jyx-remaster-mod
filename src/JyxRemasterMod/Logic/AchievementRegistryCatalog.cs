using System;

namespace JyxRemasterMod.Logic
{
    public sealed class AchievementEntry
    {
        public string Nick { get; }
        public string Description { get; }
        public bool RequiresNewSects { get; }

        public AchievementEntry(string nick, string description, bool requiresNewSects)
        {
            Nick = nick;
            Description = description;
            RequiresNewSects = requiresNewSects;
        }

        public string ResourceKey
        {
            get { return "nick." + Nick; }
        }
    }

    /// <summary>
    /// Titles that are granted by a NICK story action but were never registered as "nick.*" in resource.xml,
    /// so the Achievement panel never listed them and 完成度 never counted them.
    /// 7 vanilla v1.0.0.4 titles + 2 MOD new-sect graduate titles.
    /// </summary>
    public static class AchievementRegistryCatalog
    {
        public static readonly AchievementEntry[] HiddenTitles =
        {
            new AchievementEntry("侠客行", "参透侠客岛石壁上的《侠客行》，领悟太玄神功。", false),
            new AchievementEntry("全真高手", "获得全真教比武大校优胜。", false),
            new AchievementEntry("画地为牢", "点化卓一航悟得坐忘无我之境，获赠紫阳剑经。", false),
            new AchievementEntry("血刀高手", "获得血刀门门内比武第一名。", false),
            new AchievementEntry("血海魔功", "为血刀老祖办成大事，获传血刀门绝世心法血海魔功。", false),
            new AchievementEntry("重阳祖师", "凭重阳遗剑镇住九阴总纲，习得全真教相传的九阴真经。", false),
            new AchievementEntry("金刚伏魔圈", "随张无忌破少林金刚伏魔圈，劝少林不援陈友谅。", false),
            new AchievementEntry("玄火圣使", "拜入玄火教并完成出师试炼。", true),
            new AchievementEntry("六扇金章", "通过六扇门总捕头刘雄的出师考核，授六扇金章。", true)
        };

        public static int CountRegistered(bool newSectsEnabled)
        {
            int n = 0;
            for (int i = 0; i < HiddenTitles.Length; i++)
            {
                if (!HiddenTitles[i].RequiresNewSects || newSectsEnabled)
                {
                    n++;
                }
            }
            return n;
        }

        public static bool IsHiddenTitle(string nick)
        {
            if (string.IsNullOrEmpty(nick)) return false;
            for (int i = 0; i < HiddenTitles.Length; i++)
            {
                if (string.Equals(HiddenTitles[i].Nick, nick, StringComparison.Ordinal)) return true;
            }
            return false;
        }
    }
}
