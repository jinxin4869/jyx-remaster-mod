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
            List<MemoEntry> list = new List<MemoEntry>(5);

            // 1. 鹿鼎记支线
            list.Add(EvaluateLudingji(finished));

            // 2. 碧血剑・铁剑门
            list.Add(EvaluateTiejianmen(finished));

            // 3. 离线武道大会
            list.Add(EvaluateWudao(rank));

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
    }
}
