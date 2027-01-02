using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using HarmonyLib;
using JyGame;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.32 Clean 10-Portrait Protagonist Selector:
    /// - Removes all 17 vanilla selectable protagonist portraits shared with mobs or named NPCs.
    /// - Keeps the 7 protagonist-exclusive HD portraits + registers 3 original HD portraits
    ///   (mod_hero_01, mod_hero_02, mod_hero_03) for a curated, 100% HD set of 10.
    /// </summary>
    [HarmonyPatch]
    internal static class HeroPortraitSelectionPatches
    {
        private static readonly FieldInfo RollHeadsField = AccessTools.Field(typeof(RollRoleUI), "heads");

        private static readonly string[][] CustomHeroResources =
        {
            new[] { "头像.原创主角1", "Heads/mod_hero_01" },
            new[] { "头像.原创主角2", "Heads/mod_hero_02" },
            new[] { "头像.原创主角3", "Heads/mod_hero_03" }
        };

        private static readonly string[] CuratedHeroHeadKeys =
        {
            "头像.主角",     // zhujue2 (HD)
            "头像.主角2",    // zhujue (HD)
            "头像.主角3",    // zhujue3 (HD)
            "头像.主角4",    // zhujue4 (HD)
            "头像.魔君",     // mojun (HD)
            "头像.林平之瞎", // linpingzhi2 (HD)
            "头像.侠客2",    // yuanchengzhi2 (HD)
            "头像.原创主角1", // mod_hero_01 (HD)
            "头像.原创主角2", // mod_hero_02 (HD)
            "头像.原创主角3"  // mod_hero_03 (HD)
        };

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void InjectCustomHeroPortraitsPostfix(string url, ref string __result)
        {
            if (string.IsNullOrEmpty(__result)
                || !string.Equals(url, "resource", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(__result);
                XmlElement root = doc.DocumentElement;
                if (root == null) return;

                int added = 0;
                for (int i = 0; i < CustomHeroResources.Length; i++)
                {
                    string key = CustomHeroResources[i][0];
                    string val = CustomHeroResources[i][1];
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

                if (added > 0)
                {
                    __result = doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogError("[HeroPortraits] Failed to register custom hero portraits in resource.xml: " + ex.Message);
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RollRoleUI), "Start")]
        private static void CurateHeroHeadListPostfix(RollRoleUI __instance)
        {
            if (__instance == null || RollHeadsField == null) return;

            List<string> curated = new List<string>(CuratedHeroHeadKeys);
            RollHeadsField.SetValue(__instance, curated);
        }
    }
}
