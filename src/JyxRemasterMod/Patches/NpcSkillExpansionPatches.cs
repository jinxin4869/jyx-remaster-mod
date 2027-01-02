using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Restores 17 previously unobtainable NPC martial arts &amp; 8 dead vanilla Aoyis:
    /// - Injects 19 manuals (including symmetric Good/Evil 寒冰神掌真本 &amp; 寒冰真气真本) into items.xml.
    /// - Injects 17 Canzhang scrolls into Wudao VIP1-VIP3 shops (Lv10 -> Lv20 progression via Canzhang).
    /// - Attaches rewards organically to existing vanilla story climaxes (嵩山正邪, 汝阳王府, 侠客行雪山,
    ///   华山剑宗, 少林金刚伏魔圈 + 谢逊皈依对话, 湘江李白10, 黑木崖, 逍遥无崖子) plus minimal sub-events
    ///   for Zhou Botong's 2nd serious fight, South Shaolin stele, Damo Cave, and Chang'an Wuwang Taoist.
    /// - Enforces strictly ONE-TIME-EVER story MAXLEVEL unlock per skill via MOD_UNLOCK_ONCE.
    /// </summary>
    [HarmonyPatch]
    internal static class NpcSkillExpansionPatches
    {
        private const string ZhouFirstWinStory = "original_周伯通胜";

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlNpcSkillPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableNpcSkillExpansion.Value || string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (string.Equals(url, "items", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchItemsXml(__result);
            }
            else if (string.Equals(url, "shops", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchShopsXml(__result);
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

        // Handle MOD_UNLOCK_ONCE (strictly 1 story maxlevel unlock ever) & MOD_ZHOUBOTONG_HUB (1st vs 2nd fight)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), "ExecuteAction")]
        private static bool ExecuteNpcSkillActionPrefix(MapUI __instance, StoryAction action, CommonSettings.VoidCallBack callback)
        {
            if (!Plugin.OverrideConfig.EnableNpcSkillExpansion.Value || __instance == null || action == null)
            {
                return true;
            }

            if (string.Equals(action.type, "MOD_UNLOCK_ONCE", StringComparison.Ordinal))
            {
                string[] parts = (action.value ?? string.Empty).Split('#');
                string skillName = parts.Length > 0 ? parts[0].Trim() : string.Empty;
                int delta = 1;
                if (parts.Length > 1)
                {
                    int parsed;
                    if (int.TryParse(parts[1], out parsed) && parsed > 0)
                    {
                        delta = parsed;
                    }
                }

                if (!string.IsNullOrEmpty(skillName))
                {
                    string globalKey = NpcSkillCatalog.GetOnceEverStoryUnlockKey(skillName);
                    if (!GlobalData.KeyValues.ContainsKey(globalKey))
                    {
                        int newMax = GlobalData.AddSkillMaxLevel(skillName, delta, globalKey);
                        if (newMax > 0)
                        {
                            __instance.ShowDialog(
                                "主角",
                                string.Format("解锁技能精通！{0}的等级上限提升至{1}", skillName, newMax),
                                delegate { __instance.ExecuteNextStoryAction(callback); });
                            return false;
                        }
                    }
                }

                __instance.ExecuteNextStoryAction(callback);
                return false;
            }

            if (string.Equals(action.type, "MOD_ZHOUBOTONG_HUB", StringComparison.Ordinal))
            {
                ShowZhouBotongMenu(__instance);
                return false;
            }

            return true;
        }

        private static void ShowZhouBotongMenu(MapUI mapUi)
        {
            bool beatFirst = RuntimeData.Instance != null
                && RuntimeData.Instance.KeyValues != null
                && RuntimeData.Instance.KeyValues.ContainsKey(ZhouFirstWinStory);

            int heroLv = 1;
            if (RuntimeData.Instance != null && RuntimeData.Instance.Team != null && RuntimeData.Instance.Team.Count > 0)
            {
                Role hero = RuntimeData.Instance.GetTeamRole("主角");
                if (hero != null)
                {
                    heroLv = hero.Level;
                }
            }

            bool canSerious = NpcSkillCatalog.CanChallengeSeriousZhouBotong(beatFirst, heroLv);
            bool alreadyGotKongming = RuntimeData.Instance != null
                && RuntimeData.Instance.KeyValues != null
                && RuntimeData.Instance.KeyValues.ContainsKey("mod_zhoubotong_2_win");

            List<string> options = new List<string>();
            List<string> targets = new List<string>();

            options.Add("切磋玩玩（原版第一战）");
            targets.Add("original_周伯通_战斗");

            if (canSerious)
            {
                string tag = alreadyGotKongming ? "【重温】认真切磋・老顽童绝学（第二战）" : "[[yellow:★【认真切磋】请教空明拳真意（第二战）]]";
                options.Add(tag);
                targets.Add("mod_zhoubotong_2_start");
            }
            else if (beatFirst)
            {
                options.Add(string.Format("【未解锁】请教空明拳（需主角达到Lv.{0}，当前Lv.{1}）", NpcSkillCatalog.ZhouBotongSecondFightMinLevel, heroLv));
                targets.Add("LOCKED_LV");
            }

            options.Add("算了");
            targets.Add(null);

            mapUi.LoadSelection("周伯通：来来来，今天要跟老顽童怎么玩？", options, delegate(int idx)
            {
                if (idx >= 0 && idx < targets.Count)
                {
                    string target = targets[idx];
                    if (target == "LOCKED_LV")
                    {
                        mapUi.ShowDialog(
                            "周伯通",
                            string.Format("嘿嘿，老顽童的空明拳可不好接！等你练到{0}级再来认真跟我打第二场吧！", NpcSkillCatalog.ZhouBotongSecondFightMinLevel),
                            delegate { mapUi.LoadMap(RuntimeData.Instance.CurrentBigMap); });
                        return;
                    }
                    if (!string.IsNullOrEmpty(target))
                    {
                        mapUi.LoadStory(target);
                        return;
                    }
                }
                mapUi.LoadMap(RuntimeData.Instance.CurrentBigMap);
            }, "周伯通");
        }

        private static string PatchItemsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                for (int i = 0; i < NpcSkillCatalog.Manuals.Length; i++)
                {
                    NpcManualSpec spec = NpcSkillCatalog.Manuals[i];
                    if (root.SelectSingleNode("item[@name='" + spec.ItemName + "']") != null)
                    {
                        continue;
                    }

                    XmlElement item = doc.CreateElement("item");
                    item.SetAttribute("name", spec.ItemName);
                    item.SetAttribute("desc", spec.Description);
                    item.SetAttribute("pic", spec.PicKey);
                    item.SetAttribute("type", "4");
                    item.SetAttribute("level", spec.RarityLevel.ToString());
                    item.SetAttribute("price", spec.Price.ToString());
                    item.SetAttribute("cd", "0");
                    item.SetAttribute("drop", "false");
                    item.SetAttribute("talent", string.Empty);

                    XmlElement trig = doc.CreateElement("trigger");
                    trig.SetAttribute("name", spec.IsInternalSkill ? "internalskill" : "skill");
                    trig.SetAttribute("argvs", spec.SkillName + "," + spec.TeachMaxLevel);
                    item.AppendChild(trig);

                    for (int r = 0; r < spec.RequireSpecs.Length; r++)
                    {
                        string[] kv = spec.RequireSpecs[r].Split(':');
                        if (kv.Length == 2)
                        {
                            XmlElement req = doc.CreateElement("require");
                            req.SetAttribute("name", kv[0]);
                            req.SetAttribute("argvs", kv[1]);
                            item.AppendChild(req);
                        }
                    }

                    root.AppendChild(item);
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[NpcSkills] Injected manuals/true-manuals into items.xml: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NpcSkills] Failed to patch items.xml: " + ex);
            }
            return xml;
        }

        private static string PatchShopsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                for (int i = 0; i < NpcSkillCatalog.VipCanzhangs.Length; i++)
                {
                    NpcCanzhangShopSpec spec = NpcSkillCatalog.VipCanzhangs[i];
                    string shopName = "武道大会.VIP" + spec.VipLevel;
                    XmlElement shop = root.SelectSingleNode("shop[@name='" + shopName + "']") as XmlElement;
                    if (shop == null) continue;

                    string czName = spec.CanzhangItemName;
                    if (shop.SelectSingleNode("sale[@name='" + czName + "']") != null) continue;

                    XmlElement sale = doc.CreateElement("sale");
                    sale.SetAttribute("name", czName);
                    sale.SetAttribute("price", "-1");
                    sale.SetAttribute("yuanbao", spec.YuanbaoCost.ToString());
                    sale.SetAttribute("limit", "-1");
                    shop.AppendChild(sale);
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[NpcSkills] Added Canzhang scrolls to Wudao VIP shops: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NpcSkills] Failed to patch shops.xml: " + ex);
            }
            return xml;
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
                // 1. Serious Zhou Botong (2nd fight for 空明拳)
                added += EnsureSubEventBattle(doc, root, "mod_zhoubotong_2", "zhulin", "音乐.紧张感", 3, new[] { "周伯通", "全真派弟子", "全真派弟子" });
                // 2. South Shaolin Ancient Stele trial (小洪拳 + 大洪拳 + 如来神掌 alternate unlock)
                added += EnsureSubEventBattle(doc, root, "mod_nanshaolin_trial", "simiao", "音乐.刀间鼓", 3, new[] { "无名老僧", "少林禅师", "少林禅师" });
                // 3. Shaolin Back-Mountain Damo Cave trial (天竺佛指)
                added += EnsureSubEventBattle(doc, root, "mod_damo_trial", "simiao", "音乐.紧张感", 3, new[] { "无名老僧", "少林禅师", "少林禅师" });
                // 4. Chang'an Outskirts Wuwang Taoist (无妄神功)
                added += EnsureSubEventBattle(doc, root, "mod_wuwang_trial", "zhulin", "音乐.刀间鼓", 3, new[] { "王重阳", "全真派弟子" });

                if (added > 0)
                {
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NpcSkills] Failed to patch battles.xml: " + ex);
            }
            return xml;
        }

        private static int EnsureSubEventBattle(
            XmlDocument doc,
            XmlElement root,
            string battleKey,
            string mapKey,
            string music,
            int allySlots,
            string[] enemyKeys)
        {
            if (root.SelectSingleNode("battle[@key='" + battleKey + "']") != null) return 0;

            XmlElement battle = doc.CreateElement("battle");
            battle.SetAttribute("key", battleKey);
            battle.SetAttribute("mapkey", mapKey);
            battle.SetAttribute("music", music);
            battle.SetAttribute("must", "主角");

            XmlElement roles = doc.CreateElement("roles");
            int[,] allyCoords = { { 2, 1 }, { 2, 2 }, { 2, 3 } };
            for (int i = 0; i < allySlots && i < 3; i++)
            {
                XmlElement slot = doc.CreateElement("role");
                slot.SetAttribute("team", "1");
                slot.SetAttribute("key", string.Empty);
                slot.SetAttribute("index", i.ToString());
                slot.SetAttribute("x", allyCoords[i, 0].ToString());
                slot.SetAttribute("y", allyCoords[i, 1].ToString());
                slot.SetAttribute("face", "1");
                roles.AppendChild(slot);
            }

            int[,] enemyCoords = { { 8, 2 }, { 8, 1 }, { 8, 3 } };
            for (int i = 0; i < enemyKeys.Length && i < 3; i++)
            {
                XmlElement slot = doc.CreateElement("role");
                slot.SetAttribute("team", "2");
                slot.SetAttribute("key", enemyKeys[i]);
                slot.SetAttribute("index", string.Empty);
                slot.SetAttribute("x", enemyCoords[i, 0].ToString());
                slot.SetAttribute("y", enemyCoords[i, 1].ToString());
                slot.SetAttribute("face", "0");
                roles.AppendChild(slot);
            }

            battle.AppendChild(roles);
            battle.AppendChild(doc.CreateElement("random"));
            root.AppendChild(battle);
            return 1;
        }

        private static string PatchStorysXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                // 1. Symmetric Good/Evil 寒冰真气 + 寒冰神掌 (秘籍 & 真本)
                // Good route (嵩山決戦勝利): 寒冰真气秘籍 + 寒冰神掌真本
                AppendRewardBundle(doc, root, "笑傲江湖_嵩山.阻止2",
                    "主角#在嵩山派正殿之中，意外寻得左冷禅所藏的寒冰心法与【寒冰神掌真本】！",
                    new[] { "寒冰真气秘籍#1", "寒冰神掌真本#1" },
                    new[] { "寒冰真气", "寒冰神掌" });
                AppendRewardBundle(doc, root, "笑傲江湖_嵩山.不阻止2",
                    "主角#战后清点嵩山派遗物，寻得左冷禅秘藏的寒冰心法与【寒冰神掌真本】！",
                    new[] { "寒冰真气秘籍#1", "寒冰神掌真本#1" },
                    new[] { "寒冰真气", "寒冰神掌" });

                // Evil route (五嶽併派大会勝利): 寒冰真气真本 + 寒冰神掌秘籍
                AppendRewardBundle(doc, root, "笑傲邪_并派大会胜利2",
                    "左冷禅#哈哈哈！少侠助我完成五岳并派大业，这卷【寒冰真气真本】与寒冰神掌秘籍，便赐予你参悟！",
                    new[] { "寒冰真气真本#1", "寒冰神掌秘籍#1" },
                    new[] { "寒冰真气", "寒冰神掌" });

                // 2. 玄冥神掌 (汝阳王府・武当派・倚天邪线)
                AppendRewardBundle(doc, root, "倚天屠龙_张无忌入队",
                    "主角#方才与玄冥二老交手，竟从二人落下的秘囊中寻得一卷【玄冥神掌秘籍】！",
                    new[] { "玄冥神掌秘籍#1" },
                    new[] { "玄冥神掌" });
                AppendRewardBundle(doc, root, "武当派_宋远桥玄冥二老胜利",
                    "主角#玄冥二老败逃之际遗落了一本【玄冥神掌秘籍】，正好收入囊中。",
                    new[] { "玄冥神掌秘籍#1" },
                    new[] { "玄冥神掌" });

                // 3. 控鹤功 (侠客行・大雪山 谢烟客)
                AppendRewardBundle(doc, root, "侠客行_主雪山",
                    "谢烟客#哼，小辈身手倒有几分意思。这本老夫早年手录的【控鹤功秘籍】，权当今日交手之礼！",
                    new[] { "控鹤功秘籍#1" },
                    new[] { "控鹤功" });
                AppendRewardBundle(doc, root, "侠客行_石雪山1",
                    "谢烟客#哼，这本【控鹤功秘籍】便赠予你，莫要辱没了老夫名号！",
                    new[] { "控鹤功秘籍#1" },
                    new[] { "控鹤功" });

                // 4. 夺命连环三仙剑 (华山后山剑宗・封不平)
                AppendRewardBundle(doc, root, "笑傲江湖_华山后山.剑宗4",
                    "令狐冲#方才封不平所使的【夺命连环三仙剑】剑意凌厉，这册他遗落的剑谱就交由少侠参详吧。",
                    new[] { "夺命连环三仙剑秘籍#1" },
                    new[] { "夺命连环三仙剑" });

                // 5. 日月神鞭 + 谢逊皈依佛门赠【七伤拳秘籍】 (倚天正/邪 劝说少林・金刚伏魔圈成功)
                AppendXieXunAndRiyueWhipRewards(doc, root, "倚天屠龙_劝说少林成功", false);
                AppendXieXunAndRiyueWhipRewards(doc, root, "倚天邪线_劝说少林成功", true);

                // 6. 青莲掌法 (湘江・李白10)
                AppendRewardBundle(doc, root, "original_李白10",
                    "李白#哈哈，兴之所至，再将我醉后所悟的一套【青莲掌法秘籍】留予小兄弟吧！",
                    new[] { "青莲掌法秘籍#1" },
                    new[] { "青莲掌法" });

                // 7. 须弥山掌 (光明圣火阵胜利)
                AppendRewardBundle(doc, root, "倚天屠龙_朱元璋1",
                    "主角#闯过光明圣火阵后，竟在阵眼古案上寻得一册【须弥山掌秘籍】！",
                    new[] { "须弥山掌秘籍#1" },
                    new[] { "须弥山掌" });

                // 8. 日月神掌 + 日月心经 (黑木崖决战 正/邪)
                AppendRewardBundle(doc, root, "笑傲江湖_吸星大法",
                    "任我行#哼，黑木崖秘库中藏有本教历代相传的【日月神掌秘籍】与【日月心经秘籍】，便一并赏予少侠！",
                    new[] { "日月神掌秘籍#1", "日月心经秘籍#1" },
                    new[] { "日月神掌", "日月心经" });
                AppendRewardBundle(doc, root, "笑傲邪_围攻黑木崖战斗3胜利",
                    "主角#攻破黑木崖后，在教主密室中觅得日月神教秘传的【日月神掌秘籍】与【日月心经秘籍】！",
                    new[] { "日月神掌秘籍#1", "日月心经秘籍#1" },
                    new[] { "日月神掌", "日月心经" });

                // 9. 天山剑法 (逍遥派终盘)
                AppendRewardBundle(doc, root, "tlbb.dy_无量山洞无崖子战胜",
                    "主角#洞中玉壁之侧尚藏有一卷【天山剑法秘籍】，剑意玄奥非凡！",
                    new[] { "天山剑法秘籍#1" },
                    new[] { "天山剑法" });
                AppendRewardBundle(doc, root, "tlbb.dy_曼陀山庄逍遥子胜",
                    "主角#逍遥一脉书阁之中，竟还留存着一卷绝世【天山剑法秘籍】！",
                    new[] { "天山剑法秘籍#1" },
                    new[] { "天山剑法" });

                // 10. 南少林大洪拳胜利补发小/大洪拳秘籍
                AppendRewardBundle(doc, root, "南少林_大洪拳胜利",
                    "主角#南少林拳理融会贯通，顺手将【小洪拳秘籍】与【大洪拳秘籍】整理成册！",
                    new[] { "小洪拳秘籍#1", "大洪拳秘籍#1" },
                    new[] { "小洪拳", "大洪拳" });

                // 11. 周伯通 2戦目 (空明拳)
                PatchZhouBotongStories(doc, root);

                // 12. 3 Sub-Event Stories (南少林古碑 / 少林后山达摩洞 / 长安城郊无妄道人)
                EnsureSubEventStories(doc, root);

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NpcSkills] Failed to patch storys.xml: " + ex);
            }
            return xml;
        }

        private static void AppendRewardBundle(
            XmlDocument doc,
            XmlElement root,
            string storyName,
            string dialogLine,
            string[] items,
            string[] unlockOnceSkills)
        {
            XmlElement story = root.SelectSingleNode("story[@name='" + storyName + "']") as XmlElement;
            if (story == null) return;

            if (!string.IsNullOrEmpty(dialogLine))
            {
                AppendActionBeforeResults(doc, story, "DIALOG", dialogLine);
            }
            if (items != null)
            {
                for (int i = 0; i < items.Length; i++)
                {
                    AppendActionBeforeResults(doc, story, "ITEM", items[i]);
                }
            }
            if (unlockOnceSkills != null)
            {
                for (int i = 0; i < unlockOnceSkills.Length; i++)
                {
                    AppendActionBeforeResults(doc, story, "MOD_UNLOCK_ONCE", unlockOnceSkills[i] + "#1");
                }
            }
        }

        private static void AppendXieXunAndRiyueWhipRewards(XmlDocument doc, XmlElement root, string storyName, bool includeXuanmingFallback)
        {
            XmlElement story = root.SelectSingleNode("story[@name='" + storyName + "']") as XmlElement;
            if (story == null) return;

            // Three-Du Diamond Circle reward: 日月神鞭
            AppendActionBeforeResults(doc, story, "DIALOG", "主角#闯过少林三渡的金刚伏魔圈，三位神僧感佩少侠武艺，赠予【日月神鞭秘籍】以作印证！");
            AppendActionBeforeResults(doc, story, "ITEM", "日月神鞭秘籍#1");
            AppendActionBeforeResults(doc, story, "MOD_UNLOCK_ONCE", "日月神鞭#1");

            // Xie Xun monk farewell conversation -> 七伤拳秘籍
            AppendActionBeforeResults(doc, story, "DIALOG", "谢逊#阿弥陀佛……少侠，老夫昔日杀孽太重，今日决心在渡厄大师座下剃度出家，从此不再问江湖恩怨。");
            AppendActionBeforeResults(doc, story, "DIALOG", "谢逊#这册崆峒派的【七伤拳秘籍】随老夫半生，戾气虽重却亦是一代绝学。今日便托付于你，望你以正心驾驭之！");
            AppendActionBeforeResults(doc, story, "DIALOG", "主角#谢前辈大彻大悟，晚辈定当妥善珍藏！");
            AppendActionBeforeResults(doc, story, "ITEM", "七伤拳秘籍#1");
            AppendActionBeforeResults(doc, story, "MOD_UNLOCK_ONCE", "七伤拳#1");

            if (includeXuanmingFallback)
            {
                AppendActionBeforeResults(doc, story, "DIALOG", "主角#另外还在少林战后遗物中搜出了一卷【玄冥神掌秘籍】！");
                AppendActionBeforeResults(doc, story, "ITEM", "玄冥神掌秘籍#1");
                AppendActionBeforeResults(doc, story, "MOD_UNLOCK_ONCE", "玄冥神掌#1");
            }
        }

        private static void PatchZhouBotongStories(XmlDocument doc, XmlElement root)
        {
            // Replace original_周伯通 menu with dynamic 1st / 2nd fight hub
            XmlElement zhouHub = root.SelectSingleNode("story[@name='original_周伯通']") as XmlElement;
            if (zhouHub != null)
            {
                zhouHub.RemoveAll();
                zhouHub.SetAttribute("name", "original_周伯通");
                AppendAction(doc, zhouHub, "MOD_ZHOUBOTONG_HUB", "1");
            }

            // Hint after 1st victory that a 2nd serious fight awaits at Lv20+
            XmlElement zhouWin1 = root.SelectSingleNode("story[@name='original_周伯通胜']") as XmlElement;
            if (zhouWin1 != null)
            {
                AppendActionBeforeResults(doc, zhouWin1, "DIALOG", "周伯通#哈哈哈！痛快痛快！等你练到20级以后再来找我认真打第二场，老顽童把看家的【空明拳】也传给你玩玩！");
            }

            if (root.SelectSingleNode("story[@name='mod_zhoubotong_2_start']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", "mod_zhoubotong_2_start");
                AppendAction(doc, st, "DIALOG", "周伯通#好小子，果然变强了不少！这次老顽童可要动真格使出空明拳了，接招吧！");
                AppendAction(doc, st, "BATTLE", "mod_zhoubotong_2");
                AppendResult(doc, st, "story", "mod_zhoubotong_2_win", "win");
                AppendResult(doc, st, "story", "mod_subevent_lose", "lose");
                root.AppendChild(st);
            }

            if (root.SelectSingleNode("story[@name='mod_zhoubotong_2_win']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", "mod_zhoubotong_2_win");
                AppendAction(doc, sw, "DIALOG", "周伯通#哎呀呀，真打不过你啦！说话算数，这本【空明拳秘籍】归你啦！要是你会左右互搏，还能悟出【空明神拳】噢！");
                AppendAction(doc, sw, "ITEM", "空明拳秘籍#1");
                AppendAction(doc, sw, "MOD_UNLOCK_ONCE", "空明拳#1");
                AppendResult(doc, sw, "map", "大地图", "0");
                root.AppendChild(sw);
            }
        }

        private static void EnsureSubEventStories(XmlDocument doc, XmlElement root)
        {
            // Safe lose story for optional sub-event spars (no Game Over)
            if (root.SelectSingleNode("story[@name='mod_subevent_lose']") == null)
            {
                XmlElement lose = doc.CreateElement("story");
                lose.SetAttribute("name", "mod_subevent_lose");
                AppendAction(doc, lose, "DIALOG", "主角#前辈武功高深，今日切磋受益匪浅，待晚辈精进后再来请教！");
                AppendResult(doc, lose, "map", "大地图", "0");
                root.AppendChild(lose);
            }

            // 1. South Shaolin Ancient Stele (小洪拳 + 大洪拳 + 如来神掌补完 for non-Shaolin routes)
            if (root.SelectSingleNode("story[@name='mod_nanshaolin_trial_start']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", "mod_nanshaolin_trial_start");
                AppendAction(doc, st, "DIALOG", "无名老僧#阿弥陀佛。此碑铭刻南少林洪拳与佛门掌法真意，施主可愿一试身手？");
                AppendAction(doc, st, "SELECT", "主角#是否接受南少林古碑试炼？#欣然应战#改日再来");
                AppendResult(doc, st, "story", "mod_nanshaolin_trial_battle", "0");
                root.AppendChild(st);
            }
            if (root.SelectSingleNode("story[@name='mod_nanshaolin_trial_battle']") == null)
            {
                XmlElement sb = doc.CreateElement("story");
                sb.SetAttribute("name", "mod_nanshaolin_trial_battle");
                AppendAction(doc, sb, "BATTLE", "mod_nanshaolin_trial");
                AppendResult(doc, sb, "story", "mod_nanshaolin_trial_win", "win");
                AppendResult(doc, sb, "story", "mod_subevent_lose", "lose");
                root.AppendChild(sb);
            }
            if (root.SelectSingleNode("story[@name='mod_nanshaolin_trial_win']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", "mod_nanshaolin_trial_win");
                AppendAction(doc, sw, "DIALOG", "无名老僧#善哉！施主与佛有缘。这【小洪拳秘籍】、【大洪拳秘籍】与【如来神掌秘籍】便赠予施主，集齐三艺可参悟【如来神掌.万佛朝宗】！");
                AppendAction(doc, sw, "ITEM", "小洪拳秘籍#1");
                AppendAction(doc, sw, "ITEM", "大洪拳秘籍#1");
                AppendAction(doc, sw, "ITEM", "如来神掌秘籍#1");
                AppendAction(doc, sw, "MOD_UNLOCK_ONCE", "小洪拳#1");
                AppendAction(doc, sw, "MOD_UNLOCK_ONCE", "大洪拳#1");
                AppendAction(doc, sw, "MOD_UNLOCK_ONCE", "如来神掌#1");
                AppendResult(doc, sw, "map", "南少林", "0");
                root.AppendChild(sw);
            }

            // 2. Shaolin Back Mountain Damo Cave (天竺佛指 -> 达摩焚天)
            if (root.SelectSingleNode("story[@name='mod_damo_trial_start']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", "mod_damo_trial_start");
                AppendAction(doc, st, "DIALOG", "无名老僧#达摩洞遗存少林七十二绝技【天竺佛指】真诀。若能接下老衲与护法一战，便将指谱相赠。");
                AppendAction(doc, st, "SELECT", "主角#是否挑战达摩洞试炼？#请大师赐教#暂且告辞");
                AppendResult(doc, st, "story", "mod_damo_trial_battle", "0");
                root.AppendChild(st);
            }
            if (root.SelectSingleNode("story[@name='mod_damo_trial_battle']") == null)
            {
                XmlElement sb = doc.CreateElement("story");
                sb.SetAttribute("name", "mod_damo_trial_battle");
                AppendAction(doc, sb, "BATTLE", "mod_damo_trial");
                AppendResult(doc, sb, "story", "mod_damo_trial_win", "win");
                AppendResult(doc, sb, "story", "mod_subevent_lose", "lose");
                root.AppendChild(sb);
            }
            if (root.SelectSingleNode("story[@name='mod_damo_trial_win']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", "mod_damo_trial_win");
                AppendAction(doc, sw, "DIALOG", "无名老僧#阿弥陀佛！此卷【天竺佛指秘籍】归你了，若合参燃木刀法与如来千手法，必能领悟【达摩焚天】！");
                AppendAction(doc, sw, "ITEM", "天竺佛指秘籍#1");
                AppendAction(doc, sw, "MOD_UNLOCK_ONCE", "天竺佛指#1");
                AppendResult(doc, sw, "map", "少林后山", "0");
                root.AppendChild(sw);
            }

            // 3. Chang'an Outskirts Wuwang Taoist (无妄神功)
            if (root.SelectSingleNode("story[@name='mod_wuwang_trial_start']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", "mod_wuwang_trial_start");
                AppendAction(doc, st, "DIALOG", "王重阳#天雷无妄，无妄而得，必有所失。这位少侠观你气息沉稳，可愿试一试贫道所悟的无妄卦理？");
                AppendAction(doc, st, "SELECT", "主角#是否向奇人请教无妄神功？#愿闻其详，请赐教#改日再会");
                AppendResult(doc, st, "story", "mod_wuwang_trial_battle", "0");
                root.AppendChild(st);
            }
            if (root.SelectSingleNode("story[@name='mod_wuwang_trial_battle']") == null)
            {
                XmlElement sb = doc.CreateElement("story");
                sb.SetAttribute("name", "mod_wuwang_trial_battle");
                AppendAction(doc, sb, "BATTLE", "mod_wuwang_trial");
                AppendResult(doc, sb, "story", "mod_wuwang_trial_win", "win");
                AppendResult(doc, sb, "story", "mod_subevent_lose", "lose");
                root.AppendChild(sb);
            }
            if (root.SelectSingleNode("story[@name='mod_wuwang_trial_win']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", "mod_wuwang_trial_win");
                AppendAction(doc, sw, "DIALOG", "王重阳#好一个不急不躁！这卷【无妄神功秘籍】便赠与少侠，愿你守心如一。");
                AppendAction(doc, sw, "ITEM", "无妄神功秘籍#1");
                AppendAction(doc, sw, "MOD_UNLOCK_ONCE", "无妄神功#1");
                AppendResult(doc, sw, "map", "长安城郊", "0");
                root.AppendChild(sw);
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

                int added = 0;
                added += EnsureMapSubEventUnit(doc, root, "南少林", "古碑试炼", "刻有南少林洪拳与如来神掌真意的古碑（全门派可挑战）", "头像.扫地僧", "mod_nanshaolin_trial_start", "mod_nanshaolin_trial_win");
                added += EnsureBigMapSubEvent(doc, root, "福建小林寺", "古碑试炼（南少林）", "全门派可挑战：胜得小洪拳・大洪拳・如来神掌秘籍", "头像.扫地僧", "mod_nanshaolin_trial_start", "mod_nanshaolin_trial_win");
                added += EnsureMapSubEventUnit(doc, root, "少林后山", "达摩洞", "隐约传来炽烈指风，似有高僧在此参悟天竺佛指", "头像.扫地僧", "mod_damo_trial_start", "mod_damo_trial_win");
                added += EnsureMapSubEventUnit(doc, root, "长安城郊", "无妄道人", "林间盘坐着一位研读《易经》无妄卦的世外高人", "头像.冲虚道长", "mod_wuwang_trial_start", "mod_wuwang_trial_win");

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[NpcSkills] Added map sub-event triggers to maps.xml: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NpcSkills] Failed to patch maps.xml: " + ex);
            }
            return xml;
        }

        private static int EnsureBigMapSubEvent(
            XmlDocument doc,
            XmlElement root,
            string bigMapUnitName,
            string desc,
            string eventDesc,
            string imageKey,
            string startStory,
            string winStoryFlag)
        {
            XmlNode unit = root.SelectSingleNode("//map[@name='大地图']/mapunit[@name='" + bigMapUnitName + "']");
            if (unit == null) return 0;
            if (unit.SelectSingleNode("event[@value='" + startStory + "']") != null) return 0;

            XmlElement ev = doc.CreateElement("event");
            ev.SetAttribute("type", "story");
            ev.SetAttribute("value", startStory);
            ev.SetAttribute("probability", "100");
            ev.SetAttribute("repeat", string.Empty);
            ev.SetAttribute("image", imageKey ?? string.Empty);
            ev.SetAttribute("description", eventDesc ?? desc ?? string.Empty);

            XmlElement cond = doc.CreateElement("condition");
            cond.SetAttribute("type", "should_not_finish");
            cond.SetAttribute("value", winStoryFlag);
            ev.AppendChild(cond);

            unit.AppendChild(ev);
            return 1;
        }

        private static int EnsureMapSubEventUnit(
            XmlDocument doc,
            XmlElement root,
            string mapName,
            string unitName,
            string unitDesc,
            string imageKey,
            string startStory,
            string winStoryFlag)
        {
            XmlElement map = root.SelectSingleNode("map[@name='" + mapName + "']") as XmlElement;
            if (map == null) return 0;
            if (map.SelectSingleNode("mapunit[@name='" + unitName + "']") != null) return 0;

            XmlElement unit = doc.CreateElement("mapunit");
            unit.SetAttribute("name", unitName);
            unit.SetAttribute("description", unitDesc);
            unit.SetAttribute("pic", imageKey ?? string.Empty);
            unit.SetAttribute("x", "-1");
            unit.SetAttribute("y", "-1");

            XmlElement ev = doc.CreateElement("event");
            ev.SetAttribute("type", "story");
            ev.SetAttribute("value", startStory);
            ev.SetAttribute("probability", "100");
            ev.SetAttribute("repeat", string.Empty);
            ev.SetAttribute("image", imageKey ?? string.Empty);
            ev.SetAttribute("description", string.Empty);

            XmlElement cond = doc.CreateElement("condition");
            cond.SetAttribute("type", "should_not_finish");
            cond.SetAttribute("value", winStoryFlag);
            ev.AppendChild(cond);

            unit.AppendChild(ev);
            map.AppendChild(unit);
            return 1;
        }

        private static void AppendAction(XmlDocument doc, XmlElement story, string type, string value)
        {
            XmlElement act = doc.CreateElement("action");
            act.SetAttribute("type", type);
            act.SetAttribute("value", value);
            story.AppendChild(act);
        }

        private static void AppendActionBeforeResults(XmlDocument doc, XmlElement story, string type, string value)
        {
            if (story.SelectSingleNode("action[@type='" + type + "' and @value='" + value + "']") != null)
            {
                return;
            }

            XmlElement act = doc.CreateElement("action");
            act.SetAttribute("type", type);
            act.SetAttribute("value", value);

            XmlNode firstResult = story.SelectSingleNode("result");
            if (firstResult != null)
            {
                story.InsertBefore(act, firstResult);
            }
            else
            {
                story.AppendChild(act);
            }
        }

        private static void AppendResult(XmlDocument doc, XmlElement story, string type, string value, string ret)
        {
            XmlElement res = doc.CreateElement("result");
            res.SetAttribute("type", type);
            res.SetAttribute("value", value);
            res.SetAttribute("ret", ret);
            story.AppendChild(res);
        }
    }
}
