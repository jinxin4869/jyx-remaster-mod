using System;
using System.Xml;
using HarmonyLib;
using JyGame;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Repairs broken skill and internal-skill passive triggers at XML load time
    /// without modifying original game files.
    /// </summary>
    [HarmonyPatch(typeof(AssetBundleManager))]
    internal static class SkillDataPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(nameof(AssetBundleManager.GetXml))]
        private static void GetXmlPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.FixDeadSkillTriggers.Value || string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (string.Equals(url, "skills", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchSkillsXml(__result);
            }
            else if (string.Equals(url, "internal_skills", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchInternalSkillsXml(__result);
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
                        // 九阴白骨爪 Lv20: "九阴白骨爪.九阴神爪" is an Aoyi, not a unique skill named "九阴神功.九阴神爪"
                        else if (name == "powerup_uniqueskill" && argvs == "九阴神功.九阴神爪,50")
                        {
                            elem.SetAttribute("name", "powerup_aoyi");
                            elem.SetAttribute("argvs", "九阴白骨爪.九阴神爪,50,0");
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
    }
}
