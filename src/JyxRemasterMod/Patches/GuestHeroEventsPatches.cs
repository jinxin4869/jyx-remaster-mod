using System;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.18 Guest Heroes &amp; Breakthrough Story Events:
    /// 1. 宇文逸 (武当派): 3-question Taiji/Chunyang quiz + Wudang trial -> 纯阳无极功 MaxLevel+1, 残章×1, recruit 宇文逸; plus R2+ peak boss 宗师宇文逸.
    /// 2. 葵花参悟 (黑木崖): 3-battle no-mid-save gauntlet (心魔 -> 任我行/向问天 -> 强化东方不败) -> 葵花宝典 MaxLevel+1, 残章×1, 元宝+3.
    /// 3. 东方未明 (杭州): 正派 recruit (with _v2 portrait switch) / 邪派 challenge / R2+ peak boss 宗师东方未明.
    /// </summary>
    [HarmonyPatch]
    internal static class GuestHeroEventsPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlGuestEventsPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableGuestHeroAndBreakthroughEvents.Value
                || string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (string.Equals(url, "resource", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchResourceXml(__result);
            }
            else if (string.Equals(url, "roles", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchRolesXml(__result);
            }
            else if (string.Equals(url, "battles", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchBattlesXml(__result);
            }
            else if (string.Equals(url, "storys", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchStorysXml(__result);
            }
            else if (string.Equals(url, "maps", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchMapsXml(__result);
            }
        }

        private static string PatchResourceXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                for (int i = 0; i < GuestHeroEventsLogic.PortraitResources.Length; i++)
                {
                    string key = GuestHeroEventsLogic.PortraitResources[i][0];
                    string val = GuestHeroEventsLogic.PortraitResources[i][1];
                    if (root.SelectSingleNode("resource[@key='" + key + "']") == null)
                    {
                        XmlElement el = doc.CreateElement("resource");
                        el.SetAttribute("key", key);
                        el.SetAttribute("value", val);
                        el.SetAttribute("icon", string.Empty);
                        root.AppendChild(el);
                        added++;
                    }
                }
                return added > 0 ? doc.OuterXml : xml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[GuestEvents] resource.xml patch failed: " + ex.Message);
                return xml;
            }
        }

        private static string PatchRolesXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                added += EnsureRole(doc, root, GuestHeroEventsLogic.YuwenyiRoleKey, "头像.宇文逸", "jianke_bai", 18, 95, 110, 95, 95, 100, 105, 80, 120, 70, 70,
                    new[] { "太极剑", "武当心法" },
                    new[] { new[] { "太极剑", "12" }, new[] { "太极拳", "10" }, new[] { "武当剑法", "10" } },
                    new[] { new[] { "纯阳无极功", "10", "1" }, new[] { "太极神功", "10", "0" } },
                    "阴阳#剑法增益");

                added += EnsureRole(doc, root, GuestHeroEventsLogic.YuwenyiBossRoleKey, "头像.宗师宇文逸", "jianke_lv", 30, 160, 165, 150, 155, 145, 165, 120, 180, 100, 100,
                    null,
                    new[] { new[] { "太极剑", "20" }, new[] { "独孤九剑", "18" }, new[] { "太极拳", "18" } },
                    new[] { new[] { "纯阳无极功", "20", "1" }, new[] { "太极神功", "18", "0" } },
                    "阴阳#剑神#无尽斗志");

                added += EnsureRole(doc, root, GuestHeroEventsLogic.DongfangWeimingRoleKey, "头像.东方未明", "xiake", 18, 105, 100, 100, 90, 110, 95, 110, 95, 95, 90,
                    null,
                    new[] { new[] { "野球拳", "12" }, new[] { "打狗棒法", "10" }, new[] { "逍遥剑法", "10" } },
                    new[] { new[] { "小无相功", "10", "1" }, new[] { "北冥神功", "10", "0" } },
                    "草头百姓#异世人");

                added += EnsureRole(doc, root, GuestHeroEventsLogic.DongfangWeimingEvilRoleKey, "头像.邪派东方未明", "xiake", 25, 145, 140, 130, 120, 135, 130, 150, 120, 130, 110,
                    null,
                    new[] { new[] { "野球拳", "16" }, new[] { "玄冥神掌", "15" }, new[] { "辟邪剑法", "15" } },
                    new[] { new[] { "化功大法", "16", "1" }, new[] { "九阴神功", "14", "0" } },
                    "阴毒#嗜血狂魔#异世人");

                added += EnsureRole(doc, root, GuestHeroEventsLogic.DongfangWeimingBossRoleKey, "头像.宗师东方未明", "xiake", 30, 175, 165, 160, 155, 165, 155, 175, 155, 155, 140,
                    null,
                    new[] { new[] { "野球拳", "20" }, new[] { "降龙十八掌", "18" }, new[] { "独孤九剑", "18" } },
                    new[] { new[] { "太玄神功", "20", "1" }, new[] { "北冥神功", "18", "0" } },
                    "草头百姓#无尽斗志#心眼通明");

                return added > 0 ? doc.OuterXml : xml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[GuestEvents] roles.xml patch failed: " + ex.Message);
                return xml;
            }
        }

        private static string PatchBattlesXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                added += EnsureBattle(doc, root, GuestHeroEventsLogic.YuwenyiTrialBattleKey, "wudang", "音乐.天龙八部.激烈",
                    new[] { new[] { "主角", "1", "2", "1" }, new[] { GuestHeroEventsLogic.YuwenyiRoleKey, "1", "3", "1" } },
                    new[] { new[] { "冲虚道长", "7", "2", "2" }, new[] { "张松溪", "7", "3", "2" } });

                added += EnsureBattle(doc, root, GuestHeroEventsLogic.YuwenyiBossBattleKey, "wudang", "音乐.决战",
                    new[] { new[] { "主角", "1", "2", "1" } },
                    new[] { new[] { GuestHeroEventsLogic.YuwenyiBossRoleKey, "7", "2", "2" } });

                added += EnsureBattle(doc, root, GuestHeroEventsLogic.KuihuaB1Key, "heishui", "音乐.黑暗",
                    new[] { new[] { "主角", "1", "2", "1" } },
                    new[] { new[] { "东方不败", "7", "2", "2" } });

                added += EnsureBattle(doc, root, GuestHeroEventsLogic.KuihuaB2Key, "heishui", "音乐.激烈",
                    new[] { new[] { "主角", "1", "2", "1" } },
                    new[] { new[] { "任我行", "7", "2", "2" }, new[] { "向问天", "7", "3", "2" } });

                added += EnsureBattle(doc, root, GuestHeroEventsLogic.KuihuaB3Key, "heishui", "音乐.决战",
                    new[] { new[] { "主角", "1", "2", "1" } },
                    new[] { new[] { "东方不败", "7", "2", "2" }, new[] { "林平之", "7", "3", "2" } });

                added += EnsureBattle(doc, root, GuestHeroEventsLogic.WeimingGoodBattleKey, "city2", "音乐.逍遥",
                    new[] { new[] { "主角", "1", "2", "1" } },
                    new[] { new[] { GuestHeroEventsLogic.DongfangWeimingRoleKey, "7", "2", "2" } });

                added += EnsureBattle(doc, root, GuestHeroEventsLogic.WeimingEvilBattleKey, "city2", "音乐.激烈",
                    new[] { new[] { "主角", "1", "2", "1" } },
                    new[] { new[] { GuestHeroEventsLogic.DongfangWeimingEvilRoleKey, "7", "2", "2" } });

                added += EnsureBattle(doc, root, GuestHeroEventsLogic.WeimingBossBattleKey, "city2", "音乐.决战",
                    new[] { new[] { "主角", "1", "2", "1" } },
                    new[] { new[] { GuestHeroEventsLogic.DongfangWeimingBossRoleKey, "7", "2", "2" } });

                return added > 0 ? doc.OuterXml : xml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[GuestEvents] battles.xml patch failed: " + ex.Message);
                return xml;
            }
        }

        private static string PatchStorysXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                // ---- 1. 宇文逸 (武当派・纯阳无极功) ----
                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.YuwenyiEntryStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.YuwenyiEntryStory);
                    AppendAction(doc, s, "BACKGROUND", "地图.武当山门");
                    AppendAction(doc, s, "DIALOG", "宇文逸#在下宇文逸，游历至此偶闻武当太极与纯阳之道，愿与少侠切磋印证。");
                    AppendAction(doc, s, "DIALOG", "张三丰#呵呵，远来是客。若能答出老道三问并通过大比，纯阳无极之理便传予尔等。");
                    AppendAction(doc, s, "SELECT", "张三丰#第一问：武当太极讲究什么？#以刚制刚#以柔克刚，圆转不息#先发制人");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiTrialStory, "0");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiQuiz2Story, "1");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiTrialStory, "2");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.YuwenyiQuiz2Story + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.YuwenyiQuiz2Story);
                    AppendAction(doc, s, "SELECT", "张三丰#第二问：纯阳内功之根基在于？#阴阳相济，纯阳为体#焚尽万物#压制经脉");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiQuiz3Story, "0");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiTrialStory, "1");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiTrialStory, "2");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.YuwenyiQuiz3Story + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.YuwenyiQuiz3Story);
                    AppendAction(doc, s, "SELECT", "张三丰#第三问：武学至境为何？#称霸天下#毁尽敌手#道法自然，无为而治");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiTrialStory, "0");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiTrialStory, "1");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiWinStory, "2");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.YuwenyiTrialStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.YuwenyiTrialStory);
                    AppendAction(doc, s, "DIALOG", "宇文逸#既如此，便请少侠与我联手，向两位道长请教太极之道！");
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.YuwenyiTrialBattleKey);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiWinStory, "win");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.YuwenyiWinStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.YuwenyiWinStory);
                    AppendAction(doc, s, "DIALOG", "张三丰#善哉！尔等心境通明，老道便授你【纯阳无极功】突破法门与残章！");
                    AppendAction(doc, s, "MAXLEVEL", "纯阳无极功#1");
                    AppendAction(doc, s, "ITEM", "纯阳无极功残章#1");
                    AppendAction(doc, s, "JOIN", GuestHeroEventsLogic.YuwenyiRoleKey);
                    AppendAction(doc, s, "LOG", "武当山结识宇文逸并获传【纯阳无极功】上限+1与残章×1。");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.YuwenyiBossStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.YuwenyiBossStory);
                    AppendAction(doc, s, "BACKGROUND", "地图.武当山门");
                    AppendAction(doc, s, "DIALOG", "宗师宇文逸#少侠别来无恙！今日我以武当宗师之境全力相迎，请赐教！");
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.YuwenyiBossBattleKey);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.YuwenyiBossWinStory, "win");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.YuwenyiBossWinStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.YuwenyiBossWinStory);
                    AppendAction(doc, s, "DIALOG", "宗师宇文逸#好剑意！这一卷【纯阳无极功残章】与银两8000，归你了！");
                    AppendAction(doc, s, "ITEM", "纯阳无极功残章#1");
                    AppendAction(doc, s, "GET_MONEY", "8000");
                    AppendAction(doc, s, "LOG", "击败【宗师宇文逸】，获纯阳无极功残章×1与银两8000。");
                    root.AppendChild(s);
                }

                // ---- 2. 葵花参悟 3连战 (黑木崖・葵花宝典) ----
                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.KuihuaEntryStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.KuihuaEntryStory);
                    AppendAction(doc, s, "BACKGROUND", "地图.黑木崖");
                    AppendAction(doc, s, "DIALOG", "东方不败#想再进一步参悟《葵花宝典》？须连过三关，中途不得歇息。");
                    AppendAction(doc, s, "SELECT", "主角#是否开启【葵花参悟・三连战】？（无中途存档）#迎战！#暂且作罢");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.KuihuaB1Story, "0");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.KuihuaB1Story + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.KuihuaB1Story);
                    AppendAction(doc, s, "DIALOG", "旁白#第一战：内观幻影・葵花初悟！");
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.KuihuaB1Key);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.KuihuaB2Story, "win");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.KuihuaB2Story + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.KuihuaB2Story);
                    AppendAction(doc, s, "DIALOG", "任我行#第二战：日月精锐・欲夺神功者先过我这一关！");
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.KuihuaB2Key);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.KuihuaB3Story, "win");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.KuihuaB3Story + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.KuihuaB3Story);
                    AppendAction(doc, s, "DIALOG", "东方不败#终战：天人化生・让我看看你究竟悟到几分！");
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.KuihuaB3Key);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.KuihuaWinStory, "win");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.KuihuaWinStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.KuihuaWinStory);
                    AppendAction(doc, s, "DIALOG", "东方不败#哈哈哈哈！不错！《葵花宝典》残章与元宝3枚，便赠予你吧。");
                    AppendAction(doc, s, "MAXLEVEL", "葵花宝典#1");
                    AppendAction(doc, s, "ITEM", "葵花宝典残章#1");
                    AppendAction(doc, s, "YUANBAO", "3");
                    AppendAction(doc, s, "LOG", "突破黑木崖【葵花参悟・三连战】，葵花宝典上限+1并获残章×1与元宝×3。");
                    root.AppendChild(s);
                }

                // ---- 3. 东方未明 (杭州) ----
                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.WeimingEntryStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.WeimingEntryStory);
                    AppendAction(doc, s, "BACKGROUND", "地图.杭州");
                    AppendAction(doc, s, "DIALOG", "东方未明#哟，这位兄弟看着面善！在下东方未明，不知可愿切磋几招？");
                    AppendAction(doc, s, "SELECT", "东方未明#想怎么过招？#正派切磋（胜可结伴同行）#邪派交锋（胜得元宝+悟道丹）#宗师巅峰战（胜得元宝+传承录）#算了");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.WeimingGoodBattleStory, "0");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.WeimingEvilBattleStory, "1");
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.WeimingBossBattleStory, "2");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.WeimingGoodBattleStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.WeimingGoodBattleStory);
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.WeimingGoodBattleKey);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.WeimingGoodWinStory, "win");
                    root.AppendChild(s);
                }
                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.WeimingGoodWinStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.WeimingGoodWinStory);
                    AppendAction(doc, s, "DIALOG", "东方未明#痛快！以后我就跟着兄弟一起闯江湖啦！（可在选项→立绘切换中切换旧版立绘）");
                    AppendAction(doc, s, "JOIN", GuestHeroEventsLogic.DongfangWeimingRoleKey);
                    AppendAction(doc, s, "ITEM", "洗练书#2");
                    AppendAction(doc, s, "LOG", "杭州结识【东方未明】并结伴同行。");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.WeimingEvilBattleStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.WeimingEvilBattleStory);
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.WeimingEvilBattleKey);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.WeimingEvilWinStory, "win");
                    root.AppendChild(s);
                }
                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.WeimingEvilWinStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.WeimingEvilWinStory);
                    AppendAction(doc, s, "DIALOG", "邪派东方未明#哼，算你赢了。这些东西拿去吧。");
                    AppendAction(doc, s, "YUANBAO", "3");
                    AppendAction(doc, s, "ITEM", "武学悟道丹#1");
                    AppendAction(doc, s, "LOG", "击败【邪派东方未明】，获元宝×3与武学悟道丹×1。");
                    root.AppendChild(s);
                }

                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.WeimingBossBattleStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.WeimingBossBattleStory);
                    AppendAction(doc, s, "BATTLE", GuestHeroEventsLogic.WeimingBossBattleKey);
                    AppendResult(doc, s, "story", GuestHeroEventsLogic.WeimingBossWinStory, "win");
                    root.AppendChild(s);
                }
                if (root.SelectSingleNode("story[@name='" + GuestHeroEventsLogic.WeimingBossWinStory + "']") == null)
                {
                    XmlElement s = CreateStory(doc, GuestHeroEventsLogic.WeimingBossWinStory);
                    AppendAction(doc, s, "DIALOG", "宗师东方未明#哈哈，不愧是你！这本【大宗师传承录】和5枚元宝拿好！");
                    AppendAction(doc, s, "YUANBAO", "5");
                    AppendAction(doc, s, "ITEM", "大宗师传承录#1");
                    AppendAction(doc, s, "LOG", "击败【宗师东方未明】，获元宝×5与大宗师传承录×1。");
                    root.AppendChild(s);
                }

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[GuestEvents] storys.xml patch failed: " + ex.Message);
                return xml;
            }
        }

        private static string PatchMapsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                EnsureSubMapUnit(doc, root, "武当派", "宇文逸", GuestHeroEventsLogic.YuwenyiEntryStory, "宇文逸・纯阳无极问答", "头像.宇文逸", "mainStory_神秘剑客1", GuestHeroEventsLogic.YuwenyiWinStory);
                EnsureSubMapUnit(doc, root, "武当派", "宗师宇文逸", GuestHeroEventsLogic.YuwenyiBossStory, "挑战・宗师宇文逸", "头像.宗师宇文逸", GuestHeroEventsLogic.YuwenyiWinStory, GuestHeroEventsLogic.YuwenyiBossWinStory);
                EnsureSubMapUnit(doc, root, "黑木崖下", "葵花参悟", GuestHeroEventsLogic.KuihuaEntryStory, "葵花参悟・三连战", "头像.东方不败", "mainStory_神秘剑客1", GuestHeroEventsLogic.KuihuaWinStory);
                EnsureSubMapUnit(doc, root, "杭州", "东方未明", GuestHeroEventsLogic.WeimingEntryStory, "异界来客・东方未明", "头像.东方未明", "mainStory_黑暗的阴影1", GuestHeroEventsLogic.WeimingBossWinStory);

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null) Plugin.Log.LogError("[GuestEvents] maps.xml patch failed: " + ex.Message);
                return xml;
            }
        }

        private static void EnsureSubMapUnit(XmlDocument doc, XmlElement root, string mapName, string unitName, string storyKey, string desc, string imageKey, string reqFinish, string reqNotFinish)
        {
            XmlNode mapNode = root.SelectSingleNode("//map[@name='" + mapName + "']");
            if (mapNode == null || mapNode.SelectSingleNode("mapunit[@name='" + unitName + "']") != null)
            {
                return;
            }

            XmlElement unit = doc.CreateElement("mapunit");
            unit.SetAttribute("name", unitName);
            unit.SetAttribute("description", desc);
            unit.SetAttribute("pic", imageKey ?? string.Empty);
            unit.SetAttribute("x", "-1");
            unit.SetAttribute("y", "-1");

            XmlElement ev = doc.CreateElement("event");
            ev.SetAttribute("probability", "100");
            ev.SetAttribute("repeat", string.Empty);
            ev.SetAttribute("image", imageKey ?? string.Empty);
            ev.SetAttribute("value", storyKey);
            ev.SetAttribute("description", desc);
            ev.SetAttribute("type", "story");

            if (!string.IsNullOrEmpty(reqFinish))
            {
                XmlElement c1 = doc.CreateElement("condition");
                c1.SetAttribute("type", "should_finish");
                c1.SetAttribute("value", reqFinish);
                ev.AppendChild(c1);
            }
            if (!string.IsNullOrEmpty(reqNotFinish))
            {
                XmlElement c2 = doc.CreateElement("condition");
                c2.SetAttribute("type", "should_not_finish");
                c2.SetAttribute("value", reqNotFinish);
                ev.AppendChild(c2);
            }

            unit.AppendChild(ev);
            mapNode.AppendChild(unit);
        }

        private static int EnsureRole(
            XmlDocument doc,
            XmlElement root,
            string key,
            string head,
            string anim,
            int level,
            int bili, int shenfa, int wuxing, int fuyuan, int gengu, int dingli,
            int quanzhang, int jianfa, int daofa, int qimen,
            string[] unused,
            string[][] skills,
            string[][] internals,
            string talent)
        {
            if (root.SelectSingleNode("role[@key='" + key + "']") != null) return 0;

            XmlElement r = doc.CreateElement("role");
            r.SetAttribute("key", key);
            r.SetAttribute("name", key);
            r.SetAttribute("head", head);
            r.SetAttribute("animation", anim);
            r.SetAttribute("level", level.ToString());
            r.SetAttribute("female", "0");
            r.SetAttribute("wuxue", "200");
            r.SetAttribute("arena", "no");
            r.SetAttribute("grow_template", "剑侠");
            r.SetAttribute("bili", bili.ToString());
            r.SetAttribute("shenfa", shenfa.ToString());
            r.SetAttribute("wuxing", wuxing.ToString());
            r.SetAttribute("fuyuan", fuyuan.ToString());
            r.SetAttribute("gengu", gengu.ToString());
            r.SetAttribute("dingli", dingli.ToString());
            r.SetAttribute("quanzhang", quanzhang.ToString());
            r.SetAttribute("jianfa", jianfa.ToString());
            r.SetAttribute("daofa", daofa.ToString());
            r.SetAttribute("qimen", qimen.ToString());
            r.SetAttribute("talent", talent ?? string.Empty);

            if (skills != null)
            {
                for (int i = 0; i < skills.Length; i++)
                {
                    XmlElement sk = doc.CreateElement("skill");
                    sk.SetAttribute("name", skills[i][0]);
                    sk.SetAttribute("level", skills[i][1]);
                    sk.SetAttribute("maxlevel", "20");
                    r.AppendChild(sk);
                }
            }
            if (internals != null)
            {
                for (int i = 0; i < internals.Length; i++)
                {
                    XmlElement isk = doc.CreateElement("internal_skill");
                    isk.SetAttribute("name", internals[i][0]);
                    isk.SetAttribute("level", internals[i][1]);
                    isk.SetAttribute("maxlevel", "20");
                    isk.SetAttribute("equipped", internals[i][2]);
                    r.AppendChild(isk);
                }
            }

            root.AppendChild(r);
            return 1;
        }

        private static int EnsureBattle(XmlDocument doc, XmlElement root, string key, string mapKey, string music, string[][] allies, string[][] enemies)
        {
            if (root.SelectSingleNode("battle[@key='" + key + "']") != null) return 0;

            XmlElement b = doc.CreateElement("battle");
            b.SetAttribute("key", key);
            b.SetAttribute("mapkey", mapKey);
            b.SetAttribute("music", music);
            b.SetAttribute("bonus", "1");

            if (allies != null)
            {
                for (int i = 0; i < allies.Length; i++)
                {
                    AppendBattleRole(doc, b, allies[i][0], allies[i][1], allies[i][2], allies[i][3]);
                }
            }
            if (enemies != null)
            {
                for (int i = 0; i < enemies.Length; i++)
                {
                    AppendBattleRole(doc, b, enemies[i][0], enemies[i][1], enemies[i][2], enemies[i][3]);
                }
            }

            root.AppendChild(b);
            return 1;
        }

        private static void AppendBattleRole(XmlDocument doc, XmlElement battle, string key, string x, string y, string team)
        {
            XmlElement br = doc.CreateElement("role");
            br.SetAttribute("key", key);
            br.SetAttribute("x", x);
            br.SetAttribute("y", y);
            br.SetAttribute("team", team);
            br.SetAttribute("boss", "0");
            battle.AppendChild(br);
        }

        private static XmlElement CreateStory(XmlDocument doc, string name)
        {
            XmlElement s = doc.CreateElement("story");
            s.SetAttribute("name", name);
            return s;
        }

        private static void AppendAction(XmlDocument doc, XmlElement story, string type, string value)
        {
            XmlElement a = doc.CreateElement("action");
            a.SetAttribute("type", type);
            a.SetAttribute("value", value);
            story.AppendChild(a);
        }

        private static void AppendResult(XmlDocument doc, XmlElement story, string type, string value, string ret)
        {
            XmlElement r = doc.CreateElement("result");
            r.SetAttribute("type", type);
            r.SetAttribute("value", value);
            r.SetAttribute("ret", ret);
            story.AppendChild(r);
        }
    }
}
