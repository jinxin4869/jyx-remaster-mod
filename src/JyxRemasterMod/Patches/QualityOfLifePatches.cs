using System;
using System.Reflection;
using HarmonyLib;
using JyGame;
using UnityEngine;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch]
    internal static class QualityOfLifePatches
    {
        private static readonly FieldInfo BonusBattleField = AccessTools.Field(typeof(BonusLogic), "_battle");

        // [C1] Boost battle speed-up Time.timeScale (v1.0.0.6 fast auto-battle parity)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleConfigUI), "Start")]
        private static void BattleConfigStartPostfix()
        {
            ApplyConfiguredBattleSpeed();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(BattleConfigUI), nameof(BattleConfigUI.OnSpeedUp))]
        private static void BattleConfigOnSpeedUpPostfix()
        {
            ApplyConfiguredBattleSpeed();
        }

        private static void ApplyConfiguredBattleSpeed()
        {
            if (!Plugin.OverrideConfig.EnableBattleSpeedBoost.Value)
            {
                return;
            }

            if (Configer.IsSpeedUp)
            {
                float targetScale = Mathf.Clamp(Plugin.OverrideConfig.BattleSpeedUpScale.Value, 1.0f, 10.0f);
                Time.timeScale = targetScale;
            }
        }

        // [C2] Allow skill Canzhang drops in Normal difficulty (v1.0.0.6 feature)
        [HarmonyPostfix]
        [HarmonyPatch(typeof(BonusLogic), "CalcItems")]
        private static void BonusCalcItemsPostfix(BonusLogic __instance)
        {
            if (!Plugin.OverrideConfig.EnableNormalModeCanzhangDrop.Value || __instance == null)
            {
                return;
            }

            if (RuntimeData.Instance.GameMode != "normal"
                || RuntimeData.Instance.gameEngine.battleType == BattleType.Zhenlongqiju)
            {
                return;
            }

            Battle battle = BonusBattleField != null ? BonusBattleField.GetValue(__instance) as Battle : null;
            if (battle == null || !battle.Bonus)
            {
                return;
            }

            double rate = Math.Max(0.0, Math.Min(1.0, (double)Plugin.OverrideConfig.NormalModeCanzhangDropRate.Value));
            if (rate <= 0.0)
            {
                return;
            }

            foreach (BattleRole battleRole in battle.Roles)
            {
                if (battleRole.Team == 1)
                {
                    continue;
                }

                Role role = battleRole.role;
                double maxHard = 2.0;
                if (role != null)
                {
                    maxHard += role.Level / 3.0;
                    if (role.Level == 30)
                    {
                        maxHard = 99999.0;
                    }
                }

                if (Tools.ProbabilityTest(rate))
                {
                    Skill chosen = null;
                    for (int tries = 0; tries < 100; tries++)
                    {
                        Skill candidate = ResourceManager.GetRandom<Skill>();
                        if (candidate == null)
                        {
                            break;
                        }
                        if ((role != null && role.Level == 30 && candidate.Hard < 5f)
                            || (role != null && role.Level >= 20 && candidate.Hard < 3f)
                            || candidate.Hard >= 8f
                            || candidate.Hard >= maxHard)
                        {
                            continue;
                        }
                        chosen = candidate;
                        break;
                    }

                    if (chosen != null)
                    {
                        Item scroll = Item.GetItem(chosen.Name + "残章");
                        if (scroll != null)
                        {
                            __instance.Items.Add(scroll.Generate());
                        }
                    }
                }

                if (Tools.ProbabilityTest(rate / 2.0))
                {
                    InternalSkill chosenInternal = null;
                    for (int tries = 0; tries < 100; tries++)
                    {
                        InternalSkill candidate = ResourceManager.GetRandom<InternalSkill>();
                        if (candidate == null)
                        {
                            break;
                        }
                        if (candidate.Hard < 8f && candidate.Hard < maxHard)
                        {
                            chosenInternal = candidate;
                            break;
                        }
                    }

                    if (chosenInternal != null)
                    {
                        Item scroll = Item.GetItem(chosenInternal.Name + "残章");
                        if (scroll != null)
                        {
                            __instance.Items.Add(scroll.Generate());
                        }
                    }
                }
            }
        }

        // [C3] Expand Squirrel Inn chest capacity via configurable bonus slots
        [HarmonyPostfix]
        [HarmonyPatch(typeof(RuntimeData), nameof(RuntimeData.MaxXiangziItemCount), MethodType.Getter)]
        private static void MaxXiangziItemCountPostfix(ref int __result)
        {
            int bonus = Plugin.OverrideConfig.XiangziBonusSlots.Value;
            if (bonus > 0)
            {
                __result += bonus;
            }
        }
    }
}
