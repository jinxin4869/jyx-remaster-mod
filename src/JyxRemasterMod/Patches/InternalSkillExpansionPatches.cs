using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.17 internal skill foundation:
    /// 1. Injects 八荒六合唯我独尊功秘籍 (manual ONLY, no MaxLevel unlock) and a once-per-round event at 灵鹫宫.
    /// 2. Unlocks hard 8..10 InternalSkill Canzhang drops in 珍珑棋局 starting from Round 11+
    ///    (hidden-boss-exclusive internal arts remain excluded).
    /// </summary>
    [HarmonyPatch]
    internal static class InternalSkillExpansionPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlInternalSkillFoundationPostfix(string url, ref string __result)
        {
            if (string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (Plugin.OverrideConfig.EnableBahuangManualEvent.Value)
            {
                if (string.Equals(url, "items", StringComparison.OrdinalIgnoreCase))
                {
                    __result = PatchItemsXml(__result);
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
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(ZhenlongqijuLogic), nameof(ZhenlongqijuLogic.CalcItems))]
        private static void ZhenlongHighInternalCanzhangPostfix(List<ItemInstance> items)
        {
            if (items == null
                || !Plugin.OverrideConfig.EnableZhenlongHighInternalCanzhang.Value
                || RuntimeData.Instance == null
                || RuntimeData.Instance.Round < InternalSkillExpansionLogic.ZhenlongInternalMinRound)
            {
                return;
            }

            List<InternalSkill> pool = new List<InternalSkill>();
            foreach (InternalSkill isk in ResourceManager.GetAll<InternalSkill>())
            {
                if (isk != null && InternalSkillExpansionLogic.IsEligibleZhenlongHighInternalSkill(isk.Name, isk.Hard))
                {
                    pool.Add(isk);
                }
            }

            if (pool.Count == 0)
            {
                return;
            }

            int level = Math.Max(1, GlobalData.ZhenlongqijuLevel);
            for (int i = 0; i < level; i++)
            {
                if (Tools.ProbabilityTest(0.3))
                {
                    InternalSkill chosen = pool[Tools.GetRandomInt(0, pool.Count - 1)];
                    Item cz = Item.GetItem(chosen.Name + "残章");
                    if (cz != null)
                    {
                        items.Add(cz.Generate());
                        if (Plugin.OverrideConfig.VerboseLogging.Value && Plugin.Log != null)
                        {
                            Plugin.Log.LogInfo(string.Format(
                                "[Zhenlong] R{0} high-tier internal Canzhang dropped: {1}残章",
                                RuntimeData.Instance.Round,
                                chosen.Name));
                        }
                    }
                    break;
                }
            }
        }

        private static string PatchItemsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                if (root.SelectSingleNode("item[@name='" + InternalSkillExpansionLogic.BahuangManualItemName + "']") != null)
                {
                    return xml;
                }

                XmlElement el = doc.CreateElement("item");
                el.SetAttribute("name", InternalSkillExpansionLogic.BahuangManualItemName);
                el.SetAttribute("type", "4");
                el.SetAttribute("level", "6");
                el.SetAttribute("price", "-1");
                el.SetAttribute("drop", "false");
                el.SetAttribute("cd", "0");
                el.SetAttribute("talent", string.Empty);
                el.SetAttribute("pic", "物品.宝典");
                el.SetAttribute("desc", "记载灵鹫宫绝世内功【八荒六合唯我独尊功】的心法秘籍（习得至Lv.10，不含上限突破）。");

                XmlElement tr = doc.CreateElement("trigger");
                tr.SetAttribute("name", "internalskill");
                tr.SetAttribute("argvs", InternalSkillExpansionLogic.BahuangSkillName + ",10");
                el.AppendChild(tr);

                root.AppendChild(el);
                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogError("[BahuangManual] Failed to patch items.xml: " + ex.Message);
                }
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

                if (root.SelectSingleNode("story[@name='" + InternalSkillExpansionLogic.BahuangManualStoryKey + "']") != null)
                {
                    return xml;
                }

                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", InternalSkillExpansionLogic.BahuangManualStoryKey);

                AppendAction(doc, st, "DIALOG", "天山童姥#哼，看在你闯到天山缥缈峰的份上，这卷【八荒六合唯我独尊功秘籍】便赐予你了。");
                AppendAction(doc, st, "DIALOG", "天山童姥#记住，这只是基础心法秘籍，想要突破更高境界，还需你自己去闯荡领悟！");
                AppendAction(doc, st, "ITEM", InternalSkillExpansionLogic.BahuangManualItemName + "#1");
                AppendAction(doc, st, "LOG", "于灵鹫宫获赠【八荒六合唯我独尊功秘籍】（仅秘籍，无上限突破）。");

                root.AppendChild(st);
                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogError("[BahuangManual] Failed to patch storys.xml: " + ex.Message);
                }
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

                XmlNode ljgUnit = root.SelectSingleNode("//map[@name='大地图']/mapunit[@name='灵鹫宫']");
                if (ljgUnit == null)
                {
                    return xml;
                }

                if (ljgUnit.SelectSingleNode("event[@value='" + InternalSkillExpansionLogic.BahuangManualStoryKey + "']") != null)
                {
                    return xml;
                }

                XmlElement ev = doc.CreateElement("event");
                ev.SetAttribute("probability", "100");
                ev.SetAttribute("repeat", "once");
                ev.SetAttribute("image", "town.2");
                ev.SetAttribute("value", InternalSkillExpansionLogic.BahuangManualStoryKey);
                ev.SetAttribute("description", "天山童姥・八荒秘籍");
                ev.SetAttribute("type", "story");

                XmlElement cond1 = doc.CreateElement("condition");
                cond1.SetAttribute("type", "should_finish");
                cond1.SetAttribute("value", "mainStory_神秘剑客1");
                ev.AppendChild(cond1);

                XmlElement cond2 = doc.CreateElement("condition");
                cond2.SetAttribute("type", "should_not_finish");
                cond2.SetAttribute("value", InternalSkillExpansionLogic.BahuangManualStoryKey);
                ev.AppendChild(cond2);

                ljgUnit.PrependChild(ev);
                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogError("[BahuangManual] Failed to patch maps.xml: " + ex.Message);
                }
                return xml;
            }
        }

        private static void AppendAction(XmlDocument doc, XmlElement story, string type, string value)
        {
            XmlElement a = doc.CreateElement("action");
            a.SetAttribute("type", type);
            a.SetAttribute("value", value);
            story.AppendChild(a);
        }
    }
}
