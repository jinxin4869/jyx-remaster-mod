using System;
using System.Collections.Generic;
using HarmonyLib;
using JyGame;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.47 Zhenlongqiju (擂鼓山) Retry-Same-Floor QoL:
    /// Officializes the classic "keep Canzhang, retry current floor" loop without needing to force-close
    /// and restart the game. On victory (story "珍珑棋局_胜利"), players can either advance normally
    /// or re-enter the exact same floor immediately (rolling back ZhenlongqijuLevel by 1 while keeping
    /// any Canzhang scrolls already applied to GlobalData).
    /// </summary>
    [HarmonyPatch]
    internal static class ZhenlongRetryPatches
    {
        private static bool _inRetryPrompt;

        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameEngine), nameof(GameEngine.SwitchGameScene))]
        private static bool InterceptZhenlongWinPrefix(string type, string value)
        {
            if (_inRetryPrompt
                || RuntimeData.Instance == null
                || RuntimeData.Instance.mapUI == null
                || !string.Equals(type, "story", StringComparison.Ordinal)
                || !string.Equals(value, "珍珑棋局_胜利", StringComparison.Ordinal))
            {
                return true;
            }

            MapUI mapUi = RuntimeData.Instance.mapUI;
            int completedFloor = Math.Max(1, GlobalData.ZhenlongqijuLevel);

            List<string> opts = new List<string>
            {
                string.Format("推进至下一层（已完成第 {0} 层）", completedFloor),
                string.Format("[[yellow:重打第 {0} 层（保留已得残章，不推进层级）]]", completedFloor)
            };

            _inRetryPrompt = true;
            mapUi.LoadSelection(
                "珍珑棋局获胜！请选择继续推进或重打本层（免重启游戏）：",
                opts,
                delegate(int idx)
                {
                    _inRetryPrompt = false;
                    if (idx == 1)
                    {
                        // Roll back floor counter by 1 while keeping all Canzhang max-level boosts in GlobalData
                        GlobalData.ZhenlongqijuLevel = Math.Max(0, GlobalData.ZhenlongqijuLevel - 1);
                        RuntimeData.Instance.gameEngine.SwitchGameScene("zhenlongqiju", string.Empty);
                    }
                    else
                    {
                        RuntimeData.Instance.gameEngine.SwitchGameScene("story", "珍珑棋局_胜利");
                    }
                },
                "苏星河");

            return false;
        }
    }
}
