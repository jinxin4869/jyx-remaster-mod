using System;

namespace JyxRemasterMod.Logic
{
    public enum AchievementFilterMode
    {
        All = 0,
        Missing = 1,
        Unlocked = 2
    }

    /// <summary>
    /// Pure-C# helper that provides concise, spoiler-safe unlock condition hints
    /// for achievements in the clickable Achievement panel (especially missing ones).
    /// </summary>
    public static class AchievementHintLogic
    {
        public static bool MatchesFilter(bool isUnlocked, AchievementFilterMode mode)
        {
            if (mode == AchievementFilterMode.Missing) return !isUnlocked;
            if (mode == AchievementFilterMode.Unlocked) return isUnlocked;
            return true;
        }

        public static string GetActionableHint(string nick, string resourceDescription)
        {
            if (string.IsNullOrEmpty(nick))
            {
                return "暂无说明。";
            }

            switch (nick)
            {
                // Tianguan 4 (fixed in v0.9.13)
                case "决战光明顶": return "【天关】持有「天关.决战光明顶之证」挑战并通关即可解锁。";
                case "林平之复仇": return "【天关】持有「天关.林平之的复仇」挑战并通关即可解锁。";
                case "血战少林": return "【天关】持有「天关.血战少室山」挑战并通关即可解锁。";
                case "越女传奇": return "【天关】持有「天关.越女剑」击败阿青即可解锁（同时必掉越女剑法秘籍）。";

                // Sect joining (fast, no battle)
                case "古墓弟子": return "【开局门派】在南贤门派选择画面选择「古墓派」即可立即解锁。";
                case "大轮弟子": return "【开局门派】在南贤门派选择画面选择「大轮寺」即可立即解锁。";
                case "星宿门人": return "【开局门派】在南贤门派选择画面选择「星宿派」即可立即解锁。";
                case "血刀门人": return "【开局门派】在南贤门派选择画面选择「血刀门」即可立即解锁。";
                case "俗家弟子": return "【开局门派】选择「少林派」，入门对话选第2项（拯救天下苍生）即可解锁。";
                case "黑衣墨道": return "【主线分支】在主线后期事件中选择加入黑衣教。";

                // Hidden titles newly registered in v0.9.15
                case "侠客行": return "【侠客岛】参透石壁《侠客行》并领悟太玄神功。";
                case "全真高手": return "【全真教】拜入全真教后，在门内比武大校中获胜。";
                case "重阳祖师": return "【全真教】持有重阳遗剑，完成全真教真九阴正线试炼。";
                case "画地为牢": return "【武当派】推进武当支线，在卓一航剧情中点化其悟得坐忘无我。";
                case "血刀高手": return "【血刀门】拜入血刀门后，在门内比武中获得第一名。";
                case "血海魔功": return "【血刀门】拜入血刀门后，完成血刀老祖指派的狄云任务。";
                case "金刚伏魔圈": return "【倚天屠龙】随张无忌闯少林破金刚伏魔圈，劝阻少林援兵。";
                case "玄火圣使": return "【新门派】拜入南疆「玄火教总坛」并通过出师试炼。";
                case "六扇金章": return "【新门派】拜入京畿「六扇门总衙」并通过刘雄总捕头出师考核。";

                // MOD expansion achievements
                case "武道大会天下第一": return "【离线武道大会】连破VIP5至VIP1共五段突破三连战，登顶Rank 1。";
                case "御前红人": return "【鹿鼎记支线】完成朝廷线剧情，协助康熙平定神龙岛风波。";
                case "神龙教主": return "【鹿鼎记支线】完成神龙岛线剧情，执掌神龙教。";

                // Notable early / easy side-quest achievements
                case "铁剑传人": return "【碧血剑】携袁承志与温青青到华山仙境，在穆人清切磋中战败即可解锁。";
                case "长安一梦": return "【长安支线】女主未在队时，前往长安西市与民女对话推进梦境剧情。";
                case "双刀之谜": return "【鸳鸯刀邪线】携韦小宝推进风陵渡→西夏酒楼→佛山镇小孩剧情。";
                case "闪电毒貂": return "【天龙支线】钟灵在队且「黑暗的阴影」后、「紧急1」前，在大理树林触发。";
            }

            if (!string.IsNullOrEmpty(resourceDescription))
            {
                return "达成条件：" + resourceDescription;
            }
            return "推进对应主线或门派支线即可解锁。";
        }
    }
}
