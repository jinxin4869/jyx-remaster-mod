using System;
using System.Collections.Generic;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.67 Bulk Item Usage from normal Inventory (MapUI.OnUseItem):
    /// - When using a stackable permanent-upgrade item (ItemType.Upgrade such as 王母蟠桃 / 道家仙丹)
    ///   or 武学悟道丹 with owned count > 1, prompts to use 1 / 5 / 10 / All at once.
    /// - Automatically stops early if both MaxHP and MaxMP reach CommonSettings.MAX_HPMP so no items are wasted.
    /// </summary>
    [HarmonyPatch]
    internal static class BatchItemUsePatches
    {
        private const string WudaoDanItemName = "武学悟道丹";
        private static bool _bypassBatchPrompt;

        [HarmonyPrefix]
        [HarmonyPriority(Priority.High)]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.OnUseItem))]
        private static bool BatchUseUpgradeItemPrefix(MapUI __instance, ItemInstance item, Role role, ItemDetailMode itemMode)
        {
            if (_bypassBatchPrompt
                || __instance == null
                || item == null
                || role == null
                || itemMode != ItemDetailMode.Usable
                || RuntimeData.Instance == null
                || RuntimeData.Instance.Items == null)
            {
                return true;
            }

            bool isUpgrade = item.Type == ItemType.Upgrade;
            bool isWudaoDan = string.Equals(item.Name, WudaoDanItemName, StringComparison.Ordinal);
            if (!isUpgrade && !isWudaoDan)
            {
                return true;
            }

            int owned;
            if (!RuntimeData.Instance.Items.TryGetValue(item, out owned) || owned <= 1)
            {
                return true;
            }

            List<string> labels = new List<string>();
            List<int> quantities = new List<int>();

            labels.Add("使用 1 个");
            quantities.Add(1);

            if (owned >= 5)
            {
                labels.Add("使用 5 个");
                quantities.Add(5);
            }
            if (owned >= 10)
            {
                labels.Add("使用 10 个");
                quantities.Add(10);
            }
            if (owned != 5 && owned != 10)
            {
                labels.Add(string.Format("全部使用（{0} 个）", owned));
                quantities.Add(owned);
            }
            labels.Add("取消");
            quantities.Add(0);

            string prompt = string.Format("对【{0}】使用多少个【{1}】？（当前持有：{2}）", role.Name, item.Name, owned);
            __instance.LoadSelection(prompt, labels, delegate(int idx)
            {
                if (idx < 0 || idx >= quantities.Count)
                {
                    return;
                }

                int qty = quantities[idx];
                if (qty <= 0)
                {
                    return;
                }

                if (qty == 1)
                {
                    _bypassBatchPrompt = true;
                    try
                    {
                        __instance.OnUseItem(item, role, itemMode);
                    }
                    finally
                    {
                        _bypassBatchPrompt = false;
                    }
                    return;
                }

                if (isWudaoDan)
                {
                    ApplyBatchWudaoDan(__instance, item, role, qty);
                }
                else
                {
                    ApplyBatchUpgrade(__instance, item, role, qty);
                }
            });

            return false;
        }

        private static void ApplyBatchUpgrade(MapUI mapUI, ItemInstance item, Role role, int requestedQty)
        {
            int owned = 0;
            if (RuntimeData.Instance != null && RuntimeData.Instance.Items != null)
            {
                RuntimeData.Instance.Items.TryGetValue(item, out owned);
            }
            int limit = Math.Min(requestedQty, owned);
            if (limit <= 0) return;

            int used = 0;
            int totalHp = 0;
            int totalMp = 0;

            for (int i = 0; i < limit; i++)
            {
                ItemResult res = item.TryUse(role, role);
                bool canGainHp = res.MaxHp > 0 && role.Attributes["maxhp"] < CommonSettings.MAX_HPMP;
                bool canGainMp = res.MaxMp > 0 && role.Attributes["maxmp"] < CommonSettings.MAX_HPMP;

                if (res.MaxHp > 0 || res.MaxMp > 0)
                {
                    if (!canGainHp && !canGainMp)
                    {
                        break;
                    }
                }

                if (res.MaxHp != 0)
                {
                    int before = role.Attributes["maxhp"];
                    int next = Math.Min(CommonSettings.MAX_HPMP, before + res.MaxHp);
                    role.maxhp = next;
                    role.hp = role.Attributes["maxhp"];
                    totalHp += Math.Max(0, next - before);
                }

                if (res.MaxMp != 0)
                {
                    int before = role.Attributes["maxmp"];
                    int next = Math.Min(CommonSettings.MAX_HPMP, before + res.MaxMp);
                    role.maxmp = next;
                    role.mp = role.Attributes["maxmp"];
                    totalMp += Math.Max(0, next - before);
                }

                used++;
            }

            if (used <= 0)
            {
                mapUI.ShowDialog(role.Key, string.Format("{0}的气血/内力已达上限，未消耗【{1}】。", role.Name, item.Name), delegate
                {
                    if (mapUI.RolePanel != null)
                    {
                        mapUI.RolePanel.GetComponent<RolePanelUI>().Show(role);
                    }
                });
                return;
            }

            RuntimeData.Instance.addItem(item, -used);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayEffect("音效.升级");
            }

            List<string> parts = new List<string>();
            if (totalHp > 0) parts.Add("气血上限 +" + totalHp);
            if (totalMp > 0) parts.Add("内力上限 +" + totalMp);
            string gainText = parts.Count > 0 ? string.Join("，", parts.ToArray()) : "效果已生效";
            string extraNote = used < limit ? "（已达上限，剩余未消耗）" : string.Empty;

            string msg = string.Format(
                "{0}连续使用 {1} 个【{2}】！{3}！{4}",
                role.Name,
                used,
                item.Name,
                gainText,
                extraNote);

            mapUI.ShowDialog(role.Key, msg, delegate
            {
                if (mapUI.RolePanel != null)
                {
                    mapUI.RolePanel.GetComponent<RolePanelUI>().Show(role);
                }
            });
        }

        private static void ApplyBatchWudaoDan(MapUI mapUI, ItemInstance item, Role role, int requestedQty)
        {
            int owned = 0;
            if (RuntimeData.Instance != null && RuntimeData.Instance.Items != null)
            {
                RuntimeData.Instance.Items.TryGetValue(item, out owned);
            }
            int used = Math.Min(requestedQty, owned);
            if (used <= 0) return;

            RuntimeData.Instance.addItem(item, -used);
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayEffect("音效.升级");
            }

            int prevLv = role.Level;
            int totalExp = 15000 * used;
            role.AddExp(totalExp);

            int skillsBoosted = 0;
            foreach (SkillInstance sk in role.Skills)
            {
                if (sk != null && sk.Level < sk.MaxLevel)
                {
                    sk.TryAddExp(5000 * used);
                    skillsBoosted++;
                }
            }
            foreach (InternalSkillInstance isk in role.InternalSkills)
            {
                if (isk != null && isk.Level < isk.MaxLevel)
                {
                    isk.TryAddExp(5000 * used);
                    skillsBoosted++;
                }
            }

            string msg = string.Format(
                "{0}连续服下 {1} 枚【{2}】！角色获得 {3} 点经验（Lv.{4}→Lv.{5}），{6} 门已学武学各获 {7} 点修为！",
                role.Name,
                used,
                WudaoDanItemName,
                totalExp,
                prevLv,
                role.Level,
                skillsBoosted,
                5000 * used);

            mapUI.ShowDialog(role.Key, msg, delegate
            {
                if (mapUI.RolePanel != null)
                {
                    mapUI.RolePanel.GetComponent<RolePanelUI>().Show(role);
                }
            });
        }
    }
}
