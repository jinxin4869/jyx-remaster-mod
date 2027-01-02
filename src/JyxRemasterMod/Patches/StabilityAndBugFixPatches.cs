using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Fixes audited stability, data-integrity, and gameplay logic defects discovered in v1.0.0.4:
    /// [H1] Non-atomic SaveManager.SetSave delete-before-write &amp; unguarded crcm Base64 parsing
    /// [H2] RuntimeData.GetItem in-place mutation corrupting RuntimeData.Items dictionary during xilian
    /// [H3] Unbounded while(true) freeze in ItemInstance.GenerateRandomTrigger when trigger pool is exhausted
    /// [H4] NullReferenceException crashes when Role.GetEquippedInternalSkill() is null
    /// [M1] Talent skill-name mismatches (易经伐髓->如来千手法, 射雕英雄/玲珑璇玑->九阴神功/九阴白骨爪)
    /// [M2] Parameter shadowing bug in ItemInstance.HasTalent(string talent) always returning true
    /// [M3] Unweighted BFS bug in BattleAI.GetMoveRange when enemy ZOC (cost 2) and normal tiles (cost 1) mix
    /// </summary>
    [HarmonyPatch]
    internal static class StabilityAndBugFixPatches
    {
        private static readonly FieldInfo BattleAiFieldField = AccessTools.Field(typeof(BattleAI), "Field");
        private static readonly FieldInfo RolePanelRoleField = AccessTools.Field(typeof(RolePanelUI), "_role");
        private static readonly MethodInfo AttackLogicLogMethod = AccessTools.Method(typeof(AttackLogic), "Log", new[] { typeof(string) });

        // [H1] Atomic save writing with 1-generation .bak backup
        [HarmonyPrefix]
        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.SetSave))]
        private static bool SaveManagerSetSavePrefix(string saveName, string content)
        {
            if (!Plugin.OverrideConfig.FixSaveAtomicity.Value)
            {
                return true;
            }

            if (Application.platform == RuntimePlatform.WindowsPlayer
                || Application.platform == RuntimePlatform.WindowsEditor
                || CommonSettings.MOD_EDITOR_MODE)
            {
                string payload = CommonSettings.MOD_EDITOR_MODE ? content : SaveManager.crcjm(content);
                AtomicFileWriter.WriteTextWithBackup("Save/" + saveName + ".xml", payload);
                return false;
            }

            return true;
        }

        // [H1b] Guard SaveManager.crcm against malformed/corrupted save payloads instead of throwing
        [HarmonyFinalizer]
        [HarmonyPatch(typeof(SaveManager), nameof(SaveManager.crcm))]
        private static Exception SaveManagerCrcmFinalizer(Exception __exception, ref string __result)
        {
            if (__exception != null && Plugin.OverrideConfig.FixSaveAtomicity.Value)
            {
                Plugin.Log.LogWarning("[SaveGuard] Suppressed corrupted save decode error: " + __exception.Message);
                __result = string.Empty;
                return null;
            }

            return __exception;
        }

        // [H2] Return a detached clone from RuntimeData.GetItem so xilian never mutates an active Dictionary key in place
        [HarmonyPostfix]
        [HarmonyPatch(typeof(RuntimeData), nameof(RuntimeData.GetItem))]
        private static void RuntimeDataGetItemPostfix(ref ItemInstance __result)
        {
            if (!Plugin.OverrideConfig.FixXilianAndItemBugs.Value || __result == null)
            {
                return;
            }

            try
            {
                __result = BasePojo.Create<ItemInstance>(__result.Xml);
            }
            catch (Exception ex)
            {
                Plugin.Log.LogWarning("[XilianFix] Failed to clone ItemInstance: " + ex.Message);
            }
        }

        // [H3] Prevent infinite loop freeze in ItemInstance.GenerateRandomTrigger when pool is empty or exhausted
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ItemInstance), nameof(ItemInstance.GenerateRandomTrigger))]
        private static bool GenerateRandomTriggerPrefix(ItemInstance __instance, ref Trigger __result)
        {
            if (!Plugin.OverrideConfig.FixXilianAndItemBugs.Value || __instance == null)
            {
                return true;
            }

            if (__instance.Type != ItemType.Weapon
                && __instance.Type != ItemType.Armor
                && __instance.Type != ItemType.Accessories)
            {
                __result = null;
                return false;
            }

            List<ITTrigger> pool = new List<ITTrigger>();
            int totalWeight = 0;
            foreach (ItemTrigger itemTrigger in ResourceManager.GetAll<ItemTrigger>())
            {
                if ((__instance.level < itemTrigger.MinLevel || __instance.level > itemTrigger.MaxLevel)
                    && !__instance.Name.Equals(itemTrigger.Name))
                {
                    continue;
                }

                foreach (ITTrigger candidate in itemTrigger.Triggers)
                {
                    if (candidate.Weight > 0)
                    {
                        totalWeight += candidate.Weight;
                        pool.Add(candidate);
                    }
                }
            }

            if (pool.Count == 0 || totalWeight <= 0)
            {
                __result = null;
                return false;
            }

            const int MaxAttempts = 256;
            for (int attempt = 0; attempt < MaxAttempts; attempt++)
            {
                Trigger generated = null;
                ITTrigger pickedSpec = null;

                for (int i = 0; i < pool.Count; i++)
                {
                    ITTrigger spec = pool[i];
                    double probability = (double)spec.Weight / (double)totalWeight;
                    if (Tools.ProbabilityTest(probability))
                    {
                        generated = spec.GenerateItemTrigger(__instance.level);
                        pickedSpec = spec;
                        break;
                    }
                }

                if (generated == null)
                {
                    continue;
                }

                bool duplicate = false;
                for (int j = 0; j < __instance.AdditionTriggers.Count; j++)
                {
                    Trigger existing = __instance.AdditionTriggers[j];
                    if (generated.Name == existing.Name && !pickedSpec.HasPool)
                    {
                        duplicate = true;
                        break;
                    }

                    if (generated.Name == existing.Name
                        && pickedSpec.HasPool
                        && generated.Argvs.Count > 0
                        && existing.Argvs.Count > 0
                        && generated.Argvs[0] == existing.Argvs[0])
                    {
                        duplicate = true;
                        break;
                    }
                }

                if (!duplicate)
                {
                    __result = generated;
                    return false;
                }
            }

            Plugin.Log.LogWarning(string.Format(
                "[ItemTriggerGuard] Exhausted trigger pool for '{0}' (lv={1}) after {2} attempts.",
                __instance.Name,
                __instance.level,
                MaxAttempts));
            __result = null;
            return false;
        }

        // [M2] Fix parameter shadowing in ItemInstance.HasTalent(string talent) that caused it to always return true
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ItemInstance), nameof(ItemInstance.HasTalent))]
        private static bool ItemInstanceHasTalentPrefix(ItemInstance __instance, string talent, ref bool __result)
        {
            if (!Plugin.OverrideConfig.FixXilianAndItemBugs.Value || __instance == null)
            {
                return true;
            }

            if (string.IsNullOrEmpty(talent))
            {
                __result = false;
                return false;
            }

            string[] ownTalents = __instance.Talents;
            if (ownTalents != null)
            {
                for (int i = 0; i < ownTalents.Length; i++)
                {
                    if (ownTalents[i].Equals(talent))
                    {
                        __result = true;
                        return false;
                    }
                }
            }

            foreach (Trigger trigger in __instance.Triggers)
            {
                if (trigger.Name == "talent" && trigger.Argvs.Count > 0 && trigger.Argvs[0] == talent)
                {
                    __result = true;
                    return false;
                }
            }

            foreach (Trigger additionTrigger in __instance.AdditionTriggers)
            {
                if (additionTrigger.Name == "talent" && additionTrigger.Argvs.Count > 0 && additionTrigger.Argvs[0] == talent)
                {
                    __result = true;
                    return false;
                }
            }

            __result = false;
            return false;
        }

        // [H4a] Auto-fallback to first internal skill if a role owns internal skills but none is flagged equipped
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Role), nameof(Role.GetEquippedInternalSkill))]
        private static void RoleGetEquippedInternalSkillPostfix(Role __instance, ref InternalSkillInstance __result)
        {
            if (!Plugin.OverrideConfig.FixNullInternalSkillGuards.Value || __result != null || __instance == null)
            {
                return;
            }

            if (__instance.InternalSkills != null && __instance.InternalSkills.Count > 0)
            {
                __result = __instance.InternalSkills[0];
            }
        }

        // [H4b] Guard RolePanelUI.RefreshTalents when a role truly has zero internal skills
        [HarmonyPrefix]
        [HarmonyPatch(typeof(RolePanelUI), "RefreshTalents")]
        private static bool RolePanelRefreshTalentsPrefix(RolePanelUI __instance)
        {
            if (!Plugin.OverrideConfig.FixNullInternalSkillGuards.Value || __instance == null)
            {
                return true;
            }

            Role role = RolePanelRoleField != null ? RolePanelRoleField.GetValue(__instance) as Role : null;
            if (role == null || role.GetEquippedInternalSkill() != null)
            {
                return true;
            }

            List<string> seen = new List<string>();
            string text = string.Empty;
            int costTotal = 0;

            foreach (string t in role.Talents)
            {
                seen.Add(t);
                text += string.Format(
                    "<color='#9E231B'>{0}</color> <color='#1D4D6B'>【消耗武学常识:{1}】</color>\n<color='#261E16'>{2}</color>\n\n",
                    t,
                    Resource.GetTalentCost(t),
                    Resource.GetTalentDesc(t));
                costTotal += Resource.GetTalentCost(t);
            }

            foreach (string eqTalent in role.EquipmentTalents)
            {
                if (!seen.Contains(eqTalent))
                {
                    seen.Add(eqTalent);
                    text += string.Format(
                        "<color='#8A4B08'>{0}</color> <color='#1D4D6B'>【装备/武学被动生效】</color>\n<color='#261E16'>{1}</color>\n\n",
                        eqTalent,
                        Resource.GetTalentDesc(eqTalent));
                }
            }

            if (__instance.WuxueTextObj != null)
            {
                Text wuxueText = __instance.WuxueTextObj.GetComponent<Text>();
                if (wuxueText != null)
                {
                    wuxueText.text = string.Format("武学常识 {0}/{1}", costTotal, role.AttributesFinal["wuxue"]);
                }
            }

            if (__instance.TianfuTextObj != null)
            {
                Text tianfuText = __instance.TianfuTextObj.GetComponent<Text>();
                if (tianfuText != null)
                {
                    tianfuText.text = text;
                }
            }

            return false;
        }

        // [H4c] Guard Role.Attack and Role.Defence getters if a character has zero internal skills
        [HarmonyFinalizer]
        [HarmonyPatch(typeof(Role), nameof(Role.Attack), MethodType.Getter)]
        private static Exception RoleAttackFinalizer(Exception __exception, ref double __result)
        {
            if (__exception is NullReferenceException && Plugin.OverrideConfig.FixNullInternalSkillGuards.Value)
            {
                __result = 0.0;
                return null;
            }

            return __exception;
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(Role), nameof(Role.Defence), MethodType.Getter)]
        private static Exception RoleDefenceFinalizer(Exception __exception, ref double __result)
        {
            if (__exception is NullReferenceException && Plugin.OverrideConfig.FixNullInternalSkillGuards.Value)
            {
                __result = 0.0;
                return null;
            }

            return __exception;
        }

        // [M1] Apply missing talent damage multipliers broken by skill-name typos in vanilla AttackLogic
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AttackLogic), nameof(AttackLogic.GetAttackResult))]
        private static void AttackResultTalentTypoPostfix(
            BattleSprite sourceSprite,
            BattleSprite targetSprite,
            SkillBox skill,
            ref AttackResult __result)
        {
            if (!Plugin.OverrideConfig.FixTalentSkillNameMismatches.Value
                || sourceSprite == null
                || sourceSprite.Role == null
                || skill == null
                || __result == null
                || __result.Hp <= 0)
            {
                return;
            }

            TalentDamageBonusRule[] rules = TalentSkillMatcher.GetMissingBonusRules(
                talentName => sourceSprite.Role.HasTalent(talentName),
                skill.Name);

            for (int i = 0; i < rules.Length; i++)
            {
                TalentDamageBonusRule rule = rules[i];
                if (rule.CastLines != null && rule.CastLines.Length > 0)
                {
                    string line = rule.CastLines[Tools.GetRandomInt(0, rule.CastLines.Length) % rule.CastLines.Length];
                    __result.AddCastInfo(sourceSprite, line, rule.CastDisplayChance);
                }

                __result.Hp = (int)((double)__result.Hp * Tools.GetRandom(rule.MinMultiplier, rule.MaxMultiplier));

                if (AttackLogicLogMethod != null)
                {
                    AttackLogicLogMethod.Invoke(
                        null,
                        new object[] { sourceSprite.Role.Name + "天赋【" + rule.TalentName + "】发动，增加攻击力" });
                }
            }
        }

        // [M3] Weighted Dijkstra solver for BattleAI.GetMoveRange (fixes enemy ZOC cost-2 blocking cost-1 paths)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BattleAI), nameof(BattleAI.GetMoveRange))]
        private static bool BattleAiGetMoveRangePrefix(BattleAI __instance, int x, int y, ref List<LocationBlock> __result)
        {
            if (!Plugin.OverrideConfig.FixWeightedMoveRange.Value || __instance == null || BattleAiFieldField == null)
            {
                return true;
            }

            BattleField field = BattleAiFieldField.GetValue(__instance) as BattleField;
            if (field == null || field.currentSprite == null || field.currentSprite.Role == null)
            {
                return true;
            }

            BattleSprite mover = field.currentSprite;
            bool ignoreZoc = mover.Role.HasTalent("轻功大师");

            List<GridPoint> points = MoveRangeSolver.ComputeReachable(
                x,
                y,
                mover.MoveAbility,
                ignoreZoc,
                (tx, ty) => __instance.IsEmptyBlock(tx, ty),
                (ex, ey) =>
                {
                    BattleSprite sp = field.GetSprite(ex, ey);
                    return sp != null && sp.Team != mover.Team;
                });

            List<LocationBlock> blocks = new List<LocationBlock>(points.Count);
            for (int i = 0; i < points.Count; i++)
            {
                blocks.Add(new LocationBlock
                {
                    X = points[i].X,
                    Y = points[i].Y
                });
            }

            __result = blocks;
            return false;
        }
    }
}
