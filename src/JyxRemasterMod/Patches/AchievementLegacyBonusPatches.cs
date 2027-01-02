using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Grants cumulative Achievement Legacy rewards + Veteran Catch-Up bonuses + Round Milestone supplies
    /// via a one-time system story right after the opening 南贤 intro (新手村_小村介绍 -> 小村),
    /// injects the Tier 100 heirloom accessory (百战侠名佩), and accelerates newly joined companions
    /// when 100+ achievements are unlocked.
    /// </summary>
    [HarmonyPatch]
    internal static class AchievementLegacyBonusPatches
    {
        private const string LegacyBonusGrantedKey = "mod_legacy_bonus_granted_v1";
        private const string LegacyBonusStoryKey = "mod_legacy_bonus_grant";

        private static bool _justCompletedNanxianIntro;
        private static bool _inCompanionCatchUp;

        internal static bool HasHeirloomInPlay()
        {
            if (RuntimeData.Instance == null
                || !AchievementLegacyBonusLogic.IsHeirloomEffectActive(RuntimeData.Instance.Round))
            {
                return false;
            }

            if (RuntimeData.Instance.Items != null)
            {
                foreach (KeyValuePair<ItemInstance, int> kv in RuntimeData.Instance.Items)
                {
                    if (kv.Key != null && kv.Value > 0
                        && string.Equals(kv.Key.Name, AchievementLegacyBonusLogic.HeirloomItemName, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            if (RuntimeData.Instance.Xiangzi != null)
            {
                foreach (KeyValuePair<ItemInstance, int> kv in RuntimeData.Instance.Xiangzi)
                {
                    if (kv.Key != null && kv.Value > 0
                        && string.Equals(kv.Key.Name, AchievementLegacyBonusLogic.HeirloomItemName, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            if (RuntimeData.Instance.Team != null)
            {
                for (int i = 0; i < RuntimeData.Instance.Team.Count; i++)
                {
                    Role r = RuntimeData.Instance.Team[i];
                    if (r == null || r.Equipment == null) continue;
                    for (int j = 0; j < r.Equipment.Count; j++)
                    {
                        ItemInstance eq = r.Equipment[j];
                        if (eq != null && string.Equals(eq.Name, AchievementLegacyBonusLogic.HeirloomItemName, StringComparison.Ordinal))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void InjectHeirloomItemPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableAchievementLegacyBonus.Value
                || string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (string.Equals(url, "storys", StringComparison.OrdinalIgnoreCase))
            {
                InjectLegacyGrantStory(ref __result);
                return;
            }

            if (string.Equals(url, "resource", StringComparison.OrdinalIgnoreCase))
            {
                InjectHeirloomResource(ref __result);
                return;
            }

            if (!string.Equals(url, "items", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(__result);
                XmlElement root = doc.DocumentElement;
                if (root == null) return;

                if (root.SelectSingleNode("item[@name='" + AchievementLegacyBonusLogic.HeirloomItemName + "']") != null)
                {
                    return;
                }

                XmlElement el = doc.CreateElement("item");
                el.SetAttribute("name", AchievementLegacyBonusLogic.HeirloomItemName);
                el.SetAttribute("type", "3");
                el.SetAttribute("level", "10");
                el.SetAttribute("price", "-1");
                el.SetAttribute("drop", "false");
                el.SetAttribute("cd", "0");
                el.SetAttribute("talent", "百战侠名");
                el.SetAttribute("pic", "物品.百战侠名佩");
                el.SetAttribute("desc", "百项成就纪念信物。第3周目起生效（持有或装备时）：全队经验与武学修为+50%；新加入同伴等级自动追近主角并额外获赠自由属性点+10。");

                XmlElement t1 = doc.CreateElement("trigger");
                t1.SetAttribute("name", "attack");
                t1.SetAttribute("argvs", "60,0");
                el.AppendChild(t1);

                XmlElement t2 = doc.CreateElement("trigger");
                t2.SetAttribute("name", "defence");
                t2.SetAttribute("argvs", "45,0");
                el.AppendChild(t2);

                XmlElement t3 = doc.CreateElement("trigger");
                t3.SetAttribute("name", "critical");
                t3.SetAttribute("argvs", "10");
                el.AppendChild(t3);

                root.AppendChild(el);
                __result = doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogError("[LegacyBonus] Failed to inject heirloom item: " + ex.Message);
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RuntimeData), nameof(RuntimeData.addTeamMember), new[] { typeof(string) })]
        private static void OnAddTeamMemberSinglePostfix(RuntimeData __instance, string roleKey)
        {
            ApplyCompanionCatchUp(__instance, roleKey);
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RuntimeData), nameof(RuntimeData.addTeamMember), new[] { typeof(string), typeof(string) })]
        private static void OnAddTeamMemberNamedPostfix(RuntimeData __instance, string roleKey)
        {
            ApplyCompanionCatchUp(__instance, roleKey);
        }

        private static void ApplyCompanionCatchUp(RuntimeData rt, string roleKey)
        {
            if (_inCompanionCatchUp
                || !Plugin.OverrideConfig.EnableAchievementLegacyBonus.Value
                || rt == null
                || rt.Team == null
                || rt.Team.Count < 2
                || string.Equals(roleKey, "主角", StringComparison.Ordinal))
            {
                return;
            }

            if (!AchievementLegacyBonusLogic.IsHeirloomEffectActive(rt.Round)
                || (GetAchievementCount() < 100 && !HasHeirloomInPlay()))
            {
                return;
            }

            Role hero = rt.Team[0];
            Role joined = rt.Team[rt.Team.Count - 1];
            if (hero == null || joined == null || ReferenceEquals(hero, joined))
            {
                return;
            }

            _inCompanionCatchUp = true;
            try
            {
                int targetLv = AchievementLegacyBonusLogic.ComputeCompanionCatchUpTargetLevel(hero.Level, joined.Level);
                if (targetLv > joined.Level)
                {
                    int safety = 0;
                    while (joined.Level < targetLv && safety < 40)
                    {
                        safety++;
                        int nextNeed = joined.LevelupExp - joined.Exp + 1;
                        if (nextNeed <= 0) nextNeed = 500;
                        joined.AddExp(nextNeed);
                    }
                }

                joined.leftpoint += AchievementLegacyBonusLogic.CompanionJoinBonusStatPoints;
            }
            finally
            {
                _inCompanionCatchUp = false;
            }
        }

        internal static int GetHistoricalMaxRound()
        {
            int stored = GlobalData.GetParam(GlobalData.MAX_ROUND_KEY);
            int cur = RuntimeData.Instance != null ? RuntimeData.Instance.Round : 1;
            return Math.Max(cur, Math.Max(1, stored));
        }

        internal static int GetAchievementCount()
        {
            return GlobalData.Nicks != null ? GlobalData.Nicks.Count : 0;
        }

        private static void InjectHeirloomResource(ref string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null || root.SelectSingleNode("resource[@key='物品.百战侠名佩']") != null)
                {
                    return;
                }

                XmlElement el = doc.CreateElement("resource");
                el.SetAttribute("key", "物品.百战侠名佩");
                el.SetAttribute("value", "Items/T_baizhanxiamingpei");
                el.SetAttribute("icon", string.Empty);
                root.AppendChild(el);
                xml = doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogError("[LegacyBonus] Failed to register heirloom resource: " + ex.Message);
                }
            }
        }

        private static void InjectLegacyGrantStory(ref string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null || root.SelectSingleNode("story[@name='" + LegacyBonusStoryKey + "']") != null)
                {
                    return;
                }

                XmlElement story = doc.CreateElement("story");
                story.SetAttribute("name", LegacyBonusStoryKey);

                XmlElement a1 = doc.CreateElement("action");
                a1.SetAttribute("type", "SUGGEST");
                a1.SetAttribute("value", "【系统】南贤感应到你过往的江湖历练，已为你发放成就传承与周目补给（详见左侧日志与人物属性面板）。");
                story.AppendChild(a1);

                XmlElement a2 = doc.CreateElement("action");
                a2.SetAttribute("type", "SUGGEST");
                a2.SetAttribute("value", "【提示】自由属性点可随时在游戏内「人物 → 属性」界面分配，无需在开局摇点界面急着加完。");
                story.AppendChild(a2);

                XmlElement res = doc.CreateElement("result");
                res.SetAttribute("type", "map");
                res.SetAttribute("value", "小村");
                res.SetAttribute("ret", "0");
                story.AppendChild(res);

                root.AppendChild(story);
                xml = doc.OuterXml;
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogError("[LegacyBonus] Failed to inject legacy grant story: " + ex.Message);
                }
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameEngine), nameof(GameEngine.SwitchGameScene))]
        private static bool GrantLegacyBonusAfterNanxianPrefix(string type, ref string value)
        {
            if (!Plugin.OverrideConfig.EnableAchievementLegacyBonus.Value
                || RuntimeData.Instance == null
                || string.IsNullOrEmpty(type)
                || string.IsNullOrEmpty(value))
            {
                return true;
            }

            if (string.Equals(type, "story", StringComparison.Ordinal)
                && string.Equals(value, "新手村_小村介绍", StringComparison.Ordinal))
            {
                _justCompletedNanxianIntro = true;
                return true;
            }

            if (!string.Equals(type, "map", StringComparison.Ordinal)
                || !string.Equals(value, "小村", StringComparison.Ordinal)
                || !_justCompletedNanxianIntro)
            {
                return true;
            }

            _justCompletedNanxianIntro = false;

            if (RuntimeData.Instance.KeyValues != null
                && RuntimeData.Instance.KeyValues.ContainsKey(LegacyBonusGrantedKey))
            {
                return true;
            }

            int currentRound = Math.Max(1, RuntimeData.Instance.Round);
            int historicalMax = GetHistoricalMaxRound();
            int achievements = GetAchievementCount();

            LegacyBonusPackage pkg = AchievementLegacyBonusLogic.EvaluateOpeningBonus(
                achievements,
                currentRound,
                historicalMax);

            if (!pkg.HasAnyReward)
            {
                return true;
            }

            if (RuntimeData.Instance.KeyValues != null)
            {
                RuntimeData.Instance.KeyValues[LegacyBonusGrantedKey] = "1";
            }

            // 1. Silver
            if (pkg.Silver > 0)
            {
                RuntimeData.Instance.Money += pkg.Silver;
            }

            // 2. Free stat points on Hero
            if (pkg.FreeStatPoints > 0 && RuntimeData.Instance.Team != null && RuntimeData.Instance.Team.Count > 0)
            {
                Role hero = RuntimeData.Instance.Team[0];
                if (hero != null)
                {
                    hero.leftpoint += pkg.FreeStatPoints;
                }
            }

            // 3. Items (safely skip any null item if an expansion feature is toggled off)
            if (pkg.Items.Length > 0)
            {
                for (int i = 0; i < pkg.Items.Length; i++)
                {
                    Item it = Item.GetItem(pkg.Items[i]);
                    if (it != null)
                    {
                        RuntimeData.Instance.addItem(it);
                    }
                }
            }

            string summary = AchievementLegacyBonusLogic.BuildLogSummary(pkg);
            if (!string.IsNullOrEmpty(summary))
            {
                RuntimeData.Instance.AddLog(summary);
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogInfo("[LegacyBonus] Granted after Nanxian intro: " + summary);
                }
            }

            // Redirect once to system notification story, which then returns directly to 小村
            RuntimeData.Instance.gameEngine.SwitchGameScene("story", LegacyBonusStoryKey);
            return false;
        }
    }
}
