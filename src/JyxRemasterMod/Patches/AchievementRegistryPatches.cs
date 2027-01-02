using System;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Registers titles that are granted by NICK story actions but were missing from resource.xml
    /// (7 vanilla + 2 new-sect graduate titles) so they appear on 我的成就 and count toward 完成度.
    /// </summary>
    [HarmonyPatch]
    internal static class AchievementRegistryPatches
    {
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlRegisterHiddenTitlesPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.RegisterHiddenTitleAchievements.Value
                || string.IsNullOrEmpty(__result)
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

                bool sectsOn = Plugin.OverrideConfig.EnableNewSaberSects.Value;
                int added = 0;
                for (int i = 0; i < AchievementRegistryCatalog.HiddenTitles.Length; i++)
                {
                    AchievementEntry e = AchievementRegistryCatalog.HiddenTitles[i];
                    if (e.RequiresNewSects && !sectsOn) continue;
                    if (root.SelectSingleNode("resource[@key='" + e.ResourceKey + "']") != null) continue;

                    XmlElement el = doc.CreateElement("resource");
                    el.SetAttribute("key", e.ResourceKey);
                    el.SetAttribute("value", e.Description);
                    el.SetAttribute("icon", string.Empty);
                    root.AppendChild(el);
                    added++;
                }

                if (added > 0)
                {
                    __result = doc.OuterXml;
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo("[Achievements] Registered hidden title achievements: " + added);
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Achievements] Failed to register hidden titles: " + ex);
            }
        }
    }
}
