using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Save &amp; Cross-PC Portability + Official v1.0.0.5 Bug-Fix Parity:
    /// 1. Expands SavePanelUI from 6 fixed slots to configurable 24 slots (save0.xml .. save23.xml).
    /// 2. Mirrors GlobalData (Nicks, SkillMaxLevels, KeyValues) atomically to Save/global_backup.xml
    ///    and auto-merges it on load so copying Save/ alone preserves achievements &amp; unlocks across PCs.
    /// 3. Ports the exact v1.0.0.5 Assembly-CSharp fixes:
    ///    - Role.InitBind(): calls RefreshUniquSkills() on all Skills &amp; InternalSkills and binds Owner.
    ///    - MapUI.LoadMap(): refreshes BigMap Image via Resource.GetImage(map.Pic) for custom map art.
    /// </summary>
    [HarmonyPatch]
    internal static class SaveAndGlobalDataPatches
    {
        private const string GlobalBackupRelPath = "Save/global_backup.xml";

        private static bool _suppressBackupWrite;
        private static bool _mergedBackupThisSession;

        // ==================== 1. Expanded Save Slots (6 -> 24) ====================

        [HarmonyPostfix]
        [HarmonyPatch(typeof(SavePanelUI), nameof(SavePanelUI.Show))]
        private static void SavePanelExpandSlotsPostfix(SavePanelUI __instance)
        {
            if (__instance == null || __instance.SelectMenuObj == null)
            {
                return;
            }

            int totalSlots = GlobalDataMergeLogic.ClampSaveSlotCount(Plugin.OverrideConfig.SaveSlotCount.Value);
            if (totalSlots <= GlobalDataMergeLogic.MinSaveSlots)
            {
                return;
            }

            SelectMenu menu = __instance.SelectMenuObj.GetComponent<SelectMenu>();
            if (menu == null)
            {
                return;
            }

            // Vanilla SavePanelUI.Show already added slots 0..5; append slots 6..(totalSlots-1)
            for (int i = GlobalDataMergeLogic.MinSaveSlots; i < totalSlots; i++)
            {
                menu.AddItem(__instance.GetSaveItem(i));
            }
        }

        // ==================== 2. Portable GlobalData Backup & Auto-Merge ====================

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GlobalData), nameof(GlobalData.Load))]
        private static void GlobalDataLoadMergeBackupPostfix()
        {
            MergeBackupIntoLiveGlobalData();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(MainMenu), "Start")]
        private static void MainMenuEnsureGlobalMergePostfix()
        {
            if (!_mergedBackupThisSession)
            {
                MergeBackupIntoLiveGlobalData();
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(GlobalData), nameof(GlobalData.Save))]
        private static void GlobalDataSaveMirrorBackupPostfix()
        {
            if (_suppressBackupWrite || !Plugin.OverrideConfig.EnablePortableGlobalDataBackup.Value)
            {
                return;
            }

            WriteGlobalBackupXml();
        }

        private static void MergeBackupIntoLiveGlobalData()
        {
            if (!Plugin.OverrideConfig.EnablePortableGlobalDataBackup.Value)
            {
                return;
            }

            _mergedBackupThisSession = true;

            try
            {
                if (!File.Exists(GlobalBackupRelPath))
                {
                    // First run with portable backup enabled: create initial backup from current PlayerPrefs
                    if ((GlobalData.Nicks != null && GlobalData.Nicks.Count > 0)
                        || (GlobalData.SkillMaxLevels != null && GlobalData.SkillMaxLevels.Count > 0))
                    {
                        WriteGlobalBackupXml();
                    }
                    return;
                }

                string xml = File.ReadAllText(GlobalBackupRelPath);
                if (string.IsNullOrEmpty(xml))
                {
                    return;
                }

                List<string> backupNicks = new List<string>();
                Dictionary<string, string> backupKvs = new Dictionary<string, string>(StringComparer.Ordinal);
                Dictionary<string, int> backupSkills = new Dictionary<string, int>(StringComparer.Ordinal);

                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null)
                {
                    return;
                }

                XmlNodeList nickNodes = root.SelectNodes("n");
                if (nickNodes != null)
                {
                    for (int i = 0; i < nickNodes.Count; i++)
                    {
                        string val = nickNodes[i].InnerText != null ? nickNodes[i].InnerText.Trim() : string.Empty;
                        if (!string.IsNullOrEmpty(val)) backupNicks.Add(val);
                    }
                }

                XmlNodeList kvNodes = root.SelectNodes("kv");
                if (kvNodes != null)
                {
                    for (int i = 0; i < kvNodes.Count; i++)
                    {
                        XmlElement el = kvNodes[i] as XmlElement;
                        if (el == null) continue;
                        string k = el.GetAttribute("k");
                        string v = el.GetAttribute("v");
                        if (!string.IsNullOrEmpty(k)) backupKvs[k] = v;
                    }
                }

                XmlNodeList skNodes = root.SelectNodes("s");
                if (skNodes != null)
                {
                    for (int i = 0; i < skNodes.Count; i++)
                    {
                        XmlElement el = skNodes[i] as XmlElement;
                        if (el == null) continue;
                        string k = el.GetAttribute("k");
                        int v;
                        if (!string.IsNullOrEmpty(k) && int.TryParse(el.GetAttribute("v"), out v))
                        {
                            backupSkills[k] = v;
                        }
                    }
                }

                bool changed = GlobalDataMergeLogic.MergeGlobalData(
                    GlobalData.Nicks,
                    GlobalData.KeyValues,
                    GlobalData.SkillMaxLevels,
                    backupNicks,
                    backupKvs,
                    backupSkills);

                if (changed)
                {
                    _suppressBackupWrite = true;
                    try
                    {
                        GlobalData.Save();
                    }
                    finally
                    {
                        _suppressBackupWrite = false;
                    }

                    // Re-write backup so the merged superset is saved atomically too
                    WriteGlobalBackupXml();

                    if (Plugin.Log != null)
                    {
                        Plugin.Log.LogInfo(string.Format(
                            "[GlobalDataBackup] Restored & merged from {0} (Nicks={1}, Skills={2}, MaxRound={3})",
                            GlobalBackupRelPath,
                            GlobalData.Nicks.Count,
                            GlobalData.SkillMaxLevels.Count,
                            GlobalData.GetParam(GlobalData.MAX_ROUND_KEY)));
                    }
                }
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[GlobalDataBackup] Failed to merge Save/global_backup.xml: " + ex.Message);
                }
            }
        }

        private static void WriteGlobalBackupXml()
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                XmlDeclaration decl = doc.CreateXmlDeclaration("1.0", "utf-8", null);
                doc.AppendChild(decl);

                XmlElement root = doc.CreateElement("globalsave");
                doc.AppendChild(root);

                if (GlobalData.Nicks != null)
                {
                    List<string> nicks = new List<string>(GlobalData.Nicks);
                    nicks.Sort(StringComparer.Ordinal);
                    for (int i = 0; i < nicks.Count; i++)
                    {
                        if (string.IsNullOrEmpty(nicks[i])) continue;
                        XmlElement nEl = doc.CreateElement("n");
                        nEl.InnerText = nicks[i];
                        root.AppendChild(nEl);
                    }
                }

                if (GlobalData.KeyValues != null)
                {
                    List<string> keys = new List<string>(GlobalData.KeyValues.Keys);
                    keys.Sort(StringComparer.Ordinal);
                    for (int i = 0; i < keys.Count; i++)
                    {
                        XmlElement kvEl = doc.CreateElement("kv");
                        kvEl.SetAttribute("k", keys[i]);
                        kvEl.SetAttribute("v", GlobalData.KeyValues[keys[i]] ?? string.Empty);
                        root.AppendChild(kvEl);
                    }
                }

                if (GlobalData.SkillMaxLevels != null)
                {
                    List<string> skKeys = new List<string>(GlobalData.SkillMaxLevels.Keys);
                    skKeys.Sort(StringComparer.Ordinal);
                    for (int i = 0; i < skKeys.Count; i++)
                    {
                        XmlElement sEl = doc.CreateElement("s");
                        sEl.SetAttribute("k", skKeys[i]);
                        sEl.SetAttribute("v", GlobalData.SkillMaxLevels[skKeys[i]].ToString());
                        root.AppendChild(sEl);
                    }
                }

                AtomicFileWriter.WriteTextWithBackup(GlobalBackupRelPath, doc.OuterXml);
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[GlobalDataBackup] Failed to write Save/global_backup.xml: " + ex.Message);
                }
            }
        }

        // ==================== 3. Official v1.0.0.5 Bug-Fix Parity ====================

        // v1.0.0.5 Role.cs fix: call RefreshUniquSkills() and bind Owner on all skills & internal skills during InitBind
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Role), nameof(Role.InitBind))]
        private static void RoleInitBindRefreshUniqueSkillsPostfix(Role __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableV1005BugFixes.Value)
            {
                return;
            }

            if (__instance.Skills != null)
            {
                for (int i = 0; i < __instance.Skills.Count; i++)
                {
                    SkillInstance skill = __instance.Skills[i];
                    if (skill == null) continue;
                    skill.Owner = __instance;
                    skill.RefreshUniquSkills();
                    if (skill.UniqueSkills != null)
                    {
                        for (int j = 0; j < skill.UniqueSkills.Count; j++)
                        {
                            if (skill.UniqueSkills[j] != null)
                            {
                                skill.UniqueSkills[j].Owner = __instance;
                            }
                        }
                    }
                }
            }

            if (__instance.InternalSkills != null)
            {
                for (int i = 0; i < __instance.InternalSkills.Count; i++)
                {
                    InternalSkillInstance isk = __instance.InternalSkills[i];
                    if (isk == null) continue;
                    isk.Owner = __instance;
                    isk.RefreshUniquSkills();
                    if (isk.UniqueSkills != null)
                    {
                        for (int j = 0; j < isk.UniqueSkills.Count; j++)
                        {
                            if (isk.UniqueSkills[j] != null)
                            {
                                isk.UniqueSkills[j].Owner = __instance;
                            }
                        }
                    }
                }
            }
        }

        // v1.0.0.5 MapUI.cs fix: refresh BigMap Image via Resource.GetImage(map.Pic)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.LoadMap), new[] { typeof(string) })]
        private static void MapUiBigMapSpriteRefreshPostfix(MapUI __instance, string mapName)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableV1005BugFixes.Value
                || string.IsNullOrEmpty(mapName)
                || __instance.BigMap == null
                || !__instance.BigMap.activeSelf)
            {
                return;
            }

            Map map = ResourceManager.Get<Map>(mapName);
            if (map == null || string.IsNullOrEmpty(map.Pic))
            {
                return;
            }

            Sprite pic = Resource.GetImage(map.Pic);
            Image img = __instance.BigMap.GetComponent<Image>();
            if (img != null && pic != null)
            {
                img.sprite = pic;
            }
        }
    }
}
