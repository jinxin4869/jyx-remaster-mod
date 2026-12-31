using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using JyGame;
using UnityEngine;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Restores all 39 unreleased stories of the bundled-but-unloaded Ludingji expansion
    /// (Phase 1: Prologue, Shuang'er companion, Kangxi branch, Shaolin quest;
    ///  Phase 2: Empress Dowager battle, Songshan Pang Toutuo, Shenlong Island finale,
    ///           Su Quan conversation route, Shenlong Leader branch, and Shenlong Aoyi)
    /// purely at XML load time from the user's local 'storysLudingji' TextAsset.
    /// </summary>
    [HarmonyPatch(typeof(AssetBundleManager))]
    internal static class LudingjiExpansionPatches
    {
        private static readonly HashSet<string> ExpansionStoryNames = new HashSet<string>(StringComparer.Ordinal)
        {
            // Phase 1: Prologue (Yangzhou & Beijing)
            "鹿鼎剧情1", "鹿鼎记1.1.1战斗", "鹿鼎记_救援茅十八_胜",
            "鹿鼎剧情1.1.2", "鹿鼎剧情1.1.3", "鹿鼎记_助陈近南_胜",
            "鹿鼎剧情1.2", "鹿鼎记_救人", "鹿鼎记_救人_胜", "鹿鼎记_救人_胜a", "鹿鼎剧情1.3",
            // Phase 1: Mid-game (Qingmutang, Shuang'er joins, Wutai Mountain, Kangxi branch, Shaolin)
            "鹿鼎剧情4", "鹿鼎剧情4.2", "鹿鼎剧情4.4", "鹿鼎剧情4.5", "鹿鼎剧情4.6",
            "鹿鼎剧情4.7", "鹿鼎剧情4.8_拒绝", "鹿鼎剧情4.8b", "鹿鼎剧情4.8c",
            "鹿鼎剧情5", "鹿鼎剧情6",
            // Phase 2: Late-game (Empress Dowager, 42 Chapters, Songshan, Shenlong Island finale)
            "鹿鼎剧情7", "偷看太后", "鹿鼎记战斗7_胜",
            "鹿鼎剧情9",
            "鹿鼎剧情13", "鹿鼎剧情13.1a", "鹿鼎剧情13.1b",
            "鹿鼎剧情14", "鹿鼎剧情14.1a", "鹿鼎剧情14.1a_win",
            "鹿鼎记_神龙教不当教主", "鹿鼎记_神龙教当教主",
            "鹿鼎剧情14.1b", "鹿鼎剧情14.1b_win",
            "鹿鼎剧情14.2", "鹿鼎剧情14.2.1a", "鹿鼎剧情14.2.2a"
        };

        [HarmonyPostfix]
        [HarmonyPatch(nameof(AssetBundleManager.GetXml))]
        private static void GetXmlPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableLudingjiExpansion.Value || string.IsNullOrEmpty(__result))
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
            else if (string.Equals(url, "aoyis", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchAoyisXml(__result);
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
                if (root == null)
                {
                    return xml;
                }

                int added = 0;
                added += EnsureResource(doc, root, "地图.扬州", "Maps/hangzhou");
                added += EnsureResource(doc, root, "地图.御书房", "Maps/sanqingdian");
                added += EnsureResource(doc, root, "地图.宫殿", "Maps/bangpaidating2");
                added += EnsureResource(doc, root, "头像.双儿", "Heads/shaonv2");
                added += EnsureResource(doc, root, "nick.御前红人", "受康熙赏识，协助朝廷平定江湖风波");
                added += EnsureResource(doc, root, "nick.神龙教主", "执掌神龙教，号令神龙岛群豪");

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[Ludingji] Added resource.xml entries: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Ludingji] Failed to patch resource.xml: " + ex);
            }

            return xml;
        }

        private static int EnsureResource(XmlDocument doc, XmlElement root, string key, string value)
        {
            if (root.SelectSingleNode("resource[@key='" + key + "']") != null)
            {
                return 0;
            }

            XmlElement el = doc.CreateElement("resource");
            el.SetAttribute("key", key);
            el.SetAttribute("value", value);
            el.SetAttribute("icon", string.Empty);
            root.AppendChild(el);
            return 1;
        }

        private static string PatchRolesXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null)
                {
                    return xml;
                }

                int added = 0;

                // Companion: Shuang'er (high agility, sword/hidden-weapon + heal/support)
                if (root.SelectSingleNode("role[@key='双儿']") == null)
                {
                    XmlElement role = CreateRoleElement(
                        doc,
                        key: "双儿",
                        name: "双儿",
                        head: "头像.双儿",
                        animation: "chengying",
                        female: "1",
                        level: "10",
                        maxhp: "750",
                        maxmp: "700",
                        bili: "45",
                        gengu: "60",
                        shenfa: "90",
                        dingli: "75",
                        wuxing: "70",
                        fuyuan: "85",
                        quanzhang: "45",
                        jianfa: "75",
                        daofa: "40",
                        qimen: "75",
                        growTemplate: "小龙女",
                        talent: "妙手仁心#神行百变");

                    AddRoleSpecialSkill(doc, role, "华佗再世");
                    AddRoleSpecialSkill(doc, role, "解毒");
                    AddRoleInternalSkill(doc, role, "基本内功", "10", "10", "1");
                    AddRoleSkill(doc, role, "华山剑法", "8", "10");
                    AddRoleSkill(doc, role, "漫天花雨", "8", "10");
                    root.AppendChild(role);
                    added++;
                }

                // Combat guest ally: Mao Shiba
                if (root.SelectSingleNode("role[@key='茅十八']") == null)
                {
                    XmlElement mao = CreateRoleElement(
                        doc,
                        key: "茅十八",
                        name: "茅十八",
                        head: "头像.刀客",
                        animation: "daoke",
                        female: "0",
                        level: "12",
                        maxhp: "1400",
                        maxmp: "900",
                        bili: "80",
                        gengu: "70",
                        shenfa: "60",
                        dingli: "65",
                        wuxing: "45",
                        fuyuan: "55",
                        quanzhang: "50",
                        jianfa: "40",
                        daofa: "85",
                        qimen: "40",
                        growTemplate: "刀客",
                        talent: "奋战");

                    AddRoleInternalSkill(doc, mao, "基本内功", "10", "10", "1");
                    AddRoleSkill(doc, mao, "狂风刀法", "10", "10");
                    root.AppendChild(mao);
                    added++;
                }

                // Shenlong Cult combat NPCs (Phase 2)
                if (root.SelectSingleNode("role[@key='陆高轩']") == null)
                {
                    XmlElement lu = CreateRoleElement(
                        doc, "陆高轩", "陆高轩", "头像.侠客2", "huodu", "0",
                        "16", "2200", "1800", "75", "75", "75", "70", "85", "60",
                        "80", "70", "60", "70", "default", "清心");
                    AddRoleInternalSkill(doc, lu, "基本内功", "12", "12", "1");
                    AddRoleSkill(doc, lu, "化骨绵掌", "12", "12");
                    root.AppendChild(lu);
                    added++;
                }

                if (root.SelectSingleNode("role[@key='钟志灵']") == null)
                {
                    XmlElement zhong = CreateRoleElement(
                        doc, "钟志灵", "钟志灵", "头像.刀客", "zhongniannan", "0",
                        "16", "2400", "1600", "85", "80", "65", "75", "60", "60",
                        "85", "60", "70", "60", "default", "奋战");
                    AddRoleInternalSkill(doc, zhong, "基本内功", "12", "12", "1");
                    AddRoleSkill(doc, zhong, "如来千手法", "12", "12");
                    root.AppendChild(zhong);
                    added++;
                }

                if (root.SelectSingleNode("role[@key='神龙教众']") == null)
                {
                    XmlElement mob = CreateRoleElement(
                        doc, "神龙教众", "神龙教众", "头像.小兵1", "shibing", "0",
                        "12", "1300", "900", "65", "65", "65", "60", "55", "55",
                        "70", "60", "60", "60", "default", string.Empty);
                    AddRoleInternalSkill(doc, mob, "基本内功", "10", "10", "1");
                    AddRoleSkill(doc, mob, "化骨绵掌", "8", "10");
                    root.AppendChild(mob);
                    added++;
                }

                // Dialogue NPCs (Phase 1 + Phase 2)
                string[,] dialogNpcs =
                {
                    { "张康年", "头像.士兵", "shibing", "0" },
                    { "康亲王", "头像.王爷", "huodu", "0" },
                    { "徐天川", "头像.侠客2", "zhongniannan", "0" },
                    { "玄贞道长", "头像.一般道士.青", "qiuchuji", "0" },
                    { "风际中", "头像.侠客2", "lljk", "0" },
                    { "庄家少奶奶", "头像.女人1", "nvyapu", "1" },
                    { "鬼", "头像.杀手黑", "asdg", "0" },
                    { "行痴", "头像.老和尚", "laoheshang", "0" },
                    { "悔聪", "头像.老和尚", "laoheshang", "0" },
                    { "澄观", "头像.老和尚", "laoheshang", "0" },
                    { "方怡", "头像.少女1", "guofu", "1" },
                    { "沐剑屏", "头像.少女3", "chengying", "1" },
                    { "洪安通", "头像.洪教主", "ouyangfeng", "0" }
                };

                for (int i = 0; i < dialogNpcs.GetLength(0); i++)
                {
                    string npcKey = dialogNpcs[i, 0];
                    if (root.SelectSingleNode("role[@key='" + npcKey + "']") != null)
                    {
                        continue;
                    }

                    XmlElement npc = CreateRoleElement(
                        doc,
                        key: npcKey,
                        name: npcKey,
                        head: dialogNpcs[i, 1],
                        animation: dialogNpcs[i, 2],
                        female: dialogNpcs[i, 3],
                        level: "10",
                        maxhp: "1000",
                        maxmp: "800",
                        bili: "60",
                        gengu: "60",
                        shenfa: "60",
                        dingli: "60",
                        wuxing: "60",
                        fuyuan: "60",
                        quanzhang: "60",
                        jianfa: "60",
                        daofa: "60",
                        qimen: "60",
                        growTemplate: "default",
                        talent: string.Empty);
                    AddRoleInternalSkill(doc, npc, "基本内功", "10", "10", "1");
                    AddRoleSkill(doc, npc, "罗汉拳", "8", "10");
                    root.AppendChild(npc);
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[Ludingji] Added roles.xml entries: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Ludingji] Failed to patch roles.xml: " + ex);
            }

            return xml;
        }

        private static XmlElement CreateRoleElement(
            XmlDocument doc,
            string key,
            string name,
            string head,
            string animation,
            string female,
            string level,
            string maxhp,
            string maxmp,
            string bili,
            string gengu,
            string shenfa,
            string dingli,
            string wuxing,
            string fuyuan,
            string quanzhang,
            string jianfa,
            string daofa,
            string qimen,
            string growTemplate,
            string talent)
        {
            XmlElement el = doc.CreateElement("role");
            el.SetAttribute("key", key);
            el.SetAttribute("name", name);
            el.SetAttribute("head", head);
            el.SetAttribute("animation", animation);
            el.SetAttribute("female", female);
            el.SetAttribute("level", level);
            el.SetAttribute("maxhp", maxhp);
            el.SetAttribute("maxmp", maxmp);
            el.SetAttribute("bili", bili);
            el.SetAttribute("gengu", gengu);
            el.SetAttribute("shenfa", shenfa);
            el.SetAttribute("dingli", dingli);
            el.SetAttribute("wuxing", wuxing);
            el.SetAttribute("fuyuan", fuyuan);
            el.SetAttribute("quanzhang", quanzhang);
            el.SetAttribute("jianfa", jianfa);
            el.SetAttribute("daofa", daofa);
            el.SetAttribute("qimen", qimen);
            el.SetAttribute("wuxue", "-1");
            el.SetAttribute("arena", string.Empty);
            el.SetAttribute("grow_template", growTemplate);
            el.SetAttribute("talent", talent);

            el.AppendChild(doc.CreateElement("special_skills"));
            el.AppendChild(doc.CreateElement("internal_skills"));
            el.AppendChild(doc.CreateElement("items"));
            el.AppendChild(doc.CreateElement("skills"));
            return el;
        }

        private static void AddRoleSkill(XmlDocument doc, XmlElement role, string name, string level, string maxLevel)
        {
            XmlNode container = role.SelectSingleNode("skills");
            XmlElement sk = doc.CreateElement("skill");
            sk.SetAttribute("name", name);
            sk.SetAttribute("level", level);
            sk.SetAttribute("maxlevel", maxLevel);
            container.AppendChild(sk);
        }

        private static void AddRoleInternalSkill(XmlDocument doc, XmlElement role, string name, string level, string maxLevel, string equipped)
        {
            XmlNode container = role.SelectSingleNode("internal_skills");
            XmlElement sk = doc.CreateElement("internal_skill");
            sk.SetAttribute("name", name);
            sk.SetAttribute("level", level);
            sk.SetAttribute("maxlevel", maxLevel);
            sk.SetAttribute("equipped", equipped);
            container.AppendChild(sk);
        }

        private static void AddRoleSpecialSkill(XmlDocument doc, XmlElement role, string name)
        {
            XmlNode container = role.SelectSingleNode("special_skills");
            XmlElement sk = doc.CreateElement("skill");
            sk.SetAttribute("name", name);
            container.AppendChild(sk);
        }

        private static string PatchBattlesXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null)
                {
                    return xml;
                }

                int added = 0;

                // Phase 1 Battle 1: Rescue Mao Shiba in Yangzhou
                if (root.SelectSingleNode("battle[@key='鹿鼎记_救援茅十八']") == null)
                {
                    XmlElement battle = CreateBattleElement(doc, "鹿鼎记_救援茅十八", "city", "音乐.刀间鼓", "主角");
                    XmlNode roles = battle.SelectSingleNode("roles");
                    AddBattleSlot(doc, roles, "1", string.Empty, "0", "2", "1", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "1", "2", "2", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "2", "2", "3", "1");
                    AddBattleSlot(doc, roles, "1", "茅十八", string.Empty, "3", "2", "1");
                    AddBattleSlot(doc, roles, "2", "精兵铁卫", string.Empty, "8", "2", "0");
                    AddBattleSlot(doc, roles, "2", "士兵", string.Empty, "7", "1", "0");
                    AddBattleSlot(doc, roles, "2", "士兵", string.Empty, "7", "3", "0");
                    AddBattleSlot(doc, roles, "2", "士兵", string.Empty, "8", "1", "0");
                    root.AppendChild(battle);
                    added++;
                }

                // Phase 1 Battle 2: Aid Chen Jinnan against Oboi & soldiers
                if (root.SelectSingleNode("battle[@key='鹿鼎记_助陈近南']") == null)
                {
                    XmlElement battle = CreateBattleElement(doc, "鹿鼎记_助陈近南", "city2", "音乐.紧张感", "主角");
                    XmlNode roles = battle.SelectSingleNode("roles");
                    AddBattleSlot(doc, roles, "1", string.Empty, "0", "2", "1", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "1", "2", "2", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "2", "2", "3", "1");
                    AddBattleSlot(doc, roles, "1", "陈近南", string.Empty, "3", "2", "1");
                    AddBattleSlot(doc, roles, "2", "鳌拜", string.Empty, "8", "2", "0");
                    AddBattleSlot(doc, roles, "2", "士兵", string.Empty, "7", "1", "0");
                    AddBattleSlot(doc, roles, "2", "士兵", string.Empty, "7", "3", "0");
                    AddBattleSlot(doc, roles, "2", "精兵铁卫", string.Empty, "8", "1", "0");
                    root.AppendChild(battle);
                    added++;
                }

                // Phase 1 Battle 3: Rescue Mao Shiba & Wei Xiaobao from Palace eunuchs
                if (root.SelectSingleNode("battle[@key='鹿鼎记_救人']") == null)
                {
                    XmlElement battle = CreateBattleElement(doc, "鹿鼎记_救人", "city2", "音乐.刀间鼓", "主角");
                    XmlNode roles = battle.SelectSingleNode("roles");
                    AddBattleSlot(doc, roles, "1", string.Empty, "0", "2", "1", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "1", "2", "2", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "2", "2", "3", "1");
                    AddBattleSlot(doc, roles, "1", "茅十八", string.Empty, "3", "2", "1");
                    AddBattleSlot(doc, roles, "2", "太监", string.Empty, "7", "1", "0");
                    AddBattleSlot(doc, roles, "2", "太监", string.Empty, "7", "2", "0");
                    AddBattleSlot(doc, roles, "2", "太监", string.Empty, "7", "3", "0");
                    AddBattleSlot(doc, roles, "2", "太监", string.Empty, "8", "2", "0");
                    root.AppendChild(battle);
                    added++;
                }

                // Phase 2 Battle 4: Empress Dowager palace ambush (42 Chapters)
                if (root.SelectSingleNode("battle[@key='鹿鼎记战斗7']") == null)
                {
                    XmlElement battle = CreateBattleElement(doc, "鹿鼎记战斗7", "city2", "音乐.紧张感", "主角#韦小宝");
                    XmlNode roles = battle.SelectSingleNode("roles");
                    AddBattleSlot(doc, roles, "1", string.Empty, "0", "2", "1", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "1", "2", "2", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "2", "2", "3", "1");
                    AddBattleSlot(doc, roles, "2", "太后", string.Empty, "8", "2", "0");
                    AddBattleSlot(doc, roles, "2", "太监", string.Empty, "7", "1", "0");
                    AddBattleSlot(doc, roles, "2", "太监", string.Empty, "7", "3", "0");
                    AddBattleSlot(doc, roles, "2", "精兵铁卫", string.Empty, "8", "1", "0");
                    root.AppendChild(battle);
                    added++;
                }

                // Phase 2 Battle 5: Songshan Pang Toutuo ambush
                if (root.SelectSingleNode("battle[@key='鹿鼎记战斗10']") == null)
                {
                    XmlElement battle = CreateBattleElement(doc, "鹿鼎记战斗10", "city", "音乐.刀间鼓", "主角#韦小宝");
                    XmlNode roles = battle.SelectSingleNode("roles");
                    AddBattleSlot(doc, roles, "1", string.Empty, "0", "2", "1", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "1", "2", "2", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "2", "2", "3", "1");
                    AddBattleSlot(doc, roles, "2", "胖头陀", string.Empty, "8", "2", "0");
                    AddBattleSlot(doc, roles, "2", "神龙教众", string.Empty, "7", "1", "0");
                    AddBattleSlot(doc, roles, "2", "神龙教众", string.Empty, "7", "2", "0");
                    AddBattleSlot(doc, roles, "2", "神龙教众", string.Empty, "7", "3", "0");
                    root.AppendChild(battle);
                    added++;
                }

                // Phase 2 Battle 6: Shenlong Island showdown against Hong Antong
                if (root.SelectSingleNode("battle[@key='鹿鼎记战斗13']") == null)
                {
                    XmlElement battle = CreateBattleElement(doc, "鹿鼎记战斗13", "zhulin", "音乐.武林至尊", "主角");
                    XmlNode roles = battle.SelectSingleNode("roles");
                    AddBattleSlot(doc, roles, "1", string.Empty, "0", "2", "1", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "1", "2", "2", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "2", "2", "3", "1");
                    AddBattleSlot(doc, roles, "1", string.Empty, "3", "1", "2", "1");
                    AddBattleSlot(doc, roles, "2", "洪教主", string.Empty, "8", "2", "0");
                    AddBattleSlot(doc, roles, "2", "陆高轩", string.Empty, "7", "1", "0");
                    AddBattleSlot(doc, roles, "2", "钟志灵", string.Empty, "7", "3", "0");
                    AddBattleSlot(doc, roles, "2", "神龙教众", string.Empty, "8", "1", "0");
                    AddBattleSlot(doc, roles, "2", "神龙教众", string.Empty, "8", "3", "0");
                    root.AppendChild(battle);
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[Ludingji] Added battles.xml entries: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Ludingji] Failed to patch battles.xml: " + ex);
            }

            return xml;
        }

        private static XmlElement CreateBattleElement(XmlDocument doc, string key, string mapKey, string music, string must)
        {
            XmlElement battle = doc.CreateElement("battle");
            battle.SetAttribute("key", key);
            battle.SetAttribute("mapkey", mapKey);
            battle.SetAttribute("music", music);
            battle.SetAttribute("must", must);
            battle.AppendChild(doc.CreateElement("roles"));
            battle.AppendChild(doc.CreateElement("random"));
            return battle;
        }

        private static void AddBattleSlot(XmlDocument doc, XmlNode rolesNode, string team, string key, string index, string x, string y, string face)
        {
            XmlElement slot = doc.CreateElement("role");
            slot.SetAttribute("team", team);
            slot.SetAttribute("key", key);
            slot.SetAttribute("index", index);
            slot.SetAttribute("x", x);
            slot.SetAttribute("y", y);
            slot.SetAttribute("face", face);
            rolesNode.AppendChild(slot);
        }

        private static string PatchAoyisXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null)
                {
                    return xml;
                }

                if (root.SelectSingleNode("aoyi[@name='神龙绝学.化骨绵掌']") != null)
                {
                    return xml;
                }

                // 4 prioritized trigger conditions favoring Wei Xiaobao's signature talents
                // without buffing enemy base Huagu Mianzhang
                string[,] condSpecs =
                {
                    { "talent", "鹿鼎.一品鹿鼎公", string.Empty, "0.5" },
                    { "talent", "隔空取物", string.Empty, "0.4" },
                    { "talent", "神行百变", string.Empty, "0.35" },
                    { "skill", "如来千手法", "10", "0.35" }
                };

                for (int i = 0; i < condSpecs.GetLength(0); i++)
                {
                    XmlElement aoyi = doc.CreateElement("aoyi");
                    aoyi.SetAttribute("name", "神龙绝学.化骨绵掌");
                    aoyi.SetAttribute("start", "化骨绵掌");
                    aoyi.SetAttribute("level", "10");
                    aoyi.SetAttribute("probability", condSpecs[i, 3]);
                    aoyi.SetAttribute("animation", "aoyi_quanpurple");
                    aoyi.SetAttribute("buff", "重伤.5.3.100#内伤.5.3.100#伤害加深.4.3.100");

                    XmlElement cond = doc.CreateElement("condition");
                    cond.SetAttribute("type", condSpecs[i, 0]);
                    cond.SetAttribute("value", condSpecs[i, 1]);
                    if (!string.IsNullOrEmpty(condSpecs[i, 2]))
                    {
                        cond.SetAttribute("level", condSpecs[i, 2]);
                    }
                    aoyi.AppendChild(cond);
                    root.AppendChild(aoyi);
                }

                if (Plugin.OverrideConfig.VerboseLogging.Value)
                {
                    Plugin.Log.LogInfo("[Ludingji] Added Aoyi '神龙绝学.化骨绵掌' entries: 4");
                }

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Ludingji] Failed to patch aoyis.xml: " + ex);
            }

            return xml;
        }

        private static string PatchStorysXml(string xml)
        {
            try
            {
                if (AssetBundleManager.XmlAssets == null)
                {
                    return xml;
                }

                TextAsset ludingjiAsset = AssetBundleManager.XmlAssets.LoadAsset("storysLudingji") as TextAsset;
                if (ludingjiAsset == null || string.IsNullOrEmpty(ludingjiAsset.text))
                {
                    Plugin.Log.LogWarning("[Ludingji] Local 'storysLudingji' TextAsset not found in xml AssetBundle.");
                    return xml;
                }

                XmlDocument targetDoc = new XmlDocument();
                targetDoc.LoadXml(xml);
                XmlElement targetRoot = targetDoc.DocumentElement;
                if (targetRoot == null)
                {
                    return xml;
                }

                XmlDocument sourceDoc = new XmlDocument();
                sourceDoc.LoadXml(ludingjiAsset.text);
                XmlNodeList sourceStories = sourceDoc.SelectNodes("//story");
                if (sourceStories == null)
                {
                    return xml;
                }

                int imported = 0;
                foreach (XmlNode node in sourceStories)
                {
                    XmlElement srcStory = node as XmlElement;
                    if (srcStory == null)
                    {
                        continue;
                    }

                    string name = srcStory.GetAttribute("name");
                    if (!ExpansionStoryNames.Contains(name))
                    {
                        continue;
                    }

                    if (targetRoot.SelectSingleNode("story[@name='" + name + "']") != null)
                    {
                        continue;
                    }

                    XmlElement importedStory = (XmlElement)targetDoc.ImportNode(srcStory, true);
                    FixExpansionStoryFlow(targetDoc, importedStory, name);
                    targetRoot.AppendChild(importedStory);
                    imported++;
                }

                if (imported > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[Ludingji] Imported expansion stories from local bundle: {0}", imported));
                    }
                    return targetDoc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Ludingji] Failed to merge expansion stories: " + ex);
            }

            return xml;
        }

        private static void FixExpansionStoryFlow(XmlDocument doc, XmlElement story, string name)
        {
            // Phase 1 flow & rewards
            if (name == "鹿鼎剧情4.4")
            {
                EnsureResult(doc, story, "map", "北京", "0");
            }
            else if (name == "鹿鼎剧情4.5")
            {
                EnsureResult(doc, story, "story", "鹿鼎剧情4.6", "0");
            }
            else if (name == "鹿鼎剧情4.6")
            {
                EnsureResult(doc, story, "story", "鹿鼎剧情4.7", "0");
            }
            else if (name == "鹿鼎剧情4.8_拒绝")
            {
                ReplaceResults(doc, story, "story", "鹿鼎剧情4.8b", "0");
            }
            else if (name == "鹿鼎剧情4.8b")
            {
                AppendAction(doc, story, "UPGRADE.身法", "双儿#10");
                AppendAction(doc, story, "MAXLEVEL", "华山剑法#1");
            }
            else if (name == "鹿鼎剧情4.8c")
            {
                AppendAction(doc, story, "GET_MONEY", "3000");
                AppendAction(doc, story, "NICK", "御前红人");
                AppendAction(doc, story, "MAXLEVEL", "化骨绵掌#1");
                EnsureResult(doc, story, "map", "北京", "0");
            }
            else if (name == "鹿鼎剧情5")
            {
                EnsureResult(doc, story, "map", "北京", "0");
            }
            else if (name == "鹿鼎剧情6")
            {
                AppendAction(doc, story, "MAXLEVEL", "如来千手法#1");
                EnsureResult(doc, story, "map", "少林寺", "0");
            }
            // Phase 2 flow & upgraded top-tier rewards
            else if (name == "鹿鼎记战斗7_胜")
            {
                AppendAction(doc, story, "ITEM", "神行百变秘籍#1");
                AppendAction(doc, story, "MAXLEVEL", "化骨绵掌#1");
            }
            else if (name == "鹿鼎剧情9")
            {
                EnsureResult(doc, story, "map", "北京", "0");
            }
            else if (name == "鹿鼎剧情13.1a" || name == "鹿鼎剧情13.1b")
            {
                EnsureResult(doc, story, "map", "大地图", "0");
            }
            else if (name == "鹿鼎剧情14.1a_win")
            {
                // Defeating Hong Antong grants his signature top-tier AoE stun talent book
                InsertActionBeforeFirstSelect(doc, story, "ITEM", "碎裂的怒吼#1");
            }
            else if (name == "鹿鼎记_神龙教不当教主")
            {
                AppendAction(doc, story, "JOIN", "韦小宝");
                AppendAction(doc, story, "ITEM", "妙手仁心#1");
                AppendAction(doc, story, "MAXLEVEL", "如来千手法#2");
                EnsureResult(doc, story, "map", "大地图", "0");
            }
            else if (name == "鹿鼎记_神龙教当教主")
            {
                AppendAction(doc, story, "JOIN", "韦小宝");
                AppendAction(doc, story, "NICK", "神龙教主");
                AppendAction(doc, story, "GET_MONEY", "5000");
                AppendAction(doc, story, "LEARN.SKILL", "主角#化骨绵掌#10");
                AppendAction(doc, story, "LEARN.SKILL", "韦小宝#化骨绵掌#10");
                AppendAction(doc, story, "UPGRADE.拳掌", "韦小宝#15");
                AppendAction(doc, story, "GET_POINT", "韦小宝#10");
                AppendAction(doc, story, "MAXLEVEL", "化骨绵掌#2");
                EnsureResult(doc, story, "map", "大地图", "0");
            }
            else if (name == "鹿鼎剧情14.1b")
            {
                // Repair missing TOUCH 苏荃 & invalid <action type="story"> tags with a clean dialogue choice
                RemoveActionsByType(story, "TOUCH");
                RemoveActionsByType(story, "story");
                AppendAction(doc, story, "SELECT", "主角#如何为教主夫人逼毒？#以内力小心导引化毒#强行震散毒气（引发洪安通警觉）");
                ReplaceResults(doc, story, "story", "鹿鼎剧情14.1b_win", "0");
                AddResult(doc, story, "story", "鹿鼎剧情14.1a", "1");
            }
            else if (name == "鹿鼎剧情14.1b_win")
            {
                AppendAction(doc, story, "JOIN", "韦小宝");
                AppendAction(doc, story, "ITEM", "灵心慧质#1");
                AppendAction(doc, story, "LEARN.SKILL", "主角#化骨绵掌#10");
                AppendAction(doc, story, "MAXLEVEL", "化骨绵掌#1");
            }
            else if (name == "鹿鼎剧情14.2.1a" || name == "鹿鼎剧情14.2.2a")
            {
                EnsureResult(doc, story, "map", "大地图", "0");
            }
        }

        private static void AppendAction(XmlDocument doc, XmlElement story, string type, string value)
        {
            if (story.SelectSingleNode("action[@type='" + type + "' and @value='" + value + "']") != null)
            {
                return;
            }
            XmlElement act = doc.CreateElement("action");
            act.SetAttribute("type", type);
            act.SetAttribute("value", value);
            story.AppendChild(act);
        }

        private static void InsertActionBeforeFirstSelect(XmlDocument doc, XmlElement story, string type, string value)
        {
            if (story.SelectSingleNode("action[@type='" + type + "' and @value='" + value + "']") != null)
            {
                return;
            }
            XmlElement act = doc.CreateElement("action");
            act.SetAttribute("type", type);
            act.SetAttribute("value", value);
            XmlNode selectNode = story.SelectSingleNode("action[@type='SELECT']");
            if (selectNode != null)
            {
                story.InsertBefore(act, selectNode);
            }
            else
            {
                story.AppendChild(act);
            }
        }

        private static void RemoveActionsByType(XmlElement story, string type)
        {
            XmlNodeList nodes = story.SelectNodes("action[@type='" + type + "']");
            if (nodes != null)
            {
                for (int i = nodes.Count - 1; i >= 0; i--)
                {
                    story.RemoveChild(nodes[i]);
                }
            }
        }

        private static void EnsureResult(XmlDocument doc, XmlElement story, string type, string value, string ret)
        {
            if (story.SelectSingleNode("result") != null)
            {
                return;
            }
            AddResult(doc, story, type, value, ret);
        }

        private static void AddResult(XmlDocument doc, XmlElement story, string type, string value, string ret)
        {
            XmlElement res = doc.CreateElement("result");
            res.SetAttribute("type", type);
            res.SetAttribute("value", value);
            res.SetAttribute("ret", ret);
            story.AppendChild(res);
        }

        private static void ReplaceResults(XmlDocument doc, XmlElement story, string type, string value, string ret)
        {
            XmlNodeList existing = story.SelectNodes("result");
            if (existing != null)
            {
                for (int i = existing.Count - 1; i >= 0; i--)
                {
                    story.RemoveChild(existing[i]);
                }
            }
            AddResult(doc, story, type, value, ret);
        }

        private static string PatchMapsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                int addedUnits = 0;

                // 1. Hangzhou: Prologue Mao Shiba rescue
                XmlElement hangzhou = doc.SelectSingleNode("//map[@name='杭州']") as XmlElement;
                if (hangzhou != null && hangzhou.SelectSingleNode("mapunit[@name='茅十八']") == null)
                {
                    XmlElement unit = CreateMapUnit(doc, "茅十八", "头像.刀客", "江南茶馆外似有官兵追捕一名大汉。");
                    AddMapEvent(doc, unit, "story", "鹿鼎剧情1", "once", "100", null);
                    InsertBeforeReturnUnit(hangzhou, unit);
                    addedUnits++;
                }

                // 2. Beijing: Prologue + Mid-game + Phase 2 Empress Dowager / 42 Chapters
                XmlElement beijing = doc.SelectSingleNode("//map[@name='北京']") as XmlElement;
                if (beijing != null)
                {
                    if (beijing.SelectSingleNode("mapunit[@name='京城茶肆']") == null)
                    {
                        XmlElement prologueUnit = CreateMapUnit(doc, "京城茶肆", "地图.城市2", "京城街巷近日风云涌动，似有大事发生。");
                        AddMapEvent(doc, prologueUnit, "story", "鹿鼎剧情1.1.2", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎记_救援茅十八_胜" }
                        });
                        AddMapEvent(doc, prologueUnit, "story", "鹿鼎剧情1.2", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎记_助陈近南_胜" }
                        });
                        AddMapEvent(doc, prologueUnit, "story", "鹿鼎剧情1.3", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎记_救人_胜a" },
                            new[] { "should_not_finish", "鹿鼎记_北京韦小宝加入" }
                        });
                        InsertBeforeReturnUnit(beijing, prologueUnit);
                        addedUnits++;
                    }

                    if (beijing.SelectSingleNode("mapunit[@name='皇宫风云']") == null)
                    {
                        XmlElement midUnit = CreateMapUnit(doc, "皇宫风云", "头像.康熙", "鳌拜伏诛后，宫中与天地会暗流涌动。");
                        AddMapEvent(doc, midUnit, "story", "鹿鼎剧情4", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎记_皇宫鳌拜结束" },
                            new[] { "in_team", "韦小宝" }
                        });
                        AddMapEvent(doc, midUnit, "story", "鹿鼎剧情4.2", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎剧情4" },
                            new[] { "in_team", "韦小宝" }
                        });
                        AddMapEvent(doc, midUnit, "story", "鹿鼎剧情4.4", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎剧情4.2" },
                            new[] { "in_team", "韦小宝" }
                        });
                        AddMapEvent(doc, midUnit, "story", "鹿鼎剧情4.5", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎剧情4.4" },
                            new[] { "in_team", "韦小宝" }
                        });
                        AddMapEvent(doc, midUnit, "story", "鹿鼎剧情5", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎剧情4.7" },
                            new[] { "in_team", "韦小宝" }
                        });
                        // Phase 2 Beijing triggers
                        AddMapEvent(doc, midUnit, "story", "鹿鼎剧情7", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎剧情6" },
                            new[] { "should_finish", "鹿鼎记_皇宫太后7" },
                            new[] { "in_team", "韦小宝" }
                        });
                        AddMapEvent(doc, midUnit, "story", "鹿鼎剧情9", "once", "100", new[]
                        {
                            new[] { "should_finish", "鹿鼎记战斗7_胜" },
                            new[] { "in_team", "韦小宝" },
                            new[] { "in_team", "双儿" }
                        });
                        InsertBeforeReturnUnit(beijing, midUnit);
                        addedUnits++;
                    }
                }

                // 3. Shaolin Temple: Wei Xiaobao monk training
                XmlElement shaolin = doc.SelectSingleNode("//map[@name='少林寺']") as XmlElement;
                if (shaolin != null && shaolin.SelectSingleNode("mapunit[@name='悔聪禅师']") == null)
                {
                    XmlElement unit = CreateMapUnit(doc, "悔聪禅师", "头像.老和尚", "少林方丈正在等候韦大人代帝出家。");
                    AddMapEvent(doc, unit, "story", "鹿鼎剧情6", "once", "100", new[]
                    {
                        new[] { "should_finish", "鹿鼎剧情5" },
                        new[] { "in_team", "韦小宝" }
                    });
                    InsertBeforeReturnUnit(shaolin, unit);
                    addedUnits++;
                }

                // 4. Songshan (Phase 2): Pang Toutuo ambush for 42 Chapters
                XmlElement songshan = doc.SelectSingleNode("//map[@name='嵩山']") as XmlElement;
                if (songshan != null && songshan.SelectSingleNode("mapunit[@name='胖头陀']") == null)
                {
                    XmlElement unit = CreateMapUnit(doc, "胖头陀", "头像.传功长老", "神龙教胖头陀正在山道截堵韦小宝！");
                    AddMapEvent(doc, unit, "story", "鹿鼎剧情13", "once", "100", new[]
                    {
                        new[] { "should_finish", "鹿鼎剧情9" },
                        new[] { "in_team", "韦小宝" }
                    });
                    InsertBeforeReturnUnit(songshan, unit);
                    addedUnits++;
                }

                // 5. World Map -> Shenlong Island (Phase 2 finale after Songshan win OR lose)
                XmlElement shenlongUnit = doc.SelectSingleNode("//map[@name='大地图']/mapunit[@name='神龙岛']") as XmlElement;
                if (shenlongUnit != null && shenlongUnit.SelectSingleNode("event[@value='鹿鼎剧情14']") == null)
                {
                    AddMapEvent(doc, shenlongUnit, "story", "鹿鼎剧情14", "once", "100", new[]
                    {
                        new[] { "should_finish", "鹿鼎剧情13.1a" },
                        new[] { "should_not_finish", "鹿鼎剧情14" }
                    });
                    AddMapEvent(doc, shenlongUnit, "story", "鹿鼎剧情14", "once", "100", new[]
                    {
                        new[] { "should_finish", "鹿鼎剧情13.1b" },
                        new[] { "should_not_finish", "鹿鼎剧情14" }
                    });
                    addedUnits++;
                }

                if (addedUnits > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[Ludingji] Added maps.xml entry units/triggers: {0}", addedUnits));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Ludingji] Failed to patch maps.xml: " + ex);
            }

            return xml;
        }

        private static XmlElement CreateMapUnit(XmlDocument doc, string name, string pic, string description)
        {
            XmlElement unit = doc.CreateElement("mapunit");
            unit.SetAttribute("name", name);
            unit.SetAttribute("pic", pic);
            unit.SetAttribute("description", description);
            unit.SetAttribute("x", "-1");
            unit.SetAttribute("y", "-1");
            return unit;
        }

        private static void AddMapEvent(XmlDocument doc, XmlElement unit, string type, string value, string repeat, string probability, string[][] conditions)
        {
            XmlElement ev = doc.CreateElement("event");
            ev.SetAttribute("type", type);
            ev.SetAttribute("value", value);
            ev.SetAttribute("repeat", repeat);
            ev.SetAttribute("probability", probability);
            ev.SetAttribute("image", string.Empty);
            ev.SetAttribute("description", string.Empty);

            if (conditions != null)
            {
                for (int i = 0; i < conditions.Length; i++)
                {
                    XmlElement cond = doc.CreateElement("condition");
                    cond.SetAttribute("type", conditions[i][0]);
                    cond.SetAttribute("value", conditions[i][1]);
                    ev.AppendChild(cond);
                }
            }

            unit.AppendChild(ev);
        }

        private static void InsertBeforeReturnUnit(XmlElement mapElement, XmlElement newUnit)
        {
            XmlNode returnUnit = mapElement.SelectSingleNode("mapunit[@name='返回']");
            if (returnUnit != null)
            {
                mapElement.InsertBefore(newUnit, returnUnit);
            }
            else
            {
                mapElement.AppendChild(newUnit);
            }
        }
    }
}
