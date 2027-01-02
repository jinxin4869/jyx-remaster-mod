using System;

namespace JyxRemasterMod.Logic
{
    /// <summary>
    /// Pure-C# catalog and constants for v0.9.18 guest hero &amp; breakthrough events:
    /// 1. 宇文逸 (逸剑风云决) Wudang Chunyang / Taiji event -> 纯阳无极功 MaxLevel+1, 残章×1, recruit 宇文逸 + peak Boss fight.
    /// 2. 葵花参悟 3-battle no-mid-save gauntlet at 黑木崖 -> 葵花宝典 MaxLevel+1, 残章×1, 元宝+3.
    /// 3. 东方未明 (侠客风云传) event at 杭州 -> 正派 recruit (with _v2 portrait switch) / 邪派 challenge / peak Boss fight.
    /// </summary>
    public static class GuestHeroEventsLogic
    {
        // Role keys
        public const string YuwenyiRoleKey = "宇文逸";
        public const string YuwenyiBossRoleKey = "宗师宇文逸";
        public const string DongfangWeimingRoleKey = "东方未明";
        public const string DongfangWeimingEvilRoleKey = "邪派东方未明";
        public const string DongfangWeimingBossRoleKey = "宗师东方未明";

        // Portrait resource keys -> Mod/Heads/<file>.png
        public static readonly string[][] PortraitResources =
        {
            new[] { "头像.宇文逸", "Heads/mod_yuwenyi" },
            new[] { "头像.宗师宇文逸", "Heads/mod_yuwenyi_boss" },
            new[] { "头像.东方未明", "Heads/mod_dongfangweiming" },
            new[] { "头像.邪派东方未明", "Heads/mod_dongfangweiming_evil" },
            new[] { "头像.宗师东方未明", "Heads/mod_dongfangweiming_boss" }
        };

        // Story keys
        public const string YuwenyiEntryStory = "mod_yuwenyi_chunyang_entry";
        public const string YuwenyiQuiz1Story = "mod_yuwenyi_quiz1";
        public const string YuwenyiQuiz2Story = "mod_yuwenyi_quiz2";
        public const string YuwenyiQuiz3Story = "mod_yuwenyi_quiz3";
        public const string YuwenyiTrialStory = "mod_yuwenyi_wudang_trial";
        public const string YuwenyiWinStory = "mod_yuwenyi_wudang_win";
        public const string YuwenyiBossStory = "mod_yuwenyi_boss_entry";
        public const string YuwenyiBossWinStory = "mod_yuwenyi_boss_win";

        public const string KuihuaEntryStory = "mod_kuihua_sanguo_entry";
        public const string KuihuaB1Story = "mod_kuihua_sanguo_b1";
        public const string KuihuaB2Story = "mod_kuihua_sanguo_b2";
        public const string KuihuaB3Story = "mod_kuihua_sanguo_b3";
        public const string KuihuaWinStory = "mod_kuihua_sanguo_win";

        public const string WeimingEntryStory = "mod_weiming_hangzhou_entry";
        public const string WeimingGoodBattleStory = "mod_weiming_good_battle";
        public const string WeimingGoodWinStory = "mod_weiming_good_win";
        public const string WeimingEvilBattleStory = "mod_weiming_evil_battle";
        public const string WeimingEvilWinStory = "mod_weiming_evil_win";
        public const string WeimingBossBattleStory = "mod_weiming_boss_battle";
        public const string WeimingBossWinStory = "mod_weiming_boss_win";

        // Battle keys
        public const string YuwenyiTrialBattleKey = "mod_yuwenyi_wudang_battle";
        public const string YuwenyiBossBattleKey = "mod_yuwenyi_boss_battle";
        public const string KuihuaB1Key = "mod_kuihua_sanguo_b1";
        public const string KuihuaB2Key = "mod_kuihua_sanguo_b2";
        public const string KuihuaB3Key = "mod_kuihua_sanguo_b3";
        public const string WeimingGoodBattleKey = "mod_weiming_good_battle";
        public const string WeimingEvilBattleKey = "mod_weiming_evil_battle";
        public const string WeimingBossBattleKey = "mod_weiming_boss_battle";

        public static bool IsCorrectWudangQuizAnswer(int questionIndex, int selectedOption)
        {
            // Q0 (刚柔): option 1 (以柔克刚，圆转不息)
            // Q1 (阴阳): option 0 (阴阳相济，纯阳为体)
            // Q2 (道武): option 2 (道法自然，无为而治)
            switch (questionIndex)
            {
                case 0: return selectedOption == 1;
                case 1: return selectedOption == 0;
                case 2: return selectedOption == 2;
                default: return false;
            }
        }
    }
}
