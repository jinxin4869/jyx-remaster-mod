using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// v0.9.20 Impeccable World A Equipment Rarity Display + R11+ 6-Slot Affix Expansion:
    /// - Keeps Plan 4 antique key-fret icon frames clean (zero neon rectangles).
    /// - 0-affix commons stay visually quiet (no seal noise) so rare gear pops instantly.
    /// - 1..6-affix equipment displays a crisp 18x16 woodblock seal stamp (精/良/稀/绝/神)
    ///   matching the Battle Buff HUD grammar, plus Xuan-paper mineral-pigment title hues and "+N" / "词条 X/6" in detail view.
    /// </summary>
    [HarmonyPatch]
    internal static class ItemRarityPatches
    {
        private const string SealStampName = "JyxMod_ItemRaritySeal";
        private static readonly FieldInfo ItemMenuItemsField = AccessTools.Field(typeof(ItemMenu), "_items");

        private static bool IsEquipment(ItemInstance item)
        {
            if (item == null) return false;
            return item.Type == ItemType.Weapon
                || item.Type == ItemType.Armor
                || item.Type == ItemType.Accessories;
        }

        private static int GetCurrentMaxSlots()
        {
            int round = RuntimeData.Instance != null ? RuntimeData.Instance.Round : 1;
            return ItemRarityLogic.GetMaxAffixSlots(
                round,
                LevelBreakthroughPatches.HasHiddenBossClear(),
                Plugin.OverrideConfig.EnableEquipmentSixSlots.Value);
        }

        // 1. Expand random affix generation up to 6 slots in R11+ breakthrough
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemInstance), nameof(ItemInstance.AddRandomTriggers))]
        private static void ExpandRandomTriggersToSixPostfix(ItemInstance __instance)
        {
            if (__instance == null
                || !IsEquipment(__instance)
                || !Plugin.OverrideConfig.EnableEquipmentSixSlots.Value
                || __instance.AdditionTriggers == null)
            {
                return;
            }

            int maxSlots = GetCurrentMaxSlots();
            if (maxSlots <= ItemRarityLogic.VanillaMaxAffixSlots)
            {
                return;
            }

            // On high-end equipment in R11+ breakthrough, grant a fair chance for 5th & 6th affix slots
            if (__instance.AdditionTriggers.Count == 4 && Tools.ProbabilityTest(0.35))
            {
                TryAppendExtraRandomTrigger(__instance);
            }
            if (__instance.AdditionTriggers.Count == 5 && Tools.ProbabilityTest(0.18))
            {
                TryAppendExtraRandomTrigger(__instance);
            }
        }

        private static void TryAppendExtraRandomTrigger(ItemInstance item)
        {
            try
            {
                Trigger added = item.GenerateRandomTrigger();
                if (added != null)
                {
                    item.AdditionTriggers.Add(added);
                }
            }
            catch
            {
                // Keep generation strictly fail-safe
            }
        }

        // 2. Detail Panel: Xuan-paper mineral-pigment title hue, "+N" suffix, "词条 X/6", and corner seal stamp
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemSkillDetailPanelUI), nameof(ItemSkillDetailPanelUI.Show), new[] { typeof(ItemInstance), typeof(ItemDetailMode), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack), typeof(CommonSettings.VoidCallBack) })]
        private static void ItemDetailRarityDisplayPostfix(ItemSkillDetailPanelUI __instance, ItemInstance item)
        {
            if (__instance == null
                || item == null
                || !Plugin.OverrideConfig.EnableImpeccableRarityUi.Value
                || !IsEquipment(item))
            {
                return;
            }

            int count = item.AdditionTriggers != null ? item.AdditionTriggers.Count : 0;
            int maxSlots = GetCurrentMaxSlots();
            ItemRarityStyle style = ItemRarityLogic.GetStyle(count, item.Name);

            Transform nameTf = __instance.transform.FindChild("NameText");
            if (nameTf != null)
            {
                Text nt = nameTf.GetComponent<Text>();
                if (nt != null)
                {
                    bool isHeirloom = string.Equals(item.Name, AchievementLegacyBonusLogic.HeirloomItemName, StringComparison.Ordinal);
                    nt.text = isHeirloom ? (item.Name + " ★") : ItemRarityLogic.FormatDetailTitle(item.Name, count);
                    nt.color = HexToColor(style.ColorHex);
                }
            }

            Transform typeTf = __instance.transform.FindChild("TypeText");
            if (typeTf != null)
            {
                Text tt = typeTf.GetComponent<Text>();
                if (tt != null)
                {
                    bool isHeirloom = string.Equals(item.Name, AchievementLegacyBonusLogic.HeirloomItemName, StringComparison.Ordinal);
                    tt.text = isHeirloom
                        ? string.Format("{0}【神话・成就信物】・词条 {1}/{2}", item.GetTypeStr(), count, maxSlots)
                        : ItemRarityLogic.FormatDetailSlotSummary(item.GetTypeStr(), count, maxSlots);
                    tt.color = ModTheme.InkTextSecondary;
                }
            }

            Transform iconTf = __instance.transform.FindChild("IconImage");
            if (iconTf != null)
            {
                ApplyOrHideSealStamp(iconTf, style, 24f, 22f, 14);
            }
        }

        // 3. ItemMenu / Chest / Shop list icons: quiet commons (0 triggers), crisp 18x16 woodblock seal for 1..6 triggers
        [HarmonyPostfix]
        [HarmonyPatch(typeof(ItemMenu), "Refresh")]
        private static void ItemMenuRaritySealsPostfix(ItemMenu __instance)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableImpeccableRarityUi.Value)
            {
                return;
            }

            Transform contentTf = __instance.transform.FindChild("ScrollRect/Content");
            if (contentTf == null)
            {
                contentTf = __instance.transform.FindChild("SelectPanel/Content");
            }
            if (contentTf == null)
            {
                return;
            }

            Dictionary<ItemInstance, int> items = ItemMenuItemsField != null
                ? ItemMenuItemsField.GetValue(__instance) as Dictionary<ItemInstance, int>
                : null;
            if (items == null)
            {
                return;
            }

            List<ItemInstance> keys = new List<ItemInstance>(items.Keys);
            int childCount = Math.Min(contentTf.childCount, keys.Count);
            for (int i = 0; i < childCount; i++)
            {
                Transform rowTf = contentTf.GetChild(i);
                Transform iconTf = rowTf.FindChild("IconImage");
                if (iconTf == null) continue;

                ItemInstance inst = keys[i];
                if (!IsEquipment(inst))
                {
                    Transform old = iconTf.FindChild(SealStampName);
                    if (old != null) old.gameObject.SetActive(false);
                    continue;
                }

                int cnt = inst.AdditionTriggers != null ? inst.AdditionTriggers.Count : 0;
                ItemRarityStyle style = ItemRarityLogic.GetStyle(cnt, inst.Name);
                ApplyOrHideSealStamp(iconTf, style, 19f, 17f, 11);
            }
        }

        private static void ApplyOrHideSealStamp(Transform iconTf, ItemRarityStyle style, float w, float h, int fontSize)
        {
            if (iconTf == null) return;

            Transform existing = iconTf.FindChild(SealStampName);
            if (!style.ShowSealStamp)
            {
                if (existing != null) existing.gameObject.SetActive(false);
                return;
            }

            int layer = iconTf.gameObject.layer;
            Font uiFont = FindAnyFont(iconTf);

            if (existing == null)
            {
                GameObject stamp = new GameObject(SealStampName, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                stamp.layer = layer;
                stamp.transform.SetParent(iconTf, false);

                CanvasGroup cg = stamp.GetComponent<CanvasGroup>();
                cg.blocksRaycasts = false;
                cg.interactable = false;

                RectTransform rt = stamp.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-2f, -2f);
                rt.sizeDelta = new Vector2(w, h);

                Image bg = stamp.GetComponent<Image>();
                bg.sprite = ModTheme.GetSolidSprite();
                bg.color = HexToColor(style.ColorHex);

                Outline ol = stamp.AddComponent<Outline>();
                ol.effectColor = style.UseGoldBorder ? ModTheme.GoldInner : ModTheme.IvoryText;
                ol.effectDistance = new Vector2(1f, -1f);

                GameObject lbl = new GameObject("Glyph", typeof(RectTransform), typeof(Text));
                lbl.layer = layer;
                lbl.transform.SetParent(stamp.transform, false);
                RectTransform lrt = lbl.GetComponent<RectTransform>();
                lrt.anchorMin = Vector2.zero;
                lrt.anchorMax = Vector2.one;
                lrt.offsetMin = Vector2.zero;
                lrt.offsetMax = Vector2.zero;

                Text txt = lbl.GetComponent<Text>();
                if (uiFont != null) txt.font = uiFont;
                txt.text = style.SealGlyph;
                txt.fontSize = fontSize;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                txt.color = ModTheme.IvoryText;

                existing = stamp.transform;
            }
            else
            {
                Image bg = existing.GetComponent<Image>();
                if (bg != null) bg.color = HexToColor(style.ColorHex);

                Outline ol = existing.GetComponent<Outline>();
                if (ol != null) ol.effectColor = style.UseGoldBorder ? ModTheme.GoldInner : ModTheme.IvoryText;

                Text[] txts = existing.GetComponentsInChildren<Text>(true);
                if (txts.Length > 0 && txts[0] != null)
                {
                    txts[0].text = style.SealGlyph;
                    txts[0].fontSize = fontSize;
                }
            }

            existing.gameObject.SetActive(true);
        }

        private static Color HexToColor(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return ModTheme.InkTextPrimary;
            string s = hex.TrimStart('#');
            if (s.Length == 6)
            {
                int r, g, b;
                if (int.TryParse(s.Substring(0, 2), System.Globalization.NumberStyles.HexNumber, null, out r)
                    && int.TryParse(s.Substring(2, 2), System.Globalization.NumberStyles.HexNumber, null, out g)
                    && int.TryParse(s.Substring(4, 2), System.Globalization.NumberStyles.HexNumber, null, out b))
                {
                    return new Color(r / 255f, g / 255f, b / 255f, 1f);
                }
            }
            return ModTheme.InkTextPrimary;
        }

        private static Font FindAnyFont(Transform root)
        {
            Transform cur = root;
            for (int depth = 0; depth < 4 && cur != null; depth++)
            {
                Text[] txts = cur.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < txts.Length; i++)
                {
                    if (txts[i] != null && txts[i].font != null)
                    {
                        return txts[i].font;
                    }
                }
                cur = cur.parent;
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
