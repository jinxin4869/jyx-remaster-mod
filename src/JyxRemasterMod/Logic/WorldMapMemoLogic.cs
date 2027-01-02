using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public enum MemoBadgeKind
    {
        Actionable = 0,
        Progress = 1,
        Done = 2,
        Locked = 3
    }

    public sealed class MemoEntry
    {
        public string Title { get; }
        public string BadgeText { get; }
        public MemoBadgeKind BadgeKind { get; }
        public string DetailText { get; }
        public bool IsHiddenBossSection { get; }

        public MemoEntry(
            string title,
            string badgeText,
            MemoBadgeKind badgeKind,
            string detailText,
            bool isHiddenBossSection)
        {
            Title = title;
            BadgeText = badgeText;
            BadgeKind = badgeKind;
            DetailText = detailText;
            IsHiddenBossSection = isHiddenBossSection;
        }
    }

    /// <summary>
    /// Pure-C# evaluator for the World Map "江湖备忘" HUD (Plan 1 Minimal look x Plan 3 structured info):
    /// - Focused strictly on the 2 user-selected blocks:
    ///   1. Active major storylines &amp; Wudao Tournament progress (鹿鼎记, 碧血剑・铁剑门, 离线武道大会).
    ///   2. Current-round Hidden Boss claim status (墨家・魔君残影 &amp; 黑炎・黑木崖密洞).
    /// </summary>
    public static class WorldMapMemoLogic
    {
        public static MemoEntry[] BuildEntries(
            int round,
            int rank,
            Func<string, bool> hasStoryFinished,
            bool mojiaClaimedThisRound,
            bool heiyanClaimedThisRound)
        {
            Func<string, bool> finished = hasStoryFinished ?? (_ => false);
            List<MemoEntry> list = new List<MemoEntry>(13);

            // Left column (scrollable): Wudao + all major Jin Yong storylines
            // 1. 鹿鼎记支线
            list.Add(EvaluateLudingji(finished));

            // 2. 碧血剑・铁剑门
            list.Add(EvaluateTiejianmen(finished));

            // 3. 离线武道大会
            list.Add(EvaluateWudao(rank));

            // 4. 射雕英雄传
            list.Add(EvaluateShediao(finished));

            // 5. 神雕侠侣
            list.Add(EvaluateShendiao(finished));

            // 6. 倚天屠龙记
            list.Add(EvaluateYitian(finished));

            // 7. 笑傲江湖
            list.Add(EvaluateXiaoao(finished));

            // 8. 天龙八部
            list.Add(EvaluateTianlong(finished));

            // 9. 书剑恩仇录
            list.Add(EvaluateShujian(finished));

            // 10. 侠客行
            list.Add(EvaluateXiakexing(finished));

            // 11. 主线・黑暗阴影
            list.Add(EvaluateMainStory(finished));

            // 4. 隐藏强敌・墨家（魔君残影）
            if (mojiaClaimedThisRound)
            {
                list.Add(new MemoEntry(
                    "墨家・魔君残影",
                    "本周目已领",
                    MemoBadgeKind.Done,
                    "已领取本周目墨家绝学（下周目重置）",
                    true));
            }
            else if (rank == 1)
            {
                list.Add(new MemoEntry(
                    "墨家・魔君残影",
                    "可挑战",
                    MemoBadgeKind.Actionable,
                    "武道大会・汉家松鼠（本周目未领取）",
                    true));
            }
            else
            {
                list.Add(new MemoEntry(
                    "墨家・魔君残影",
                    "未解锁",
                    MemoBadgeKind.Locked,
                    "需先登顶武道大会 Rank 1（天下第一）",
                    true));
            }

            // 5. 隐藏强敌・黑炎（黑木崖密洞）
            if (heiyanClaimedThisRound)
            {
                list.Add(new MemoEntry(
                    "黑炎・黑炎使者",
                    "本周目已领",
                    MemoBadgeKind.Done,
                    "已领取本周目黑炎绝学（下周目重置）",
                    true));
            }
            else if (round >= 2)
            {
                list.Add(new MemoEntry(
                    "黑炎・黑炎使者",
                    "可挑战",
                    MemoBadgeKind.Actionable,
                    "黑木崖→黑木崖密洞【黑炎密坛】（未领取）",
                    true));
            }
            else
            {
                list.Add(new MemoEntry(
                    "黑炎・黑炎使者",
                    "需2周目",
                    MemoBadgeKind.Locked,
                    "第2周目起于黑木崖密洞显现",
                    true));
            }

            return list.ToArray();
        }

        public static int CountActionable(IList<MemoEntry> entries)
        {
            if (entries == null) return 0;
            int count = 0;
            for (int i = 0; i < entries.Count; i++)
            {
                if (entries[i].BadgeKind == MemoBadgeKind.Actionable)
                {
                    count++;
                }
            }
            return count;
        }

        public sealed class RoundChallengeItem
        {
            public string Label { get; }
            public bool Completed { get; }

            public RoundChallengeItem(string label, bool completed)
            {
                Label = label;
                Completed = completed;
            }
        }

        public static RoundChallengeItem[] BuildPerRoundChecklist(
            bool daohuangClaimed,
            Func<string, bool> hasStoryFinished)
        {
            Func<string, bool> finished = hasStoryFinished ?? (_ => false);
            bool weimingDone = finished("mod_weiming_boss_win")
                || finished("mod_weiming_good_win")
                || finished("mod_weiming_evil_win");

            return new[]
            {
                new RoundChallengeItem("刀皇试炼", daohuangClaimed),
                new RoundChallengeItem("八荒秘籍", finished("mod_bahuang_manual_event")),
                new RoundChallengeItem("宇文逸・纯阳", finished("mod_yuwenyi_wudang_win")),
                new RoundChallengeItem("宗师宇文逸", finished("mod_yuwenyi_boss_win")),
                new RoundChallengeItem("葵花三连战", finished("mod_kuihua_sanguo_win")),
                new RoundChallengeItem("东方未明", weimingDone)
            };
        }

        public static RoundChallengeItem[] BuildVanillaSectChecklist(Func<string, bool> hasStoryFinished)
        {
            Func<string, bool> finished = hasStoryFinished ?? (_ => false);
            return new[]
            {
                new RoundChallengeItem("少林・木人巷", finished("original_少林.木人巷胜") || finished("original_少林.木人巷胜简单模式")),
                new RoundChallengeItem("少林・铜人巷", finished("original_少林.铜人巷胜") || finished("original_少林.铜人巷胜简单模式")),
                new RoundChallengeItem("武当・七截阵", finished("original_武当.七截阵胜") || finished("original_武当.七截阵胜简单模式")),
                new RoundChallengeItem("武当・张三丰", finished("original_武当.张三丰胜") || finished("original_武当.张三丰胜简单模式"))
            };
        }

        private static MemoEntry EvaluateLudingji(Func<string, bool> finished)
        {
            if (finished("鹿鼎记_神龙教当教主")
                || finished("鹿鼎记_神龙教不当教主")
                || finished("鹿鼎记_救人_胜")
                || finished("鹿鼎记_救人_胜a"))
            {
                return new MemoEntry(
                    "鹿鼎记支线",
                    "已完成",
                    MemoBadgeKind.Done,
                    "神龙岛决战已完结（化骨绵掌已解锁）",
                    false);
            }

            if (finished("鹿鼎记_皇宫太后7"))
            {
                return new MemoEntry(
                    "鹿鼎记支线",
                    "进行中",
                    MemoBadgeKind.Progress,
                    "下一步：嵩山胖头陀 → 神龙岛决战",
                    false);
            }

            if (finished("鹿鼎记_皇宫鳌拜结束") || finished("鹿鼎记_北京韦小宝加入"))
            {
                return new MemoEntry(
                    "鹿鼎记支线",
                    "进行中",
                    MemoBadgeKind.Progress,
                    "下一步：北京皇宫推进太后线",
                    false);
            }

            if (finished("鹿鼎记_救援茅十八_胜") || finished("鹿鼎记_助陈近南_胜"))
            {
                return new MemoEntry(
                    "鹿鼎记支线",
                    "进行中",
                    MemoBadgeKind.Progress,
                    "下一步：前往北京青木堂 / 五台山推进",
                    false);
            }

            return new MemoEntry(
                "鹿鼎记支线",
                "未开启",
                MemoBadgeKind.Locked,
                "前往扬州城触发救援茅十八",
                false);
        }

        private static MemoEntry EvaluateTiejianmen(Func<string, bool> finished)
        {
            if (finished("华山仙境变身03") || finished("包裹线end7"))
            {
                return new MemoEntry(
                    "碧血剑・铁剑门",
                    "真本已得",
                    MemoBadgeKind.Done,
                    "铁血大旗功真本已入手",
                    false);
            }

            if (finished("bixuejianShyou_铁剑门3") || finished("包裹线end6"))
            {
                return new MemoEntry(
                    "碧血剑・铁剑门",
                    "秘籍已得",
                    MemoBadgeKind.Progress,
                    "已得秘籍；华山仙境 / 灭铁剑终战可得真本",
                    false);
            }

            return new MemoEntry(
                "碧血剑・铁剑门",
                "待推进",
                MemoBadgeKind.Locked,
                "碧血剑正 / 邪线可获铁血大旗功",
                false);
        }

        private static MemoEntry EvaluateWudao(int rank)
        {
            WudaoTierSpec nextTier = WudaoTournamentLogic.GetNextPromotionTier(rank);
            if (nextTier == null)
            {
                return new MemoEntry(
                    "离线武道大会",
                    "Rank 1",
                    MemoBadgeKind.Done,
                    "已登顶天下第一（VIP1~5全商店已解锁）",
                    false);
            }

            string badge = (rank > 0 && rank <= 500) ? ("Rank " + rank) : "未入榜";
            string detail = string.Format("下段：VIP{0}・{1}（{2}）", nextTier.VipLevel, nextTier.Title, nextTier.FormatSummary);
            return new MemoEntry(
                "离线武道大会",
                badge,
                rank > 0 && rank <= 500 ? MemoBadgeKind.Progress : MemoBadgeKind.Actionable,
                detail,
                false);
        }

        private static MemoEntry EvaluateShediao(Func<string, bool> finished)
        {
            if (finished("射雕英雄传_重阳宫九阴真经胜") || finished("射雕英雄传_重阳宫胜王重阳"))
            {
                return new MemoEntry("射雕英雄传", "已完成", MemoBadgeKind.Done, "重阳宫决战已完结（九阴真经线）", false);
            }
            if (finished("射雕英雄传_桃花岛招亲2") || finished("射雕英雄传_桃花岛黄药师1"))
            {
                return new MemoEntry("射雕英雄传", "进行中", MemoBadgeKind.Progress, "下一步：重阳宫推进射雕终章", false);
            }
            return new MemoEntry("射雕英雄传", "未开启", MemoBadgeKind.Locked, "前往桃花岛 / 张家口开启射雕线", false);
        }

        private static MemoEntry EvaluateShendiao(Func<string, bool> finished)
        {
            if (finished("sdxl_绝情谷.战斗胜利3") || finished("sdxl_剑魔荒冢.战胜杨过"))
            {
                return new MemoEntry("神雕侠侣", "已完成", MemoBadgeKind.Done, "绝情谷 / 剑魔荒冢已完结", false);
            }
            if (finished("sdxl_古墓幽居.战斗胜利") || finished("sdxl_三枚金针.风陵渡口胜") || finished("sdxl_郭襄.风陵渡口.战斗胜利"))
            {
                return new MemoEntry("神雕侠侣", "进行中", MemoBadgeKind.Progress, "下一步：风陵渡口 → 绝情谷 / 剑魔荒冢", false);
            }
            return new MemoEntry("神雕侠侣", "未开启", MemoBadgeKind.Locked, "前往襄阳 / 风陵渡口开启神雕线", false);
        }

        private static MemoEntry EvaluateYitian(Func<string, bool> finished)
        {
            if (finished("倚天屠龙_劝说少林成功") || finished("倚天邪线_劝说少林成功"))
            {
                return new MemoEntry("倚天屠龙记", "已完成", MemoBadgeKind.Done, "少林金刚伏魔圈已突破（七伤拳/日月神鞭）", false);
            }
            if (finished("倚天屠龙_光明顶胜利") || finished("倚天屠龙_光明顶胜利2") || finished("倚天屠龙_张无忌入队"))
            {
                return new MemoEntry("倚天屠龙记", "进行中", MemoBadgeKind.Progress, "下一步：北京汝阳王府 → 少林三渡", false);
            }
            return new MemoEntry("倚天屠龙记", "未开启", MemoBadgeKind.Locked, "前往光明顶 / 蝴蝶谷开启倚天线", false);
        }

        private static MemoEntry EvaluateXiaoao(Func<string, bool> finished)
        {
            if (finished("笑傲江湖_吸星大法") || finished("笑傲邪_围攻黑木崖战斗3胜利"))
            {
                return new MemoEntry("笑傲江湖", "已完成", MemoBadgeKind.Done, "黑木崖决战已完结（日月神掌/日月心经）", false);
            }
            if (finished("笑傲江湖_嵩山.阻止2") || finished("笑傲江湖_嵩山.不阻止2") || finished("笑傲邪_并派大会胜利2"))
            {
                return new MemoEntry("笑傲江湖", "进行中", MemoBadgeKind.Progress, "下一步：黑木崖决战东方不败", false);
            }
            if (finished("笑傲江湖_田伯光居.胜田伯光") || finished("笑傲江湖_华山后山.剑宗4"))
            {
                return new MemoEntry("笑傲江湖", "进行中", MemoBadgeKind.Progress, "下一步：嵩山派 / 五岳并派大会", false);
            }
            return new MemoEntry("笑傲江湖", "未开启", MemoBadgeKind.Locked, "前往田伯光居 / 衡山开启笑傲线", false);
        }

        private static MemoEntry EvaluateTianlong(Func<string, bool> finished)
        {
            if (finished("tlbb.dy_少林寺帮助萧峰胜") || finished("tlbb.dy_少林寺3胜"))
            {
                return new MemoEntry("天龙八部", "已完成", MemoBadgeKind.Done, "少林寺决战已完结（萧峰/虚竹/段誉）", false);
            }
            if (finished("tlbb.dy_无量山洞无崖子战胜") || finished("tlbb.dy_曼陀山庄逍遥子胜") || finished("tlbb.dy_天龙寺.六脉神剑胜") || finished("tlbb.dy_丐帮总舵胜"))
            {
                return new MemoEntry("天龙八部", "进行中", MemoBadgeKind.Progress, "下一步：无量山洞 / 擂鼓山 → 少林寺决战", false);
            }
            return new MemoEntry("天龙八部", "未开启", MemoBadgeKind.Locked, "前往大理 / 无量山开启天龙线", false);
        }

        private static MemoEntry EvaluateShujian(Func<string, bool> finished)
        {
            if (finished("书剑恩仇录_六和塔胜"))
            {
                return new MemoEntry("书剑恩仇录", "已完成", MemoBadgeKind.Done, "杭州六和塔决战已完结", false);
            }
            if (finished("书剑恩仇录_庖丁解牛胜"))
            {
                return new MemoEntry("书剑恩仇录", "进行中", MemoBadgeKind.Progress, "下一步：杭州六和塔推进红花会线", false);
            }
            return new MemoEntry("书剑恩仇录", "未开启", MemoBadgeKind.Locked, "前往杭州 / 西域开启书剑线", false);
        }

        private static MemoEntry EvaluateXiakexing(Func<string, bool> finished)
        {
            if (finished("侠客行_主雪山") || finished("侠客行_石雪山1"))
            {
                return new MemoEntry("侠客行", "已完成", MemoBadgeKind.Done, "雪山谢烟客战已完结（控鹤功秘籍）", false);
            }
            if (finished("侠客行_侠客岛0"))
            {
                return new MemoEntry("侠客行", "进行中", MemoBadgeKind.Progress, "下一步：大雪山 / 侠客岛推进", false);
            }
            return new MemoEntry("侠客行", "未开启", MemoBadgeKind.Locked, "前往杭州 / 长乐帮开启侠客行线", false);
        }

        private static MemoEntry EvaluateMainStory(Func<string, bool> finished)
        {
            if (finished("mainStory_黑暗的阴影胜"))
            {
                return new MemoEntry("主线・黑暗阴影", "已完成", MemoBadgeKind.Done, "主线黑暗阴影决战已完结", false);
            }
            if (finished("mainStory_神秘剑客1") || finished("mainStory_黑暗的阴影1"))
            {
                return new MemoEntry("主线・黑暗阴影", "进行中", MemoBadgeKind.Progress, "下一步：推进襄阳 / 黑暗阴影决战", false);
            }
            return new MemoEntry("主线・黑暗阴影", "未开启", MemoBadgeKind.Locked, "推进主要剧情以解锁灵鹫宫等事件", false);
        }
    }
}
