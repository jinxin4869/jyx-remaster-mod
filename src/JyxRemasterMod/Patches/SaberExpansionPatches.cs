using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using UnityEngine;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.5 Saber Expansion &amp; Underperformer Skill Rebalance:
    /// - Injects 4 new Saber martial arts (五虎断门刀, 玄火刀法, 圆月天刀, 霹雳霸刀),
    ///   1 Saber internal art (玄阳离火功), 4 Aoyis (including vanilla 鸳鸯刀法's 绝学.仁者无敌),
    ///   5 manuals, 5 new Saber equipment items, dedicated icon for 冷月宝刀 (with automatic fallback),
    ///   and 5 Canzhang scrolls in Wudao VIP1-VIP3 shops.
    /// - Disperses acquisition organically across Luoyang, Dalun Snow Mountain, Heimuya,
    ///   Tianguan (血战少室山 / 决战光明顶), and Wudao Tournament (Rank 10+ 刀皇试炼).
    /// - Rebalances 7 audited severe underperformer vanilla skills without disturbing overall game balance.
    /// </summary>
    [HarmonyPatch]
    internal static class SaberExpansionPatches
    {
        private static bool _inFallbackLookup;

        public static bool HasClaimedDaohuangThisRound()
        {
            return RuntimeData.Instance != null
                && RuntimeData.Instance.KeyValues != null
                && RuntimeData.Instance.KeyValues.ContainsKey(SaberExpansionCatalog.DaohuangClaimKey);
        }

        public static bool HasClaimedTianguanSaberThisRound()
        {
            return RuntimeData.Instance != null
                && RuntimeData.Instance.KeyValues != null
                && RuntimeData.Instance.KeyValues.ContainsKey(SaberExpansionCatalog.TianguanClaimKey);
        }

        // 1. Graceful sprite fallback for the 6 custom saber icons until user drops generated PNGs into Mod/Items/
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Resource), nameof(Resource.GetImage))]
        private static void GetImageSaberFallbackPostfix(string key, bool forceLoadFromResource, ref Sprite __result)
        {
            if (__result != null || _inFallbackLookup || string.IsNullOrEmpty(key))
            {
                return;
            }

            string fallbackKey;
            if (!SaberExpansionCatalog.TryGetIconFallback(key, out fallbackKey))
            {
                return;
            }

            _inFallbackLookup = true;
            try
            {
                __result = Resource.GetImage(fallbackKey, forceLoadFromResource);
            }
            finally
            {
                _inFallbackLookup = false;
            }
        }

        // 2. Runtime XML injections
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlSaberPostfix(string url, ref string __result)
        {
            if (string.IsNullOrEmpty(__result))
            {
                return;
            }

            bool saberOn = Plugin.OverrideConfig.EnableSaberExpansion.Value;
            bool rebalOn = Plugin.OverrideConfig.EnableUnderperformerSkillRebalance.Value;
            if (!saberOn && !rebalOn)
            {
                return;
            }

            if (string.Equals(url, "resource", StringComparison.OrdinalIgnoreCase) && saberOn)
            {
                __result = PatchResourceXml(__result);
            }
            else if (string.Equals(url, "skills", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchSkillsXml(__result, saberOn, rebalOn);
            }
            else if (string.Equals(url, "internal_skills", StringComparison.OrdinalIgnoreCase) && saberOn)
            {
                __result = PatchInternalSkillsXml(__result);
            }
            else if (string.Equals(url, "aoyis", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchAoyisXml(__result, saberOn, rebalOn);
            }
            else if (string.Equals(url, "items", StringComparison.OrdinalIgnoreCase) && saberOn)
            {
                __result = PatchItemsXml(__result);
            }
            else if (string.Equals(url, "shops", StringComparison.OrdinalIgnoreCase) && saberOn)
            {
                __result = PatchShopsXml(__result);
            }
            else if (string.Equals(url, "battles", StringComparison.OrdinalIgnoreCase) && saberOn)
            {
                __result = PatchBattlesXml(__result);
            }
            else if (string.Equals(url, "storys", StringComparison.OrdinalIgnoreCase) && saberOn)
            {
                __result = PatchStorysXml(__result);
            }
            else if (string.Equals(url, "maps", StringComparison.OrdinalIgnoreCase) && saberOn)
            {
                __result = PatchMapsXml(__result);
            }
        }

        // 3. Custom StoryActions: MOD_SABER_UNLOCK_ONCE & MOD_SABER_DAOHUANG_REWARD
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), "ExecuteAction")]
        private static bool ExecuteSaberActionPrefix(MapUI __instance, StoryAction action, CommonSettings.VoidCallBack callback)
        {
            if (!Plugin.OverrideConfig.EnableSaberExpansion.Value || __instance == null || action == null)
            {
                return true;
            }

            if (string.Equals(action.type, "MOD_SABER_UNLOCK_ONCE", StringComparison.Ordinal))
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
                    string globalKey = SaberExpansionCatalog.GetOnceEverUnlockKey(skillName);
                    if (!GlobalData.KeyValues.ContainsKey(globalKey))
                    {
                        int newMax = GlobalData.AddSkillMaxLevel(skillName, delta, globalKey);
                        if (newMax > 0)
                        {
                            __instance.ShowDialog(
                                "主角",
                                string.Format("领悟刀道真意！{0}的等级上限提升至{1}", skillName, newMax),
                                delegate { __instance.ExecuteNextStoryAction(callback); });
                            return false;
                        }
                    }
                }

                __instance.ExecuteNextStoryAction(callback);
                return false;
            }

            if (string.Equals(action.type, "MOD_SABER_DAOHUANG_REWARD", StringComparison.Ordinal))
            {
                GrantDaohuangReward(__instance);
                return false;
            }

            return true;
        }

        private static void GrantDaohuangReward(MapUI mapUi)
        {
            if (HasClaimedDaohuangThisRound())
            {
                RuntimeData.Instance.Yuanbao += 2;
                RuntimeData.Instance.Money += 5000;
                AudioManager.Instance.PlayEffect("音效.升级");
                mapUi.ShowDialog(
                    "胡一刀",
                    "好痛快的刀法！本周目的刀皇秘宝你已收入囊中，再奉上元宝+2、银两+5000以助豪兴！",
                    delegate { mapUi.LoadMap("武道大会"); });
                return;
            }

            GiveItemSafe("霹雳霸刀秘籍", 1);
            GiveItemSafe("青龙偃月刀", 1);
            GiveItemSafe("刀皇玉佩", 1);
            RuntimeData.Instance.KeyValues[SaberExpansionCatalog.DaohuangClaimKey] = "1";

            string unlockKey = SaberExpansionCatalog.GetOnceEverUnlockKey("霹雳霸刀");
            int newMax = 0;
            if (!GlobalData.KeyValues.ContainsKey(unlockKey))
            {
                newMax = GlobalData.AddSkillMaxLevel("霹雳霸刀", 1, unlockKey);
            }

            AudioManager.Instance.PlayEffect("音效.升级");
            string capNote = newMax > 0 ? string.Format("（霹雳霸刀上限提升至Lv.{0}）", newMax) : string.Empty;
            mapUi.ShowDialog(
                "胡一刀",
                "痛快！今日见识少侠刀道气魄，这卷【霹雳霸刀秘籍】、神兵【青龙偃月刀】与【刀皇玉佩】便归你所有！" + capNote,
                delegate { mapUi.LoadMap("武道大会"); });
        }

        // 4. Tianguan (血战少室山 / 决战光明顶) 1-per-round clear reward -> 玄阳离火功秘籍 + 霸刀玄甲
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SceneSelectUI), nameof(SceneSelectUI.towerGetBonusStory))]
        private static void TowerSaberBonusPostfix(ref Story __result)
        {
            if (!Plugin.OverrideConfig.EnableSaberExpansion.Value
                || __result == null
                || RuntimeData.Instance == null
                || RuntimeData.Instance.gameEngine == null
                || HasClaimedTianguanSaberThisRound())
            {
                return;
            }

            GameEngine gm = RuntimeData.Instance.gameEngine;
            if (gm.currentTower == null
                || !SaberExpansionCatalog.IsSaberTianguanTowerKey(gm.currentTower.Key)
                || gm.currentTower.Maps == null
                || gm.currentTower.Maps.Count == 0
                || gm.CurrentTowerIndex != gm.currentTower.Maps.Count - 1)
            {
                return;
            }

            GiveItemSafe("玄阳离火功秘籍", 1);
            GiveItemSafe("霸刀玄甲", 1);
            RuntimeData.Instance.KeyValues[SaberExpansionCatalog.TianguanClaimKey] = "1";

            string unlockKey = SaberExpansionCatalog.GetOnceEverUnlockKey("玄阳离火功");
            int newMax = 0;
            if (!GlobalData.KeyValues.ContainsKey(unlockKey))
            {
                newMax = GlobalData.AddSkillMaxLevel("玄阳离火功", 1, unlockKey);
            }

            string capNote = newMax > 0 ? string.Format("（玄阳离火功上限提升至Lv.{0}）", newMax) : string.Empty;
            StoryAction dlg = new StoryAction();
            dlg.type = "DIALOG";
            dlg.value = "主角#闯破天关之后，在秘宝匣中寻得刀修秘典【玄阳离火功秘籍】与重甲【霸刀玄甲】！" + capNote;
            __result.Actions.Add(dlg);

            if (Plugin.OverrideConfig.VerboseLogging.Value)
            {
                Plugin.Log.LogInfo("[SaberExpansion] Granted Tianguan clear reward: 玄阳离火功秘籍 + 霸刀玄甲");
            }
        }

        private static void GiveItemSafe(string itemName, int count)
        {
            Item item = Item.GetItem(itemName);
            if (item == null)
            {
                Plugin.Log.LogWarning("[SaberExpansion] Item not found when granting reward: " + itemName);
                return;
            }
            RuntimeData.Instance.addItem(item, count);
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
                for (int i = 0; i < SaberExpansionCatalog.CustomIcons.Length; i++)
                {
                    SaberCustomIconSpec spec = SaberExpansionCatalog.CustomIcons[i];
                    if (root.SelectSingleNode("resource[@key='" + spec.PicKey + "']") != null)
                    {
                        continue;
                    }

                    XmlElement res = doc.CreateElement("resource");
                    res.SetAttribute("key", spec.PicKey);
                    res.SetAttribute("value", spec.ResourcePath);
                    root.AppendChild(res);
                    added++;
                }

                if (added > 0)
                {
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch resource.xml: " + ex);
            }
            return xml;
        }

        private static string PatchSkillsXml(string xml, bool saberOn, bool rebalOn)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                bool changed = false;
                int addedSkills = 0;
                int rebalanced = 0;

                if (saberOn)
                {
                    for (int i = 0; i < SaberExpansionCatalog.NewSaberSkills.Length; i++)
                    {
                        SaberSkillSpec spec = SaberExpansionCatalog.NewSaberSkills[i];
                        if (root.SelectSingleNode("skill[@name='" + spec.Name + "']") != null)
                        {
                            continue;
                        }

                        XmlElement sk = doc.CreateElement("skill");
                        sk.SetAttribute("name", spec.Name);
                        sk.SetAttribute("type", "2"); // 刀法
                        sk.SetAttribute("tiaohe", spec.Tiaohe.ToString());
                        sk.SetAttribute("suit", spec.Suit);
                        sk.SetAttribute("hard", spec.Hard.ToString());
                        sk.SetAttribute("info", spec.Info);
                        sk.SetAttribute("audio", spec.Audio);
                        sk.SetAttribute("basepower", spec.BasePower);
                        sk.SetAttribute("step", spec.Step);
                        sk.SetAttribute("animation", spec.Animation);
                        sk.SetAttribute("cd", "0");
                        sk.SetAttribute("icon", spec.Icon);
                        sk.SetAttribute("buff", spec.Buff ?? string.Empty);
                        if (spec.CoverType >= 0)
                        {
                            sk.SetAttribute("covertype", spec.CoverType.ToString());
                        }

                        if (spec.Unique != null)
                        {
                            sk.AppendChild(BuildUniqueElement(doc, spec.Unique));
                        }

                        for (int t = 0; t < spec.Triggers.Length; t++)
                        {
                            XmlElement tr = doc.CreateElement("trigger");
                            tr.SetAttribute("name", spec.Triggers[t].Name);
                            tr.SetAttribute("argvs", spec.Triggers[t].Argvs);
                            tr.SetAttribute("lv", spec.Triggers[t].Level.ToString());
                            sk.AppendChild(tr);
                        }

                        root.AppendChild(sk);
                        addedSkills++;
                        changed = true;
                    }
                }

                if (rebalOn)
                {
                    for (int i = 0; i < SaberExpansionCatalog.UnderperformerRebalances.Length; i++)
                    {
                        SkillRebalanceSpec r = SaberExpansionCatalog.UnderperformerRebalances[i];
                        XmlElement sk = root.SelectSingleNode("skill[@name='" + r.SkillName + "']") as XmlElement;
                        if (sk == null) continue;

                        bool localChanged = false;
                        if (!string.IsNullOrEmpty(r.NewBasePower))
                        {
                            sk.SetAttribute("basepower", r.NewBasePower);
                            localChanged = true;
                        }
                        if (!string.IsNullOrEmpty(r.NewStep))
                        {
                            sk.SetAttribute("step", r.NewStep);
                            localChanged = true;
                        }
                        if (!string.IsNullOrEmpty(r.BuffUniqueName) && !string.IsNullOrEmpty(r.BuffUniqueNewPowerAdd))
                        {
                            XmlElement u = sk.SelectSingleNode("unique[@name='" + r.BuffUniqueName + "']") as XmlElement;
                            if (u != null)
                            {
                                u.SetAttribute("poweradd", r.BuffUniqueNewPowerAdd);
                                localChanged = true;
                            }
                        }
                        if (r.AddUniqueSpec != null
                            && sk.SelectSingleNode("unique[@name='" + r.AddUniqueSpec.Name + "']") == null)
                        {
                            sk.AppendChild(BuildUniqueElement(doc, r.AddUniqueSpec));
                            localChanged = true;
                        }

                        if (localChanged)
                        {
                            rebalanced++;
                            changed = true;
                        }
                    }
                }

                if (changed)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format(
                            "[SaberExpansion] Patched skills.xml: +{0} new saber skills, {1} underperformers rebalanced.",
                            addedSkills,
                            rebalanced));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch skills.xml: " + ex);
            }
            return xml;
        }

        private static XmlElement BuildUniqueElement(XmlDocument doc, SaberUniqueSpec u)
        {
            XmlElement el = doc.CreateElement("unique");
            el.SetAttribute("name", u.Name);
            el.SetAttribute("info", u.Info);
            el.SetAttribute("poweradd", u.PowerAdd);
            el.SetAttribute("requirelv", u.RequireLevel.ToString());
            el.SetAttribute("hard", u.Hard.ToString());
            el.SetAttribute("covertype", u.CoverType.ToString());
            el.SetAttribute("castsize", u.CastSize.ToString());
            el.SetAttribute("coversize", u.CoverSize.ToString());
            el.SetAttribute("costball", u.CostBall.ToString());
            el.SetAttribute("cd", u.Cd.ToString());
            el.SetAttribute("animation", u.Animation);
            el.SetAttribute("audio", u.Audio);
            el.SetAttribute("icon", u.Icon);
            el.SetAttribute("buff", u.Buff ?? string.Empty);
            return el;
        }

        private static string PatchInternalSkillsXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                for (int i = 0; i < SaberExpansionCatalog.NewInternalSkills.Length; i++)
                {
                    SaberInternalSpec spec = SaberExpansionCatalog.NewInternalSkills[i];
                    if (root.SelectSingleNode("internal_skill[@name='" + spec.Name + "']") != null)
                    {
                        continue;
                    }

                    XmlElement ns = doc.CreateElement("internal_skill");
                    ns.SetAttribute("name", spec.Name);
                    ns.SetAttribute("info", spec.Info);
                    ns.SetAttribute("hard", spec.Hard.ToString());
                    ns.SetAttribute("attack", spec.Attack);
                    ns.SetAttribute("defence", spec.Defence);
                    ns.SetAttribute("critical", spec.Critical);
                    ns.SetAttribute("yin", spec.Yin.ToString());
                    ns.SetAttribute("yang", spec.Yang.ToString());
                    ns.SetAttribute("icon", spec.Icon);

                    for (int t = 0; t < spec.Triggers.Length; t++)
                    {
                        XmlElement tr = doc.CreateElement("trigger");
                        tr.SetAttribute("name", spec.Triggers[t].Name);
                        tr.SetAttribute("argvs", spec.Triggers[t].Argvs);
                        tr.SetAttribute("lv", spec.Triggers[t].Level.ToString());
                        ns.AppendChild(tr);
                    }

                    root.AppendChild(ns);
                    added++;
                }

                if (added > 0)
                {
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch internal_skills.xml: " + ex);
            }
            return xml;
        }

        private static string PatchAoyisXml(string xml, bool saberOn, bool rebalOn)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                int added = 0;
                for (int i = 0; i < SaberExpansionCatalog.NewAoyis.Length; i++)
                {
                    SaberAoyiSpec spec = SaberExpansionCatalog.NewAoyis[i];
                    if (spec.IsRebalanceOnly && !rebalOn) continue;
                    if (!spec.IsRebalanceOnly && !saberOn) continue;

                    XmlElement aoyi = doc.CreateElement("aoyi");
                    aoyi.SetAttribute("name", spec.Name);
                    aoyi.SetAttribute("start", spec.StartSkill);
                    aoyi.SetAttribute("level", spec.StartLevel.ToString());
                    aoyi.SetAttribute("probability", spec.Probability);
                    aoyi.SetAttribute("animation", spec.Animation);
                    aoyi.SetAttribute("buff", spec.Buff);

                    for (int c = 0; c < spec.Conditions.Length; c++)
                    {
                        XmlElement cond = doc.CreateElement("condition");
                        cond.SetAttribute("type", spec.Conditions[c].Type);
                        cond.SetAttribute("value", spec.Conditions[c].Value);
                        cond.SetAttribute("level", spec.Conditions[c].Level.ToString());
                        aoyi.AppendChild(cond);
                    }

                    root.AppendChild(aoyi);
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[SaberExpansion] Injected saber Aoyis into aoyis.xml: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch aoyis.xml: " + ex);
            }
            return xml;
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

                // Upgrade existing 冷月宝刀 pic key from 物品.屠龙刀 -> 物品.冷月宝刀
                XmlElement lengyue = root.SelectSingleNode("item[@name='冷月宝刀']") as XmlElement;
                if (lengyue != null)
                {
                    lengyue.SetAttribute("pic", "物品.冷月宝刀");
                }

                // 5 new manuals
                for (int i = 0; i < SaberExpansionCatalog.NewManuals.Length; i++)
                {
                    SaberManualSpec spec = SaberExpansionCatalog.NewManuals[i];
                    if (root.SelectSingleNode("item[@name='" + spec.ItemName + "']") != null) continue;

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

                    AppendRequires(doc, item, spec.RequireSpecs);
                    root.AppendChild(item);
                    added++;
                }

                // 5 new equipment items
                for (int i = 0; i < SaberExpansionCatalog.NewEquipItems.Length; i++)
                {
                    SaberEquipItemSpec spec = SaberExpansionCatalog.NewEquipItems[i];
                    if (root.SelectSingleNode("item[@name='" + spec.Name + "']") != null) continue;

                    XmlElement item = doc.CreateElement("item");
                    item.SetAttribute("name", spec.Name);
                    item.SetAttribute("desc", spec.Description);
                    item.SetAttribute("pic", spec.PicKey);
                    item.SetAttribute("type", spec.ItemType.ToString());
                    item.SetAttribute("level", spec.Level.ToString());
                    item.SetAttribute("price", spec.Price.ToString());
                    item.SetAttribute("cd", "0");
                    item.SetAttribute("drop", "false");
                    item.SetAttribute("talent", spec.Talent ?? string.Empty);

                    for (int t = 0; t < spec.Triggers.Length; t++)
                    {
                        XmlElement trig = doc.CreateElement("trigger");
                        trig.SetAttribute("name", spec.Triggers[t].Name);
                        trig.SetAttribute("argvs", spec.Triggers[t].Argvs);
                        item.AppendChild(trig);
                    }

                    AppendRequires(doc, item, spec.RequireSpecs);
                    root.AppendChild(item);
                    added++;
                }

                if (added > 0 || lengyue != null)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[SaberExpansion] Patched items.xml: +{0} manuals/equipment, upgraded 冷月宝刀 icon key.", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch items.xml: " + ex);
            }
            return xml;
        }

        private static void AppendRequires(XmlDocument doc, XmlElement item, string[] requireSpecs)
        {
            if (requireSpecs == null) return;
            for (int r = 0; r < requireSpecs.Length; r++)
            {
                string[] kv = requireSpecs[r].Split(':');
                if (kv.Length == 2)
                {
                    XmlElement req = doc.CreateElement("require");
                    req.SetAttribute("name", kv[0]);
                    req.SetAttribute("argvs", kv[1]);
                    item.AppendChild(req);
                }
            }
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
                for (int i = 0; i < SaberExpansionCatalog.VipCanzhangs.Length; i++)
                {
                    SaberCanzhangShopSpec spec = SaberExpansionCatalog.VipCanzhangs[i];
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
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch shops.xml: " + ex);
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
                added += EnsureBattle(doc, root, "mod_saber_wuhu_battle", "city", "音乐.刀间鼓", 3, new[] { "商剑鸣", "阎基", "陈达海" });
                added += EnsureBattle(doc, root, "mod_saber_xuanhuo_battle", "shanding", "音乐.紧张感", 3, new[] { "血刀老祖", "金轮法王", "鸠摩智" });
                added += EnsureBattle(doc, root, "mod_saber_yuanyue_battle", "menpai3", "音乐.紧张感", 3, new[] { "任我行", "向问天", "封不平" });
                added += EnsureBattle(doc, root, "mod_saber_badao_battle", "shanding2", "音乐.武林至尊", 3, new[] { "胡一刀", "胡斐", "血刀老祖" });

                if (added > 0)
                {
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch battles.xml: " + ex);
            }
            return xml;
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

                // Safe non-gameover defeat story
                if (root.SelectSingleNode("story[@name='mod_saber_lose']") == null)
                {
                    XmlElement lose = doc.CreateElement("story");
                    lose.SetAttribute("name", "mod_saber_lose");
                    AppendAction(doc, lose, "DIALOG", "主角#刀气凌厉非常，看来还得再磨砺一番再来讨教。");
                    AppendResult(doc, lose, "map", "大地图", "0");
                    root.AppendChild(lose);
                }

                // 1. Luoyang: 五虎武馆 -> 五虎断门刀秘籍
                EnsureTrialChain(
                    doc, root,
                    "mod_saber_wuhu", "mod_saber_wuhu_battle", "洛阳",
                    "商剑鸣#洛阳武馆以刀会友！若能接下我们三人的【五虎断门刀】阵势，刀谱便双手奉上！",
                    "是否挑战洛阳五虎武馆切磋？",
                    "商剑鸣#好刀法！这册【五虎断门刀秘籍】归少侠了！",
                    new[] { "五虎断门刀秘籍#1" },
                    "五虎断门刀");

                // 2. Dalun Snow Mountain: 玄火刀坛 -> 玄火刀法秘籍 + 玄火断玉刀
                EnsureTrialChain(
                    doc, root,
                    "mod_saber_xuanhuo", "mod_saber_xuanhuo_battle", "大轮寺雪山",
                    "血刀老祖#雪山绝顶藏有西域玄火一脉遗留的至阳刀诀！小辈，敢不敢先接老祖与西域众僧一战？",
                    "是否挑战雪山玄火刀坛？",
                    "血刀老祖#啧啧，果然有两下子！这本【玄火刀法秘籍】与宝刀【玄火断玉刀】拿去吧！",
                    new[] { "玄火刀法秘籍#1", "玄火断玉刀#1" },
                    "玄火刀法");

                // 3. Heimuya: 断魂刀崖 -> 圆月天刀秘籍 + 圆月弯刀
                EnsureTrialChain(
                    doc, root,
                    "mod_saber_yuanyue", "mod_saber_yuanyue_battle", "黑木崖",
                    "任我行#黑木崖断魂绝壁之上，曾有绝世刀客刻下至阴刀诀【圆月天刀】。想取此宝，先过老夫这关！",
                    "是否挑战黑木崖断魂刀崖？",
                    "任我行#好！不愧是当今豪杰！这卷【圆月天刀秘籍】与神兵【圆月弯刀】便赠予你！",
                    new[] { "圆月天刀秘籍#1", "圆月弯刀#1" },
                    "圆月天刀");

                // 4. Wudao Tournament Rank 10+ Special Trial: 刀皇试炼 -> 霹雳霸刀秘籍 + 青龙偃月刀 + 刀皇玉佩
                if (root.SelectSingleNode("story[@name='" + SaberExpansionCatalog.DaohuangTrialStory + "']") == null)
                {
                    XmlElement st = doc.CreateElement("story");
                    st.SetAttribute("name", SaberExpansionCatalog.DaohuangTrialStory);
                    AppendAction(doc, st, "DIALOG", "胡一刀#听闻少侠在武道大会跻身前十，特设【刀皇试炼】以刀论道！若胜此战，便将【霹雳霸刀】与【青龙偃月刀】相赠！");
                    AppendAction(doc, st, "SELECT", "主角#是否迎战刀皇试炼（胡一刀・胡斐・血刀老祖）？#拔刀赐教！#暂且退下");
                    AppendResult(doc, st, "story", "mod_saber_badao_battle_story", "0");
                    root.AppendChild(st);
                }
                if (root.SelectSingleNode("story[@name='mod_saber_badao_battle_story']") == null)
                {
                    XmlElement sb = doc.CreateElement("story");
                    sb.SetAttribute("name", "mod_saber_badao_battle_story");
                    AppendAction(doc, sb, "BATTLE", "mod_saber_badao_battle");
                    AppendResult(doc, sb, "story", "mod_saber_badao_win", "win");
                    AppendResult(doc, sb, "story", "mod_saber_badao_lose", "lose");
                    root.AppendChild(sb);
                }
                if (root.SelectSingleNode("story[@name='mod_saber_badao_win']") == null)
                {
                    XmlElement sw = doc.CreateElement("story");
                    sw.SetAttribute("name", "mod_saber_badao_win");
                    AppendAction(doc, sw, "MOD_SABER_DAOHUANG_REWARD", "1");
                    root.AppendChild(sw);
                }
                if (root.SelectSingleNode("story[@name='mod_saber_badao_lose']") == null)
                {
                    XmlElement sl = doc.CreateElement("story");
                    sl.SetAttribute("name", "mod_saber_badao_lose");
                    AppendAction(doc, sl, "DIALOG", "胡一刀#哈哈，刀意还差火候，整顿好队伍随时再来切磋！");
                    AppendResult(doc, sl, "map", "武道大会", "0");
                    root.AppendChild(sl);
                }

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch storys.xml: " + ex);
            }
            return xml;
        }

        private static void EnsureTrialChain(
            XmlDocument doc,
            XmlElement root,
            string prefix,
            string battleKey,
            string returnMap,
            string introDialog,
            string selectPrompt,
            string winDialog,
            string[] rewardItems,
            string unlockSkillName)
        {
            string startName = prefix + "_start";
            string battleStory = prefix + "_battle_story";
            string winName = prefix + "_win";

            if (root.SelectSingleNode("story[@name='" + startName + "']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", startName);
                AppendAction(doc, st, "DIALOG", introDialog);
                AppendAction(doc, st, "SELECT", "主角#" + selectPrompt + "#拔刀切磋#改日再战");
                AppendResult(doc, st, "story", battleStory, "0");
                root.AppendChild(st);
            }

            if (root.SelectSingleNode("story[@name='" + battleStory + "']") == null)
            {
                XmlElement sb = doc.CreateElement("story");
                sb.SetAttribute("name", battleStory);
                AppendAction(doc, sb, "BATTLE", battleKey);
                AppendResult(doc, sb, "story", winName, "win");
                AppendResult(doc, sb, "story", "mod_saber_lose", "lose");
                root.AppendChild(sb);
            }

            if (root.SelectSingleNode("story[@name='" + winName + "']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", winName);
                AppendAction(doc, sw, "DIALOG", winDialog);
                for (int i = 0; i < rewardItems.Length; i++)
                {
                    AppendAction(doc, sw, "ITEM", rewardItems[i]);
                }
                if (!string.IsNullOrEmpty(unlockSkillName))
                {
                    AppendAction(doc, sw, "MOD_SABER_UNLOCK_ONCE", unlockSkillName + "#1");
                }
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

                int added = 0;
                added += EnsureMapUnit(doc, root, "洛阳", "五虎武馆", "洛阳城中以刀会友的武馆，可切磋求取【五虎断门刀】", "mod_saber_wuhu_start", "mod_saber_wuhu_win");

                // Only add fallback mountain/cliff nodes if the dedicated 玄火教 & 六扇门 sects are explicitly disabled
                if (!Plugin.OverrideConfig.EnableNewSaberSects.Value)
                {
                    added += EnsureMapUnit(doc, root, "大轮寺雪山", "玄火刀坛", "雪山绝顶炽意逼人，似藏有至阳刀诀【玄火刀法】与神兵", "mod_saber_xuanhuo_start", "mod_saber_xuanhuo_win");
                    added += EnsureMapUnit(doc, root, "黑木崖", "断魂刀崖", "绝壁寒光森然，传闻留有至阴绝学【圆月天刀】与弯刀", "mod_saber_yuanyue_start", "mod_saber_yuanyue_win");
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[SaberExpansion] Added dispersed saber encounter nodes to maps.xml: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[SaberExpansion] Failed to patch maps.xml: " + ex);
            }
            return xml;
        }

        private static int EnsureMapUnit(
            XmlDocument doc,
            XmlElement root,
            string mapName,
            string unitName,
            string desc,
            string startStory,
            string winStoryFlag)
        {
            XmlElement map = root.SelectSingleNode("map[@name='" + mapName + "']") as XmlElement;
            if (map == null || map.SelectSingleNode("mapunit[@name='" + unitName + "']") != null)
            {
                return 0;
            }

            XmlElement unit = doc.CreateElement("mapunit");
            unit.SetAttribute("name", unitName);
            unit.SetAttribute("description", desc);
            unit.SetAttribute("pic", string.Empty);
            unit.SetAttribute("x", "-1");
            unit.SetAttribute("y", "-1");

            XmlElement ev = doc.CreateElement("event");
            ev.SetAttribute("type", "story");
            ev.SetAttribute("value", startStory);
            ev.SetAttribute("probability", "100");
            ev.SetAttribute("repeat", string.Empty);
            ev.SetAttribute("image", string.Empty);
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
