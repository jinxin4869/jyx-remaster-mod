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
    /// Pure-C# logic for Battle HUD (v0.9.0 Plan 1 Minimal):
    /// - 2-boost speed cycle: Stage 0 = 1.8x (OFF), Stage 1 = 3.0x, Stage 2 = 4.5x (or configured fast scale).
    /// - Compact overhead non-hover buff/debuff formatting with remaining rounds (debuffs prioritized first).
    /// - Detailed hover tooltip formatting with remaining rounds.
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

        /// <summary>
        /// Formats compact non-hover overhead buff text (debuffs first in coral-red, buffs in warm gold).
        /// Example: "&lt;color=#FF8273&gt;中毒4(3)&lt;/color&gt; &lt;color=#FCE076&gt;攻强3(2)&lt;/color&gt;"
        /// </summary>
        public static string FormatOverheadBuffText(IList<BuffHudSnapshot> buffs, int maxDisplayed = 4)
        {
            if (buffs == null || buffs.Count == 0)
            {
                return string.Empty;
            }

            List<BuffHudSnapshot> ordered = new List<BuffHudSnapshot>(buffs.Count);
            for (int i = 0; i < buffs.Count; i++)
            {
                if (buffs[i].IsDebuff) ordered.Add(buffs[i]);
            }
            for (int i = 0; i < buffs.Count; i++)
            {
                if (!buffs[i].IsDebuff) ordered.Add(buffs[i]);
            }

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
        /// Formats detailed hover tooltip buff lines including remaining turns.
        /// Example: "&lt;color='yellow'&gt;攻击强化 3（剩2回）&lt;/color&gt;"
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
    }
}
