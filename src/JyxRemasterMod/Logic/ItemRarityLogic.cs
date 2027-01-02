using System;

namespace JyxRemasterMod.Logic
{
    public sealed class ItemRarityStyle
    {
        public int TriggerCount { get; }
        public string SealGlyph { get; }
        public string TierLabel { get; }
        public string ColorHex { get; }
        public bool ShowSealStamp { get; }
        public bool UseGoldBorder { get; }

        public ItemRarityStyle(
            int triggerCount,
            string sealGlyph,
            string tierLabel,
            string colorHex,
            bool showSealStamp,
            bool useGoldBorder)
        {
            TriggerCount = triggerCount;
            SealGlyph = sealGlyph;
            TierLabel = tierLabel;
            ColorHex = colorHex;
            ShowSealStamp = showSealStamp;
            UseGoldBorder = useGoldBorder;
        }
    }

    /// <summary>
    /// World A (宋版書閣 · 宣紙墨韻) Rarity &amp; 6-Slot Affix System (v0.9.20):
    /// - Impeccable Design Director choice: quiet commons (no stamp at 0 triggers),
    ///   single woodblock seal stamp (精/良/稀/绝/神) matching the v0.9.12 Battle Buff HUD grammar,
    ///   and high-contrast mineral-pigment ink colors calibrated for Xuan paper (#E6DAC0).
    /// - Expands maximum random affix slots (AdditionTriggers) from 4 -> 6 in R11+ breakthrough.
    /// </summary>
    public static class ItemRarityLogic
    {
        public const int VanillaMaxAffixSlots = 4;
        public const int BreakthroughMaxAffixSlots = 6;

        public static int GetMaxAffixSlots(int round, bool hasHiddenBossClear, bool expandSlotsEnabled)
        {
            if (expandSlotsEnabled && hasHiddenBossClear && round >= LevelBreakthroughLogic.Tier1Round)
            {
                return BreakthroughMaxAffixSlots;
            }
            return VanillaMaxAffixSlots;
        }

        public static ItemRarityStyle GetStyle(int additionTriggerCount, string itemName = null)
        {
            // 100-achievement memorial heirloom always displays as Mythic (神)
            if (string.Equals(itemName, AchievementLegacyBonusLogic.HeirloomItemName, StringComparison.Ordinal))
            {
                return new ItemRarityStyle(Math.Max(6, additionTriggerCount), "神", "神话", "#9E2B22", true, true);
            }

            int c = Math.Max(0, additionTriggerCount);
            if (c >= 5)
            {
                return new ItemRarityStyle(c, "神", "神话", "#9E2B22", true, true);
            }
            if (c == 4)
            {
                return new ItemRarityStyle(c, "绝", "绝世", "#5C2A73", true, true);
            }
            if (c == 3)
            {
                return new ItemRarityStyle(c, "稀", "稀有", "#9A4D0D", true, true);
            }
            if (c == 2)
            {
                return new ItemRarityStyle(c, "良", "良品", "#225C44", true, false);
            }
            if (c == 1)
            {
                return new ItemRarityStyle(c, "精", "精良", "#1D4D6B", true, false);
            }
            return new ItemRarityStyle(0, string.Empty, "凡品", "#5E4E3C", false, false);
        }

        public static string FormatDetailTitle(string itemName, int additionTriggerCount)
        {
            string nm = itemName ?? string.Empty;
            return additionTriggerCount > 0
                ? string.Format("{0} +{1}", nm, additionTriggerCount)
                : nm;
        }

        public static string FormatDetailSlotSummary(string baseTypeStr, int additionTriggerCount, int maxSlots)
        {
            ItemRarityStyle st = GetStyle(additionTriggerCount);
            return string.Format("{0}【{1}】・词条 {2}/{3}", baseTypeStr ?? string.Empty, st.TierLabel, additionTriggerCount, maxSlots);
        }
    }
}
