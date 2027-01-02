using System;
using System.Collections.Generic;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.57 Equipment Refining (洗练) overhaul:
    /// 1. Fixes vanilla ITTrigger.HasPool returning false for C#-generated pools
    ///    (attribute, powerup_aoyi/skill/internalskill/uniqueskill), so distinct sub-types
    ///    can coexist on one item while still preventing exact duplicates.
    /// 2. Enforces a soft cap of 2 slots per trigger.Name (Plan 3) to prevent extreme stacking.
    /// 3. Rebalances Lv 6-7 item_triggers.xml weights (powerup_aoyi 100->40, school % 5->12).
    /// 4. Adds Normal (1 Yuanbao) + 3 Directed Focus (3 Yuanbao, 3x weight) refining modes (Plan 2).
    /// </summary>
    [HarmonyPatch]
    internal static class RefiningPatches
    {
        // 1. Dynamic pool fix on ITTrigger.HasPool
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ITTrigger), nameof(ITTrigger.HasPool), MethodType.Getter)]
        private static void DynamicPoolHasPoolPostfix(ITTrigger __instance, ref bool __result)
        {
            if (__result || __instance == null) return;
            if (RefiningLogic.IsDynamicPoolTrigger(__instance.Name))
            {
                __result = true;
            }
        }

        // 2. Rebalance Lv 6-7 weights in item_triggers.xml at load time
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void PatchItemTriggersXmlPostfix(string url, ref string __result)
        {
            if (string.IsNullOrEmpty(__result)
                || !string.Equals(url, "item_triggers", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(__result);
                bool changed = false;

                XmlNodeList groups = doc.SelectNodes("//item_trigger");
                if (groups != null)
                {
                    foreach (XmlNode group in groups)
                    {
                        if (group.Attributes == null) continue;
                        if (group.Attributes["name"] != null) continue;

                        int minLv = 0;
                        int maxLv = 0;
                        if (group.Attributes["minlevel"] != null) int.TryParse(group.Attributes["minlevel"].Value, out minLv);
                        if (group.Attributes["maxlevel"] != null) int.TryParse(group.Attributes["maxlevel"].Value, out maxLv);

                        XmlNodeList triggers = group.SelectNodes("trigger");
                        if (triggers == null) continue;

                        foreach (XmlNode t in triggers)
                        {
                            if (t.Attributes == null || t.Attributes["name"] == null || t.Attributes["w"] == null) continue;
                            string name = t.Attributes["name"].Value;
                            int w;
                            if (!int.TryParse(t.Attributes["w"].Value, out w)) continue;

                            int newW = RefiningLogic.AdjustLv7Weight(minLv, maxLv, name, w);
                            if (newW != w)
                            {
                                t.Attributes["w"].Value = newW.ToString();
                                changed = true;
                            }
                        }
                    }
                }

                if (changed)
                {
                    __result = doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                if (Plugin.Log != null)
                {
                    Plugin.Log.LogWarning("[Refining] Failed to rebalance item_triggers.xml: " + ex.Message);
                }
            }
        }

        // 3. Enforce max 2 slots per trigger.Name during random item generation (excluding exact duplicates)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ItemInstance), nameof(ItemInstance.GenerateRandomTrigger))]
        private static bool GenerateRandomTriggerPrefix(ItemInstance __instance, ref Trigger __result)
        {
            if (__instance == null) return true;
            __result = RollWeightedTrigger(__instance, RefiningFocus.Normal, -1);
            return false;
        }

        // 4. Replace GameEngine.SwitchGameScene("xilian", ...) with Normal + 3 Directed Focus modes
        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameEngine), nameof(GameEngine.SwitchGameScene), new[] { typeof(string), typeof(string) })]
        private static bool XilianSwitchScenePrefix(GameEngine __instance, string sceneType, string value)
        {
            if (!string.Equals(sceneType, "xilian", StringComparison.Ordinal))
            {
                return true;
            }

            RunEnhancedXilian(__instance);
            return false;
        }

        private static void RunEnhancedXilian(GameEngine engine)
        {
            MapUI mapUI = RuntimeData.Instance != null ? RuntimeData.Instance.mapUI : null;
            if (mapUI == null) return;

            Dictionary<ItemInstance, int> items = RuntimeData.Instance.GetItems(new ItemType[]
            {
                ItemType.Armor,
                ItemType.Weapon,
                ItemType.Accessories
            });

            List<ItemInstance> toRemove = new List<ItemInstance>();
            foreach (KeyValuePair<ItemInstance, int> kv in items)
            {
                if (kv.Key == null || kv.Key.AdditionTriggers == null || kv.Key.AdditionTriggers.Count == 0)
                {
                    toRemove.Add(kv.Key);
                }
            }
            for (int i = 0; i < toRemove.Count; i++)
            {
                items.Remove(toRemove[i]);
            }

            if (items.Count == 0)
            {
                engine.SwitchGameScene("story", "洗练_没有装备");
                return;
            }

            mapUI.itemMenu.Show("选择要洗练的装备", items, delegate(object obj)
            {
                ItemInstance item2 = obj as ItemInstance;
                if (item2 == null) return;
                string itemKey = item2.PK;

                mapUI.ItemDetailPanelObj.GetComponent<ItemSkillDetailPanelUI>().Show(item2, ItemDetailMode.Selectable, delegate
                {
                    ItemInstance selectItem = RuntimeData.Instance.GetItem(itemKey);
                    if (selectItem == null) return;

                    List<string> opts = new List<string>();
                    for (int i = 0; i < selectItem.AdditionTriggers.Count; i++)
                    {
                        opts.Add(selectItem.AdditionTriggers[i].ToString());
                    }

                    mapUI.LoadSelection("选择你要洗练的属性", opts, delegate(int selectIndex)
                    {
                        mapUI.itemMenu.Hide();

                        RefiningFocus[] focuses = new[]
                        {
                            RefiningFocus.Normal,
                            RefiningFocus.Growth,
                            RefiningFocus.Martial,
                            RefiningFocus.Combat
                        };

                        List<string> modeOpts = new List<string>();
                        for (int i = 0; i < focuses.Length; i++)
                        {
                            int cost = RefiningLogic.GetFocusCost(focuses[i]);
                            string label = RefiningLogic.GetFocusLabel(focuses[i]);
                            if (RuntimeData.Instance.Yuanbao < cost)
                            {
                                label += "【元宝不足】";
                            }
                            modeOpts.Add(label);
                        }
                        modeOpts.Add("返回");

                        string prompt = string.Format("选择洗练方式（当前元宝：{0}）", RuntimeData.Instance.Yuanbao);
                        mapUI.LoadSelection(prompt, modeOpts, delegate(int modeIndex)
                        {
                            if (modeIndex < 0 || modeIndex >= focuses.Length)
                            {
                                engine.SwitchGameScene("xilian", string.Empty);
                                return;
                            }

                            RefiningFocus chosenFocus = focuses[modeIndex];
                            int cost = RefiningLogic.GetFocusCost(chosenFocus);
                            if (RuntimeData.Instance.Yuanbao < cost)
                            {
                                string msg = string.Format("元宝不足！需要 {0} 元宝（当前：{1}）。", cost, RuntimeData.Instance.Yuanbao);
                                mapUI.LoadSelection(msg, new List<string> { "确定" }, delegate
                                {
                                    engine.SwitchGameScene("xilian", string.Empty);
                                });
                                return;
                            }

                            List<string> opts2 = new List<string>();
                            List<Trigger> newTriggers = new List<Trigger>();
                            for (int j = 0; j < 8; j++)
                            {
                                Trigger trigger = RollWeightedTrigger(selectItem, chosenFocus, selectIndex);
                                if (trigger == null) continue;
                                newTriggers.Add(trigger);
                                opts2.Add(trigger.ToString());
                            }
                            opts2.Add("不替换了(" + opts[selectIndex] + ")");

                            RuntimeData.Instance.Yuanbao -= cost;
                            mapUI.LoadSelection("选择你要替换的属性", opts2, delegate(int opt2SelectIndex)
                            {
                                if (opt2SelectIndex < 0 || opt2SelectIndex >= newTriggers.Count)
                                {
                                    engine.SwitchGameScene("story", "洗练选择");
                                }
                                else
                                {
                                    Trigger value2 = newTriggers[opt2SelectIndex];
                                    RuntimeData.Instance.addItem(selectItem, -1);
                                    if (selectIndex >= 0 && selectIndex < selectItem.AdditionTriggers.Count)
                                    {
                                        selectItem.AdditionTriggers[selectIndex] = value2;
                                    }
                                    RuntimeData.Instance.addItem(selectItem);
                                    if (AudioManager.Instance != null)
                                    {
                                        AudioManager.Instance.PlayEffect("音效.装备");
                                    }
                                    engine.SwitchGameScene("story", "洗练_洗练成功");
                                }
                            });
                        });
                    });
                }, delegate
                {
                    engine.SwitchGameScene("xilian", string.Empty);
                });
            }, delegate
            {
                engine.SwitchGameScene("map", RuntimeData.Instance.CurrentBigMap);
            }, (object obj) => obj is ItemInstance && ((ItemInstance)obj).AdditionTriggers.Count > 0);
        }

        private static Trigger RollWeightedTrigger(ItemInstance item, RefiningFocus focus, int excludeSlotIndex)
        {
            if (item == null || (item.Type != ItemType.Weapon && item.Type != ItemType.Armor && item.Type != ItemType.Accessories))
            {
                return null;
            }

            List<ITTrigger> pool = new List<ITTrigger>();
            List<int> weights = new List<int>();
            int totalWeight = 0;

            IEnumerable<ItemTrigger> allGroups = ResourceManager.GetAll<ItemTrigger>();
            foreach (ItemTrigger grp in allGroups)
            {
                if (grp == null || grp.Triggers == null) continue;
                if ((item.level < grp.MinLevel || item.level > grp.MaxLevel) && !string.Equals(item.Name, grp.Name, StringComparison.Ordinal))
                {
                    continue;
                }

                for (int i = 0; i < grp.Triggers.Count; i++)
                {
                    ITTrigger tr = grp.Triggers[i];
                    if (tr == null || tr.Weight <= 0) continue;

                    int effW = tr.Weight * RefiningLogic.GetWeightMultiplier(tr.Name, focus);
                    if (effW <= 0) continue;

                    pool.Add(tr);
                    weights.Add(effW);
                    totalWeight += effW;
                }
            }

            if (pool.Count == 0 || totalWeight <= 0) return null;

            List<string> existingNames = new List<string>();
            List<string> existingArg0s = new List<string>();
            if (item.AdditionTriggers != null)
            {
                for (int i = 0; i < item.AdditionTriggers.Count; i++)
                {
                    if (i == excludeSlotIndex) continue;
                    Trigger ex = item.AdditionTriggers[i];
                    if (ex == null) continue;
                    existingNames.Add(ex.Name);
                    string arg0 = (ex.Argvs != null && ex.Argvs.Count > 0) ? ex.Argvs[0] : string.Empty;
                    existingArg0s.Add(arg0);
                }
            }

            // Bounded retries so we never infinite-loop when an item is saturated
            for (int attempt = 0; attempt < 250; attempt++)
            {
                int roll = Tools.GetRandomInt(0, totalWeight - 1);
                int acc = 0;
                int picked = 0;
                for (int i = 0; i < weights.Count; i++)
                {
                    acc += weights[i];
                    if (roll < acc)
                    {
                        picked = i;
                        break;
                    }
                }

                ITTrigger chosen = pool[picked];
                Trigger generated = chosen.GenerateItemTrigger(item.level);
                if (generated == null) continue;

                string arg0 = (generated.Argvs != null && generated.Argvs.Count > 0) ? generated.Argvs[0] : string.Empty;
                bool isDynamicOrPool = chosen.HasPool || RefiningLogic.IsDynamicPoolTrigger(chosen.Name);

                if (RefiningLogic.CanAddTrigger(
                    generated.Name,
                    arg0,
                    isDynamicOrPool,
                    existingNames,
                    existingArg0s,
                    RefiningLogic.MaxSameTriggerNamePerItem))
                {
                    return generated;
                }
            }

            // Safe fallback if all capped slots are exhausted
            return pool[Tools.GetRandomInt(0, pool.Count - 1)].GenerateItemTrigger(item.level);
        }
    }
}
