using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using JyxRemasterMod.Services;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    [HarmonyPatch]
    internal static class QualityOfLifePatches
    {
        private static readonly FieldInfo BonusBattleField = AccessTools.Field(typeof(BonusLogic), "_battle");
        private static readonly FieldInfo ShopCurrentStatusField = AccessTools.Field(typeof(ShopUI), "CurrentStatus");
        private static readonly MethodInfo ShopShowMoneyMethod = AccessTools.Method(typeof(ShopUI), "ShowMoney");
        private static readonly MethodInfo ShopShowMethod = AccessTools.Method(typeof(ShopUI), "Show", new[] { typeof(ShopStatus) });
        private static readonly FieldInfo DetailConfirm2CallbackField = AccessTools.Field(typeof(ItemSkillDetailPanelUI), "_confirm2Callback");
        private static readonly FieldInfo ItemMenuFilterField = AccessTools.Field(typeof(ItemMenu), "_filter");
        private static readonly FieldInfo ItemMenuTitleField = AccessTools.Field(typeof(ItemMenu), "_title");
        private static readonly FieldInfo ItemMenuItemsField = AccessTools.Field(typeof(ItemMenu), "_items");
        private static readonly FieldInfo ItemMenuCallbackField = AccessTools.Field(typeof(ItemMenu), "_callback");
        private static readonly FieldInfo ItemMenuCancelCallbackField = AccessTools.Field(typeof(ItemMenu), "_cancelCallback");
        private static readonly FieldInfo ItemMenuIsItemActiveCallbackField = AccessTools.Field(typeof(ItemMenu), "_isItemActiveCallback");
        private static readonly MethodInfo ItemMenuRefreshMethod = AccessTools.Method(typeof(ItemMenu), "Refresh");
        private const string SortButtonName = "JyxMod_SortButton";
        private const string SubFilterBarName = "JyxMod_ItemSubFilterBar";
        private const float SubFilterBarHeight = 32f;
        private const float SubFilterGridOffset = 38f;
        private static readonly Dictionary<int, ItemSubFilter> SelectedSubFilters = new Dictionary<int, ItemSubFilter>();
        private static readonly Dictionary<int, Vector2> OriginalSelectMenuOffsetMax = new Dictionary<int, Vector2>();

        private static bool _inRoleAddExp;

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
            // When BattleHudPatches is enabled, it manages the 2-boost speed cycle (1.8x -> 3.0x -> 4.5x).
            if (Plugin.OverrideConfig.EnableBattleHudEnhancements.Value)
            {
                return;
            }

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

        // [C2b] Difficulty- & Round-scaled Yuanbao drops (normal battles + optional Zhenlongqiju difficulty bonus)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(BonusLogic), "CalcYuanbao")]
        private static bool BonusCalcYuanbaoDifficultyPrefix(BonusLogic __instance)
        {
            if (__instance == null
                || RuntimeData.Instance == null
                || RuntimeData.Instance.gameEngine == null)
            {
                return true;
            }

            if (RuntimeData.Instance.gameEngine.battleType == BattleType.Zhenlongqiju)
            {
                if (!Plugin.OverrideConfig.EnableZhenlongDifficultyYuanbaoBonus.Value)
                {
                    return true;
                }

                __instance.Yuanbao = YuanbaoDropLogic.ComputeZhenlongqijuYuanbao(
                    GlobalData.ZhenlongqijuLevel,
                    RuntimeData.Instance.GameMode,
                    true);
                return false;
            }

            if (!Plugin.OverrideConfig.EnableDifficultyYuanbaoScaling.Value)
            {
                return true;
            }

            double rate = YuanbaoDropLogic.GetNormalBattleDropRate(
                RuntimeData.Instance.GameMode,
                RuntimeData.Instance.Round);
            if (Tools.ProbabilityTest(rate))
            {
                __instance.Yuanbao = YuanbaoDropLogic.GetNormalBattleDropAmount(
                    RuntimeData.Instance.GameMode,
                    RuntimeData.Instance.Round);
            }
            else
            {
                __instance.Yuanbao = 0;
            }
            return false;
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

        // [C4] NG+ Character & Skill/Internal-Skill EXP Boost + Veteran Catch-Up below historical max_round
        internal static float GetNgPlusExpMultiplier()
        {
            if (RuntimeData.Instance == null)
            {
                return 1.0f;
            }

            int round = Math.Max(1, RuntimeData.Instance.Round);
            float roundMult = 1.0f;
            if (Plugin.OverrideConfig.EnableNgPlusExpBoost.Value && round > 1)
            {
                float perRound = Math.Max(0f, Plugin.OverrideConfig.NgPlusExpBonusPerRound.Value);
                float maxMult = Math.Max(1.0f, Plugin.OverrideConfig.NgPlusExpMaxMultiplier.Value);
                roundMult = Math.Min(maxMult, 1.0f + (round - 1) * perRound);
            }

            float catchUpMult = 1.0f;
            if (Plugin.OverrideConfig.EnableAchievementLegacyBonus.Value)
            {
                catchUpMult = AchievementLegacyBonusLogic.ComputeCatchUpExpMultiplier(
                    round,
                    AchievementLegacyBonusPatches.GetHistoricalMaxRound(),
                    AchievementLegacyBonusPatches.GetAchievementCount());
            }

            float result = Math.Max(roundMult, catchUpMult);
            if (Plugin.OverrideConfig.EnableAchievementLegacyBonus.Value
                && AchievementLegacyBonusPatches.HasHeirloomInPlay())
            {
                result *= AchievementLegacyBonusLogic.HeirloomExpMultiplier;
            }
            return result;
        }

        // Display current Round and automatic NG+ EXP multiplier on the Character Detail panel
        [HarmonyPostfix]
        [HarmonyPatch(typeof(RolePanelUI), nameof(RolePanelUI.Refresh))]
        private static void RolePanelRoundBonusPostfix(RolePanelUI __instance)
        {
            if (__instance == null || RuntimeData.Instance == null)
            {
                return;
            }

            Transform detailTf = __instance.transform.FindChild("TextRoleDetail");
            if (detailTf == null)
            {
                return;
            }

            Text detailText = detailTf.GetComponent<Text>();
            if (detailText == null)
            {
                return;
            }

            int round = Math.Max(1, RuntimeData.Instance.Round);
            float mult = GetNgPlusExpMultiplier();
            string suffix = Plugin.OverrideConfig.EnableNgPlusExpBoost.Value
                ? string.Format("\n周目 第{0}周 (经验×{1:0.0})", round, mult)
                : string.Format("\n周目 第{0}周", round);

            if (!detailText.text.Contains("\n周目 "))
            {
                detailText.verticalOverflow = VerticalWrapMode.Overflow;
                detailText.text += suffix;
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(Role), nameof(Role.AddExp))]
        private static void RoleAddExpPrefix(ref int add)
        {
            _inRoleAddExp = true;
            if (add > 0)
            {
                float mult = GetNgPlusExpMultiplier();
                if (mult > 1.001f)
                {
                    add = Math.Max(add, (int)Math.Round(add * mult));
                }
            }
        }

        [HarmonyFinalizer]
        [HarmonyPatch(typeof(Role), nameof(Role.AddExp))]
        private static void RoleAddExpFinalizer()
        {
            _inRoleAddExp = false;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(SkillInstance), nameof(SkillInstance.TryAddExp))]
        private static void SkillTryAddExpPrefix(ref int exp)
        {
            if (_inRoleAddExp || exp <= 0)
            {
                return;
            }
            float mult = GetNgPlusExpMultiplier();
            if (mult > 1.001f)
            {
                exp = Math.Max(exp, (int)Math.Round(exp * mult));
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(InternalSkillInstance), nameof(InternalSkillInstance.TryAddExp))]
        private static void InternalSkillTryAddExpPrefix(ref int exp)
        {
            if (_inRoleAddExp || exp <= 0)
            {
                return;
            }
            float mult = GetNgPlusExpMultiplier();
            if (mult > 1.001f)
            {
                exp = Math.Max(exp, (int)Math.Round(exp * mult));
            }
        }

        // [C5] Squirrel Inn chest sorting (Type -> Rarity desc -> Name), 1-click toggle, and Withdraw All button
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ShopUI), "Show", new[] { typeof(ShopStatus) })]
        private static bool ShopShowChestPrefix(ShopUI __instance, ShopStatus status)
        {
            if (!Plugin.OverrideConfig.EnableChestSortAndFastTransfer.Value
                || __instance == null
                || (status != ShopStatus.XIANGZI_GET && status != ShopStatus.XIANGZI_PUT))
            {
                return true;
            }

            ShopShowMoneyMethod.Invoke(__instance, null);
            ShopCurrentStatusField.SetValue(__instance, status);

            ItemMenu itemMenu = __instance.ItemMenuObj.GetComponent<ItemMenu>();
            Text infoText = __instance.InfoTextObj.GetComponent<Text>();
            ItemSkillDetailPanelUI itemDetailPanel = __instance.ItemDetailPanelObj.GetComponent<ItemSkillDetailPanelUI>();
            Toggle oneKeyToggle = __instance.OneKeyBuySellToggleObj != null
                ? __instance.OneKeyBuySellToggleObj.GetComponent<Toggle>()
                : null;

            if (__instance.OneKeyBuySellToggleObj != null)
            {
                __instance.OneKeyBuySellToggleObj.SetActive(true);
                Text toggleLabel = __instance.OneKeyBuySellToggleObj.GetComponentInChildren<Text>();
                if (toggleLabel != null)
                {
                    toggleLabel.text = "一键存取";
                }
            }

            if (status == ShopStatus.XIANGZI_GET)
            {
                infoText.text = string.Format(
                    "请问您取出什么物品？当前总数{0}/{1}（可点右下角切换排序）",
                    RuntimeData.Instance.XiangziCount,
                    RuntimeData.Instance.MaxXiangziItemCount);

                Dictionary<ItemInstance, int> sortedChest = SortItemsForDisplay(RuntimeData.Instance.Xiangzi);
                itemMenu.Show(string.Empty, sortedChest, delegate(object obj)
                {
                    ItemInstance selected = obj as ItemInstance;
                    if (selected == null)
                    {
                        return;
                    }

                    if (oneKeyToggle != null && oneKeyToggle.isOn)
                    {
                        RuntimeData.Instance.xiangziAddItem(selected, -1);
                        RuntimeData.Instance.addItem(selected);
                        AudioManager.Instance.PlayEffect("音效.装备");
                        ShopShowMethod.Invoke(__instance, new object[] { ShopStatus.XIANGZI_GET });
                        return;
                    }

                    itemDetailPanel.Show(selected, ItemDetailMode.Selectable, delegate
                    {
                        RuntimeData.Instance.xiangziAddItem(selected, -1);
                        RuntimeData.Instance.addItem(selected);
                        AudioManager.Instance.PlayEffect("音效.装备");
                        ShopShowMethod.Invoke(__instance, new object[] { ShopStatus.XIANGZI_GET });
                    });

                    // Expose ConfirmButton2 as "箱内全部取出" for fast NG+ startup
                    Transform btn2Tf = itemDetailPanel.transform.FindChild("ConfirmButton2");
                    if (btn2Tf != null && RuntimeData.Instance.XiangziCount > 0)
                    {
                        btn2Tf.gameObject.SetActive(true);
                        Transform txt2 = btn2Tf.FindChild("Text");
                        if (txt2 != null)
                        {
                            Text t = txt2.GetComponent<Text>();
                            if (t != null)
                            {
                                t.text = "箱内全部取出";
                            }
                        }

                        CommonSettings.VoidCallBack withdrawAllCb = delegate
                        {
                            List<KeyValuePair<ItemInstance, int>> snapshot = new List<KeyValuePair<ItemInstance, int>>(RuntimeData.Instance.Xiangzi);
                            for (int i = 0; i < snapshot.Count; i++)
                            {
                                ItemInstance itemInst = snapshot[i].Key;
                                int cnt = snapshot[i].Value;
                                if (itemInst != null && cnt > 0)
                                {
                                    RuntimeData.Instance.xiangziAddItem(itemInst, -cnt);
                                    RuntimeData.Instance.addItem(itemInst, cnt);
                                }
                            }
                            AudioManager.Instance.PlayEffect("音效.装备");
                            ShopShowMethod.Invoke(__instance, new object[] { ShopStatus.XIANGZI_GET });
                        };
                        DetailConfirm2CallbackField.SetValue(itemDetailPanel, withdrawAllCb);
                    }
                });
                return false;
            }

            // XIANGZI_PUT
            infoText.text = string.Format(
                "请问您要存入什么物品？当前总数{0}/{1}（可点右下角切换排序）",
                RuntimeData.Instance.XiangziCount,
                RuntimeData.Instance.MaxXiangziItemCount);
            if (RuntimeData.Instance.XiangziCount >= RuntimeData.Instance.MaxXiangziItemCount)
            {
                infoText.text += "【已满，无法再存更多了】";
            }

            Dictionary<ItemInstance, int> sortedBag = SortItemsForDisplay(RuntimeData.Instance.Items);
            itemMenu.Show(string.Empty, sortedBag, delegate(object obj)
            {
                if (RuntimeData.Instance.XiangziCount >= RuntimeData.Instance.MaxXiangziItemCount)
                {
                    return;
                }

                ItemInstance selected = obj as ItemInstance;
                if (selected == null || selected.Type == ItemType.Mission || selected.Type == ItemType.Canzhang)
                {
                    return;
                }

                if (oneKeyToggle != null && oneKeyToggle.isOn)
                {
                    RuntimeData.Instance.xiangziAddItem(selected);
                    RuntimeData.Instance.addItem(selected, -1);
                    AudioManager.Instance.PlayEffect("音效.装备");
                    ShopShowMethod.Invoke(__instance, new object[] { ShopStatus.XIANGZI_PUT });
                    return;
                }

                itemDetailPanel.Show(selected, ItemDetailMode.Selectable, delegate
                {
                    RuntimeData.Instance.xiangziAddItem(selected);
                    RuntimeData.Instance.addItem(selected, -1);
                    AudioManager.Instance.PlayEffect("音效.装备");
                    ShopShowMethod.Invoke(__instance, new object[] { ShopStatus.XIANGZI_PUT });
                });

                // Expose ConfirmButton2 as "同种全部存入" when player owns multiple copies and chest has space
                int ownedCount;
                int freeSlots = RuntimeData.Instance.MaxXiangziItemCount - RuntimeData.Instance.XiangziCount;
                if (RuntimeData.Instance.Items.TryGetValue(selected, out ownedCount) && ownedCount > 1 && freeSlots > 1)
                {
                    int depositCount = Math.Min(ownedCount, freeSlots);
                    Transform btn2Tf = itemDetailPanel.transform.FindChild("ConfirmButton2");
                    if (btn2Tf != null)
                    {
                        btn2Tf.gameObject.SetActive(true);
                        Transform txt2 = btn2Tf.FindChild("Text");
                        if (txt2 != null)
                        {
                            Text t = txt2.GetComponent<Text>();
                            if (t != null)
                            {
                                t.text = string.Format("同种存入({0})", depositCount);
                            }
                        }

                        CommonSettings.VoidCallBack depositAllCb = delegate
                        {
                            int curFree = RuntimeData.Instance.MaxXiangziItemCount - RuntimeData.Instance.XiangziCount;
                            int curOwned;
                            RuntimeData.Instance.Items.TryGetValue(selected, out curOwned);
                            int moveCnt = Math.Min(curOwned, curFree);
                            if (moveCnt > 0)
                            {
                                RuntimeData.Instance.xiangziAddItem(selected, moveCnt);
                                RuntimeData.Instance.addItem(selected, -moveCnt);
                                AudioManager.Instance.PlayEffect("音效.装备");
                            }
                            ShopShowMethod.Invoke(__instance, new object[] { ShopStatus.XIANGZI_PUT });
                        };
                        DetailConfirm2CallbackField.SetValue(itemDetailPanel, depositAllCb);
                    }
                }
            }, null, delegate(object obj)
            {
                ItemInstance itemInstance = obj as ItemInstance;
                return itemInstance != null && itemInstance.Type != ItemType.Mission && itemInstance.Type != ItemType.Canzhang;
            });

            return false;
        }

        // [C5b] Override ItemMenu.Refresh sorting so items are ordered by Type -> Rarity desc -> Name
        // (Vanilla ItemMenu.Refresh sorts by PK string, which otherwise overrides Dictionary order.)
        [HarmonyPrefix]
        [HarmonyPatch(typeof(ItemMenu), "Refresh")]
        private static bool ItemMenuRefreshPrefix(ItemMenu __instance)
        {
            if (!Plugin.OverrideConfig.EnableChestSortAndFastTransfer.Value || __instance == null)
            {
                return true;
            }

            Dictionary<ItemInstance, int> items = ItemMenuItemsField.GetValue(__instance) as Dictionary<ItemInstance, int>;
            if (items == null)
            {
                return true;
            }

            ItemFilter filter = (ItemFilter)ItemMenuFilterField.GetValue(__instance);
            string title = ItemMenuTitleField.GetValue(__instance) as string ?? string.Empty;
            CommonSettings.ObjectCallBack callback = ItemMenuCallbackField.GetValue(__instance) as CommonSettings.ObjectCallBack;
            CommonSettings.VoidCallBack cancelCallback = ItemMenuCancelCallbackField.GetValue(__instance) as CommonSettings.VoidCallBack;
            CommonSettings.JudgeCallback isItemActiveCallback = ItemMenuIsItemActiveCallbackField.GetValue(__instance) as CommonSettings.JudgeCallback;

            if (__instance.ItemPreviewPanelObj != null)
            {
                __instance.ItemPreviewPanelObj.SetActive(false);
            }

            Transform titleTf = __instance.transform.FindChild("TitleText");
            if (titleTf != null)
            {
                Text titleText = titleTf.GetComponent<Text>();
                if (titleText != null)
                {
                    titleText.text = title;
                }
            }

            SelectMenu selectMenu = __instance.SelectMenuObj.GetComponent<SelectMenu>();
            selectMenu.Clear();

            bool isBattleResult = __instance.transform.parent != null && __instance.transform.parent.name == "BattleResultPanel";
            ItemSubFilter selectedSub = GetSelectedSubFilter((int)filter);
            if (isBattleResult || !ItemSubFilterLogic.IsValidForTab((int)filter, selectedSub))
            {
                selectedSub = ItemSubFilter.All;
            }

            List<KeyValuePair<ItemInstance, int>> list = new List<KeyValuePair<ItemInstance, int>>();
            foreach (KeyValuePair<ItemInstance, int> kv in items)
            {
                if (kv.Key == null || kv.Value == 0)
                {
                    continue;
                }

                if (MatchesItemSubFilter(kv.Key, (int)filter, selectedSub))
                {
                    list.Add(kv);
                }
            }

            ItemSortMode sortMode = UiDisplaySettingsService.ItemSortMode;
            list.Sort((x, y) => ItemSortKey.Compare(
                (int)x.Key.Type, x.Key.level, x.Key.Name, x.Key.PK,
                (int)y.Key.Type, y.Key.level, y.Key.Name, y.Key.PK,
                sortMode));

            EnsureItemMenuSortButton(__instance, sortMode);
            EnsureItemMenuSubFilterBar(__instance, (int)filter, selectedSub, isBattleResult);

            for (int i = 0; i < list.Count; i++)
            {
                ItemInstance item = list[i].Key;
                int count = list[i].Value;
                GameObject gameObject = UnityEngine.Object.Instantiate(__instance.ItemPrefab);
                gameObject.GetComponent<ItemUI>().Bind(
                    item,
                    count,
                    delegate
                    {
                        if (callback != null)
                        {
                            callback(item);
                        }
                    },
                    isItemActiveCallback,
                    __instance.ItemPreviewPanelObj);
                selectMenu.AddItem(gameObject);
            }

            if (cancelCallback != null)
            {
                selectMenu.Show(delegate
                {
                    __instance.Hide();
                    __instance.CancelButtonClicked();
                });
            }
            else
            {
                selectMenu.Show();
            }

            return false;
        }

        private static void EnsureItemMenuSortButton(ItemMenu menu, ItemSortMode currentMode)
        {
            if (menu == null)
            {
                return;
            }

            Transform existing = menu.transform.FindChild(SortButtonName);

            // Battle Victory screen embeds an offset ItemMenu for loot display; do not show sort button there
            if (menu.transform.parent != null && menu.transform.parent.name == "BattleResultPanel")
            {
                if (existing != null)
                {
                    existing.gameObject.SetActive(false);
                }
                return;
            }

            Text labelText = null;
            if (existing == null)
            {
                Text sample = menu.GetComponentInChildren<Text>();
                Font font = sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("Arial.ttf");

                GameObject btnObj = new GameObject(SortButtonName, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                btnObj.layer = menu.gameObject.layer;
                btnObj.transform.SetParent(menu.transform, false);

                RectTransform rt = btnObj.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0.5f);
                rt.anchorMax = new Vector2(0.5f, 0.5f);
                rt.pivot = new Vector2(1f, 0f);
                rt.sizeDelta = new Vector2(158f, 53f);

                Image img = btnObj.GetComponent<Image>();
                img.sprite = ModTheme.GetSolidSprite();
                img.color = ModTheme.ChromeInk;

                Outline outline = btnObj.GetComponent<Outline>();
                outline.effectColor = ModTheme.GoldInner;
                outline.effectDistance = new Vector2(1.5f, -1.5f);

                GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtObj.layer = menu.gameObject.layer;
                txtObj.transform.SetParent(btnObj.transform, false);
                RectTransform trt = txtObj.GetComponent<RectTransform>();
                trt.anchorMin = Vector2.zero;
                trt.anchorMax = Vector2.one;
                trt.offsetMin = Vector2.zero;
                trt.offsetMax = Vector2.zero;

                labelText = txtObj.GetComponent<Text>();
                labelText.font = font;
                labelText.fontSize = 20;
                labelText.alignment = TextAnchor.MiddleCenter;
                labelText.color = ModTheme.IvoryText;
                labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
                labelText.verticalOverflow = VerticalWrapMode.Overflow;

                ItemMenu capturedMenu = menu;
                Button btn = btnObj.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(delegate
                {
                    UiDisplaySettingsService.ItemSortMode = ItemSortKey.NextMode(UiDisplaySettingsService.ItemSortMode);
                    AudioManager.Instance.PlayEffect("音效.装备");
                    if (capturedMenu != null && ItemMenuRefreshMethod != null)
                    {
                        ItemMenuRefreshMethod.Invoke(capturedMenu, null);
                    }
                });

                existing = btnObj.transform;
            }
            else
            {
                labelText = existing.GetComponentInChildren<Text>();
            }

            // Position cleanly at the bottom-right corner of ItemMenu/_bg (works for both Inventory and Chest/Shop)
            RectTransform sortRt = existing as RectTransform;
            if (sortRt != null)
            {
                Transform bgTf = menu.transform.FindChild("_bg");
                RectTransform bgRt = bgTf as RectTransform;
                if (bgRt != null && bgRt.sizeDelta.x > 200f && bgRt.sizeDelta.y > 150f)
                {
                    float rightEdge = bgRt.anchoredPosition.x + bgRt.sizeDelta.x * 0.5f - 24f;
                    float bottomEdge = bgRt.anchoredPosition.y - bgRt.sizeDelta.y * 0.5f + 22f;
                    sortRt.anchoredPosition = new Vector2(rightEdge, bottomEdge);
                }
                else
                {
                    sortRt.anchoredPosition = new Vector2(540f, -296f);
                }
                existing.SetAsLastSibling();
            }

            if (labelText != null)
            {
                labelText.text = ItemSortKey.GetModeLabel(currentMode);
            }
        }

        private static ItemSubFilter GetSelectedSubFilter(int itemFilter)
        {
            ItemSubFilter sub;
            if (SelectedSubFilters.TryGetValue(itemFilter, out sub))
            {
                return sub;
            }
            return ItemSubFilter.All;
        }

        private static bool MatchesItemSubFilter(ItemInstance inst, int itemFilter, ItemSubFilter subFilter)
        {
            if (inst == null) return false;
            int itemType = (int)inst.Type;

            bool isInternalBook = false;
            int skillType = -1;
            bool hasHp = false;
            bool hasMp = false;
            bool hasUtil = false;

            if (inst.item != null && inst.item.Triggers != null)
            {
                for (int i = 0; i < inst.item.Triggers.Count; i++)
                {
                    Trigger tr = inst.item.Triggers[i];
                    if (tr == null || string.IsNullOrEmpty(tr.Name)) continue;

                    if (itemType == ItemSubFilterLogic.TypeBook)
                    {
                        if (string.Equals(tr.Name, "internalskill", StringComparison.OrdinalIgnoreCase))
                        {
                            isInternalBook = true;
                        }
                        else if (string.Equals(tr.Name, "skill", StringComparison.OrdinalIgnoreCase) && !string.IsNullOrEmpty(tr.ArgvsString))
                        {
                            string[] args = tr.ArgvsString.Split(',');
                            if (args.Length > 0)
                            {
                                Skill sk = ResourceManager.Get<Skill>(args[0]);
                                if (sk != null) skillType = sk.Type;
                            }
                        }
                    }
                    else if (itemType == ItemSubFilterLogic.TypeCosta)
                    {
                        if (string.Equals(tr.Name, "AddHp", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(tr.Name, "RecoverHp", StringComparison.OrdinalIgnoreCase))
                        {
                            hasHp = true;
                        }
                        else if (string.Equals(tr.Name, "AddMp", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(tr.Name, "RecoverMp", StringComparison.OrdinalIgnoreCase))
                        {
                            hasMp = true;
                        }
                        else if (string.Equals(tr.Name, "解毒", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(tr.Name, "AddBuff", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(tr.Name, "Balls", StringComparison.OrdinalIgnoreCase))
                        {
                            hasUtil = true;
                        }
                    }
                }
            }

            return ItemSubFilterLogic.Matches(itemFilter, subFilter, itemType, isInternalBook, skillType, hasHp, hasMp, hasUtil);
        }

        private static void EnsureItemMenuSubFilterBar(ItemMenu menu, int itemFilter, ItemSubFilter selectedSub, bool isBattleResult)
        {
            if (menu == null) return;

            Transform existing = menu.transform.FindChild(SubFilterBarName);
            RectTransform selectRt = menu.SelectMenuObj != null ? menu.SelectMenuObj.GetComponent<RectTransform>() : null;
            int menuId = menu.GetInstanceID();

            if (selectRt != null && !OriginalSelectMenuOffsetMax.ContainsKey(menuId))
            {
                OriginalSelectMenuOffsetMax[menuId] = selectRt.anchoredPosition;
            }

            ItemSubFilterOption[] options = isBattleResult
                ? ItemSubFilterLogic.GetOptionsForTab(ItemSubFilterLogic.FilterAll)
                : ItemSubFilterLogic.GetOptionsForTab(itemFilter);

            if (options == null || options.Length == 0)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                if (selectRt != null && OriginalSelectMenuOffsetMax.ContainsKey(menuId))
                {
                    selectRt.anchoredPosition = OriginalSelectMenuOffsetMax[menuId];
                }
                return;
            }

            if (selectRt != null && OriginalSelectMenuOffsetMax.ContainsKey(menuId))
            {
                Vector2 origPos = OriginalSelectMenuOffsetMax[menuId];
                selectRt.anchoredPosition = new Vector2(origPos.x, origPos.y - SubFilterGridOffset);
            }

            GameObject barObj;
            if (existing == null)
            {
                barObj = new GameObject(SubFilterBarName, typeof(RectTransform));
                barObj.layer = menu.gameObject.layer;
                barObj.transform.SetParent(menu.transform, false);
            }
            else
            {
                barObj = existing.gameObject;
                barObj.SetActive(true);
                for (int i = barObj.transform.childCount - 1; i >= 0; i--)
                {
                    UnityEngine.Object.Destroy(barObj.transform.GetChild(i).gameObject);
                }
            }

            RectTransform barRt = barObj.GetComponent<RectTransform>();
            barRt.anchorMin = new Vector2(0.5f, 0.5f);
            barRt.anchorMax = new Vector2(0.5f, 0.5f);
            barRt.pivot = new Vector2(0f, 1f);
            barRt.sizeDelta = new Vector2(900f, SubFilterBarHeight);

            float barX = -482f;
            float barY = 176f;

            Transform bgTf = menu.transform.FindChild("_bg");
            RectTransform bgRt = bgTf as RectTransform;
            if (bgRt != null && bgRt.sizeDelta.x > 200f)
            {
                float leftEdge = bgRt.anchoredPosition.x - bgRt.sizeDelta.x * 0.5f;
                barX = leftEdge + 158f;
            }

            // Anchor Y directly below TitleText's actual bottom edge so it NEVER overlaps the title
            RectTransform menuRt = menu.GetComponent<RectTransform>();
            Transform titleTf = menu.transform.FindChild("TitleText");
            RectTransform titleRt = titleTf as RectTransform;
            if (menuRt != null && titleRt != null)
            {
                Vector3[] corners = new Vector3[4];
                titleRt.GetWorldCorners(corners);
                // corners[0] is bottom-left in world space
                Vector3 localBottom = menuRt.InverseTransformPoint(corners[0]);
                barY = localBottom.y - 10f;
            }
            else if (bgRt != null && bgRt.sizeDelta.y > 150f)
            {
                float topEdge = bgRt.anchoredPosition.y + bgRt.sizeDelta.y * 0.5f;
                barY = topEdge - 110f;
            }

            barRt.anchoredPosition = new Vector2(barX, barY);

            Text sample = menu.GetComponentInChildren<Text>();
            Font font = sample != null && sample.font != null ? sample.font : Resources.GetBuiltinResource<Font>("Arial.ttf");

            float x = 2f;
            Color inactiveBg = new Color(0.847f, 0.792f, 0.682f, 0.96f);
            Color inactiveBorder = new Color(0.643f, 0.580f, 0.463f, 1f);
            Color activeBorder = new Color(0.659f, 0.557f, 0.361f, 1f);
            Color goldBar = new Color(0.902f, 0.776f, 0.478f, 1f);

            for (int i = 0; i < options.Length; i++)
            {
                ItemSubFilterOption opt = options[i];
                bool isActive = opt.Filter == selectedSub;
                float pillW = opt.Label.Length >= 4 ? 104f : (opt.Label.Length == 3 ? 84f : 72f);

                GameObject pillObj = new GameObject("SubPill_" + opt.Filter, typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
                pillObj.layer = menu.gameObject.layer;
                pillObj.transform.SetParent(barObj.transform, false);

                RectTransform prt = pillObj.GetComponent<RectTransform>();
                prt.anchorMin = new Vector2(0f, 0.5f);
                prt.anchorMax = new Vector2(0f, 0.5f);
                prt.pivot = new Vector2(0f, 0.5f);
                prt.sizeDelta = new Vector2(pillW, SubFilterBarHeight - 2f);
                prt.anchoredPosition = new Vector2(x, 0f);

                Image img = pillObj.GetComponent<Image>();
                img.sprite = ModTheme.GetSolidSprite();
                img.color = isActive ? ModTheme.CeladonAction : inactiveBg;

                Outline outline = pillObj.GetComponent<Outline>();
                outline.effectColor = isActive ? activeBorder : inactiveBorder;
                outline.effectDistance = new Vector2(1f, -1f);

                if (isActive)
                {
                    GameObject barAccent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
                    barAccent.layer = menu.gameObject.layer;
                    barAccent.transform.SetParent(pillObj.transform, false);
                    RectTransform art = barAccent.GetComponent<RectTransform>();
                    art.anchorMin = new Vector2(0f, 0f);
                    art.anchorMax = new Vector2(0f, 1f);
                    art.pivot = new Vector2(0f, 0.5f);
                    art.sizeDelta = new Vector2(3f, -8f);
                    art.anchoredPosition = new Vector2(3f, 0f);
                    Image aimg = barAccent.GetComponent<Image>();
                    aimg.sprite = ModTheme.GetSolidSprite();
                    aimg.color = goldBar;
                }

                GameObject lblObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                lblObj.layer = menu.gameObject.layer;
                lblObj.transform.SetParent(pillObj.transform, false);
                RectTransform lrt = lblObj.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;

                Text lbl = lblObj.GetComponent<Text>();
                lbl.font = font;
                lbl.fontSize = 15;
                lbl.fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal;
                lbl.alignment = TextAnchor.MiddleCenter;
                lbl.color = isActive ? ModTheme.IvoryText : ModTheme.InkTextPrimary;
                lbl.text = opt.Label;

                ItemSubFilter capturedSub = opt.Filter;
                int capturedTab = itemFilter;
                ItemMenu capturedMenu = menu;
                Button btn = pillObj.GetComponent<Button>();
                btn.targetGraphic = img;
                btn.onClick.AddListener(delegate
                {
                    SelectedSubFilters[capturedTab] = capturedSub;
                    AudioManager.Instance.PlayEffect("音效.装备");
                    if (capturedMenu != null && ItemMenuRefreshMethod != null)
                    {
                        ItemMenuRefreshMethod.Invoke(capturedMenu, null);
                    }
                });

                x += pillW + 8f;
            }

            barObj.transform.SetAsLastSibling();
        }

        private static Dictionary<ItemInstance, int> SortItemsForDisplay(Dictionary<ItemInstance, int> source)
        {
            Dictionary<ItemInstance, int> sorted = new Dictionary<ItemInstance, int>();
            if (source == null)
            {
                return sorted;
            }

            foreach (KeyValuePair<ItemInstance, int> kv in source
                .Where(k => k.Key != null && k.Value > 0)
                .OrderBy(k => GetItemTypeSortRank(k.Key.Type))
                .ThenByDescending(k => k.Key.level)
                .ThenBy(k => k.Key.Name, StringComparer.Ordinal))
            {
                sorted[kv.Key] = kv.Value;
            }

            return sorted;
        }

        private static int GetItemTypeSortRank(ItemType type)
        {
            return ItemSortKey.GetCategoryRank((int)type);
        }
    }
}
