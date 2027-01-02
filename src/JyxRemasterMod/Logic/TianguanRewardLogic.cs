using System;
using System.Collections.Generic;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure-C# selection logic for guaranteed Tianguan token ("令 / 之证") drops upon
    /// clearing all 5 stages of 天关【江湖异人】 while keeping all vanilla probability drops intact.
    /// </summary>
    public static class TianguanRewardLogic
    {
        public const string JianghuYirenTowerKey = "江湖异人";

        /// <summary>
        /// Ordered list of the 5 unlockable Tianguan certificate ("令 / 之证") items in items.xml.
        /// </summary>
        public static readonly string[] AllTianguanTokens =
        {
            "天关.决战光明顶之证",
            "天关.林平之的复仇",
            "天关.血战少室山",
            "天关.炼狱之证",
            "天关.越女剑"
        };

        /// <summary>
        /// Picks guaranteed Tianguan token(s) to award on a full clear of 天关【江湖异人】.
        /// - Prioritizes tokens the player does not currently own (inventory, chest, or already rolled this run).
        /// - If grantAllUnowned is true, returns all missing tokens; otherwise returns the first missing token.
        /// - If the player already owns all 5 tokens, returns 1 deterministic token from AllTianguanTokens.
        /// </summary>
        public static string[] PickGuaranteedTokens(
            Func<string, bool> isTokenOwned,
            bool grantAllUnowned,
            int fallbackIndex = 0)
        {
            Func<string, bool> owned = isTokenOwned ?? (_ => false);
            List<string> unowned = new List<string>(AllTianguanTokens.Length);
            for (int i = 0; i < AllTianguanTokens.Length; i++)
            {
                string token = AllTianguanTokens[i];
                if (!owned(token))
                {
                    unowned.Add(token);
                }
            }

            if (unowned.Count > 0)
            {
                if (grantAllUnowned)
                {
                    return unowned.ToArray();
                }
                return new[] { unowned[0] };
            }

            int idx = Math.Abs(fallbackIndex) % AllTianguanTokens.Length;
            return new[] { AllTianguanTokens[idx] };
        }

        /// <summary>
        /// Maps the 4 vanilla Tianguan towers whose &lt;nick&gt; tags were omitted in towers.xml
        /// back to their exact achievement keys defined in resource.xml.
        /// </summary>
        public static string GetClearAchievementNick(string towerKey)
        {
            if (string.IsNullOrEmpty(towerKey))
            {
                return null;
            }

            switch (towerKey)
            {
                case "决战光明顶": return "决战光明顶";
                case "林平之的复仇": return "林平之复仇";
                case "血战少室山": return "血战少林";
                case "越女剑": return "越女传奇";
                default: return null;
            }
        }
    }
}
