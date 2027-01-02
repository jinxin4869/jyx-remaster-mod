using System;
using System.Xml;
using HarmonyLib;
using JyGame;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Repairs broken skill and internal-skill passive triggers and restores
    /// unimplemented Tiejianmen Aoyi / story rewards at XML load time without
    /// modifying original game files.
    /// </summary>
    [HarmonyPatch(typeof(AssetBundleManager))]
    internal static class SkillDataPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(AssetBundleManager.GetXml))]
        private static void GetXmlPostfix(string url, ref string __result)
        {
            if (string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (Plugin.OverrideConfig.FixDeadSkillTriggers.Value)
            {
                if (string.Equals(url, "skills", StringComparison.OrdinalIgnoreCase))
                {
                    __result = PatchSkillsXml(__result);
                }
                else if (string.Equals(url, "internal_skills", StringComparison.OrdinalIgnoreCase))
                {
                    __result = PatchInternalSkillsXml(__result);
                }
            }

            if (Plugin.OverrideConfig.EnableTiexueContentRestore.Value)
            {
                if (string.Equals(url, "aoyis", StringComparison.OrdinalIgnoreCase))
                {
                    __result = PatchAoyisXml(__result);
                }
                else if (string.Equals(url, "storys", StringComparison.OrdinalIgnoreCase))
                {
                    __result = PatchStorysXml(__result);
                }
            }
        }

        private static string PatchSkillsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                int fixes = 0;

                XmlNodeList triggers = doc.SelectNodes("//skill/trigger");
                if (triggers != null)
                {
                    foreach (XmlNode node in triggers)
                    {
                        XmlElement elem = node as XmlElement;
                        if (elem == null)
                        {
                            continue;
                        }

                        string name = elem.GetAttribute("name");
                        string argvs = elem.GetAttribute("argvs");

                        // 松风剑法 Lv20 & 摧心掌 Lv20: target internal skill is "青城内功", not "青城心法"
                        if (name == "powerup_internalskill" && argvs.StartsWith("青城心法,", StringComparison.Ordinal))
                        {
                            elem.SetAttribute("argvs", "青城内功" + argvs.Substring("青城心法".Length));
                            fixes++;
                        }
                        // 混元掌 Lv20: Aoyi boost erroneously tagged as powerup_skill instead of powerup_aoyi
                        else if (name == "powerup_skill" && argvs.StartsWith("混元掌奥义.劈石破玉拳,", StringComparison.Ordinal))
                        {
                            elem.SetAttribute("name", "powerup_aoyi");
                            fixes++;
                        }
                    }
                }

                if (fixes > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[SkillDataFix] Patched skills.xml dead triggers: {0}", fixes));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SkillDataFix] Failed to patch skills.xml: " + ex);
            }

            return xml;
        }

        private static string PatchInternalSkillsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                int fixes = 0;

                XmlNodeList triggers = doc.SelectNodes("//internal_skill/trigger");
                if (triggers != null)
                {
                    foreach (XmlNode node in triggers)
                    {
                        XmlElement elem = node as XmlElement;
                        if (elem == null)
                        {
                            continue;
                        }

                        string name = elem.GetAttribute("name");
                        string argvs = elem.GetAttribute("argvs");

                        // 青城内功 Lv15 & Lv20: target sword skill is "松风剑法", not "青城剑法"
                        if (name == "powerup_skill" && argvs.StartsWith("青城剑法,", StringComparison.Ordinal))
                        {
                            elem.SetAttribute("argvs", "松风剑法" + argvs.Substring("青城剑法".Length));
                            fixes++;
                        }
                        // 混元功 Lv16/18/20: Aoyi boosts erroneously tagged as powerup_skill instead of powerup_aoyi
                        else if (name == "powerup_skill" && argvs.StartsWith("混元掌奥义.劈石破玉拳,", StringComparison.Ordinal))
                        {
                            elem.SetAttribute("name", "powerup_aoyi");
                            fixes++;
                        }
                    }
                }

                if (fixes > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[SkillDataFix] Patched internal_skills.xml dead triggers: {0}", fixes));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SkillDataFix] Failed to patch internal_skills.xml: " + ex);
            }

            return xml;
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

                // Skip if already defined in a custom XML override
                if (root.SelectSingleNode("aoyi[@name='铁剑门绝学.银河落九天']") != null)
                {
                    return xml;
                }

                string[] startSkills = { "碧落苍穹", "碧落苍穹.落九天", "铁剑剑法" };
                for (int i = 0; i < startSkills.Length; i++)
                {
                    XmlElement aoyi = doc.CreateElement("aoyi");
                    aoyi.SetAttribute("name", "铁剑门绝学.银河落九天");
                    aoyi.SetAttribute("start", startSkills[i]);
                    aoyi.SetAttribute("level", "10");
                    aoyi.SetAttribute("probability", "0.3");
                    aoyi.SetAttribute("animation", "aoyi_jianying");
                    aoyi.SetAttribute("buff", "神速攻击.3.3.100#飘渺.3.3.100");

                    XmlElement cond = doc.CreateElement("condition");
                    cond.SetAttribute("type", "internalskill");
                    cond.SetAttribute("value", "铁血大旗功");
                    cond.SetAttribute("level", "10");
                    aoyi.AppendChild(cond);

                    root.AppendChild(aoyi);
                }

                if (Plugin.OverrideConfig.VerboseLogging.Value)
                {
                    Plugin.Log.LogInfo(string.Format(
                        "[ContentRestore] Added Aoyi '铁剑门绝学.银河落九天' entries: {0}",
                        startSkills.Length));
                }

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[ContentRestore] Failed to patch aoyis.xml: " + ex);
            }

            return xml;
        }

        private static string PatchStorysXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                int patchedStories = 0;

                // Good route mid-climax: 铁剑门继承 -> grant 铁血大旗功秘籍 + MaxLevel +1
                if (AppendStoryActions(
                    doc,
                    "bixuejianShyou_铁剑门3",
                    new[] { "ITEM", "MAXLEVEL" },
                    new[] { "铁血大旗功秘籍#1", "铁血大旗功#1" }))
                {
                    patchedStories++;
                }

                // Good route finale: 华山仙境炼狱金蛇郎君 -> grant 铁血大旗功真本 + MaxLevel +1
                if (AppendStoryActions(
                    doc,
                    "bixuejianShyou_华山仙境变身03",
                    new[] { "ITEM", "MAXLEVEL" },
                    new[] { "铁血大旗功真本#1", "铁血大旗功#1" }))
                {
                    patchedStories++;
                }

                // Evil route finale: 灭铁剑2后 -> grant 铁血大旗功真本 + MaxLevel +1 (秘籍 already given in 包裹线end6)
                if (AppendStoryActions(
                    doc,
                    "bixuejianShyou_包裹线end7",
                    new[] { "ITEM", "MAXLEVEL" },
                    new[] { "铁血大旗功真本#1", "铁血大旗功#1" }))
                {
                    patchedStories++;
                }

                // Vanilla typo fix: 门派大轮寺_达尔巴胜 swapped ITEM/MAXLEVEL counts (gave 秘籍#2 & 上限#1
                // while 桑结 and 灵智上人 both give 秘籍#1 & 上限#2).
                if (FixDalunsiDaerbaReward(doc))
                {
                    patchedStories++;
                }

                if (patchedStories > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format(
                            "[ContentRestore] Patched Tiejianmen story rewards: {0} stories",
                            patchedStories));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[ContentRestore] Failed to patch storys.xml: " + ex);
            }

            return xml;
        }

        private static bool FixDalunsiDaerbaReward(XmlDocument doc)
        {
            XmlElement story = doc.SelectSingleNode("//story[@name='门派大轮寺_达尔巴胜']") as XmlElement;
            if (story == null) return false;

            bool changed = false;
            XmlElement itemAct = story.SelectSingleNode("action[@type='ITEM' and @value='无上大力杵秘籍#2']") as XmlElement;
            if (itemAct != null)
            {
                itemAct.SetAttribute("value", "无上大力杵秘籍#1");
                changed = true;
            }
            XmlElement maxAct = story.SelectSingleNode("action[@type='MAXLEVEL' and @value='无上大力杵#1']") as XmlElement;
            if (maxAct != null)
            {
                maxAct.SetAttribute("value", "无上大力杵#2");
                changed = true;
            }
            return changed;
        }

        private static bool AppendStoryActions(XmlDocument doc, string storyName, string[] actionTypes, string[] actionValues)
        {
            XmlElement story = doc.SelectSingleNode("//story[@name='" + storyName + "']") as XmlElement;
            if (story == null)
            {
                return false;
            }

            bool addedAny = false;
            for (int i = 0; i < actionTypes.Length; i++)
            {
                string type = actionTypes[i];
                string val = actionValues[i];
                if (story.SelectSingleNode("action[@type='" + type + "' and @value='" + val + "']") != null)
                {
                    continue;
                }

                XmlElement action = doc.CreateElement("action");
                action.SetAttribute("type", type);
                action.SetAttribute("value", val);
                story.AppendChild(action);
                addedAny = true;
            }

            return addedAny;
        }
    }
}
