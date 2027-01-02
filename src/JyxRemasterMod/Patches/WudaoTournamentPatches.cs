using System;
using System.Collections.Generic;
using System.Reflection;
using System.Xml;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// Implements the complete Offline Wudao Tournament (武道大会):
    /// - 5 promotion tiers (VIP5 -> VIP1), each structured as a 3-battle NO-MID-SAVE gauntlet (3v3 and 5v5).
    /// - One-time character deployment lock: characters used in an earlier stage cannot be reused in later stages.
    /// - Defeat never causes Game Over; the player returns safely to 武道大会 and restarts that tier from battle 1.
    /// - Once a tier is cleared, the player can freely choose ANY unlocked VIP shop (VIP5..reached VIP).
    /// - Post-Rank-1 repeatable 3v3 &amp; 5v5 free challenges for Yuanbao and Silver farming.
    /// - Adds 2 endgame training items (武学悟道丹 &amp; 大宗师传承录) gated by Round + Crazy-mode / Crazy-clear carryover.
    /// </summary>
    [HarmonyPatch]
    internal static class WudaoTournamentPatches
    {
        private const string CrazyClearedGlobalKey = "jyx_mod_cleared_crazy";
        private const string TournamentUsedRolesSaveKey = "jyx_mod_wudao_used_roles";
        public const string WudaoDanItemName = "武学悟道丹";
        public const string MasterScrollItemName = "大宗师传承录";

        private static readonly FieldInfo RoleSelectBattleField = AccessTools.Field(typeof(RoleSelectMenu), "_battle");
        private static readonly FieldInfo RoleSelectSelectedKeysField = AccessTools.Field(typeof(RoleSelectMenu), "_selectedKeys");

        private static readonly HashSet<string> ActiveGauntletUsedRoles = new HashSet<string>(StringComparer.Ordinal);

        private static HashSet<string> GetCurrentLockedRoles()
        {
            if (Plugin.OverrideConfig.WudaoLockAcrossAllTiers.Value && RuntimeData.Instance != null)
            {
                string raw;
                if (RuntimeData.Instance.KeyValues.TryGetValue(TournamentUsedRolesSaveKey, out raw))
                {
                    return WudaoTournamentLogic.ParseUsedRoleKeys(raw);
                }
                return new HashSet<string>(StringComparer.Ordinal);
            }

            return new HashSet<string>(ActiveGauntletUsedRoles, StringComparer.Ordinal);
        }

        private static void RecordUsedRoles(IEnumerable<string> newlyUsed)
        {
            if (newlyUsed == null)
            {
                return;
            }

            if (Plugin.OverrideConfig.WudaoLockAcrossAllTiers.Value && RuntimeData.Instance != null)
            {
                HashSet<string> all = GetCurrentLockedRoles();
                foreach (string k in newlyUsed)
                {
                    if (!string.IsNullOrEmpty(k))
                    {
                        all.Add(k);
                    }
                }
                RuntimeData.Instance.KeyValues[TournamentUsedRolesSaveKey] = WudaoTournamentLogic.SerializeUsedRoleKeys(all);
                return;
            }

            foreach (string k in newlyUsed)
            {
                if (!string.IsNullOrEmpty(k))
                {
                    ActiveGauntletUsedRoles.Add(k);
                }
            }
        }

        private static void ResetGauntletLocksIfPerGauntlet()
        {
            ActiveGauntletUsedRoles.Clear();
        }

        private static int CountEligibleTeammates(HashSet<string> lockedRoles)
        {
            if (RuntimeData.Instance == null || RuntimeData.Instance.Team == null)
            {
                return 0;
            }

            int count = 0;
            foreach (Role r in RuntimeData.Instance.Team)
            {
                if (r != null && !lockedRoles.Contains(r.Key))
                {
                    count++;
                }
            }
            return count;
        }

        // Enforce one-time character lock on RoleSelectMenu.Show(Battle, ...)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(RoleSelectMenu), nameof(RoleSelectMenu.Show), new[] { typeof(Battle), typeof(List<string>), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.JudgeCallback) })]
        private static void RoleSelectShowWudaoLockPrefix(Battle battle, ref List<string> forbiddenKeys)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value
                || !Plugin.OverrideConfig.WudaoLockCharactersOneUse.Value
                || battle == null
                || !WudaoTournamentLogic.IsWudaoGauntletBattleKey(battle.Key))
            {
                return;
            }

            HashSet<string> locked = GetCurrentLockedRoles();
            if (locked.Count == 0)
            {
                return;
            }

            if (forbiddenKeys == null)
            {
                forbiddenKeys = new List<string>();
            }
            foreach (string key in locked)
            {
                if (!forbiddenKeys.Contains(key))
                {
                    forbiddenKeys.Add(key);
                }
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RoleSelectMenu), nameof(RoleSelectMenu.Show), new[] { typeof(Battle), typeof(List<string>), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.JudgeCallback) })]
        private static void RoleSelectShowWudaoHintPostfix(RoleSelectMenu __instance, Battle battle)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value
                || __instance == null
                || battle == null
                || string.IsNullOrEmpty(battle.Key)
                || !battle.Key.StartsWith("wudao_", StringComparison.Ordinal))
            {
                return;
            }

            int slots = __instance.FriendToBeFillRoles.Count;
            if (Plugin.OverrideConfig.WudaoLockCharactersOneUse.Value
                && WudaoTournamentLogic.IsWudaoGauntletBattleKey(battle.Key))
            {
                int stage = WudaoTournamentLogic.GetGauntletStageNumber(battle.Key);
                int remainingAfter = WudaoTournamentLogic.GetRemainingBattlesAfterStage(stage);
                int eligible = CountEligibleTeammates(GetCurrentLockedRoles());
                int maxNow = WudaoTournamentLogic.GetMaxAllowedSelectionsForStage(slots, eligible, remainingAfter);

                if (__instance.FriendToBeSelectedCount != null)
                {
                    __instance.FriendToBeSelectedCount.text = string.Format(
                        "第{0}/3场・最多{1}人（1~{1}人皆可）\n每人限1次｜剩余可用{2}人",
                        stage,
                        maxNow,
                        eligible);
                }
            }
            else if (__instance.FriendToBeSelectedCount != null)
            {
                __instance.FriendToBeSelectedCount.text = string.Format(
                    "最多出战{0}人（1~{0}人自由选择）",
                    slots);
            }
        }

        // Prevent over-deploying all remaining teammates in Stage 1/2 (soft-lock protection) and record deployed keys
        [HarmonyPrefix]
        [HarmonyPatch(typeof(RoleSelectMenu), nameof(RoleSelectMenu.CofirmButtonClicked))]
        private static bool RoleSelectConfirmWudaoPrefix(RoleSelectMenu __instance)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value
                || !Plugin.OverrideConfig.WudaoLockCharactersOneUse.Value
                || __instance == null)
            {
                return true;
            }

            Battle battle = RoleSelectBattleField != null ? RoleSelectBattleField.GetValue(__instance) as Battle : null;
            if (battle == null || !WudaoTournamentLogic.IsWudaoGauntletBattleKey(battle.Key))
            {
                return true;
            }

            List<string> selectedKeys = RoleSelectSelectedKeysField != null
                ? RoleSelectSelectedKeysField.GetValue(__instance) as List<string>
                : null;
            if (selectedKeys == null || selectedKeys.Count == 0)
            {
                return true;
            }

            int stage = WudaoTournamentLogic.GetGauntletStageNumber(battle.Key);
            int remainingAfter = WudaoTournamentLogic.GetRemainingBattlesAfterStage(stage);
            int eligible = CountEligibleTeammates(GetCurrentLockedRoles());
            int maxNow = WudaoTournamentLogic.GetMaxAllowedSelectionsForStage(
                __instance.FriendToBeFillRoles.Count,
                eligible,
                remainingAfter);

            if (selectedKeys.Count > maxNow && maxNow > 0)
            {
                if (__instance.FriendToBeSelectedCurrentCount != null)
                {
                    __instance.FriendToBeSelectedCurrentCount.text = string.Format(
                        "本场最多选{0}人！（需留{1}人打后续场次）",
                        maxNow,
                        remainingAfter);
                }
                AudioManager.Instance.PlayEffect("音效.装备");
                return false;
            }

            // Record every selected character so they are locked for subsequent stages
            RecordUsedRoles(selectedKeys);
            return true;
        }

        private static bool HasClearedCrazy()
        {
            return GlobalData.GetParam(CrazyClearedGlobalKey) > 0;
        }

        // Track Crazy-mode completion permanently when advancing to nextZhoumu or restarting after ending
        [HarmonyPrefix]
        [HarmonyPatch(typeof(GameEngine), nameof(GameEngine.SwitchGameScene))]
        private static void RecordCrazyClearPrefix(string type)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value || RuntimeData.Instance == null)
            {
                return;
            }

            if ((string.Equals(type, "nextZhoumu", StringComparison.Ordinal)
                 || string.Equals(type, "restart", StringComparison.Ordinal))
                && string.Equals(RuntimeData.Instance.GameMode, "crazy", StringComparison.OrdinalIgnoreCase))
            {
                if (!HasClearedCrazy())
                {
                    GlobalData.SetParam(CrazyClearedGlobalKey, 1);
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo("[Wudao] Recorded permanent Crazy-mode clear achievement for early training item unlocks.");
                    }
                }
            }
        }

        // XML Injection: items, shops, battles, storys, resource
        [HarmonyPostfix]
        [HarmonyPatch(typeof(AssetBundleManager), nameof(AssetBundleManager.GetXml))]
        private static void GetXmlWudaoPostfix(string url, ref string __result)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value || string.IsNullOrEmpty(__result))
            {
                return;
            }

            if (string.Equals(url, "resource", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchResourceXml(__result);
            }
            else if (string.Equals(url, "items", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchItemsXml(__result);
            }
            else if (string.Equals(url, "shops", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchShopsXml(__result);
            }
            else if (string.Equals(url, "battles", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchBattlesXml(__result);
            }
            else if (string.Equals(url, "storys", StringComparison.OrdinalIgnoreCase))
            {
                __result = PatchStorysXml(__result);
            }
        }

        private const string YuanbaoItemName = "元宝";
        private static readonly HashSet<ShopSale> RebalancedSales = new HashSet<ShopSale>();

        private static void ApplyWudaoCanzhangRebalance(Shop shop)
        {
            if (shop == null
                || shop.Sales == null
                || !Plugin.OverrideConfig.EnableWudaoCanzhangRebalance.Value
                || string.IsNullOrEmpty(shop.Name)
                || !shop.Name.StartsWith("武道大会.VIP", StringComparison.Ordinal))
            {
                return;
            }

            int limit = Math.Max(1, Math.Min(10, Plugin.OverrideConfig.WudaoCanzhangPerRoundLimit.Value));
            for (int i = 0; i < shop.Sales.Count; i++)
            {
                ShopSale sale = shop.Sales[i];
                if (sale == null
                    || string.IsNullOrEmpty(sale.name)
                    || !sale.name.EndsWith("残章", StringComparison.Ordinal)
                    || sale.yuanbao <= 0
                    || RebalancedSales.Contains(sale))
                {
                    continue;
                }

                sale.yuanbao = WudaoTournamentLogic.ComputeRebalancedCanzhangPrice(sale.yuanbao, sale.name);
                if (sale.limit == -1 || sale.limit > limit)
                {
                    sale.limit = limit;
                }
                RebalancedSales.Add(sale);
            }
        }

        // Defensive guard: prevent any missing <sale> item from crashing Shop.GetAvaliableSales() to an empty shop
        [HarmonyPrefix]
        [HarmonyPatch(typeof(Shop), nameof(Shop.GetAvaliableSales))]
        private static bool SafeGetAvailableSalesPrefix(Shop __instance, ref Dictionary<ItemInstance, int> __result)
        {
            if (__instance == null || __instance.Sales == null)
            {
                return true;
            }

            ApplyWudaoCanzhangRebalance(__instance);

            Dictionary<ItemInstance, int> dict = new Dictionary<ItemInstance, int>();
            for (int i = 0; i < __instance.Sales.Count; i++)
            {
                ShopSale sale = __instance.Sales[i];
                if (sale == null || string.IsNullOrEmpty(sale.name)) continue;

                if (Item.GetItem(sale.name) == null)
                {
                    if (Plugin.Log != null)
                    {
                        Plugin.Log.LogWarning(string.Format(
                            "[ShopGuard] Skipped undefined sale item '{0}' in shop '{1}' to prevent empty shop crash.",
                            sale.name,
                            __instance.Name));
                    }
                    continue;
                }

                string buyKey = "shopBuyKey_" + __instance.key + sale.name;
                if (sale.limit != -1)
                {
                    int bought = 0;
                    if (RuntimeData.Instance != null
                        && RuntimeData.Instance.KeyValues != null
                        && RuntimeData.Instance.KeyValues.ContainsKey(buyKey))
                    {
                        int.TryParse(RuntimeData.Instance.KeyValues[buyKey], out bought);
                    }
                    if (bought < sale.limit)
                    {
                        ItemInstance inst = new ItemInstance { Name = sale.name };
                        if (!dict.ContainsKey(inst))
                        {
                            dict.Add(inst, sale.limit - bought);
                        }
                    }
                }
                else
                {
                    ItemInstance inst = new ItemInstance { Name = sale.name };
                    if (!dict.ContainsKey(inst))
                    {
                        dict.Add(inst, -1);
                    }
                }
            }

            __result = dict;
            return false;
        }

        // Convert purchased "元宝" directly into GlobalData.Yuanbao currency instead of putting a dummy item in inventory
        [HarmonyPrefix]
        [HarmonyPatch(typeof(RuntimeData), nameof(RuntimeData.addItem), new[] { typeof(ItemInstance), typeof(int) })]
        private static bool AddItemYuanbaoCurrencyPrefix(RuntimeData __instance, ItemInstance item, int number)
        {
            if (__instance == null
                || item == null
                || !string.Equals(item.Name, YuanbaoItemName, StringComparison.Ordinal)
                || number <= 0)
            {
                return true;
            }

            __instance.Yuanbao += number;
            if (Plugin.OverrideConfig.VerboseLogging.Value && Plugin.Log != null)
            {
                Plugin.Log.LogInfo(string.Format("[Wudao] Converted +{0} 元宝 into currency balance (total={1}).", number, __instance.Yuanbao));
            }
            return false;
        }

        // Dynamic VIP shop gating for 武学悟道丹 & 大宗师传承录 based on Round + Crazy-mode / Crazy-clear carryover
        [HarmonyPostfix]
        [HarmonyPatch(typeof(Shop), nameof(Shop.GetAvaliableSales))]
        private static void FilterTrainingItemsInShopPostfix(Shop __instance, ref Dictionary<ItemInstance, int> __result)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value || __instance == null || __result == null)
            {
                return;
            }

            if (string.IsNullOrEmpty(__instance.Name) || !__instance.Name.StartsWith("武道大会.VIP", StringComparison.Ordinal))
            {
                return;
            }

            int round = RuntimeData.Instance != null ? RuntimeData.Instance.Round : 1;
            string mode = RuntimeData.Instance != null ? RuntimeData.Instance.GameMode : "normal";
            bool clearedCrazy = HasClearedCrazy();

            bool allowDan = WudaoTournamentLogic.IsWudaoDanUnlocked(
                round,
                mode,
                clearedCrazy,
                Plugin.OverrideConfig.WudaoDanCrazyRound.Value,
                Plugin.OverrideConfig.WudaoDanNormalRound.Value);

            bool allowScroll = WudaoTournamentLogic.IsMasterScrollUnlocked(
                round,
                mode,
                clearedCrazy,
                Plugin.OverrideConfig.MasterScrollCrazyRound.Value,
                Plugin.OverrideConfig.MasterScrollNormalRound.Value);

            List<ItemInstance> toRemove = null;
            foreach (KeyValuePair<ItemInstance, int> kv in __result)
            {
                if (kv.Key == null)
                {
                    continue;
                }
                if ((kv.Key.Name == WudaoDanItemName && !allowDan)
                    || (kv.Key.Name == MasterScrollItemName && !allowScroll))
                {
                    if (toRemove == null)
                    {
                        toRemove = new List<ItemInstance>();
                    }
                    toRemove.Add(kv.Key);
                }
            }

            if (toRemove != null)
            {
                for (int i = 0; i < toRemove.Count; i++)
                {
                    __result.Remove(toRemove[i]);
                }
            }
        }

        // Handle using 武学悟道丹 & 大宗师传承录 from Inventory on a chosen Role
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), nameof(MapUI.OnUseItem))]
        private static bool OnUseTrainingItemPrefix(MapUI __instance, ItemInstance item, Role role, ItemDetailMode itemMode)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value
                || __instance == null
                || item == null
                || role == null
                || itemMode != ItemDetailMode.Usable)
            {
                return true;
            }

            if (item.Name == WudaoDanItemName)
            {
                RuntimeData.Instance.addItem(item, -1);
                AudioManager.Instance.PlayEffect("音效.升级");

                int prevLv = role.Level;
                role.AddExp(15000);

                int skillsBoosted = 0;
                foreach (SkillInstance sk in role.Skills)
                {
                    if (sk != null && sk.Level < sk.MaxLevel)
                    {
                        sk.TryAddExp(5000);
                        skillsBoosted++;
                    }
                }
                foreach (InternalSkillInstance isk in role.InternalSkills)
                {
                    if (isk != null && isk.Level < isk.MaxLevel)
                    {
                        isk.TryAddExp(5000);
                        skillsBoosted++;
                    }
                }

                string msg = string.Format(
                    "{0}服下【{1}】！角色获得15000点经验（Lv.{2}→Lv.{3}），{4}门已学武学各获5000点修为！",
                    role.Name,
                    WudaoDanItemName,
                    prevLv,
                    role.Level,
                    skillsBoosted);
                __instance.ShowDialog(role.Key, msg, delegate
                {
                    __instance.RolePanel.GetComponent<RolePanelUI>().Show(role);
                });
                return false;
            }

            if (item.Name == MasterScrollItemName)
            {
                RuntimeData.Instance.addItem(item, -1);
                AudioManager.Instance.PlayEffect("音效.升级");

                int maxedSkills = 0;
                int maxedInternals = 0;
                foreach (SkillInstance sk in role.Skills)
                {
                    if (sk == null) continue;
                    int cap = Math.Min(LevelBreakthroughPatches.GetCurrentCap(), GlobalData.GetSkillMaxLevel(sk.Name));
                    if (sk.level < cap)
                    {
                        sk.level = cap;
                        sk.Exp = 0;
                        sk.RefreshUniquSkills();
                        maxedSkills++;
                    }
                }
                foreach (InternalSkillInstance isk in role.InternalSkills)
                {
                    if (isk == null) continue;
                    int cap = Math.Min(LevelBreakthroughPatches.GetCurrentCap(), GlobalData.GetSkillMaxLevel(isk.Name));
                    if (isk.level < cap)
                    {
                        isk.level = cap;
                        isk.Exp = 0;
                        isk.RefreshUniquSkills();
                        maxedInternals++;
                    }
                }

                string msg = string.Format(
                    "{0}研读【{1}】，融会贯通！{2}门外功、{3}门内功已全部直达当前周目等级上限！",
                    role.Name,
                    MasterScrollItemName,
                    maxedSkills,
                    maxedInternals);
                __instance.ShowDialog(role.Key, msg, delegate
                {
                    __instance.RolePanel.GetComponent<RolePanelUI>().Show(role);
                });
                return false;
            }

            return true;
        }

        // Custom story action interceptor: WUDAO_HUB (dynamic challenge & VIP shop menus) and WUDAO_PROMOTE (Rank update)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(MapUI), "ExecuteAction")]
        private static bool ExecuteWudaoActionPrefix(MapUI __instance, StoryAction action, CommonSettings.VoidCallBack callback)
        {
            if (!Plugin.OverrideConfig.EnableOfflineWudaoTournament.Value || __instance == null || action == null)
            {
                return true;
            }

            if (string.Equals(action.type, "WUDAO_PROMOTE", StringComparison.Ordinal))
            {
                int targetRank;
                if (int.TryParse(action.value, out targetRank))
                {
                    RuntimeData.Instance.Rank = WudaoTournamentLogic.ComputeImprovedRank(RuntimeData.Instance.Rank, targetRank);
                }
                ResetGauntletLocksIfPerGauntlet();
                __instance.ExecuteNextStoryAction(callback);
                return false;
            }

            if (string.Equals(action.type, "WUDAO_RESET_GAUNTLET", StringComparison.Ordinal))
            {
                ResetGauntletLocksIfPerGauntlet();
                __instance.ExecuteNextStoryAction(callback);
                return false;
            }

            // Guard mid-gauntlet BATTLE if somehow 0 unused teammates remain (zero soft-lock guarantee)
            if (string.Equals(action.type, "BATTLE", StringComparison.Ordinal)
                && Plugin.OverrideConfig.WudaoLockCharactersOneUse.Value
                && WudaoTournamentLogic.IsWudaoGauntletBattleKey(action.value))
            {
                int eligible = CountEligibleTeammates(GetCurrentLockedRoles());
                if (eligible <= 0)
                {
                    ResetGauntletLocksIfPerGauntlet();
                    __instance.ShowDialog(
                        "汉家松鼠",
                        "队伍中已无未出战的可用角色，无法继续下一场连战！请招募更多同伴或重新分配阵容后再来挑战。",
                        delegate { __instance.LoadMap("武道大会"); });
                    return false;
                }
            }

            if (string.Equals(action.type, "WUDAO_HUB", StringComparison.Ordinal))
            {
                if (string.Equals(action.value, "challenge", StringComparison.Ordinal))
                {
                    ShowChallengeHub(__instance);
                    return false;
                }
                if (string.Equals(action.value, "shop", StringComparison.Ordinal))
                {
                    ShowUnlockedVipShopSelector(__instance);
                    return false;
                }
            }

            return true;
        }

        private static void ShowChallengeHub(MapUI mapUi)
        {
            int rank = RuntimeData.Instance != null ? RuntimeData.Instance.Rank : -1;
            WudaoTierSpec nextTier = WudaoTournamentLogic.GetNextPromotionTier(rank);

            string rankText = (rank > 0 && rank <= 500)
                ? string.Format("第{0}名", rank)
                : "未入榜";

            string lockDesc = Plugin.OverrideConfig.WudaoLockCharactersOneUse.Value
                ? (Plugin.OverrideConfig.WudaoLockAcrossAllTiers.Value
                    ? "全段位每名角色仅限出战1次"
                    : "三连战中每名角色仅限出战1次")
                : "角色可重复出战";
            string header = string.Format("当前江湖排名：{0}。突破战为三连战且无中途存档（{1}）。", rankText, lockDesc);

            List<string> labels = new List<string>();
            List<string> targetStories = new List<string>();

            if (nextTier != null)
            {
                labels.Add(string.Format(
                    "[[yellow:★【VIP{0}突破三连战】{1}（{2}・无中途存档）]]",
                    nextTier.VipLevel,
                    nextTier.Title,
                    nextTier.FormatSummary));
                targetStories.Add(string.Format("wudao_t{0}_b1", nextTier.TierNumber));
            }
            else
            {
                labels.Add("[[yellow:★【无限切磋・3v3】宗师擂台（胜得元宝+2、银5000）]]");
                targetStories.Add("wudao_free_3v3_story");

                labels.Add("[[red:★【无限大乱斗・5v5】群侠总决战（胜得元宝+4、银10000）]]");
                targetStories.Add("wudao_free_5v5_story");

                if (Plugin.OverrideConfig.EnableHiddenBossEvents.Value)
                {
                    bool claimedMojia = HiddenBossSkillPatches.HasClaimedGroupThisRound(BossSkillGroup.Mojia);
                    labels.Add(claimedMojia
                        ? "【已领赏・隐藏强敌】魔君残影（5v3・墨家试炼切磋）"
                        : "[[red:★【隐藏强敌・墨家试炼】魔君残影（5v3・本周目限领墨家绝学×1）]]");
                    targetStories.Add(HiddenBossSkillPatches.MojunBattleStory);
                }
            }

            if (Plugin.OverrideConfig.EnableSaberExpansion.Value
                && SaberExpansionCatalog.CanChallengeDaohuangTrial(rank))
            {
                bool claimedDaohuang = SaberExpansionPatches.HasClaimedDaohuangThisRound();
                labels.Add(claimedDaohuang
                    ? "【已领赏・刀皇试炼】霹雳霸刀切磋（3v3・胜得元宝+2）"
                    : "[[yellow:★【刀皇试炼・3v3】胡一刀刀道挑战（得霹雳霸刀・青龙偃月刀・刀皇玉佩）]]");
                targetStories.Add(SaberExpansionCatalog.DaohuangTrialStory);
            }

            // Allow re-challenging any already-cleared tier for fun/practice
            for (int i = 0; i < WudaoTournamentLogic.Tiers.Length; i++)
            {
                WudaoTierSpec spec = WudaoTournamentLogic.Tiers[i];
                if (rank > 0 && rank <= spec.TargetRank)
                {
                    labels.Add(string.Format("重温【VIP{0}・{1}】三连战（{2}）", spec.VipLevel, spec.Title, spec.FormatSummary));
                    targetStories.Add(string.Format("wudao_t{0}_b1", spec.TierNumber));
                }
            }

            labels.Add("暂不挑战（返回武道大会）");
            targetStories.Add(null);

            mapUi.LoadSelection(header, labels, delegate(int idx)
            {
                if (idx >= 0 && idx < targetStories.Count && !string.IsNullOrEmpty(targetStories[idx]))
                {
                    string target = targetStories[idx];
                    if (Plugin.OverrideConfig.WudaoLockCharactersOneUse.Value
                        && target.StartsWith("wudao_t", StringComparison.Ordinal))
                    {
                        ResetGauntletLocksIfPerGauntlet();
                        int eligible = CountEligibleTeammates(GetCurrentLockedRoles());
                        if (eligible < 3)
                        {
                            mapUi.ShowDialog(
                                "汉家松鼠",
                                string.Format(
                                    "本段突破三连战每名角色仅可出战一次，至少需要3名可用同伴方可开赛！（当前可用同伴：{0}人，推荐准备9~11名同伴）",
                                    eligible),
                                delegate { mapUi.LoadMap("武道大会"); });
                            return;
                        }
                    }

                    mapUi.LoadStory(target);
                }
                else
                {
                    mapUi.LoadMap("武道大会");
                }
            }, "汉家松鼠");
        }

        private static void ShowUnlockedVipShopSelector(MapUI mapUi)
        {
            int rank = RuntimeData.Instance != null ? RuntimeData.Instance.Rank : -1;
            int[] unlockedVips = WudaoTournamentLogic.GetUnlockedVipLevels(rank);

            if (unlockedVips.Length == 0)
            {
                mapUi.ShowDialog(
                    "汉家松鼠",
                    "抱歉，请先通过【VIP5突破三连战・江湖五百强】取得江湖排名后，再来兑换武道大会奖品！",
                    delegate { mapUi.LoadMap("武道大会"); });
                return;
            }

            int round = RuntimeData.Instance.Round;
            string mode = RuntimeData.Instance.GameMode;
            bool clearedCrazy = HasClearedCrazy();
            bool danOpen = WudaoTournamentLogic.IsWudaoDanUnlocked(
                round, mode, clearedCrazy,
                Plugin.OverrideConfig.WudaoDanCrazyRound.Value,
                Plugin.OverrideConfig.WudaoDanNormalRound.Value);
            bool scrollOpen = WudaoTournamentLogic.IsMasterScrollUnlocked(
                round, mode, clearedCrazy,
                Plugin.OverrideConfig.MasterScrollCrazyRound.Value,
                Plugin.OverrideConfig.MasterScrollNormalRound.Value);

            string statusHint = string.Format(
                "已解锁VIP商店（悟道丹:{0} / 传承录:{1}）请选择：",
                danOpen ? "可购" : "未到周目",
                scrollOpen ? "可购" : "未到周目");

            List<string> labels = new List<string>();
            List<string> shopKeys = new List<string>();

            for (int i = 0; i < unlockedVips.Length; i++)
            {
                int vip = unlockedVips[i];
                string desc = GetVipShopTagline(vip);
                labels.Add(string.Format("武道大会 VIP{0} 商店（{1}）", vip, desc));
                shopKeys.Add("武道大会.VIP" + vip);
            }

            labels.Add("离开商店");
            shopKeys.Add(null);

            mapUi.LoadSelection(statusHint, labels, delegate(int idx)
            {
                if (idx >= 0 && idx < shopKeys.Count && !string.IsNullOrEmpty(shopKeys[idx]))
                {
                    RuntimeData.Instance.gameEngine.SwitchGameScene("shop", shopKeys[idx]);
                }
                else
                {
                    mapUi.LoadMap("武道大会");
                }
            }, "汉家松鼠");
        }

        private static string GetVipShopTagline(int vip)
        {
            switch (vip)
            {
                case 1: return "顶级残章・神话装备・大宗师传承录";
                case 2: return "洗练书・高阶残章・药王神篇・神行百变";
                case 3: return "名门残章・黯然销魂掌谱・武学悟道丹";
                case 4: return "元宝兑换・高级丹药・幽梦衣・回力跑鞋";
                default: return "元宝兑换・仙丹蟠桃・基础残章";
            }
        }

        private static string PatchResourceXml(string xml)
        {
            try
            {
                XmlDocument doc = new XmlDocument();
                doc.LoadXml(xml);
                XmlElement root = doc.DocumentElement;
                if (root == null) return xml;

                if (root.SelectSingleNode("resource[@key='nick.武道大会天下第一']") == null)
                {
                    XmlElement el = doc.CreateElement("resource");
                    el.SetAttribute("key", "nick.武道大会天下第一");
                    el.SetAttribute("value", "力压群雄连破五段突破三连战，登顶武道大会天下第一");
                    el.SetAttribute("icon", string.Empty);
                    root.AppendChild(el);
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Wudao] Failed to patch resource.xml: " + ex);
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
                if (root.SelectSingleNode("item[@name='" + YuanbaoItemName + "']") == null)
                {
                    XmlElement yb = doc.CreateElement("item");
                    yb.SetAttribute("name", YuanbaoItemName);
                    yb.SetAttribute("desc", "武道元宝，购入后自动计入元宝余额，可在武道大会VIP商店兑换各类残章、秘籍与神兵。");
                    yb.SetAttribute("pic", "物品.元宝");
                    yb.SetAttribute("type", "8");
                    yb.SetAttribute("level", "7");
                    yb.SetAttribute("price", "20000");
                    yb.SetAttribute("drop", "0");
                    root.AppendChild(yb);
                    added++;
                }

                if (root.SelectSingleNode("item[@name='" + WudaoDanItemName + "']") == null)
                {
                    XmlElement dan = doc.CreateElement("item");
                    dan.SetAttribute("name", WudaoDanItemName);
                    dan.SetAttribute("desc", "武道大会秘宝。使用后指定角色获得15000点角色经验，且所有已学外功与内功各获得5000点武学经验。（炼狱或曾通关炼狱：第2周目解禁；进阶：第3周目解禁）");
                    dan.SetAttribute("pic", "物品.生生造化丹");
                    dan.SetAttribute("type", "8");
                    dan.SetAttribute("level", "7");
                    dan.SetAttribute("price", "12000");
                    dan.SetAttribute("drop", "0");
                    root.AppendChild(dan);
                    added++;
                }

                if (root.SelectSingleNode("item[@name='" + MasterScrollItemName + "']") == null)
                {
                    XmlElement scroll = doc.CreateElement("item");
                    scroll.SetAttribute("name", MasterScrollItemName);
                    scroll.SetAttribute("desc", "绝世武学传承。使用后将指定角色已学会的所有外功与内功直接提升至当前周目等级上限。（炼狱或曾通关炼狱：第4周目解禁；进阶：第6周目解禁）");
                    scroll.SetAttribute("pic", "物品.易筋经");
                    scroll.SetAttribute("type", "8");
                    scroll.SetAttribute("level", "9");
                    scroll.SetAttribute("price", "36000");
                    scroll.SetAttribute("drop", "0");
                    root.AppendChild(scroll);
                    added++;
                }

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[Wudao] Injected training items into items.xml: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Wudao] Failed to patch items.xml: " + ex);
            }
            return xml;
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
                string[] danShops = { "武道大会.VIP3", "武道大会.VIP2", "武道大会.VIP1" };
                for (int i = 0; i < danShops.Length; i++)
                {
                    XmlElement shop = root.SelectSingleNode("shop[@name='" + danShops[i] + "']") as XmlElement;
                    if (shop != null && shop.SelectSingleNode("sale[@name='" + WudaoDanItemName + "']") == null)
                    {
                        XmlElement sale = doc.CreateElement("sale");
                        sale.SetAttribute("name", WudaoDanItemName);
                        sale.SetAttribute("price", "-1");
                        sale.SetAttribute("yuanbao", "1");
                        sale.SetAttribute("limit", "-1");
                        shop.PrependChild(sale);
                        added++;
                    }
                }

                XmlElement vip1 = root.SelectSingleNode("shop[@name='武道大会.VIP1']") as XmlElement;
                if (vip1 != null && vip1.SelectSingleNode("sale[@name='" + MasterScrollItemName + "']") == null)
                {
                    XmlElement sale = doc.CreateElement("sale");
                    sale.SetAttribute("name", MasterScrollItemName);
                    sale.SetAttribute("price", "-1");
                    sale.SetAttribute("yuanbao", "3");
                    sale.SetAttribute("limit", "-1");
                    vip1.PrependChild(sale);
                    added++;
                }

                if (added > 0)
                {
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Wudao] Failed to patch shops.xml: " + ex);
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

                // Tier 1 (VIP5 / Rank 500): 3v3 x 3
                added += EnsureWudaoBattle(doc, root, "wudao_t1_1", "zhulin", "音乐.刀间鼓", 3, new[] { "田伯光", "蓝凤凰", "曲非烟" });
                added += EnsureWudaoBattle(doc, root, "wudao_t1_2", "city", "音乐.刀间鼓", 3, new[] { "林平之", "温青青", "梅超风" });
                added += EnsureWudaoBattle(doc, root, "wudao_t1_3", "simiao", "音乐.紧张感", 3, new[] { "余沧海", "木高峰", "灭绝师太" });

                // Tier 2 (VIP4 / Rank 100): 3v3 x 3
                added += EnsureWudaoBattle(doc, root, "wudao_t2_1", "menpai2", "音乐.刀间鼓", 3, new[] { "岳不群", "莫大", "慕容复" });
                added += EnsureWudaoBattle(doc, root, "wudao_t2_2", "city2", "音乐.紧张感", 3, new[] { "成昆", "鹿杖客", "鹤笔翁" });
                added += EnsureWudaoBattle(doc, root, "wudao_t2_3", "menpai3", "音乐.紧张感", 3, new[] { "左冷禅", "丁春秋", "韦一笑" });

                // Tier 3 (VIP3 / Rank 50): 3v3 x 2 + 5v5 x 1
                added += EnsureWudaoBattle(doc, root, "wudao_t3_1", "shamo", "音乐.紧张感", 3, new[] { "鸠摩智", "段延庆", "裘千仞" });
                added += EnsureWudaoBattle(doc, root, "wudao_t3_2", "shanding", "音乐.紧张感", 3, new[] { "金轮法王", "周伯通", "殷天正" });
                added += EnsureWudaoBattle(doc, root, "wudao_t3_3", "city2", "音乐.武林至尊", 5, new[] { "杨逍", "范遥", "谢逊", "殷天正", "韦一笑" });

                // Tier 4 (VIP2 / Rank 10): 3v3 x 2 + 5v5 x 1
                added += EnsureWudaoBattle(doc, root, "wudao_t4_1", "shanding", "音乐.紧张感", 3, new[] { "黄药师", "欧阳锋", "一灯大师" });
                added += EnsureWudaoBattle(doc, root, "wudao_t4_2", "zhulin", "音乐.紧张感", 3, new[] { "杨过", "小龙女", "乔峰" });
                added += EnsureWudaoBattle(doc, root, "wudao_t4_3", "shanding2", "音乐.武林至尊", 5, new[] { "王重阳", "黄药师", "欧阳锋", "一灯大师", "洪七公" });

                // Tier 5 (VIP1 / Rank 1): 3v3 x 2 + 5v5 x 1
                added += EnsureWudaoBattle(doc, root, "wudao_t5_1", "simiao", "音乐.武林至尊", 3, new[] { "张三丰", "风清扬", "无名老僧" });
                added += EnsureWudaoBattle(doc, root, "wudao_t5_2", "menpai3", "音乐.武林至尊", 3, new[] { "东方不败", "任我行", "洪教主" });
                added += EnsureWudaoBattle(doc, root, "wudao_t5_3", "shanding2", "音乐.武林至尊", 5, new[] { "独孤求败", "无名老僧", "东方不败", "萧峰", "张三丰" });

                // Post-Rank-1 Infinite Free Battles (3v3 & 5v5)
                added += EnsureWudaoBattle(doc, root, "wudao_free_3v3", "simiao", "音乐.武林至尊", 3, new[] { "风清扬", "萧峰", "林朝英" });
                added += EnsureWudaoBattle(doc, root, "wudao_free_5v5", "shanding2", "音乐.武林至尊", 5, new[] { "独孤求败", "无名老僧", "东方不败", "王重阳", "虚竹" });

                if (added > 0)
                {
                    if (Plugin.OverrideConfig.VerboseLogging.Value)
                    {
                        Plugin.Log.LogInfo(string.Format("[Wudao] Injected offline tournament battles into battles.xml: {0}", added));
                    }
                    return doc.OuterXml;
                }
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Wudao] Failed to patch battles.xml: " + ex);
            }
            return xml;
        }

        private static int EnsureWudaoBattle(
            XmlDocument doc,
            XmlElement root,
            string battleKey,
            string mapKey,
            string music,
            int teamSize,
            string[] enemyKeys)
        {
            if (root.SelectSingleNode("battle[@key='" + battleKey + "']") != null)
            {
                return 0;
            }

            XmlElement battle = doc.CreateElement("battle");
            battle.SetAttribute("key", battleKey);
            battle.SetAttribute("mapkey", mapKey);
            battle.SetAttribute("music", music);
            battle.SetAttribute("must", string.Empty);

            XmlElement rolesNode = doc.CreateElement("roles");

            // Player slots (3v3 or 5v5)
            int[,] allyCoords3 = { { 2, 1 }, { 2, 2 }, { 2, 3 } };
            int[,] allyCoords5 = { { 2, 0 }, { 2, 1 }, { 2, 2 }, { 2, 3 }, { 1, 2 } };
            int[,] allyCoords = teamSize >= 5 ? allyCoords5 : allyCoords3;

            for (int i = 0; i < teamSize; i++)
            {
                XmlElement slot = doc.CreateElement("role");
                slot.SetAttribute("team", "1");
                slot.SetAttribute("key", string.Empty);
                slot.SetAttribute("index", i.ToString());
                slot.SetAttribute("x", allyCoords[i, 0].ToString());
                slot.SetAttribute("y", allyCoords[i, 1].ToString());
                slot.SetAttribute("face", "1");
                rolesNode.AppendChild(slot);
            }

            // Enemy slots
            int[,] enemyCoords3 = { { 8, 1 }, { 8, 2 }, { 8, 3 } };
            int[,] enemyCoords5 = { { 8, 0 }, { 8, 1 }, { 8, 2 }, { 8, 3 }, { 9, 2 } };
            int[,] enemyCoords = enemyKeys.Length >= 5 ? enemyCoords5 : enemyCoords3;

            for (int i = 0; i < enemyKeys.Length; i++)
            {
                XmlElement slot = doc.CreateElement("role");
                slot.SetAttribute("team", "2");
                slot.SetAttribute("key", enemyKeys[i]);
                slot.SetAttribute("index", string.Empty);
                slot.SetAttribute("x", enemyCoords[i, 0].ToString());
                slot.SetAttribute("y", enemyCoords[i, 1].ToString());
                slot.SetAttribute("face", "0");
                rolesNode.AppendChild(slot);
            }

            battle.AppendChild(rolesNode);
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

                // 1. Rewrite first-visit intro stories (original_武道大会松鼠介绍 & original_武道大会_挑战) to match Offline Gauntlet rules
                XmlElement intro = root.SelectSingleNode("story[@name='original_武道大会松鼠介绍']") as XmlElement;
                if (intro != null)
                {
                    intro.RemoveAll();
                    intro.SetAttribute("name", "original_武道大会松鼠介绍");
                    AppendStoryAction(doc, intro, "DIALOG", "主角#这又是神马东东，比武打擂的地方吗？");
                    AppendStoryAction(doc, intro, "DIALOG", "汉家松鼠#嘿嘿，这里正是检验队伍综合实力的【离线武道大会】！");
                    AppendStoryAction(doc, intro, "DIALOG", "主角#离线武道大会？这里是怎么个打法，赢了有什么奖励？");
                    AppendStoryAction(doc, intro, "DIALOG", "汉家松鼠#大会共分VIP5至VIP1五个段位，每段都是【三连战突破赛】，途中不可存档！第三段起压轴战更有5v5门派总力战！");
                    AppendStoryAction(doc, intro, "DIALOG", "汉家松鼠#而且突破三连战里，【每名同伴只能出战一次】，同一角色无法包打全部场次！不过每场只需至少1人（最多3人或5人），可以用1~2名精锐以少胜多、把主力留到决战！");
                    AppendStoryAction(doc, intro, "DIALOG", "主角#听起来很有挑战性啊！战斗里能自己操作吗？输了会直接结束游戏吗？");
                    AppendStoryAction(doc, intro, "DIALOG", "汉家松鼠#放心！每场都能自由切换手动或自动战斗，就算中途惜败也不会结束游戏，整顿后重新挑战该段即可。");
                    AppendStoryAction(doc, intro, "DIALOG", "汉家松鼠#只要突破段位，就能晋升江湖排名并解锁对应VIP商店，所有已解锁的VIP商店都可以随时自由进入兑换珍宝！");

                    if (!Plugin.OverrideConfig.AllowWudaoInNormalMode.Value)
                    {
                        XmlElement normRes = doc.CreateElement("result");
                        normRes.SetAttribute("type", "story");
                        normRes.SetAttribute("value", "original_武道大会_简单模式");
                        normRes.SetAttribute("ret", "0");
                        XmlElement cond = doc.CreateElement("condition");
                        cond.SetAttribute("type", "game_mode");
                        cond.SetAttribute("value", "normal");
                        normRes.AppendChild(cond);
                        intro.AppendChild(normRes);
                    }
                    AppendStoryResult(doc, intro, "story", "original_武道大会_挑战", "0");
                }

                XmlElement introReady = root.SelectSingleNode("story[@name='original_武道大会_挑战']") as XmlElement;
                if (introReady != null)
                {
                    introReady.RemoveAll();
                    introReady.SetAttribute("name", "original_武道大会_挑战");
                    AppendStoryAction(doc, introReady, "DIALOG", "汉家松鼠#准备好至少3名同伴（推荐9~11名满编阵容）后，再来找我选择【挑战武道大会】即可开始突破三连战！");
                }

                // 2. Replace stubbed original_武道大会_战 with dynamic Offline Wudao Challenge Hub
                ReplaceStoryWithSingleAction(doc, root, "original_武道大会_战", "WUDAO_HUB", "challenge");

                // 3. Replace original_武道大会_买 with dynamic All-Unlocked VIP Shop Selector
                ReplaceStoryWithSingleAction(doc, root, "original_武道大会_买", "WUDAO_HUB", "shop");

                // 4. Update original_武道大会_问 to accurately explain Offline 3-battle gauntlets & one-use character lock
                XmlElement askStory = root.SelectSingleNode("story[@name='original_武道大会_问']") as XmlElement;
                if (askStory != null)
                {
                    askStory.RemoveAll();
                    askStory.SetAttribute("name", "original_武道大会_问");
                    AppendStoryAction(doc, askStory, "DIALOG", "汉家松鼠#离线武道大会共分五个段位（VIP5至VIP1），每段均为【三连战突破赛】，途中不可存档！");
                    AppendStoryAction(doc, askStory, "DIALOG", "汉家松鼠#突破三连战中，【每名角色仅可出战一次】，同一角色无法包打全部场次！每场出战人数不强制满编（3v3为1~3人、5v5为1~5人），可自由以少胜多分配战力。");
                    AppendStoryAction(doc, askStory, "DIALOG", "汉家松鼠#每场战斗均可自由切换手动或自动战斗；第三段起每段决战更有5v5门派总力战！若中途落败不会结束游戏，整顿后重新挑战该段即可。");
                    AppendStoryAction(doc, askStory, "DIALOG", "汉家松鼠#突破成功后即可晋升江湖排名并解锁对应VIP商店，且已解锁的全部VIP商店皆可随时自由切换选购！");
                    AppendStoryAction(doc, askStory, "DIALOG", "汉家松鼠#此外，VIP商店中藏有【武学悟道丹】与【大宗师传承录】，炼狱难度（或曾通关过炼狱的侠客）可更早周目提前解禁！");
                }

                // 5. Add safe defeat story (no Game Over!)
                EnsureDefeatStory(doc, root);

                // 6. Add all 5 no-mid-save 3-battle gauntlet story chains + clear reward stories
                for (int i = 0; i < WudaoTournamentLogic.Tiers.Length; i++)
                {
                    EnsureTierGauntletStories(doc, root, WudaoTournamentLogic.Tiers[i]);
                }

                // 7. Add post-Rank-1 repeatable 3v3 & 5v5 free challenge stories
                EnsureFreeChallengeStory(doc, root, "wudao_free_3v3_story", "wudao_free_3v3", "宗师擂台（3v3）", 5000, 2);
                EnsureFreeChallengeStory(doc, root, "wudao_free_5v5_story", "wudao_free_5v5", "群侠总决战（5v5）", 10000, 4);

                return doc.OuterXml;
            }
            catch (Exception ex)
            {
                Plugin.Log.LogError("[Wudao] Failed to patch storys.xml: " + ex);
            }
            return xml;
        }

        private static void ReplaceStoryWithSingleAction(XmlDocument doc, XmlElement root, string storyName, string actionType, string actionValue)
        {
            XmlElement story = root.SelectSingleNode("story[@name='" + storyName + "']") as XmlElement;
            if (story == null)
            {
                story = doc.CreateElement("story");
                root.AppendChild(story);
            }
            else
            {
                story.RemoveAll();
            }

            story.SetAttribute("name", storyName);
            AppendStoryAction(doc, story, actionType, actionValue);
        }

        private static void EnsureDefeatStory(XmlDocument doc, XmlElement root)
        {
            if (root.SelectSingleNode("story[@name='wudao_gauntlet_lose']") != null) return;
            XmlElement st = doc.CreateElement("story");
            st.SetAttribute("name", "wudao_gauntlet_lose");
            AppendStoryAction(doc, st, "WUDAO_RESET_GAUNTLET", "1");
            AppendStoryAction(doc, st, "DIALOG", "汉家松鼠#惜败一场，本段突破三连战就此中止！不要气馁，休整武备后再从第一场重新挑战吧。");
            AppendStoryResult(doc, st, "map", "武道大会", "0");
            root.AppendChild(st);
        }

        private static void EnsureTierGauntletStories(XmlDocument doc, XmlElement root, WudaoTierSpec spec)
        {
            int t = spec.TierNumber;
            string b1Story = string.Format("wudao_t{0}_b1", t);
            string b2Story = string.Format("wudao_t{0}_b2", t);
            string b3Story = string.Format("wudao_t{0}_b3", t);
            string clearStory = string.Format("wudao_t{0}_clear", t);

            if (root.SelectSingleNode("story[@name='" + b1Story + "']") == null)
            {
                XmlElement s1 = doc.CreateElement("story");
                s1.SetAttribute("name", b1Story);
                AppendStoryAction(doc, s1, "DIALOG", string.Format("汉家松鼠#【VIP{0}突破战・{1}】第一场开战！（三连战途中不可存档，请全力以赴！）", spec.VipLevel, spec.Title));
                AppendStoryAction(doc, s1, "BATTLE", string.Format("wudao_t{0}_1", t));
                AppendStoryResult(doc, s1, "story", b2Story, "win");
                AppendStoryResult(doc, s1, "story", "wudao_gauntlet_lose", "lose");
                root.AppendChild(s1);
            }

            if (root.SelectSingleNode("story[@name='" + b2Story + "']") == null)
            {
                XmlElement s2 = doc.CreateElement("story");
                s2.SetAttribute("name", b2Story);
                AppendStoryAction(doc, s2, "DIALOG", string.Format("汉家松鼠#首战告捷！紧接着迎来【{0}】第二场连战！", spec.Title));
                AppendStoryAction(doc, s2, "BATTLE", string.Format("wudao_t{0}_2", t));
                AppendStoryResult(doc, s2, "story", b3Story, "win");
                AppendStoryResult(doc, s2, "story", "wudao_gauntlet_lose", "lose");
                root.AppendChild(s2);
            }

            if (root.SelectSingleNode("story[@name='" + b3Story + "']") == null)
            {
                string finalNote = t >= 3 ? "5v5最终决战" : "第三场突破决战";
                XmlElement s3 = doc.CreateElement("story");
                s3.SetAttribute("name", b3Story);
                AppendStoryAction(doc, s3, "DIALOG", string.Format("汉家松鼠#二连胜！只要赢下这场【{0}・{1}】，即可成功晋升VIP{2}！", spec.Title, finalNote, spec.VipLevel));
                AppendStoryAction(doc, s3, "BATTLE", string.Format("wudao_t{0}_3", t));
                AppendStoryResult(doc, s3, "story", clearStory, "win");
                AppendStoryResult(doc, s3, "story", "wudao_gauntlet_lose", "lose");
                root.AppendChild(s3);
            }

            if (root.SelectSingleNode("story[@name='" + clearStory + "']") == null)
            {
                XmlElement sc = doc.CreateElement("story");
                sc.SetAttribute("name", clearStory);
                AppendStoryAction(doc, sc, "WUDAO_PROMOTE", spec.TargetRank.ToString());
                AppendStoryAction(doc, sc, "GET_MONEY", spec.SilverReward.ToString());
                AppendStoryAction(doc, sc, "YUANBAO", spec.YuanbaoReward.ToString());
                if (spec.TargetRank == 1)
                {
                    AppendStoryAction(doc, sc, "NICK", "武道大会天下第一");
                }
                AppendStoryAction(doc, sc, "DIALOG", string.Format(
                    "汉家松鼠#恭喜大侠连破三关！江湖排名晋升至第{0}名，已解锁【武道大会 VIP{1} 商店】！（所有已解锁VIP商店均可自由选择进入）",
                    spec.TargetRank,
                    spec.VipLevel));
                AppendStoryResult(doc, sc, "map", "武道大会", "0");
                root.AppendChild(sc);
            }
        }

        private static void EnsureFreeChallengeStory(
            XmlDocument doc,
            XmlElement root,
            string storyName,
            string battleKey,
            string title,
            int silverReward,
            int yuanbaoReward)
        {
            string winStoryName = storyName + "_win";
            if (root.SelectSingleNode("story[@name='" + storyName + "']") == null)
            {
                XmlElement st = doc.CreateElement("story");
                st.SetAttribute("name", storyName);
                AppendStoryAction(doc, st, "DIALOG", string.Format("汉家松鼠#【{0}】开战！展示天下第一的绝世风采吧！", title));
                AppendStoryAction(doc, st, "BATTLE", battleKey);
                AppendStoryResult(doc, st, "story", winStoryName, "win");
                AppendStoryResult(doc, st, "story", "wudao_gauntlet_lose", "lose");
                root.AppendChild(st);
            }

            if (root.SelectSingleNode("story[@name='" + winStoryName + "']") == null)
            {
                XmlElement sw = doc.CreateElement("story");
                sw.SetAttribute("name", winStoryName);
                AppendStoryAction(doc, sw, "GET_MONEY", silverReward.ToString());
                AppendStoryAction(doc, sw, "YUANBAO", yuanbaoReward.ToString());
                AppendStoryAction(doc, sw, "DIALOG", string.Format("汉家松鼠#精彩绝伦！大侠赢得【{0}】胜利，请收下赏金与元宝！", title));
                AppendStoryResult(doc, sw, "map", "武道大会", "0");
                root.AppendChild(sw);
            }
        }

        private static void AppendStoryAction(XmlDocument doc, XmlElement story, string type, string value)
        {
            XmlElement act = doc.CreateElement("action");
            act.SetAttribute("type", type);
            act.SetAttribute("value", value);
            story.AppendChild(act);
        }

        private static void AppendStoryResult(XmlDocument doc, XmlElement story, string type, string value, string ret)
        {
            XmlElement res = doc.CreateElement("result");
            res.SetAttribute("type", type);
            res.SetAttribute("value", value);
            res.SetAttribute("ret", ret);
            story.AppendChild(res);
        }
    }
}
