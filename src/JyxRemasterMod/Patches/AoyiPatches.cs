using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using BepInEx;
using HarmonyLib;
using JyGame;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Enhances Aoyi mechanics and UI:
    /// 1) Empty-buff Aoyis inherit parent skill buffs and gain +15% power instead of losing buffs.
    /// 2) Higher-tier / stricter-condition Aoyis are prioritized over lower-tier Aoyis.
    /// 3) Players can pin a specific Aoyi per skill directly in the Skill Detail UI.
    /// 4) Skill Detail UI displays derived Aoyis, live (√)/(×) conditions, and effective trigger rates.
    /// </summary>
    [HarmonyPatch]
    internal static class AoyiPatches
    {
        private static readonly FieldInfo AoyiInstanceParentField = AccessTools.Field(typeof(AoyiInstance), "_parent");
        private static readonly FieldInfo AoyiInstanceAoyiField = AccessTools.Field(typeof(AoyiInstance), "_aoyi");
        private static readonly FieldInfo DetailConfirmCallbackField = AccessTools.Field(typeof(ItemSkillDetailPanelUI), "_confirmCallback");

        private static readonly Dictionary<string, string> PinnedAoyis = new Dictionary<string, string>(StringComparer.Ordinal);
        private static bool _pinsLoaded;

        private static string PinFilePath
        {
            get { return Path.Combine(Paths.ConfigPath, "jyx_aoyi_pins.txt"); }
        }

        private static void EnsurePinsLoaded()
        {
            if (_pinsLoaded)
            {
                return;
            }
            _pinsLoaded = true;

            try
            {
                if (!File.Exists(PinFilePath))
                {
                    return;
                }

                string[] lines = File.ReadAllLines(PinFilePath, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i].Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#", StringComparison.Ordinal))
                    {
                        continue;
                    }
                    int eq = line.IndexOf('=');
                    if (eq > 0 && eq < line.Length - 1)
                    {
                        string key = line.Substring(0, eq).Trim();
                        string val = line.Substring(eq + 1).Trim();
                        if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(val))
                        {
                            PinnedAoyis[key] = val;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[Aoyi] Failed to load pin file: " + ex.Message);
            }
        }

        private static void SavePins()
        {
            try
            {
                List<string> lines = new List<string>();
                lines.Add("# JyxRemasterMod Aoyi pins (SkillName=AoyiName)");
                foreach (KeyValuePair<string, string> kv in PinnedAoyis)
                {
                    if (!string.IsNullOrEmpty(kv.Value))
                    {
                        lines.Add(kv.Key + "=" + kv.Value);
                    }
                }
                File.WriteAllLines(PinFilePath, lines.ToArray(), Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[Aoyi] Failed to save pin file: " + ex.Message);
            }
        }

        private static string GetPinKey(Role owner, string skillName)
        {
            if (owner != null && !string.IsNullOrEmpty(owner.Key))
            {
                return owner.Key + "::" + skillName;
            }
            return skillName;
        }

        private static string GetPinnedAoyi(Role owner, string skillName)
        {
            EnsurePinsLoaded();
            string pinned;
            if (owner != null && !string.IsNullOrEmpty(owner.Key)
                && PinnedAoyis.TryGetValue(owner.Key + "::" + skillName, out pinned))
            {
                return pinned;
            }
            if (PinnedAoyis.TryGetValue(skillName, out pinned))
            {
                return pinned;
            }
            return null;
        }

        private static void SetPinnedAoyi(Role owner, string skillName, string aoyiName)
        {
            EnsurePinsLoaded();
            string key = GetPinKey(owner, skillName);
            if (string.IsNullOrEmpty(aoyiName))
            {
                PinnedAoyis.Remove(key);
            }
            else
            {
                PinnedAoyis[key] = aoyiName;
            }
            SavePins();
        }

        // [1] Empty-buff Aoyi fallback: inherit parent buffs so triggering never strips parent buffs
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AoyiInstance), nameof(AoyiInstance.Buffs), MethodType.Getter)]
        private static void AoyiBuffsPostfix(AoyiInstance __instance, ref IEnumerable<Buff> __result)
        {
            if (!Plugin.OverrideConfig.FixEmptyBuffAoyis.Value || __instance == null)
            {
                return;
            }

            Aoyi aoyi = AoyiInstanceAoyiField.GetValue(__instance) as Aoyi;
            if (aoyi != null && string.IsNullOrEmpty(aoyi.buff))
            {
                SkillBox parent = AoyiInstanceParentField.GetValue(__instance) as SkillBox;
                if (parent != null)
                {
                    __result = parent.Buffs;
                }
            }
        }

        // [1b] Empty-buff Aoyi power bonus (+15%) so buffless Aoyis always deal meaningfully more damage
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AoyiInstance), nameof(AoyiInstance.Power), MethodType.Getter)]
        private static void AoyiPowerPostfix(AoyiInstance __instance, ref float __result)
        {
            if (!Plugin.OverrideConfig.FixEmptyBuffAoyis.Value || __instance == null)
            {
                return;
            }

            Aoyi aoyi = AoyiInstanceAoyiField.GetValue(__instance) as Aoyi;
            if (aoyi != null && string.IsNullOrEmpty(aoyi.buff))
            {
                __result = __result * 1.15f;
            }
        }

        // [2] Smart priority ordering + per-skill Aoyi pinning in AoyiLogic.ChangeToAoyi
        [HarmonyPrefix]
        [HarmonyPatch(typeof(AoyiLogic), nameof(AoyiLogic.ChangeToAoyi))]
        private static bool ChangeToAoyiPrefix(BattleSprite sprite, SkillBox currentSkill, ref Aoyi __result)
        {
            if (!Plugin.OverrideConfig.EnableAoyiPriorityAndPin.Value || sprite == null || sprite.Role == null || currentSkill == null)
            {
                return true;
            }

            string pinnedName = GetPinnedAoyi(sprite.Role, currentSkill.Name);
            List<Aoyi> candidates = GetSortedAoyisForSkill(currentSkill.Name);
            if (candidates.Count == 0)
            {
                __result = null;
                return false;
            }

            __result = null;
            for (int i = 0; i < candidates.Count; i++)
            {
                Aoyi item = candidates[i];
                if (!string.IsNullOrEmpty(pinnedName) && !string.Equals(item.Name, pinnedName, StringComparison.Ordinal))
                {
                    continue;
                }

                if (currentSkill.Level < item.level)
                {
                    continue;
                }

                if (!CheckConditions(sprite.Role, item))
                {
                    continue;
                }

                double effectiveProb = ComputeEffectiveProbability(sprite.Role, currentSkill.Name, item);
                if (Tools.ProbabilityTest(effectiveProb))
                {
                    __result = item;
                    break;
                }
            }

            return false;
        }

        // [3] Skill Detail UI: append Aoyi conditions + live effective probability + Aoyi Pin cycler button
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemSkillDetailPanelUI), nameof(ItemSkillDetailPanelUI.Show), new[] { typeof(SkillBox), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack) })]
        private static void ShowSkillDetailPostfix(ItemSkillDetailPanelUI __instance, SkillBox skill)
        {
            if (!Plugin.OverrideConfig.ShowAoyiDetailsInSkillPanel.Value || __instance == null || skill == null)
            {
                return;
            }

            List<Aoyi> aoyis = GetSortedAoyisForSkill(skill.Name);
            if (aoyis.Count == 0)
            {
                return;
            }

            Role owner = skill.Owner;
            string pinnedName = GetPinnedAoyi(owner, skill.Name);

            List<string> distinctNames = new List<string>();
            for (int i = 0; i < aoyis.Count; i++)
            {
                if (!distinctNames.Contains(aoyis[i].Name))
                {
                    distinctNames.Add(aoyis[i].Name);
                }
            }

            // World A high-contrast ink tokens readable on aged Xuan paper (#E6DAC0)
            StringBuilder sb = new StringBuilder();
            sb.Append("\n\n<color='#7A1E16'>【可触发奥义】</color>");
            if (!string.IsNullOrEmpty(pinnedName))
            {
                sb.AppendFormat(" <color='#8A4B08'>★已锁定：{0}</color>", pinnedName);
            }
            else if (distinctNames.Count > 1)
            {
                sb.Append(" <color='#5E4E3C'>(自动优先高阶)</color>");
            }
            sb.Append("\n");

            for (int i = 0; i < aoyis.Count; i++)
            {
                Aoyi ao = aoyis[i];
                bool isPinned = !string.IsNullOrEmpty(pinnedName) && string.Equals(ao.Name, pinnedName, StringComparison.Ordinal);
                bool isDimmed = !string.IsNullOrEmpty(pinnedName) && !isPinned;

                bool lvOk = owner == null || skill.Level >= ao.level;
                bool condOk = owner == null || CheckConditions(owner, ao);
                bool allOk = lvOk && condOk;

                double basePct = ao.probability * 100.0;
                double effPct = (owner != null)
                    ? Math.Min(100.0, ComputeEffectiveProbability(owner, skill.Name, ao) * 100.0)
                    : basePct;

                string statusTag = owner == null
                    ? string.Empty
                    : (allOk ? "<color='#1E5C32'>(√)</color>" : "<color='#9E231B'>(×)</color>");
                string nameColor = isDimmed ? "#7A6E60" : (isPinned ? "#8A4B08" : "#6B1D3B");

                sb.AppendFormat("{0}<color='{1}'>{2}</color>", statusTag, nameColor, ao.Name);
                if (owner != null)
                {
                    sb.AppendFormat(" <color='#1D4D6B'>概率:{0:0.#}%→{1:0.#}%</color>", basePct, effPct);
                }
                else
                {
                    sb.AppendFormat(" <color='#1D4D6B'>基础概率:{0:0.#}%</color>", basePct);
                }
                sb.Append("\n");

                // Condition breakdown
                sb.Append("  条件: ");
                sb.AppendFormat("{0}Lv{1}", skill.Name, ao.level);
                if (ao.Conditions != null)
                {
                    for (int c = 0; c < ao.Conditions.Count; c++)
                    {
                        AoyiCondition cond = ao.Conditions[c];
                        bool ok = owner == null || CheckSingleCondition(owner, cond);
                        string condText = FormatCondition(cond);
                        if (owner != null)
                        {
                            sb.AppendFormat(" + <color='{0}'>{1}</color>", ok ? "#1E5C32" : "#9E231B", condText);
                        }
                        else
                        {
                            sb.Append(" + " + condText);
                        }
                    }
                }
                sb.Append("\n");

                // Buffs
                string buffInfo = string.IsNullOrEmpty(ao.buff) ? "继承原技特效(+15%威力)" : ao.buff.Replace("#", " / ");
                sb.AppendFormat("  效果: <color='#4A3B2C'>{0}</color>\n", buffInfo);
            }

            Transform textTf = __instance.transform.FindChild("SelectPanel");
            if (textTf != null)
            {
                Transform innerTextTf = textTf.FindChild("Text");
                if (innerTextTf != null)
                {
                    Text contentText = innerTextTf.GetComponent<Text>();
                    if (contentText != null)
                    {
                        contentText.text = NormalizeXuanPaperRichText(contentText.text) + sb.ToString();
                    }
                }
            }

            // Only repurpose ConfirmButton as an Aoyi pin cycler when in read-only inspection mode (no existing callback)
            bool hasExistingConfirm = DetailConfirmCallbackField != null && DetailConfirmCallbackField.GetValue(__instance) != null;
            if (Plugin.OverrideConfig.EnableAoyiPriorityAndPin.Value && distinctNames.Count > 1 && !hasExistingConfirm)
            {
                Transform btnTf = __instance.transform.FindChild("ConfirmButton");
                if (btnTf != null)
                {
                    btnTf.gameObject.SetActive(true);
                    Transform btnTextTf = btnTf.FindChild("Text");
                    if (btnTextTf != null)
                    {
                        Text btnText = btnTextTf.GetComponent<Text>();
                        if (btnText != null)
                        {
                            btnText.text = string.IsNullOrEmpty(pinnedName) ? "锁定奥义" : "切换锁定";
                        }
                    }

                    SkillBox capturedSkill = skill;
                    ItemSkillDetailPanelUI capturedPanel = __instance;
                    List<string> capturedNames = distinctNames;
                    CommonSettings.VoidCallBack cycleCb = delegate
                    {
                        string cur = GetPinnedAoyi(capturedSkill.Owner, capturedSkill.Name);
                        string next = null;
                        if (string.IsNullOrEmpty(cur))
                        {
                            next = capturedNames[0];
                        }
                        else
                        {
                            int idx = capturedNames.IndexOf(cur);
                            if (idx >= 0 && idx + 1 < capturedNames.Count)
                            {
                                next = capturedNames[idx + 1];
                            }
                            else
                            {
                                next = null; // cycle back to Auto
                            }
                        }

                        SetPinnedAoyi(capturedSkill.Owner, capturedSkill.Name, next);
                        capturedPanel.Show(capturedSkill);
                    };

                    DetailConfirmCallbackField.SetValue(__instance, cycleCb);
                }
            }
        }

        private static List<Aoyi> GetSortedAoyisForSkill(string skillName)
        {
            List<Aoyi> list = new List<Aoyi>();
            IEnumerable<Aoyi> all = ResourceManager.GetAll<Aoyi>();
            if (all == null)
            {
                return list;
            }

            foreach (Aoyi item in all)
            {
                if (item != null && string.Equals(item.start, skillName, StringComparison.Ordinal))
                {
                    list.Add(item);
                }
            }

            // Priority order:
            // 1) Guaranteed (prob >= 1.0) first (e.g., 纯阳无极功.太极奥义 before 20% 武当绝学.太极奥义)
            // 2) More conditions first (e.g., 这下子逆天了 [4 conds] before 百姓也有春天 [1 cond])
            // 3) Higher required level first
            // 4) Higher base probability first
            return list
                .OrderByDescending(a => a.probability >= 0.99f ? 1 : 0)
                .ThenByDescending(a => a.Conditions != null ? a.Conditions.Count : 0)
                .ThenByDescending(a => a.level)
                .ThenByDescending(a => a.probability)
                .ToList();
        }

        private static double ComputeEffectiveProbability(Role role, string skillName, Aoyi item)
        {
            double mult = 1.0;
            mult *= 1.0 + (double)role.wuxing / 150.0 * 0.2;
            if (role.HasTalent("博览群书"))
            {
                mult += 0.5;
            }
            if (role.HasTalent("屌丝") && skillName == "野球拳")
            {
                mult += 0.1;
            }
            foreach (Trigger trigger in role.GetTriggers("powerup_aoyi"))
            {
                if (trigger.Argvs.Count >= 3 && trigger.Argvs[0] == item.Name)
                {
                    int bonus;
                    if (int.TryParse(trigger.Argvs[2], out bonus))
                    {
                        mult += (double)((float)bonus / 100f);
                    }
                }
            }
            return (double)item.probability * mult;
        }

        private static bool CheckConditions(Role role, Aoyi item)
        {
            if (item.Conditions == null || item.Conditions.Count == 0)
            {
                return true;
            }
            for (int i = 0; i < item.Conditions.Count; i++)
            {
                if (!CheckSingleCondition(role, item.Conditions[i]))
                {
                    return false;
                }
            }
            return true;
        }

        private static bool CheckSingleCondition(Role role, AoyiCondition condition)
        {
            if (condition.type == "skill")
            {
                foreach (SkillInstance sk in role.Skills)
                {
                    if (sk.Skill != null && sk.Skill.Name == condition.value && sk.Level >= condition.level)
                    {
                        return true;
                    }
                }
                return false;
            }
            if (condition.type == "internalskill")
            {
                foreach (InternalSkillInstance ins in role.InternalSkills)
                {
                    if (ins.InternalSkill != null && ins.InternalSkill.Name == condition.value && ins.Level >= condition.level)
                    {
                        return true;
                    }
                }
                return false;
            }
            if (condition.type == "talent")
            {
                return role.HasTalent(condition.value);
            }
            return true;
        }

        private static string FormatCondition(AoyiCondition cond)
        {
            if (cond.type == "skill")
            {
                return cond.level > 0 ? string.Format("{0}Lv{1}", cond.value, cond.level) : cond.value;
            }
            if (cond.type == "internalskill")
            {
                return cond.level > 0 ? string.Format("内功:{0}Lv{1}", cond.value, cond.level) : ("内功:" + cond.value);
            }
            if (cond.type == "talent")
            {
                return "天赋:" + cond.value;
            }
            return cond.value;
        }

        internal static string NormalizeXuanPaperRichText(string raw)
        {
            if (string.IsNullOrEmpty(raw))
            {
                return raw;
            }

            // Luminous, jewel-toned World A colors calibrated for crisp legibility on Xuan paper (#E6DAC0)
            return raw
                .Replace("<color='cyan'>", "<color='#0F6E8C'>")
                .Replace("<color='yellow'>", "<color='#B45309'>")
                .Replace("<color='green'>", "<color='#1E7E45'>")
                .Replace("<color='red'>", "<color='#C0392B'>")
                .Replace("<color='blue'>", "<color='#1D4D6B'>")
                .Replace("<color='magenta'>", "<color='#8E24AA'>");
        }
    }
}
