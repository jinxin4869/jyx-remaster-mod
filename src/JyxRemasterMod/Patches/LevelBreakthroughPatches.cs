using System;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Implements NG+ Level Breakthrough (R11+: Lv30, R21+: Lv35, R31+: Lv40):
    /// - Unlocked once the player reaches Round 11+ AND defeats at least one hidden boss (Mojia or Heiyan).
    /// - Syncs enemy Role.addRoundSkillLevel() cap with player cap so late NG+ battles stay challenging.
    /// - Grants Lv25 (+10% damage) and Lv30 (+20% damage) combat bonuses on skills/internal skills.
    /// </summary>
    [HarmonyPatch]
    internal static class LevelBreakthroughPatches
    {
        private const string BossClearGlobalKey = "jyx_mod_breakthrough_boss_cleared";

        internal static bool HasHiddenBossClear()
        {
            if (GlobalData.GetParam(BossClearGlobalKey) > 0)
            {
                return true;
            }

            if (HiddenBossSkillPatches.HasClaimedGroupThisRound(BossSkillGroup.Mojia)
                || HiddenBossSkillPatches.HasClaimedGroupThisRound(BossSkillGroup.Heiyan))
            {
                GlobalData.SetParam(BossClearGlobalKey, 1);
                return true;
            }

            return false;
        }

        internal static int GetCurrentCap()
        {
            int round = RuntimeData.Instance != null ? RuntimeData.Instance.Round : 1;
            return LevelBreakthroughLogic.ComputeMaxSkillCap(
                round,
                HasHiddenBossClear(),
                Plugin.OverrideConfig.EnableLevelBreakthrough.Value);
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(GlobalData), nameof(GlobalData.GetSkillMaxLevel))]
        private static bool GetSkillMaxLevelBreakthroughPrefix(string skillName, ref int __result)
        {
            if (!Plugin.OverrideConfig.EnableLevelBreakthrough.Value)
            {
                return true;
            }

            int cap = GetCurrentCap();
            if (cap <= LevelBreakthroughLogic.BaseCap)
            {
                return true;
            }

            int round = RuntimeData.Instance != null ? RuntimeData.Instance.Round : 1;
            int divisor = Math.Max(1, Plugin.OverrideConfig.ZhoumuPerMaxLevelBonus.Value);
            int stored = (GlobalData.SkillMaxLevels != null && GlobalData.SkillMaxLevels.ContainsKey(skillName))
                ? GlobalData.SkillMaxLevels[skillName]
                : 10;

            __result = LevelBreakthroughLogic.ComputeEffectiveSkillMaxLevel(stored, round, divisor, true, true);
            return false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(GlobalData), nameof(GlobalData.AddSkillMaxLevel))]
        private static bool AddSkillMaxLevelBreakthroughPrefix(string skillName, int level, string storyKey, ref int __result)
        {
            if (!Plugin.OverrideConfig.EnableLevelBreakthrough.Value)
            {
                return true;
            }

            int cap = GetCurrentCap();
            if (cap <= LevelBreakthroughLogic.BaseCap)
            {
                return true;
            }

            if (!string.IsNullOrEmpty(storyKey) && GlobalData.KeyValues.ContainsKey(storyKey))
            {
                __result = -1;
                return false;
            }

            int cur = GlobalData.SkillMaxLevels.ContainsKey(skillName) ? GlobalData.SkillMaxLevels[skillName] : 10;
            int updated = Math.Min(cap, cur + level);
            GlobalData.SkillMaxLevels[skillName] = updated;
            if (!string.IsNullOrEmpty(storyKey))
            {
                GlobalData.KeyValues[storyKey] = "1";
            }
            GlobalData.Save();
            __result = updated;
            return false;
        }

        // Sync enemy Role.addRoundSkillLevel() cap with player breakthrough cap so high rounds stay fair & challenging
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Role), nameof(Role.addRoundSkillLevel))]
        private static bool RoleAddRoundSkillLevelSyncPrefix(Role __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableLevelBreakthrough.Value)
            {
                return true;
            }

            int cap = GetCurrentCap();
            if (cap <= LevelBreakthroughLogic.BaseCap)
            {
                return true;
            }

            int round = RuntimeData.Instance != null ? RuntimeData.Instance.Round : 1;
            int bonus = round / 2;
            if (bonus <= 0)
            {
                return false;
            }

            if (__instance.Skills != null)
            {
                for (int i = 0; i < __instance.Skills.Count; i++)
                {
                    SkillInstance sk = __instance.Skills[i];
                    if (sk == null) continue;
                    sk.level = Math.Min(cap, sk.level + bonus);
                }
            }

            if (__instance.InternalSkills != null)
            {
                for (int i = 0; i < __instance.InternalSkills.Count; i++)
                {
                    InternalSkillInstance isk = __instance.InternalSkills[i];
                    if (isk == null) continue;
                    isk.level = Math.Min(cap, isk.level + bonus);
                }
            }

            return false;
        }

        // Allow SkillInstance.TryAddExp to level past 20 when breakthrough cap > 20
        [HarmonyPostfix]
        [HarmonyPatch(typeof(SkillInstance), nameof(SkillInstance.TryAddExp))]
        private static void SkillTryAddExpBreakthroughPostfix(SkillInstance __instance, int exp)
        {
            if (__instance == null || exp <= 0 || !Plugin.OverrideConfig.EnableLevelBreakthrough.Value)
            {
                return;
            }

            int cap = GetCurrentCap();
            if (cap <= LevelBreakthroughLogic.BaseCap)
            {
                return;
            }

            int effectiveMax = Math.Min(cap, __instance.MaxLevel);
            while (__instance.level < effectiveMax && __instance.level >= 20 && __instance.Exp >= __instance.LevelupExp)
            {
                __instance.Exp -= __instance.LevelupExp;
                __instance.level++;
            }
        }

        // Allow InternalSkillInstance.TryAddExp to level past 20 when breakthrough cap > 20
        [HarmonyPostfix]
        [HarmonyPatch(typeof(InternalSkillInstance), nameof(InternalSkillInstance.TryAddExp))]
        private static void InternalSkillTryAddExpBreakthroughPostfix(InternalSkillInstance __instance, int exp)
        {
            if (__instance == null || exp <= 0 || !Plugin.OverrideConfig.EnableLevelBreakthrough.Value)
            {
                return;
            }

            int cap = GetCurrentCap();
            if (cap <= LevelBreakthroughLogic.BaseCap)
            {
                return;
            }

            int effectiveMax = Math.Min(cap, __instance.MaxLevel);
            while (__instance.level < effectiveMax && __instance.level >= 20 && __instance.Exp >= __instance.LevelupExp)
            {
                __instance.Exp -= __instance.LevelupExp;
                __instance.level++;
            }
        }

        // Lv25 (+10% dmg) and Lv30 (+20% dmg) breakthrough milestone combat bonus
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AttackLogic), nameof(AttackLogic.GetAttackResult))]
        private static void BreakthroughMilestoneDamagePostfix(
            BattleSprite sourceSprite,
            SkillBox skill,
            ref AttackResult __result)
        {
            if (!Plugin.OverrideConfig.EnableLevelBreakthrough.Value
                || sourceSprite == null
                || sourceSprite.Role == null
                || __result == null
                || __result.Hp <= 0)
            {
                return;
            }

            int skLv = skill != null ? skill.Level : 0;
            InternalSkillInstance eqInt = sourceSprite.Role.GetEquippedInternalSkill();
            int intLv = eqInt != null ? eqInt.Level : 0;

            float mult = LevelBreakthroughLogic.GetMilestoneDamageMultiplier(skLv, intLv);
            if (mult > 1.001f)
            {
                __result.Hp = (int)Math.Round(__result.Hp * mult);
            }
        }
    }
}
