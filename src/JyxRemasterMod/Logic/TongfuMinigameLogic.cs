using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    public sealed class DodgeRewardTier
    {
        public int MinSeconds { get; }
        public int MaxSecondsExclusive { get; }
        public string Label { get; }
        public string[] Items { get; }

        public DodgeRewardTier(int minSeconds, int maxSecondsExclusive, string label, string[] items)
        {
            MinSeconds = minSeconds;
            MaxSecondsExclusive = maxSecondsExclusive;
            Label = label ?? string.Empty;
            Items = items ?? new string[0];
        }
    }

    /// <summary>
    /// Exact verified vanilla reward tables and progress math for 同福客栈 minigames:
    /// - 佟湘玉 轻功 (DodgeUI.cs)
    /// - 白展堂 葵花点穴手 (WhacAMole.cs)
    /// Both share the save key "_tfkz" for one-time unique equipment/manual drops.
    /// </summary>
    public static class TongfuMinigameLogic
    {
        public const float DodgeMaxGaugeSeconds = 23f;
        public const float WhacAMoleDurationSeconds = 30f;

        public static readonly int[] DodgeScaleTicks = { 5, 10, 14, 17, 20, 23 };
        public static readonly int[] WhacAMoleScaleTicks = { 10, 20, 30 };

        public static readonly DodgeRewardTier[] DodgeTiers =
        {
            new DodgeRewardTier(5, 10, "5–9秒", new[]
            {
                "特制鸡腿"
            }),
            new DodgeRewardTier(10, 14, "10–13秒", new[]
            {
                "冬虫夏草", "金丝道袍", "阔剑", "精钢拳套", "金刚杵", "柳叶刀"
            }),
            new DodgeRewardTier(14, 17, "14–16秒", new[]
            {
                "生生造化丹", "冬虫夏草", "罗汉拳谱", "天山掌法谱", "松风剑法秘籍",
                "华山剑法秘籍", "三分剑术", "雷震剑法秘籍", "南山刀法谱", "袖箭秘诀",
                "拂尘秘诀", "蛇鹤八打"
            }),
            new DodgeRewardTier(17, 20, "17–19秒", new[]
            {
                "生生造化丹", "黑玉断续膏", "君子剑", "淑女剑"
            }),
            new DodgeRewardTier(20, 23, "20–22秒", new[]
            {
                "生生造化丹", "黑玉断续膏", "天王保命丹", "乌蚕衣"
            }),
            new DodgeRewardTier(23, int.MaxValue, "23秒+", new[]
            {
                "生生造化丹", "黑玉断续膏", "天王保命丹", "凌波微步图谱", "天下轻功总决"
            })
        };

        public static readonly HashSet<string> DodgeUniqueItems = new HashSet<string>(StringComparer.Ordinal)
        {
            "金丝道袍", "阔剑", "精钢拳套", "金刚杵", "柳叶刀",
            "罗汉拳谱", "天山掌法谱", "松风剑法秘籍", "华山剑法秘籍", "三分剑术",
            "雷震剑法秘籍", "南山刀法谱", "袖箭秘诀", "拂尘秘诀", "蛇鹤八打",
            "君子剑", "淑女剑", "乌蚕衣", "凌波微步图谱", "天下轻功总决"
        };

        public static readonly string[] WhacAMoleUniqueItems =
        {
            "柳叶刀", "金丝道袍", "黄金项链", "乌蚕衣"
        };

        public static readonly HashSet<string> WhacAMoleUniqueSet = new HashSet<string>(WhacAMoleUniqueItems, StringComparer.Ordinal);

        public static HashSet<string> ParseAcquiredUniqueItems(string tfkzValue)
        {
            HashSet<string> set = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(tfkzValue))
            {
                return set;
            }

            string[] parts = tfkzValue.Split(new[] { '#' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                string trimmed = parts[i].Trim();
                if (trimmed.Length > 0)
                {
                    set.Add(trimmed);
                }
            }
            return set;
        }

        public static int GetDodgeTierIndex(float elapsedSeconds)
        {
            int sec = (int)Math.Floor(Math.Max(0f, elapsedSeconds));
            for (int i = DodgeTiers.Length - 1; i >= 0; i--)
            {
                if (sec >= DodgeTiers[i].MinSeconds)
                {
                    return i;
                }
            }
            return -1;
        }

        public static float GetDodgeProgressRatio(float elapsedSeconds)
        {
            if (elapsedSeconds <= 0f) return 0f;
            if (elapsedSeconds >= DodgeMaxGaugeSeconds) return 1f;
            return elapsedSeconds / DodgeMaxGaugeSeconds;
        }

        public static float GetWhacAMoleRemainingRatio(float elapsedSeconds)
        {
            float remain = WhacAMoleDurationSeconds - Math.Max(0f, elapsedSeconds);
            if (remain <= 0f) return 0f;
            if (remain >= WhacAMoleDurationSeconds) return 1f;
            return remain / WhacAMoleDurationSeconds;
        }

        public static string FormatDodgeTierStatus(float elapsedSeconds)
        {
            int idx = GetDodgeTierIndex(elapsedSeconds);
            if (idx < 0)
            {
                float wait = Math.Max(0f, 5f - elapsedSeconds);
                return string.Format("未入档  |  距 5秒档 还差 {0:0.0} 秒", wait);
            }
            if (idx >= DodgeTiers.Length - 1)
            {
                return "已达最高档【23秒+】";
            }

            DodgeRewardTier cur = DodgeTiers[idx];
            DodgeRewardTier next = DodgeTiers[idx + 1];
            float remain = Math.Max(0f, next.MinSeconds - elapsedSeconds);
            return string.Format("当前【{0}】  |  距【{1}】还差 {2:0.0} 秒", cur.Label, next.Label, remain);
        }

        public static string FormatDodgeTierItemsSummary(DodgeRewardTier tier, HashSet<string> acquired)
        {
            if (tier == null || tier.Items.Length == 0) return string.Empty;

            List<string> unownedUniques = new List<string>();
            List<string> ownedUniques = new List<string>();
            List<string> consumables = new List<string>();

            for (int i = 0; i < tier.Items.Length; i++)
            {
                string name = tier.Items[i];
                if (DodgeUniqueItems.Contains(name))
                {
                    if (acquired != null && acquired.Contains(name))
                    {
                        ownedUniques.Add(string.Format("{0}(已得)", name));
                    }
                    else
                    {
                        unownedUniques.Add(name);
                    }
                }
                else
                {
                    consumables.Add(name);
                }
            }

            List<string> parts = new List<string>();
            if (unownedUniques.Count > 0)
            {
                parts.Add("未得限定：" + string.Join("、", unownedUniques.ToArray()));
            }
            if (ownedUniques.Count > 0)
            {
                parts.Add("已得限定：<color=#7A6D5C>" + string.Join("、", ownedUniques.ToArray()) + "</color>");
            }
            if (consumables.Count > 0)
            {
                parts.Add("常驻：" + string.Join("、", consumables.ToArray()));
            }

            return string.Join("  |  ", parts.ToArray());
        }

        public static string FormatWhacAMoleUniqueChecklist(HashSet<string> acquired)
        {
            List<string> tokens = new List<string>(WhacAMoleUniqueItems.Length);
            for (int i = 0; i < WhacAMoleUniqueItems.Length; i++)
            {
                string name = WhacAMoleUniqueItems[i];
                bool has = acquired != null && acquired.Contains(name);
                tokens.Add(has ? string.Format("{0}(已得)", name) : string.Format("{0}(未得)", name));
            }
            return string.Join("  ·  ", tokens.ToArray());
        }

        public const string LeizhenSwordManualName = "雷震剑法秘籍";

        /// <summary>
        /// Builds the weighted DodgeUI reward pool:
        /// - When prioritizeUniques is true and at least one unowned unique exists in candidates,
        ///   consumables are excluded so the run always awards an unowned unique.
        /// - Applies leizhenWeight (clamped 1..10) to 雷震剑法秘籍 when it is in the active pool.
        /// </summary>
        public static List<string> BuildWeightedDodgePool(
            string[] candidates,
            HashSet<string> acquired,
            bool prioritizeUniques,
            int leizhenWeight)
        {
            List<string> pool = new List<string>();
            if (candidates == null || candidates.Length == 0)
            {
                return pool;
            }

            List<string> unownedUniques = new List<string>();
            List<string> fallbackAll = new List<string>();
            for (int i = 0; i < candidates.Length; i++)
            {
                string name = candidates[i];
                if (string.IsNullOrEmpty(name)) continue;

                bool isUnique = DodgeUniqueItems.Contains(name);
                bool owned = acquired != null && acquired.Contains(name);
                if (isUnique && !owned)
                {
                    unownedUniques.Add(name);
                    fallbackAll.Add(name);
                }
                else if (!isUnique)
                {
                    fallbackAll.Add(name);
                }
            }

            List<string> active = (prioritizeUniques && unownedUniques.Count > 0) ? unownedUniques : fallbackAll;
            int clampedWeight = Math.Max(1, Math.Min(10, leizhenWeight));

            for (int i = 0; i < active.Count; i++)
            {
                string name = active[i];
                int copies = string.Equals(name, LeizhenSwordManualName, StringComparison.Ordinal) ? clampedWeight : 1;
                for (int c = 0; c < copies; c++)
                {
                    pool.Add(name);
                }
            }

            return pool;
        }
    }
}
