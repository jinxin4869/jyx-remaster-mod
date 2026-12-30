using System;
using HarmonyLib;
using JyGame;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch(typeof(BuffInstance))]
    internal static class BuffPatches
    {
        [HarmonyPrefix]
        [HarmonyPatch(nameof(BuffInstance.RoundEffect))]
        private static bool RoundEffectPrefix(BuffInstance __instance, ref RoundBuffResult __result)
        {
            if (__instance == null || __instance.buff == null || __instance.Owner == null)
            {
                return true;
            }

            string name = __instance.buff.Name;

            // [B1-safe] Prevent Neishang from reversing into MP healing when Dingli >= 150
            if (name == "内伤" && (Plugin.OverrideConfig.FixNeishangReverseHeal.Value || Plugin.OverrideConfig.FixBuffDoubleApply.Value))
            {
                RoundBuffResult res = new RoundBuffResult { buff = __instance };
                int raw = Math.Max(0, 150 - __instance.Owner.Role.dingli);
                int mpLoss = (int)((raw / 4.0 * __instance.Level) * (1.0 + Tools.GetRandom(0.0, 0.5)));
                if (mpLoss > __instance.Owner.Mp)
                {
                    mpLoss = __instance.Owner.Mp;
                }

                if (!Plugin.OverrideConfig.FixBuffDoubleApply.Value)
                {
                    // Preserve original double-tick cadence when strict fix is OFF, while preventing negative drain
                    __instance.Owner.Mp -= mpLoss;
                }

                res.AddMp = -mpLoss;
                __result = res;
                return false;
            }

            // [B2-optional] Floating-point Dingli poison reduction
            if (name == "中毒" && Plugin.OverrideConfig.FixPoisonDingliReduction.Value)
            {
                RoundBuffResult res = new RoundBuffResult { buff = __instance };
                int dingli = Math.Min(__instance.Owner.Role.dingli, 200);
                int dmg = (int)((35 * __instance.Level) * (1.0 - (dingli / 200.0) * 0.5) * Tools.GetRandom(0.5, 1.0));
                if (dmg <= 0)
                {
                    dmg = 1;
                }
                if (__instance.Owner.Role.HasTalent("毒素抗性"))
                {
                    dmg /= 2;
                }
                if (__instance.Owner.Hp - dmg <= 0)
                {
                    dmg = Math.Max(0, __instance.Owner.Hp - 1);
                }

                res.AddHp = -dmg;
                __result = res;
                return false;
            }

            // [B1-optional] Prevent double-application of Recovery and Jiqi (BattleField.BuffsEffect applies RoundBuffResult)
            if (Plugin.OverrideConfig.FixBuffDoubleApply.Value)
            {
                if (name == "恢复")
                {
                    RoundBuffResult res = new RoundBuffResult { buff = __instance };
                    int heal = (int)((__instance.Owner.Role.gengu / 3.0 * __instance.Level) * (1.0 + Tools.GetRandom(0.0, 0.5)));
                    if (__instance.Owner.Hp + heal > __instance.Owner.MaxHp)
                    {
                        heal = __instance.Owner.MaxHp - __instance.Owner.Hp;
                    }
                    res.AddHp = Math.Max(0, heal);
                    __result = res;
                    return false;
                }

                if (name == "集气")
                {
                    RoundBuffResult res = new RoundBuffResult { buff = __instance };
                    if (Tools.ProbabilityTest(0.15 + 0.2 * __instance.Level))
                    {
                        res.AddBall = 1;
                    }
                    __result = res;
                    return false;
                }
            }

            return true;
        }
    }
}
