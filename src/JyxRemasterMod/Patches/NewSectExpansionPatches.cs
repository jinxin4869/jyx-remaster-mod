using System;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using UnityEngine;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.6 Playable Sects Expansion:
    /// - Adds 玄火教 (Yang Saber) and 六扇门 (Yin Saber) directly into menpai.xml before 无门派.
    /// - Provides full sect entry, sparring, and graduation stories granting sect-exclusive
    ///   graduate titles and talents (玄火教: 至刚至阳 + 刀法增益; 六扇门: 追魂 + 鬼魅).
    /// - For non-sect players, replaces free visiting with high-stakes 3v3 sect raid ("踢馆讨伐")
    ///   battles to earn the sect's saber manuals &amp; signature blades (without sect-exclusive talents).
    /// - Provides automatic fallback for the 4 new NPC portraits until custom art is placed in Mod/Heads/.
    /// </summary>
    [HarmonyPatch]
    internal static class NewSectExpansionPatches
    {
        private static bool _inHeadFallbackLookup;

        // 1. Automatic portrait fallback until user places custom Mod/Heads/mod_*.png
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Resource), nameof(Resource.GetImage))]
        private static void GetImageSectHeadFallbackPostfix(string key, bool forceLoadFromResource, ref Sprite __result)
        {
            if (__result != null || _inHeadFallbackLookup || string.IsNullOrEmpty(key))
            {
                return;
            }

            string fallbackKey;
            if (!NewSectExpansionCatalog.TryGetHeadFallback(key, out fallbackKey))
            {
                return;
            }

            _inHeadFallbackLookup = true;
            try
            {
                __result = Resource.GetImage(fallbackKey, forceLoadFromResource);
            }
            finally
            {
                _inHeadFallbackLookup = false;
            }
        }

        // 2. Runtime XML injections for resource, menpai, roles, battles, storys, maps
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlNewSectsPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableSaberExpansion.Value
                || !Plugin.OverrideConfig.EnableNewSaberSects.Value
                || string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (string.Equals(url, "resource", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchResourceXml(__result);
            }
            else if (string.Equals(url, "menpai", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchMenpaiXml(__result);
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
                for (int i = 0; i < NewSectExpansionCatalog.CustomNpcHeads.Length; i++)
                {
                    NewSectNpcHeadSpec spec = NewSectExpansionCatalog.CustomNpcHeads[i];
                    if (root.SelectSingleNode("resource[@key='" + spec.PicKey + "']") != null) continue;

                    XmlElement res = doc.CreateElement("resource");
                    res.SetAttribute("key", spec.PicKey);
                    res.SetAttribute("value", spec.ResourcePath);
                    root.AppendChild(res);
                    added++;
                }

                return added > 0 ? doc.OuterXml : xml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NewSects] Failed to patch resource.xml: " + ex);
                return xml;
            }
        }

        private static string PatchMenpaiXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                XmlNode noSectNode = root.SelectSingleNode("menpai[@name='无门派']");
                int added = 0;
                for (int i = 0; i < NewSectExpansionCatalog.NewSects.Length; i++)
                {
                    NewSectSpec s = NewSectExpansionCatalog.NewSects[i];
                    if (root.SelectSingleNode("menpai[@name='" + s.Name + "']") != null) continue;

                    XmlElement mp = doc.CreateElement("menpai");
                    mp.SetAttribute("name", s.Name);
                    mp.SetAttribute("story", s.EntryStory);
                    mp.SetAttribute("zhuxiu", s.Zhuxiu);
                    mp.SetAttribute("wuxue", s.Wuxue);
                    mp.SetAttribute("shifu", s.Shifu);
                    mp.SetAttribute("tedian", s.Tedian);
                    mp.SetAttribute("pic", s.PicKey);
                    mp.SetAttribute("bg", s.BackgroundKey);
                    mp.SetAttribute("info", s.Info);

                    if (noSectNode != null)
                    {
                        root.InsertBefore(mp, noSectNode);
                    }
                    else
                    {
                        root.AppendChild(mp);
                    }
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[NewSects] Added {0} selectable sects to menpai.xml (玄火教, 六扇门).", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NewSects] Failed to patch menpai.xml: " + ex);
            }
            return xml;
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
                for (int i = 0; i < NewSectExpansionCatalog.NewSectRoles.Length; i++)
                {
                    NewSectRoleSpec r = NewSectExpansionCatalog.NewSectRoles[i];
                    if (root.SelectSingleNode("role[@key='" + r.Key + "']") != null) continue;

                    XmlElement role = doc.CreateElement("role");
                    role.SetAttribute("key", r.Key);
                    role.SetAttribute("name", r.Name);
                    role.SetAttribute("head", r.HeadKey);
                    role.SetAttribute("animation", r.Animation);
                    role.SetAttribute("female", r.Female.ToString());
                    role.SetAttribute("level", r.Level.ToString());
                    role.SetAttribute("maxhp", r.MaxHp.ToString());
                    role.SetAttribute("hp", r.MaxHp.ToString());
                    role.SetAttribute("maxmp", r.MaxMp.ToString());
                    role.SetAttribute("mp", r.MaxMp.ToString());
                    role.SetAttribute("bili", r.Bili.ToString());
                    role.SetAttribute("shenfa", r.Shenfa.ToString());
                    role.SetAttribute("gengu", r.Gengu.ToString());
                    role.SetAttribute("dingli", r.Dingli.ToString());
                    role.SetAttribute("wuxing", r.Wuxing.ToString());
                    role.SetAttribute("fuyuan", r.Fuyuan.ToString());
                    role.SetAttribute("quanzhang", "40");
                    role.SetAttribute("jianfa", "40");
                    role.SetAttribute("daofa", r.Daofa.ToString());
                    role.SetAttribute("qimen", "30");
                    role.SetAttribute("wuxue", "-1");
                    role.SetAttribute("arena", "no");
                    role.SetAttribute("grow_template", "刀客");
                    role.SetAttribute("talent", r.Talent ?? string.Empty);

                    role.AppendChild(doc.CreateElement("special_skills"));

                    XmlElement internals = doc.CreateElement("internal_skills");
                    XmlElement ns = doc.CreateElement("internal_skill");
                    ns.SetAttribute("name", r.InternalSkillName);
                    ns.SetAttribute("level", r.InternalSkillLevel.ToString());
                    ns.SetAttribute("maxlevel", Math.Max(10, r.InternalSkillLevel).ToString());
                    ns.SetAttribute("equipped", "1");
                    internals.AppendChild(ns);
                    role.AppendChild(internals);

                    XmlElement items = doc.CreateElement("items");
                    for (int eq = 0; eq < r.EquipItems.Length; eq++)
                    {
                        XmlElement it = doc.CreateElement("item");
                        it.SetAttribute("name", r.EquipItems[eq]);
                        items.AppendChild(it);
                    }
                    role.AppendChild(items);

                    XmlElement skills = doc.CreateElement("skills");
                    for (int s = 0; s < r.SkillPairs.Length; s++)
                    {
                        string[] kv = r.SkillPairs[s].Split(':');
                        if (kv.Length == 2)
                        {
                            XmlElement sk = doc.CreateElement("skill");
                            sk.SetAttribute("name", kv[0]);
                            sk.SetAttribute("level", kv[1]);
                            sk.SetAttribute("maxlevel", kv[1]);
                            skills.AppendChild(sk);
                        }
                    }
                    role.AppendChild(skills);

                    root.AppendChild(role);
                    added++;
                }

                return added > 0 ? doc.OuterXml : xml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NewSects] Failed to patch roles.xml: " + ex);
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
                // 玄火教: 門内修練(1v1) / 出師試練(1v1) / 外派踢馆討伐戦(3v3)
                added += EnsureBattle(doc, root, "mod_sect_xuanhuo_sparring", "menpai2", "音乐.圣火令", 1, new[] { "瑶姬" });
                added += EnsureBattle(doc, root, "mod_sect_xuanhuo_grad", "menpai3", "音乐.紧张感", 2, new[] { "玄离" });
                added += EnsureBattle(doc, root, "mod_sect_xuanhuo_raid", "menpai3", "音乐.武林至尊", 3, new[] { "玄离", "瑶姬", "玄火护法" });

                // 六扇门: 門内切磋(1v1) / 出師試練(1v1) / 外派強闖総衙討伐戦(3v3)
                added += EnsureBattle(doc, root, "mod_sect_liusanmen_sparring", "city", "音乐.太行八径", 1, new[] { "冷无情" });
                added += EnsureBattle(doc, root, "mod_sect_liusanmen_grad", "city2", "音乐.紧张感", 2, new[] { "刘雄" });
                added += EnsureBattle(doc, root, "mod_sect_liusanmen_raid", "city2", "音乐.武林至尊", 3, new[] { "刘雄", "冷无情", "六扇门神捕" });

                return added > 0 ? doc.OuterXml : xml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NewSects] Failed to patch battles.xml: " + ex);
                return xml;
            }
        }

        private static int EnsureBattle(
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
            int[,] allyCoords = { { 2, 2 }, { 2, 1 }, { 2, 3 } };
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

                // Safe non-gameover defeat stories
                EnsureSimpleReturnStory(doc, root, "mod_sect_xuanhuo_lose", "玄火教总坛", "瑶姬#莫要气馁，玄火刀法讲究以气驭焰，多加磨砺再来试手便是！");
                EnsureSimpleReturnStory(doc, root, "mod_sect_liusanmen_lose", "六扇门总衙", "冷无情#刀意尚欠火候，整顿后再来向本捕讨教吧。");
                EnsureSimpleReturnStory(doc, root, "mod_sect_raid_lose", "大地图", "主角#对方门派底蕴深厚，果然名不虚传……待我武艺更进一步再来踢馆！");

                // ==================== 1. 玄火教 入門・修練・出師・踢館 ====================
                if (root.SelectSingleNode("story[@name='门派玄火教_入门']") == null)
                {
                    XmlElement st = doc.CreateElement("story");
                    st.SetAttribute("name", "门派玄火教_入门");
                    AppendAction(doc, st, "BACKGROUND", "地图.大殿2");
                    AppendAction(doc, st, "MUSIC", "音乐.圣火令");
                    AppendAction(doc, st, "DIALOG", "瑶姬#欢迎来到南疆玄火教！教主玄离见你骨格清奇、极具刀道天赋，特许你拜入本教门下。");
                    AppendAction(doc, st, "DIALOG", "玄离#哼，入我玄火教，便要以至阳烈火锤炼刀心！这册【玄火刀法秘籍】先赐予你打牢根基。");
                    AppendAction(doc, st, "DIALOG", "玄离#先在教中与瑶姬切磋磨砺，待学成心法后再来接受本座的出师试炼。若初入江湖功力尚浅，亦可随时外出历练后再回总坛迎战！通过试炼者，本座亲赐【玄火圣使】称号与门派专属天赋！");
                    AppendAction(doc, st, "MENPAI", NewSectExpansionCatalog.XuanhuoSectName);
                    AppendAction(doc, st, "GROWTEMPLATE", "主角#刀客");
                    AppendAction(doc, st, "ITEM", "玄火刀法秘籍#1");
                    AppendAction(doc, st, "LOG", "拜入玄火教，获赐【玄火刀法秘籍】。");
                    AppendResult(doc, st, "map", "玄火教总坛", "0");
                    root.AppendChild(st);
                }

                // 瑶姬 門内切磋 -> 玄阳离火功秘籍 + 玄火断玉刀
                EnsureDuelChain(
                    doc, root,
                    "mod_sect_xuanhuo_yaoji", "mod_sect_xuanhuo_sparring", "玄火教总坛", "mod_sect_xuanhuo_lose",
                    "瑶姬#师弟，玄火刀法若无本门烈阳心法相辅，便难发焚空之威。先接师姐几招，胜过我便将心法与宝刀交予你！",
                    "是否与瑶姬师姐切磋刀法？",
                    "瑶姬#好精妙的刀势！这卷【玄阳离火功秘籍】与【玄火断玉刀】便归你了，快去准备玄离教主的出师试炼吧！",
                    new[] { "玄阳离火功秘籍#1", "玄火断玉刀#1" },
                    new[] { "玄阳离火功" },
                    null, null, null);

                // 玄离（玄火教主）出師試練 -> 称号【玄火圣使】 + 門派限定天賦【至刚至阳】【刀法增益】
                EnsureDuelChain(
                    doc, root,
                    "mod_sect_xuanhuo_grad", "mod_sect_xuanhuo_grad", "大地图", "mod_sect_xuanhuo_lose",
                    "玄离#你已尽得瑶姬所授心法与宝刀，今日便是你的出师试炼！若能接下本座的玄火绝刀，便赐你【玄火圣使】之名与至阳刀心！",
                    "是否接受玄离教主的出师试炼？",
                    "玄离#哈哈哈哈！好一个至阳烈焰刀！从今日起你便是本教【玄火圣使】，赐你门派专属天赋【至刚至阳】与【刀法增益】，去闯荡中原武林吧！",
                    null,
                    new[] { "玄火刀法" },
                    "玄火圣使",
                    new[] { "至刚至阳", "刀法增益" },
                    "通过玄离教主试炼，出师玄火教并获赐专属天赋【至刚至阳】【刀法增益】。");

                // 出師後 瑶姬自由切磋
                EnsureReplayChain(
                    doc, root,
                    "mod_sect_xuanhuo_replay", "mod_sect_xuanhuo_sparring", "玄火教总坛", "mod_sect_xuanhuo_lose",
                    "瑶姬#师弟回山啦！要不要再来跟师姐切磋几招活动筋骨？",
                    "瑶姬#哈哈，师弟在江湖上果然越发精进了！");

                // 非玄火教：外派踢馆討伐戦 -> 玄火刀法秘籍 + 玄火断玉刀（天賦・称号は不可）
                EnsureDuelChain(
                    doc, root,
                    "mod_sect_xuanhuo_raid", "mod_sect_xuanhuo_raid", "大地图", "mod_sect_raid_lose",
                    "玄离#放肆！非我玄火教弟子竟敢擅闯南疆圣坛！既想窥探本教【玄火刀法】，便接下本座与圣女、护法大阵一战吧！",
                    "【踢馆讨伐】是否强闯玄火教总坛挑战玄离与圣女大阵（3v3高难总力战）？",
                    "玄离#咳……中原武林竟有这等人物！技不如人，这册【玄火刀法秘籍】与【玄火断玉刀】任你取走便是！（注：玄火教专属天赋与称号仅限入门出师者获得）",
                    new[] { "玄火刀法秘籍#1", "玄火断玉刀#1" },
                    new[] { "玄火刀法" },
                    null, null,
                    "力克玄火教总坛大阵，夺得【玄火刀法秘籍】与【玄火断玉刀】。");

                // ==================== 2. 六扇门 入門・修練・出師・踢館 ====================
                if (root.SelectSingleNode("story[@name='门派六扇门_入门']") == null)
                {
                    XmlElement st = doc.CreateElement("story");
                    st.SetAttribute("name", "门派六扇门_入门");
                    AppendAction(doc, st, "BACKGROUND", "地图.平西王府");
                    AppendAction(doc, st, "MUSIC", "音乐.太行八径");
                    AppendAction(doc, st, "DIALOG", "冷无情#既然决意投身六扇门，便要谨记铁律：缉凶除恶，出刀无情！");
                    AppendAction(doc, st, "DIALOG", "刘雄#老夫乃六扇门总捕头刘雄，先授你【五虎断门刀秘籍】作为入衙刀法。先向冷无情请教切磋、领悟至阴刀意，再通过老夫考核，方可获封【六扇金章】与专属捕快天赋！若初入江湖实力尚浅，也可先外出巡查历练后再回总衙考核。");
                    AppendAction(doc, st, "MENPAI", NewSectExpansionCatalog.LiusanmenSectName);
                    AppendAction(doc, st, "GROWTEMPLATE", "主角#刀客");
                    AppendAction(doc, st, "ITEM", "五虎断门刀秘籍#1");
                    AppendAction(doc, st, "LOG", "拜入六扇门，获赐【五虎断门刀秘籍】。");
                    AppendResult(doc, st, "map", "六扇门总衙", "0");
                    root.AppendChild(st);
                }

                // 冷无情（四大神捕之首）切磋 -> 圆月天刀秘籍 + 圆月弯刀
                EnsureDuelChain(
                    doc, root,
                    "mod_sect_liusanmen_liuxiong", "mod_sect_liusanmen_sparring", "六扇门总衙", "mod_sect_liusanmen_lose",
                    "冷无情#五虎断门刀刚猛有余，但缉拿绝顶高手还需至阴诡谲的【圆月天刀】！来与我切磋一场，胜了便将绝学与弯刀传你！",
                    "是否向四大神捕之首冷无情请教切磋圆月天刀？",
                    "冷无情#好快的身法与眼力！这卷【圆月天刀秘籍】与神兵【圆月弯刀】交予你了，去见刘雄总捕头接受金章出师考核吧！",
                    new[] { "圆月天刀秘籍#1", "圆月弯刀#1" },
                    new[] { "五虎断门刀" },
                    null, null, null);

                // 刘雄（六扇门总捕头）出師考核 -> 称号【六扇金章】 + 門派限定天賦【追魂】【鬼魅】
                EnsureDuelChain(
                    doc, root,
                    "mod_sect_liusanmen_grad", "mod_sect_liusanmen_grad", "大地图", "mod_sect_liusanmen_lose",
                    "刘雄#冷无情已将圆月天刀倾囊相授。今日由老夫亲自校考，胜过老夫便赐你【六扇金章】与神捕专属天赋！",
                    "是否接受刘雄总捕头的金章出师考核？",
                    "刘雄#刀意凝练、追魂夺命！即日起封你为【六扇金章】捕头，赐予专属天赋【追魂】与【鬼魅】，代衙门巡行江湖吧！",
                    null,
                    new[] { "圆月天刀" },
                    "六扇金章",
                    new[] { "追魂", "鬼魅" },
                    "通过刘雄总捕头考核，出师六扇门并获赐专属天赋【追魂】【鬼魅】。");

                // 出師後 冷无情自由切磋
                EnsureReplayChain(
                    doc, root,
                    "mod_sect_liusanmen_replay", "mod_sect_liusanmen_sparring", "六扇门总衙", "mod_sect_liusanmen_lose",
                    "冷无情#金章捕头回衙了？可要与我再演练几招圆月天刀？",
                    "冷无情#痛快！你的刀法愈发凌厉无双了！");

                // 非六扇门：外派強闖総衙討伐戦 -> 圆月天刀秘籍 + 圆月弯刀（天賦・称号は不可）
                EnsureDuelChain(
                    doc, root,
                    "mod_sect_liusanmen_raid", "mod_sect_liusanmen_raid", "大地图", "mod_sect_raid_lose",
                    "刘雄#大胆狂徒！六扇门重地岂容外派武人擅闯？若想强夺本衙镇门绝学【圆月天刀】，先破老夫与冷无情的名捕大阵！",
                    "【强闯总衙】是否挑战刘雄总捕头与名捕大阵（3v3高难总力战）？",
                    "刘雄#好霸道的武功……老夫认栽！【圆月天刀秘籍】与【圆月弯刀】交予你便是！（注：六扇门专属天赋与称号仅限入门出师者获得）",
                    new[] { "圆月天刀秘籍#1", "圆月弯刀#1" },
                    new[] { "圆月天刀" },
                    null, null,
                    "力破六扇门总衙大阵，夺得【圆月天刀秘籍】与【圆月弯刀】。");

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NewSects] Failed to patch storys.xml: " + ex);
                return xml;
            }
        }

        private static void EnsureSimpleReturnStory(XmlDocument doc, XmlElement root, string name, string returnMap, string dialog)
        {
            if (root.SelectSingleNode("story[@name='" + name + "']") != null) return;
            XmlElement st = doc.CreateElement("story");
            st.SetAttribute("name", name);
            AppendAction(doc, st, "DIALOG", dialog);
            AppendResult(doc, st, "map", returnMap, "0");
            root.AppendChild(st);
        }

        private static void EnsureDuelChain(
            XmlDocument doc,
            XmlElement root,
            string prefix,
            string battleKey,
            string winReturnMap,
            string loseStory,
            string introDialog,
            string selectPrompt,
            string winDialog,
            string[] items,
            string[] unlockSkills,
            string nick,
            string[] exclusiveTalents,
            string logText)
        {
            string startName = prefix + "_start";
            string battleStory = prefix + "_battle_story";
            string winName = prefix + "_win";

            if (root.SelectSingleNode("story[@name='" + startName + "']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", startName);
                AppendAction(doc, st, "DIALOG", introDialog);
                AppendAction(doc, st, "SELECT", "主角#" + selectPrompt + "#拔刀迎战！#暂且退下");
                AppendResult(doc, st, "story", battleStory, "0");
                root.AppendChild(st);
            }

            if (root.SelectSingleNode("story[@name='" + battleStory + "']") == null)
            {
                XmlElement sb = doc.CreateElement("story");
                sb.SetAttribute("name", battleStory);
                AppendAction(doc, sb, "BATTLE", battleKey);
                AppendResult(doc, sb, "story", winName, "win");
                AppendResult(doc, sb, "story", loseStory, "lose");
                root.AppendChild(sb);
            }

            if (root.SelectSingleNode("story[@name='" + winName + "']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", winName);
                AppendAction(doc, sw, "DIALOG", winDialog);

                if (items != null)
                {
                    for (int i = 0; i < items.Length; i++)
                    {
                        AppendAction(doc, sw, "ITEM", items[i]);
                    }
                }
                if (!string.IsNullOrEmpty(nick))
                {
                    AppendAction(doc, sw, "NICK", nick);
                }
                if (exclusiveTalents != null)
                {
                    for (int i = 0; i < exclusiveTalents.Length; i++)
                    {
                        AppendAction(doc, sw, "LEARN.TALENT", "主角#" + exclusiveTalents[i]);
                    }
                }
                if (unlockSkills != null)
                {
                    for (int i = 0; i < unlockSkills.Length; i++)
                    {
                        AppendAction(doc, sw, "MOD_SABER_UNLOCK_ONCE", unlockSkills[i] + "#1");
                    }
                }
                if (!string.IsNullOrEmpty(logText))
                {
                    AppendAction(doc, sw, "LOG", logText);
                }

                AppendResult(doc, sw, "map", winReturnMap, "0");
                root.AppendChild(sw);
            }
        }

        private static void EnsureReplayChain(
            XmlDocument doc,
            XmlElement root,
            string prefix,
            string battleKey,
            string returnMap,
            string loseStory,
            string introDialog,
            string winDialog)
        {
            string startName = prefix + "_start";
            string battleStory = prefix + "_battle_story";
            string winName = prefix + "_win";

            if (root.SelectSingleNode("story[@name='" + startName + "']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", startName);
                AppendAction(doc, st, "DIALOG", introDialog);
                AppendAction(doc, st, "SELECT", "主角#是否切磋演练？#请赐教！#下次再来");
                AppendResult(doc, st, "story", battleStory, "0");
                root.AppendChild(st);
            }
            if (root.SelectSingleNode("story[@name='" + battleStory + "']") == null)
            {
                XmlElement sb = doc.CreateElement("story");
                sb.SetAttribute("name", battleStory);
                AppendAction(doc, sb, "BATTLE", battleKey);
                AppendResult(doc, sb, "story", winName, "win");
                AppendResult(doc, sb, "story", loseStory, "lose");
                root.AppendChild(sb);
            }
            if (root.SelectSingleNode("story[@name='" + winName + "']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", winName);
                AppendAction(doc, sw, "DIALOG", winDialog);
                AppendResult(doc, sw, "map", returnMap, "0");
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

                XmlElement bigMap = root.SelectSingleNode("map[@name='大地图']") as XmlElement;
                if (bigMap != null)
                {
                    for (int i = 0; i < NewSectExpansionCatalog.NewSects.Length; i++)
                    {
                        NewSectSpec s = NewSectExpansionCatalog.NewSects[i];
                        if (bigMap.SelectSingleNode("mapunit[@name='" + s.BigMapUnitName + "']") != null) continue;

                        XmlElement unit = doc.CreateElement("mapunit");
                        unit.SetAttribute("name", s.BigMapUnitName);
                        unit.SetAttribute("description", s.Name + "总坛所在。");
                        unit.SetAttribute("pic", string.Empty);
                        unit.SetAttribute("x", s.BigMapX.ToString());
                        unit.SetAttribute("y", s.BigMapY.ToString());

                        // Event 1: In sect -> enter sect map freely
                        XmlElement evIn = doc.CreateElement("event");
                        evIn.SetAttribute("type", "map");
                        evIn.SetAttribute("value", s.SectMapName);
                        evIn.SetAttribute("probability", "100");
                        evIn.SetAttribute("repeat", string.Empty);
                        evIn.SetAttribute("image", s.BigMapTownImage);
                        evIn.SetAttribute("description", string.Empty);
                        XmlElement condIn = doc.CreateElement("condition");
                        condIn.SetAttribute("type", "in_menpai");
                        condIn.SetAttribute("value", s.Name);
                        evIn.AppendChild(condIn);
                        unit.AppendChild(evIn);

                        // Event 2: Not in sect & raid not yet cleared -> kick-the-door raid battle!
                        XmlElement evOut = doc.CreateElement("event");
                        evOut.SetAttribute("type", "story");
                        evOut.SetAttribute("value", s.RaidWinFlagStory.Replace("_win", "_start"));
                        evOut.SetAttribute("probability", "100");
                        evOut.SetAttribute("repeat", string.Empty);
                        evOut.SetAttribute("image", s.BigMapTownImage);
                        evOut.SetAttribute("description", string.Empty);
                        XmlElement condOut = doc.CreateElement("condition");
                        condOut.SetAttribute("type", "not_in_menpai");
                        condOut.SetAttribute("value", s.Name);
                        evOut.AppendChild(condOut);
                        XmlElement condNotDone = doc.CreateElement("condition");
                        condNotDone.SetAttribute("type", "should_not_finish");
                        condNotDone.SetAttribute("value", s.RaidWinFlagStory);
                        evOut.AppendChild(condNotDone);
                        unit.AppendChild(evOut);

                        bigMap.AppendChild(unit);
                    }
                }

                // Interior map 1: 玄火教总坛
                if (root.SelectSingleNode("map[@name='玄火教总坛']") == null)
                {
                    XmlElement map = doc.CreateElement("map");
                    map.SetAttribute("name", "玄火教总坛");
                    map.SetAttribute("pic", "地图.大殿2");
                    map.SetAttribute("desc", "南疆玄火教圣火大殿，殿中烈焰长明，刀气炽热逼人。");

                    // 瑶姬: before sparring win -> sparring; after -> replay
                    XmlElement uYaoji = CreateMapUnit(doc, "瑶姬", "玄火教圣女・师姐，可向其切磋请教【玄阳离火功】与宝刀");
                    AppendUnitStoryEvent(doc, uYaoji, "mod_sect_xuanhuo_yaoji_start", "should_not_finish", "mod_sect_xuanhuo_yaoji_win");
                    AppendUnitStoryEvent(doc, uYaoji, "mod_sect_xuanhuo_replay_start", "should_finish", "mod_sect_xuanhuo_yaoji_win");
                    map.AppendChild(uYaoji);

                    // 玄离（玄火教主）: available after 瑶姬 sparring until graduation
                    XmlElement uLeader = CreateMapUnit(doc, "玄离", "玄火教教主，通过出师试炼可获专属天赋【至刚至阳】【刀法增益】");
                    XmlElement evGrad = doc.CreateElement("event");
                    evGrad.SetAttribute("type", "story");
                    evGrad.SetAttribute("value", "mod_sect_xuanhuo_grad_start");
                    evGrad.SetAttribute("probability", "100");
                    evGrad.SetAttribute("repeat", string.Empty);
                    evGrad.SetAttribute("image", string.Empty);
                    evGrad.SetAttribute("description", string.Empty);
                    AppendCondition(doc, evGrad, "should_finish", "mod_sect_xuanhuo_yaoji_win");
                    AppendCondition(doc, evGrad, "should_not_finish", "mod_sect_xuanhuo_grad_win");
                    uLeader.AppendChild(evGrad);
                    map.AppendChild(uLeader);

                    // Safe exit to world map (prevents soft-lock if player wants to train before graduation)
                    XmlElement uExit = CreateMapUnit(doc, "外出历练（大地图）", "离开玄火教总坛前往中原江湖历练");
                    AppendUnitMapEvent(doc, uExit, "大地图");
                    map.AppendChild(uExit);

                    root.AppendChild(map);
                }

                // Interior map 2: 六扇门总衙
                if (root.SelectSingleNode("map[@name='六扇门总衙']") == null)
                {
                    XmlElement map = doc.CreateElement("map");
                    map.SetAttribute("name", "六扇门总衙");
                    map.SetAttribute("pic", "地图.平西王府");
                    map.SetAttribute("desc", "京畿六扇门总衙大堂，悬有“明镜高悬”匾额，捕快往来森严。");

                    XmlElement uLeng = CreateMapUnit(doc, "冷无情", "六扇门四大神捕之首，可向其切磋请教至阴绝学【圆月天刀】与弯刀");
                    AppendUnitStoryEvent(doc, uLeng, "mod_sect_liusanmen_liuxiong_start", "should_not_finish", "mod_sect_liusanmen_liuxiong_win");
                    AppendUnitStoryEvent(doc, uLeng, "mod_sect_liusanmen_replay_start", "should_finish", "mod_sect_liusanmen_liuxiong_win");
                    map.AppendChild(uLeng);

                    XmlElement uChief = CreateMapUnit(doc, "刘雄", "六扇门总捕头，通过金章考核可获专属天赋【追魂】【鬼魅】");
                    XmlElement evGrad = doc.CreateElement("event");
                    evGrad.SetAttribute("type", "story");
                    evGrad.SetAttribute("value", "mod_sect_liusanmen_grad_start");
                    evGrad.SetAttribute("probability", "100");
                    evGrad.SetAttribute("repeat", string.Empty);
                    evGrad.SetAttribute("image", string.Empty);
                    evGrad.SetAttribute("description", string.Empty);
                    AppendCondition(doc, evGrad, "should_finish", "mod_sect_liusanmen_liuxiong_win");
                    AppendCondition(doc, evGrad, "should_not_finish", "mod_sect_liusanmen_grad_win");
                    uChief.AppendChild(evGrad);
                    map.AppendChild(uChief);

                    XmlElement uExit = CreateMapUnit(doc, "外出巡查（大地图）", "离开六扇门总衙前往江湖历练");
                    AppendUnitMapEvent(doc, uExit, "大地图");
                    map.AppendChild(uExit);

                    root.AppendChild(map);
                }

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[NewSects] Failed to patch maps.xml: " + ex);
                return xml;
            }
        }

        private static XmlElement CreateMapUnit(XmlDocument doc, string name, string desc)
        {
            XmlElement u = doc.CreateElement("mapunit");
            u.SetAttribute("name", name);
            u.SetAttribute("description", desc);
            u.SetAttribute("pic", string.Empty);
            u.SetAttribute("x", "-1");
            u.SetAttribute("y", "-1");
            return u;
        }

        private static void AppendUnitStoryEvent(XmlDocument doc, XmlElement unit, string storyName, string condType, string condVal)
        {
            XmlElement ev = doc.CreateElement("event");
            ev.SetAttribute("type", "story");
            ev.SetAttribute("value", storyName);
            ev.SetAttribute("probability", "100");
            ev.SetAttribute("repeat", string.Empty);
            ev.SetAttribute("image", string.Empty);
            ev.SetAttribute("description", string.Empty);
            if (!string.IsNullOrEmpty(condType))
            {
                AppendCondition(doc, ev, condType, condVal);
            }
            unit.AppendChild(ev);
        }

        private static void AppendUnitMapEvent(XmlDocument doc, XmlElement unit, string mapName)
        {
            XmlElement ev = doc.CreateElement("event");
            ev.SetAttribute("type", "map");
            ev.SetAttribute("value", mapName);
            ev.SetAttribute("probability", "100");
            ev.SetAttribute("repeat", string.Empty);
            ev.SetAttribute("image", string.Empty);
            ev.SetAttribute("description", string.Empty);
            unit.AppendChild(ev);
        }

        private static void AppendCondition(XmlDocument doc, XmlElement ev, string type, string value)
        {
            XmlElement c = doc.CreateElement("condition");
            c.SetAttribute("type", type);
            c.SetAttribute("value", value);
            ev.AppendChild(c);
        }

        private static void AppendAction(XmlDocument doc, XmlElement story, string type, string value)
        {
            XmlElement act = doc.CreateElement("action");
            act.SetAttribute("type", type);
            act.SetAttribute("value", value);
            story.AppendChild(act);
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
