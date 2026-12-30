using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using JyGame;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch(typeof(AttackLogic))]
    internal static class CombatBugFixPatches
    {
        private static readonly FieldInfo BuffPropertyField = AccessTools.Field(typeof(Buff), nameof(Buff.Property));
        private static readonly FieldInfo AttackResultHpField = AccessTools.Field(typeof(AttackResult), nameof(AttackResult.Hp));
        private static readonly FieldInfo AttackResultMpField = AccessTools.Field(typeof(AttackResult), nameof(AttackResult.Mp));
        private static readonly FieldInfo AttackResultCostBallField = AccessTools.Field(typeof(AttackResult), nameof(AttackResult.costBall));
        private static readonly FieldInfo RoleDingliField = AccessTools.Field(typeof(Role), nameof(Role.dingli));
        private static readonly MethodInfo BattleSpriteGetRoleMethod = AccessTools.PropertyGetter(typeof(BattleSprite), nameof(BattleSprite.Role));
        private static readonly MethodInfo ApplyMpDrainDingliScaleMethod = AccessTools.Method(typeof(CombatBugFixPatches), nameof(ApplyMpDrainDingliScale));

        [HarmonyTranspiler]
        [HarmonyPatch(nameof(AttackLogic.Attack))]
        private static IEnumerable<CodeInstruction> AttackTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new List<CodeInstruction>(instructions);
            int zuoyouFixes = 0;
            int popupFixes = 0;
            int mpDrainFixes = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                // [A1] Fix buff name typo "左右互博" -> "左右互搏"
                if (Plugin.OverrideConfig.FixZuoyouHuboTypo.Value
                    && codes[i].opcode == OpCodes.Ldstr
                    && (string)codes[i].operand == "左右互博")
                {
                    codes[i].operand = "左右互搏";
                    zuoyouFixes++;
                }

                // [A5] Fix MP / Rage gain popup condition checking AttackResult.Hp < 0 instead of Mp / costBall
                if (Plugin.OverrideConfig.FixCombatPopupAndDialogTypos.Value
                    && codes[i].opcode == OpCodes.Ldfld
                    && Equals(codes[i].operand, AttackResultHpField)
                    && i + 3 < codes.Count
                    && codes[i + 3].opcode == OpCodes.Ldstr)
                {
                    string nextText = codes[i + 3].operand as string;
                    if (nextText == "+{0}内力")
                    {
                        codes[i].operand = AttackResultMpField;
                        popupFixes++;
                    }
                    else if (nextText == "+{0}怒气")
                    {
                        codes[i].operand = AttackResultCostBallField;
                        popupFixes++;
                    }
                }

                // [A6] Fix MP-drain integer division: baseAmount * (2 - target.Role.dingli / 100)
                // Pattern (8 ops): ldc.i4.2, ldarg.2, callvirt get_Role, ldfld dingli, ldc.i4.s 100, div, sub, mul
                if (Plugin.OverrideConfig.FixMpDrainDingliDivision.Value
                    && i + 7 < codes.Count
                    && codes[i].opcode == OpCodes.Ldc_I4_2
                    && codes[i + 1].opcode == OpCodes.Ldarg_2
                    && codes[i + 2].opcode == OpCodes.Callvirt
                    && Equals(codes[i + 2].operand, BattleSpriteGetRoleMethod)
                    && codes[i + 3].opcode == OpCodes.Ldfld
                    && Equals(codes[i + 3].operand, RoleDingliField)
                    && IsLdcI4Value(codes[i + 4], 100)
                    && codes[i + 5].opcode == OpCodes.Div
                    && codes[i + 6].opcode == OpCodes.Sub
                    && codes[i + 7].opcode == OpCodes.Mul)
                {
                    List<Label> preservedLabels = new List<Label>(codes[i].labels);
                    codes[i] = new CodeInstruction(OpCodes.Ldarg_2) { labels = preservedLabels };
                    codes[i + 1] = new CodeInstruction(OpCodes.Callvirt, BattleSpriteGetRoleMethod);
                    codes[i + 2] = new CodeInstruction(OpCodes.Ldfld, RoleDingliField);
                    codes[i + 3] = new CodeInstruction(OpCodes.Call, ApplyMpDrainDingliScaleMethod);
                    codes[i + 4] = new CodeInstruction(OpCodes.Nop);
                    codes[i + 5] = new CodeInstruction(OpCodes.Nop);
                    codes[i + 6] = new CodeInstruction(OpCodes.Nop);
                    codes[i + 7] = new CodeInstruction(OpCodes.Nop);
                    mpDrainFixes++;
                }
            }

            if (Plugin.OverrideConfig.VerboseLogging.Value)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[CombatBugFix] AttackLogic.Attack patched: ZuoyouHubo={0}, PopupFixes={1}, MpDrainDiv={2}",
                    zuoyouFixes,
                    popupFixes,
                    mpDrainFixes));
            }

            return codes;
        }

        private static int ApplyMpDrainDingliScale(int baseAmount, int targetDingli)
        {
            double factor = 2.0 - (double)targetDingli / 100.0;
            if (factor < 0.2)
            {
                factor = 0.2;
            }
            return (int)Math.Round(baseAmount * factor);
        }

        [HarmonyTranspiler]
        [HarmonyPatch(nameof(AttackLogic.GetAttackResult))]
        private static IEnumerable<CodeInstruction> GetAttackResultTranspiler(IEnumerable<CodeInstruction> instructions)
        {
            List<CodeInstruction> codes = new List<CodeInstruction>(instructions);
            int propDivFixes = 0;
            int fuyuanDivFixes = 0;
            int yishirenFixes = 0;
            int hanbingFixes = 0;
            int yufengFixes = 0;
            int caotouCount = 0;

            for (int i = 0; i < codes.Count; i++)
            {
                // [A2] Fix Buff.Property / 100 integer division -> floating-point division
                if (Plugin.OverrideConfig.FixBuffProbabilityIntegerDivision.Value
                    && i + 3 < codes.Count
                    && codes[i].opcode == OpCodes.Ldfld
                    && Equals(codes[i].operand, BuffPropertyField)
                    && IsLdcI4Value(codes[i + 1], 100)
                    && codes[i + 2].opcode == OpCodes.Div
                    && codes[i + 3].opcode == OpCodes.Conv_R8)
                {
                    codes[i + 1] = new CodeInstruction(OpCodes.Conv_R8);
                    codes[i + 2] = new CodeInstruction(OpCodes.Ldc_R8, 100.0);
                    codes[i + 3] = new CodeInstruction(OpCodes.Div);
                    propDivFixes++;
                }

                // [A3] Fix AttributesFinal["fuyuan"] / 300 integer division -> floating-point division
                if (Plugin.OverrideConfig.FixBuffProbabilityIntegerDivision.Value
                    && i + 4 < codes.Count
                    && codes[i].opcode == OpCodes.Ldstr
                    && (string)codes[i].operand == "fuyuan"
                    && IsLdcI4Value(codes[i + 2], 300)
                    && codes[i + 3].opcode == OpCodes.Div
                    && codes[i + 4].opcode == OpCodes.Conv_R8)
                {
                    codes[i + 2] = new CodeInstruction(OpCodes.Conv_R8);
                    codes[i + 3] = new CodeInstruction(OpCodes.Ldc_R8, 300.0);
                    codes[i + 4] = new CodeInstruction(OpCodes.Div);
                    fuyuanDivFixes++;
                }

                // [B5-safe] Second "草头百姓" check belongs to defender (role2 = ldloc.1), not attacker (role = ldloc.0)
                if (codes[i].opcode == OpCodes.Ldstr && (string)codes[i].operand == "草头百姓")
                {
                    caotouCount++;
                    if (caotouCount == 2
                        && Plugin.OverrideConfig.FixDefenderYishirenTalent.Value
                        && i > 0
                        && codes[i - 1].opcode == OpCodes.Ldloc_0)
                    {
                        codes[i - 1] = new CodeInstruction(OpCodes.Ldloc_1);
                        yishirenFixes++;
                    }
                }

                // [B4-optional] Fix Hanbing Zhenqi rate (Level * 0.5 -> configurable rate per level)
                if (Plugin.OverrideConfig.FixHanbingZhenqiRate.Value
                    && codes[i].opcode == OpCodes.Ldstr
                    && (string)codes[i].operand == "寒冰真气")
                {
                    for (int j = i + 1; j < i + 10 && j < codes.Count; j++)
                    {
                        if (codes[j].opcode == OpCodes.Ldc_R8 && codes[j].operand is double d && d == 0.5)
                        {
                            codes[j].operand = (double)Plugin.OverrideConfig.HanbingZhenqiRatePerLevel.Value;
                            hanbingFixes++;
                            break;
                        }
                    }
                }

                // [B5-optional] Fix Yufeng integer division (role2.Level / 30 -> floating point)
                if (Plugin.OverrideConfig.FixYufengIntegerDivision.Value
                    && codes[i].opcode == OpCodes.Ldstr
                    && (string)codes[i].operand == "御风")
                {
                    for (int j = i + 1; j < i + 14 && j + 2 < codes.Count; j++)
                    {
                        if (IsLdcI4Value(codes[j], 30)
                            && codes[j + 1].opcode == OpCodes.Div
                            && codes[j + 2].opcode == OpCodes.Conv_R8)
                        {
                            codes[j] = new CodeInstruction(OpCodes.Conv_R8);
                            codes[j + 1] = new CodeInstruction(OpCodes.Ldc_R8, 30.0);
                            codes[j + 2] = new CodeInstruction(OpCodes.Div);
                            yufengFixes++;
                            break;
                        }
                    }
                }
            }

            if (Plugin.OverrideConfig.VerboseLogging.Value)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[CombatBugFix] GetAttackResult patched: PropDiv={0}, FuyuanDiv={1}, Yishiren={2}, Hanbing={3}, Yufeng={4}",
                    propDivFixes,
                    fuyuanDivFixes,
                    yishirenFixes,
                    hanbingFixes,
                    yufengFixes));
            }

            return codes;
        }

        // [A4] Refresh buff durations when special skills / Xixing Dafa reapply an already-active buff
        [HarmonyPostfix]
        [HarmonyPatch(nameof(AttackLogic.Attack))]
        private static void AttackRefreshBuffPostfix(SkillBox skill, BattleSprite source, BattleSprite target, BattleField bf)
        {
            if (!Plugin.OverrideConfig.FixSpecialBuffDurationRefresh.Value || skill == null || source == null || bf == null)
            {
                return;
            }

            if (skill.Name == "笑傲江湖曲")
            {
                RefreshTeamBuff(bf, source.Team, "攻击强化", 5, 3);
            }
            else if (skill.Name == "武穆兵法")
            {
                RefreshTeamBuff(bf, source.Team, "攻击强化", 5, 3);
                RefreshTeamBuff(bf, source.Team, "防御强化", 5, 3);
                RefreshTeamBuff(bf, source.Team, "神速攻击", 5, 3);
            }
            else if (skill.Name == "易容术")
            {
                RefreshSingleBuff(source, "易容", 0, 3);
            }
            else if (skill.Name == "吴侬软语" && source.Role.HasTalent("吴侬软语"))
            {
                foreach (BattleSprite sprite in bf.Sprites)
                {
                    if (sprite.Team != source.Team)
                    {
                        RefreshSingleBuff(sprite, "晕眩", 0, 2);
                    }
                }
            }
            else if (skill.Name == "飞星术")
            {
                foreach (BattleSprite sprite in bf.Sprites)
                {
                    RefreshSingleBuff(sprite, "中毒", 1, 3);
                }
            }

            if (target != null && source != target && source.Role.HasTalent("吸星大法"))
            {
                RefreshSingleBuff(target, "封穴", 0, 3);
            }
        }

        private static void RefreshTeamBuff(BattleField bf, int team, string buffName, int minLevel, int minRounds)
        {
            foreach (BattleSprite sprite in bf.Sprites)
            {
                if (sprite.Team == team)
                {
                    RefreshSingleBuff(sprite, buffName, minLevel, minRounds);
                }
            }
        }

        private static void RefreshSingleBuff(BattleSprite sprite, string buffName, int minLevel, int minRounds)
        {
            if (sprite == null)
            {
                return;
            }

            BuffInstance existing = sprite.GetBuff(buffName);
            if (existing == null)
            {
                return;
            }

            bool changed = false;
            if (existing.Level < minLevel)
            {
                existing.Level = minLevel;
                changed = true;
            }
            if (existing.LeftRound < minRounds)
            {
                existing.LeftRound = minRounds;
                changed = true;
            }
            if (changed)
            {
                sprite.Refresh();
            }
        }

        private static bool IsLdcI4Value(CodeInstruction ci, int expected)
        {
            if (ci.opcode == OpCodes.Ldc_I4 && ci.operand is int iVal)
            {
                return iVal == expected;
            }
            if (ci.opcode == OpCodes.Ldc_I4_S && ci.operand is sbyte sbVal)
            {
                return sbVal == expected;
            }
            return false;
        }
    }
}
