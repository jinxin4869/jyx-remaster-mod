using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace JyxRemasterMod.Logic
{
    public struct BuffHudSnapshot
    {
        public string Name;
        public int Level;
        public int LeftRound;
        public bool IsDebuff;

        public BuffHudSnapshot(string name, int level, int leftRound, bool isDebuff)
        {
            Name = name ?? string.Empty;
            Level = level;
            LeftRound = leftRound;
            IsDebuff = isDebuff;
        }
    }

    /// <summary>
    /// Pure-C# logic for Battle HUD:
    /// - 2-boost speed cycle: Stage 0 = 1.8x (OFF), Stage 1 = 3.0x, Stage 2 = 4.5x (or configured fast scale).
    /// - Mix 1+3 Seal-Stamp Monogram Chips (1-char Song seal + turn counter stacked vertically right of HP/MP bar).
    /// - World A Xuan-paper hover tooltip lines with full buff name, level, remaining turns, and concise effect explanation.
    /// </summary>
    public static class BattleHudLogic
    {
        public const float BaseSpeedScale = 1.8f;
        public const float BoostStage1Scale = 3.0f;
        public const float DefaultBoostStage2Scale = 4.5f;

        public const int StageNormal = 0;
        public const int StageFast1 = 1;
        public const int StageFast2 = 2;

        private static readonly Dictionary<string, string> ShortBuffNames = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "攻击强化", "攻强" },
            { "攻击弱化", "攻弱" },
            { "防御强化", "防强" },
            { "神速攻击", "神速" },
            { "左右互搏", "互搏" },
            { "诸般封印", "封印" },
            { "伤害加深", "易伤" },
            { "魔神降临", "魔神" },
            { "不动明王", "明王" },
            { "圣战", "圣战" },
            { "破甲", "破甲" },
            { "中毒", "中毒" },
            { "缓速", "缓速" },
            { "内伤", "内伤" },
            { "重伤", "重伤" },
            { "封穴", "封穴" },
            { "晕眩", "晕眩" },
            { "定身", "定身" },
            { "麻痹", "麻痹" },
            { "致盲", "致盲" },
            { "恢复", "恢复" },
            { "集气", "集气" },
            { "护盾", "护盾" },
            { "飘渺", "飘渺" },
            { "神行", "神行" },
            { "醉酒", "醉酒" },
            { "烈焰", "烈焰" }
        };

        private static readonly Dictionary<string, string> SingleCharSealGlyphs = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            // Debuffs (Crimson Seal)
            { "伤害加深", "伤" },
            { "内伤", "内" },
            { "重伤", "重" },
            { "中毒", "毒" },
            { "缓速", "缓" },
            { "封穴", "封" },
            { "诸般封印", "禁" },
            { "晕眩", "晕" },
            { "定身", "定" },
            { "麻痹", "麻" },
            { "致盲", "盲" },
            { "攻击弱化", "弱" },
            { "破甲", "破" },
            { "烈焰", "焰" },
            // Buffs (Celadon-Gold Seal)
            { "恢复", "回" },
            { "攻击强化", "攻" },
            { "防御强化", "防" },
            { "神速攻击", "速" },
            { "集气", "气" },
            { "护盾", "盾" },
            { "左右互搏", "搏" },
            { "魔神降临", "魔" },
            { "不动明王", "明" },
            { "圣战", "圣" },
            { "飘渺", "渺" },
            { "神行", "行" },
            { "醉酒", "醉" }
        };

        private static readonly Dictionary<string, string> BuffEffectHints = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "伤害加深", "所受伤害增加" },
            { "内伤", "回合损失气血内力" },
            { "重伤", "受疗降低且易受暴击" },
            { "中毒", "每回合按层数掉血" },
            { "缓速", "集气速度降低" },
            { "封穴", "封禁武功施展" },
            { "诸般封印", "封印部分武学天赋" },
            { "晕眩", "本回合无法行动" },
            { "定身", "无法移动位置" },
            { "麻痹", "行动与集气受阻" },
            { "致盲", "攻击命中率下降" },
            { "攻击弱化", "造成伤害降低" },
            { "破甲", "防御减伤降低" },
            { "烈焰", "持续灼烧扣血" },
            { "恢复", "每回合回复生命" },
            { "攻击强化", "造成伤害提升" },
            { "防御强化", "所受伤害降低" },
            { "神速攻击", "大幅加快集气" },
            { "集气", "提升集气效率" },
            { "护盾", "护体吸收伤害" },
            { "左右互搏", "概率触发连击" },
            { "魔神降临", "伤害暴击大幅强化" },
            { "不动明王", "大幅减伤抗控制" },
            { "圣战", "攻防战意强化" },
            { "飘渺", "闪避与减伤提升" },
            { "神行", "移动范围提升" },
            { "醉酒", "暴击与闪避变化" }
        };

        public static int NormalizeStage(int stage)
        {
            if (stage <= StageNormal) return StageNormal;
            if (stage >= StageFast2) return StageFast2;
            return StageFast1;
        }

        public static int CycleNextStage(int currentStage)
        {
            int s = NormalizeStage(currentStage);
            return (s + 1) % 3;
        }

        public static float ResolveStage2Scale(float configuredFastScale)
        {
            if (configuredFastScale > 3.5f && configuredFastScale <= 10.0f)
            {
                return configuredFastScale;
            }
            return DefaultBoostStage2Scale;
        }

        public static float GetTimeScaleForStage(int stage, float configuredFastScale)
        {
            int s = NormalizeStage(stage);
            if (s == StageNormal) return BaseSpeedScale;
            if (s == StageFast1) return BoostStage1Scale;
            return ResolveStage2Scale(configuredFastScale);
        }

        public static string FormatSpeedLabel(int stage, float configuredFastScale)
        {
            float scale = GetTimeScaleForStage(stage, configuredFastScale);
            return string.Format(CultureInfo.InvariantCulture, "倍速 {0:0.0}x", scale);
        }

        public static string FormatCompactSpeedLabel(int stage, float configuredFastScale)
        {
            int s = NormalizeStage(stage);
            float scale = GetTimeScaleForStage(s, configuredFastScale);
            return s == StageNormal
                ? string.Format(CultureInfo.InvariantCulture, "{0:0.0}x", scale)
                : string.Format(CultureInfo.InvariantCulture, "» {0:0.0}x", scale);
        }

        public static string AbbreviateBuffName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            string mapped;
            if (ShortBuffNames.TryGetValue(name, out mapped))
            {
                return mapped;
            }

            return name.Length > 2 ? name.Substring(0, 2) : name;
        }

        public static string GetSingleCharSealGlyph(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "态";
            }

            string glyph;
            if (SingleCharSealGlyphs.TryGetValue(name, out glyph))
            {
                return glyph;
            }

            return name.Substring(0, 1);
        }

        public static string GetBuffEffectHint(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            string hint;
            return BuffEffectHints.TryGetValue(name, out hint) ? hint : string.Empty;
        }

        public static List<BuffHudSnapshot> OrderBuffsForDisplay(IList<BuffHudSnapshot> buffs)
        {
            List<BuffHudSnapshot> ordered = new List<BuffHudSnapshot>();
            if (buffs == null || buffs.Count == 0)
            {
                return ordered;
            }

            for (int i = 0; i < buffs.Count; i++)
            {
                if (buffs[i].IsDebuff) ordered.Add(buffs[i]);
            }
            for (int i = 0; i < buffs.Count; i++)
            {
                if (!buffs[i].IsDebuff) ordered.Add(buffs[i]);
            }
            return ordered;
        }

        /// <summary>
        /// Formats compact non-hover overhead buff text (legacy text helper kept for backwards compatibility).
        /// </summary>
        public static string FormatOverheadBuffText(IList<BuffHudSnapshot> buffs, int maxDisplayed = 4)
        {
            if (buffs == null || buffs.Count == 0)
            {
                return string.Empty;
            }

            List<BuffHudSnapshot> ordered = OrderBuffsForDisplay(buffs);
            int limit = maxDisplayed > 0 ? Math.Min(ordered.Count, maxDisplayed) : ordered.Count;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < limit; i++)
            {
                if (i > 0) sb.Append(" ");
                BuffHudSnapshot b = ordered[i];
                string shortName = AbbreviateBuffName(b.Name);
                string colorHex = b.IsDebuff ? "#FF8273" : "#FCE076";
                string lvPart = b.Level > 0 ? b.Level.ToString(CultureInfo.InvariantCulture) : string.Empty;
                string roundPart = b.LeftRound > 0
                    ? string.Format(CultureInfo.InvariantCulture, "({0})", b.LeftRound)
                    : string.Empty;
                sb.AppendFormat("<color={0}>{1}{2}{3}</color>", colorHex, shortName, lvPart, roundPart);
            }

            if (ordered.Count > limit)
            {
                sb.AppendFormat(" <color=#E6DAC0>+{0}</color>", ordered.Count - limit);
            }

            return sb.ToString();
        }

        /// <summary>
        /// Formats detailed hover tooltip buff lines including remaining turns (dark-theme rich text).
        /// </summary>
        public static string FormatTooltipBuffText(IList<BuffHudSnapshot> buffs)
        {
            if (buffs == null || buffs.Count == 0)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < buffs.Count; i++)
            {
                if (i > 0) sb.Append("\n");
                BuffHudSnapshot b = buffs[i];
                string colorName = b.IsDebuff ? "red" : "yellow";
                string lvPart = b.Level > 0 ? (" " + b.Level.ToString(CultureInfo.InvariantCulture)) : string.Empty;
                string roundPart = b.LeftRound > 0
                    ? string.Format(CultureInfo.InvariantCulture, "（剩{0}回）", b.LeftRound)
                    : string.Empty;
                sb.AppendFormat("<color='{0}'>{1}{2}{3}</color>", colorName, b.Name, lvPart, roundPart);
            }
            return sb.ToString();
        }

        /// <summary>
        /// Formats high-contrast World A Xuan-paper hover tooltip lines with full buff name, level,
        /// remaining rounds, and a concise 1-phrase gameplay effect reminder.
        /// </summary>
        public static string FormatXuanPaperTooltipBuffText(IList<BuffHudSnapshot> buffs)
        {
            if (buffs == null || buffs.Count == 0)
            {
                return string.Empty;
            }

            List<BuffHudSnapshot> ordered = OrderBuffsForDisplay(buffs);
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < ordered.Count; i++)
            {
                if (i > 0) sb.Append("\n");
                BuffHudSnapshot b = ordered[i];
                // Deep cinnabar for debuffs, deep celadon-jade for buffs (high contrast on #E6DAC0 Xuan paper)
                string colorHex = b.IsDebuff ? "#9E2B22" : "#225C44";
                string lvPart = b.Level > 0 ? (" " + b.Level.ToString(CultureInfo.InvariantCulture)) : string.Empty;
                string roundPart = b.LeftRound > 0
                    ? string.Format(CultureInfo.InvariantCulture, "（剩{0}回）", b.LeftRound)
                    : string.Empty;
                string hint = GetBuffEffectHint(b.Name);
                string hintPart = !string.IsNullOrEmpty(hint) ? (" · " + hint) : string.Empty;
                sb.AppendFormat("<color={0}>● {1}{2}{3}</color><color=#5E4E3C>{4}</color>",
                    colorHex, b.Name, lvPart, roundPart, hintPart);
            }
            return sb.ToString();
        }
    }
}
