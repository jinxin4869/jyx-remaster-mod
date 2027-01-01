using System;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure UI text-scaling calculations for the global font-size switcher (标准 / 较大 / 超大).
    /// </summary>
    public static class UiTextScaleCalculator
    {
        public const int ModeStandard = 0;
        public const int ModeLarge = 1;
        public const int ModeExtraLarge = 2;

        public static int NormalizeMode(int mode)
        {
            if (mode < ModeStandard)
            {
                return ModeStandard;
            }
            if (mode > ModeExtraLarge)
            {
                return ModeExtraLarge;
            }
            return mode;
        }

        public static float GetMultiplier(int mode)
        {
            switch (NormalizeMode(mode))
            {
                case ModeLarge:
                    return 1.15f;
                case ModeExtraLarge:
                    return 1.28f;
                default:
                    return 1.00f;
            }
        }

        public static string GetModeLabel(int mode)
        {
            switch (NormalizeMode(mode))
            {
                case ModeLarge:
                    return "较大";
                case ModeExtraLarge:
                    return "超大";
                default:
                    return "标准";
            }
        }

        public static int ComputeScaledFontSize(int baseFontSize, int mode, int minSize = 12, int maxSize = 48)
        {
            if (baseFontSize <= 0)
            {
                return minSize;
            }

            float mult = GetMultiplier(mode);
            int scaled = (int)Math.Round(baseFontSize * mult);
            if (scaled < minSize)
            {
                return minSize;
            }
            if (scaled > maxSize)
            {
                return maxSize;
            }
            return scaled;
        }
    }
}
