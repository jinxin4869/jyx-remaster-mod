using System;
using HarmonyLib;
using JyGame;
using JyxRemasterMod.Logic;
using JyxRemasterMod.Services;
using JyxRemasterMod.UI;
using UnityEngine;
using UnityEngine.UI;

namespace JyxRemasterMod.Patches
{
    /// <summary>
    /// World A (宋版書閣 · 宣紙墨韻) redesign for SystemPanelUI:
    /// - Adds a subtle dark ink scrim + framed Xuan-paper panel with cinnabar key-fret corners.
    /// - Restyles vanilla checkboxes &amp; labels for crisp dark-ink contrast on Xuan paper.
    /// - Adds an in-game MOD Settings column (文字大小, 战斗倍速, 周回经验, 箱子排序, 奥义优先).
    /// - Restyles the clashing bottom icons (主菜单 / 读档 / 存档) and 返回游戏 into cohesive wuxia buttons.
    /// </summary>
    [HarmonyPatch]
    internal static class SystemPanelRedesignPatches
    {
        private const string ScrimName = "JyxMod_WorldAScrim";
        private const string CardName = "JyxMod_WorldACard";
        private const string ModSectionName = "JyxMod_SettingsColumn";

        private static readonly float[] BattleSpeedPresets = { 1.0f, 3.0f, 4.5f, 6.0f };
        private static readonly string[] BattleSpeedLabels = { "1x", "3x", "4.5x", "6x" };

        private static readonly string[] TextScaleLabels = { "标准", "较大", "超大" };
        private static readonly string[] OffOnLabels = { "关", "开" };

        // Cached references for the active SystemPanelUI instance
        private static SystemPanelUI _cachedPanel;
        private static Image[] _textScaleBgs;
        private static Text[] _textScaleTxts;
        private static Image[] _speedBgs;
        private static Text[] _speedTxts;
        private static Image[] _expBgs;
        private static Text[] _expTxts;
        private static Image[] _chestBgs;
        private static Text[] _chestTxts;
        private static Image[] _aoyiBgs;
        private static Text[] _aoyiTxts;
        private static Text _roundInfoText;

        [HarmonyPostfix]
        [HarmonyPriority(Priority.High)]
        [HarmonyPatch(typeof(SystemPanelUI), nameof(SystemPanelUI.Show))]
        private static void SystemPanelShowRedesignPostfix(SystemPanelUI __instance)
        {
            if (!Plugin.OverrideConfig.EnableWorldAUiRedesign.Value || __instance == null)
            {
                return;
            }

            ApplyWorldALayout(__instance);
            SyncAllModRows();
        }

        private static void ApplyWorldALayout(SystemPanelUI panel)
        {
            Transform root = panel.transform;
            int layer = panel.gameObject.layer;

            Transform togglesRoot = root.FindChild("Toggles");
            Font uiFont = ResolveGameFont(togglesRoot);

            // 1. Backdrop scrim & main Xuan-paper card behind vanilla controls
            if (root.FindChild(ScrimName) == null)
            {
                GameObject scrim = UiControlFactory.CreateFullScreenScrim(root, layer, ScrimName, ModTheme.ScrimDark);
                scrim.transform.SetSiblingIndex(0);
            }

            Transform cardTf = root.FindChild(CardName);
            if (cardTf == null)
            {
                GameObject card = UiControlFactory.CreateXuanPaperCard(
                    root,
                    layer,
                    CardName,
                    new Vector2(0f, -6f),
                    new Vector2(1012f, 366f));
                card.transform.SetSiblingIndex(1);

                UiControlFactory.CreateSectionHeader(
                    card.transform,
                    layer,
                    "LeftSectionHeader",
                    "系统与音频",
                    uiFont,
                    new Vector2(-470f, 150f),
                    456f);

                UiControlFactory.CreateVerticalDivider(card.transform, layer, "CenterDivider", 16f, 308f);

                UiControlFactory.CreateSectionHeader(
                    card.transform,
                    layer,
                    "RightSectionHeader",
                    "重制版设定 (MOD)",
                    uiFont,
                    new Vector2(44f, 150f),
                    426f);

                cardTf = card.transform;
            }

            if (cardTf != null)
            {
                bool skinApplied = UiSkinService.TryApplySkin(cardTf.GetComponent<Image>(), "panel_options", false, true);
                if (skinApplied)
                {
                    // Hide procedural border lines & corners so the painted panel_options.png frame shines cleanly
                    Outline cardOutline = cardTf.GetComponent<Outline>();
                    if (cardOutline != null)
                    {
                        cardOutline.enabled = false;
                    }
                    string[] procBorders =
                    {
                        "InnerTop", "InnerBottom", "InnerLeft", "InnerRight",
                        "CornerTL_H", "CornerTL_V", "CornerTR_H", "CornerTR_V",
                        "CornerBL_H", "CornerBL_V", "CornerBR_H", "CornerBR_V"
                    };
                    for (int i = 0; i < procBorders.Length; i++)
                    {
                        Transform bt = cardTf.FindChild(procBorders[i]);
                        if (bt != null)
                        {
                            bt.gameObject.SetActive(false);
                        }
                    }
                }
            }

            // 2. Align & restyle vanilla toggles inside the left half of the Xuan-paper card
            if (togglesRoot != null)
            {
                RectTransform togglesRt = togglesRoot as RectTransform;
                if (togglesRt != null)
                {
                    togglesRt.anchoredPosition = new Vector2(0f, 0f);
                }

                string[] toggleOrder =
                {
                    "BattleTipToggle",
                    "AutoSaveToggle",
                    "AutoBattleToggle",
                    "MusicToggle",
                    "EffectToggle"
                };

                for (int i = 0; i < toggleOrder.Length; i++)
                {
                    Transform tf = togglesRoot.FindChild(toggleOrder[i]);
                    if (tf == null)
                    {
                        continue;
                    }

                    RectTransform trt = tf as RectTransform;
                    if (trt != null)
                    {
                        trt.anchorMin = new Vector2(0.5f, 0.5f);
                        trt.anchorMax = new Vector2(0.5f, 0.5f);
                        trt.pivot = new Vector2(0f, 0.5f);
                        trt.anchoredPosition = new Vector2(-470f, 88f - i * 54f);
                        trt.sizeDelta = new Vector2(260f, 40f);
                    }

                    RestyleVanillaToggle(tf);
                }
            }

            // 3. Build right-column MOD settings once per panel instance
            if (root.FindChild(ModSectionName) == null || _cachedPanel != panel)
            {
                Transform existing = root.FindChild(ModSectionName);
                if (existing != null)
                {
                    UnityEngine.Object.Destroy(existing.gameObject);
                }

                _cachedPanel = panel;
                BuildModSettingsColumn(root, layer, uiFont);
            }

            // 4. Restyle bottom action buttons & hotkey text
            Transform hotKeyTf = root.FindChild("_hotKeySuggestText");
            if (hotKeyTf != null)
            {
                RectTransform hrt = hotKeyTf as RectTransform;
                if (hrt != null)
                {
                    hrt.anchorMin = new Vector2(0.5f, 0.5f);
                    hrt.anchorMax = new Vector2(0.5f, 0.5f);
                    hrt.pivot = new Vector2(0f, 0.5f);
                    hrt.anchoredPosition = new Vector2(-504f, -248f);
                    hrt.sizeDelta = new Vector2(480f, 38f);
                }

                Text ht = hotKeyTf.GetComponent<Text>();
                if (ht != null)
                {
                    ht.alignment = TextAnchor.MiddleLeft;
                    ht.color = ModTheme.IvoryText;
                    ht.fontSize = 18;
                    ht.horizontalOverflow = HorizontalWrapMode.Overflow;
                    ht.verticalOverflow = VerticalWrapMode.Overflow;

                    Outline[] hOutlines = hotKeyTf.GetComponents<Outline>();
                    for (int i = 0; i < hOutlines.Length; i++)
                    {
                        hOutlines[i].effectColor = new Color(0f, 0f, 0f, 0.85f);
                        hOutlines[i].effectDistance = new Vector2(1.2f, -1.2f);
                    }
                }
            }

            UiControlFactory.RestyleActionButton(
                root.FindChild("MenuButton"),
                new Vector2(48f, -248f),
                new Vector2(158f, 58f),
                ModTheme.WalnutNeutral,
                "主菜单");

            UiControlFactory.RestyleActionButton(
                root.FindChild("LoadButton"),
                new Vector2(224f, -248f),
                new Vector2(158f, 58f),
                ModTheme.CeladonAction,
                "读 档");

            UiControlFactory.RestyleActionButton(
                root.FindChild("SaveButton"),
                new Vector2(400f, -248f),
                new Vector2(158f, 58f),
                ModTheme.CinnabarSeal,
                "存 档");

            UiControlFactory.RestyleActionButton(
                root.FindChild("CancelButton"),
                new Vector2(416f, 236f),
                new Vector2(174f, 52f),
                ModTheme.ChromeInk,
                "返回游戏");

            // Keep ConfirmPanel & DebugConsole on top of everything
            Transform confirmTf = root.FindChild("ConfirmPanel");
            if (confirmTf != null)
            {
                confirmTf.SetAsLastSibling();
            }

            if (Plugin.OverrideConfig.EnableGlobalTextScale.Value)
            {
                UiDisplaySettingsService.ApplyToHierarchy(root, 26);

                // Allow action buttons to scale visibly across 标准(24) / 较大(28) / 超大(31)
                string[] actionButtonNames = { "MenuButton", "LoadButton", "SaveButton", "CancelButton" };
                for (int i = 0; i < actionButtonNames.Length; i++)
                {
                    Transform btnTf = root.FindChild(actionButtonNames[i]);
                    if (btnTf != null)
                    {
                        Text btnText = btnTf.GetComponentInChildren<Text>();
                        UiDisplaySettingsService.ApplyToText(btnText, 32, true);
                    }
                }

                // Keep the round bonus footer note compact so it never overflows the right frame border
                if (_roundInfoText != null)
                {
                    UiDisplaySettingsService.ApplyToText(_roundInfoText, 18, true);
                }
            }
        }

        private static void BuildModSettingsColumn(Transform root, int layer, Font uiFont)
        {
            GameObject col = new GameObject(ModSectionName, typeof(RectTransform));
            col.layer = layer;
            col.transform.SetParent(root, false);

            RectTransform colRt = col.GetComponent<RectTransform>();
            colRt.anchorMin = new Vector2(0.5f, 0.5f);
            colRt.anchorMax = new Vector2(0.5f, 0.5f);
            colRt.pivot = new Vector2(0.5f, 0.5f);
            colRt.anchoredPosition = Vector2.zero;
            colRt.sizeDelta = Vector2.zero;

            const float startX = 44f;
            const float labelW = 114f;
            const float pillsW = 304f;

            // Row 0: Global UI Text Scale (标准 / 较大 / 超大)
            UiControlFactory.CreateSegmentedRow(
                col.transform,
                layer,
                "Row_TextScale",
                "文字大小",
                TextScaleLabels,
                uiFont,
                new Vector2(startX, 88f),
                labelW,
                pillsW,
                delegate(int idx)
                {
                    UiDisplaySettingsService.TextScaleMode = idx;
                    AudioManager.Instance.PlayEffect("音效.装备");
                    SyncAllModRows();
                },
                out _textScaleBgs,
                out _textScaleTxts);

            // Row 1: Battle Speed-Up Scale (1x / 3x / 4.5x / 6x)
            UiControlFactory.CreateSegmentedRow(
                col.transform,
                layer,
                "Row_BattleSpeed",
                "战斗倍速",
                BattleSpeedLabels,
                uiFont,
                new Vector2(startX, 34f),
                labelW,
                pillsW,
                delegate(int idx)
                {
                    float chosen = BattleSpeedPresets[idx];
                    Plugin.OverrideConfig.EnableBattleSpeedBoost.Value = chosen > 1.05f;
                    Plugin.OverrideConfig.BattleSpeedUpScale.Value = chosen;
                    AudioManager.Instance.PlayEffect("音效.装备");
                    SyncAllModRows();
                },
                out _speedBgs,
                out _speedTxts);

            // Row 2: Automatic NG+ EXP Boost (关 / 开; multiplier scales automatically by Round)
            UiControlFactory.CreateSegmentedRow(
                col.transform,
                layer,
                "Row_NgPlusExp",
                "周回经验",
                OffOnLabels,
                uiFont,
                new Vector2(startX, -20f),
                labelW,
                pillsW,
                delegate(int idx)
                {
                    Plugin.OverrideConfig.EnableNgPlusExpBoost.Value = (idx == 1);
                    AudioManager.Instance.PlayEffect("音效.装备");
                    SyncAllModRows();
                },
                out _expBgs,
                out _expTxts);

            // Read-only footer note inside MOD column clarifying automatic round scaling
            GameObject noteObj = new GameObject("RoundBonusNote", typeof(RectTransform), typeof(Text));
            noteObj.layer = layer;
            noteObj.transform.SetParent(col.transform, false);
            RectTransform nrt = noteObj.GetComponent<RectTransform>();
            nrt.anchorMin = new Vector2(0.5f, 0.5f);
            nrt.anchorMax = new Vector2(0.5f, 0.5f);
            nrt.pivot = new Vector2(0f, 0.5f);
            nrt.anchoredPosition = new Vector2(startX, -166f);
            nrt.sizeDelta = new Vector2(426f, 28f);
            _roundInfoText = noteObj.GetComponent<Text>();
            _roundInfoText.font = uiFont;
            _roundInfoText.fontSize = 15;
            _roundInfoText.alignment = TextAnchor.MiddleLeft;
            _roundInfoText.color = ModTheme.InkTextSecondary;
            _roundInfoText.horizontalOverflow = HorizontalWrapMode.Overflow;
            _roundInfoText.verticalOverflow = VerticalWrapMode.Overflow;

            // Row 3: Chest Sort & Fast Transfer (关 / 开)
            UiControlFactory.CreateSegmentedRow(
                col.transform,
                layer,
                "Row_ChestSort",
                "箱子排序",
                OffOnLabels,
                uiFont,
                new Vector2(startX, -74f),
                labelW,
                pillsW,
                delegate(int idx)
                {
                    Plugin.OverrideConfig.EnableChestSortAndFastTransfer.Value = (idx == 1);
                    AudioManager.Instance.PlayEffect("音效.装备");
                    SyncAllModRows();
                },
                out _chestBgs,
                out _chestTxts);

            // Row 4: Smart Aoyi Priority & Pin (关 / 开)
            UiControlFactory.CreateSegmentedRow(
                col.transform,
                layer,
                "Row_AoyiPriority",
                "奥义优先",
                OffOnLabels,
                uiFont,
                new Vector2(startX, -128f),
                labelW,
                pillsW,
                delegate(int idx)
                {
                    Plugin.OverrideConfig.EnableAoyiPriorityAndPin.Value = (idx == 1);
                    AudioManager.Instance.PlayEffect("音效.装备");
                    SyncAllModRows();
                },
                out _aoyiBgs,
                out _aoyiTxts);
        }

        private static void SyncAllModRows()
        {
            UiControlFactory.SyncSegmentedSelection(
                _textScaleBgs,
                _textScaleTxts,
                UiDisplaySettingsService.TextScaleMode);

            int speedIdx = 0;
            if (Plugin.OverrideConfig.EnableBattleSpeedBoost.Value)
            {
                float cur = Plugin.OverrideConfig.BattleSpeedUpScale.Value;
                float bestDiff = float.MaxValue;
                for (int i = 0; i < BattleSpeedPresets.Length; i++)
                {
                    float diff = Math.Abs(BattleSpeedPresets[i] - cur);
                    if (diff < bestDiff)
                    {
                        bestDiff = diff;
                        speedIdx = i;
                    }
                }
            }
            UiControlFactory.SyncSegmentedSelection(_speedBgs, _speedTxts, speedIdx);

            UiControlFactory.SyncSegmentedSelection(
                _expBgs,
                _expTxts,
                Plugin.OverrideConfig.EnableNgPlusExpBoost.Value ? 1 : 0);

            if (_roundInfoText != null)
            {
                int round = RuntimeData.Instance != null ? Math.Max(1, RuntimeData.Instance.Round) : 1;
                float activeMult = QualityOfLifePatches.GetNgPlusExpMultiplier();
                float maxMult = Math.Max(1.0f, Plugin.OverrideConfig.NgPlusExpMaxMultiplier.Value);
                _roundInfoText.text = Plugin.OverrideConfig.EnableNgPlusExpBoost.Value
                    ? string.Format("第{0}周目：自动经验×{1:0.0}（周目递增，上限×{2:0.0}）", round, activeMult, maxMult)
                    : string.Format("第{0}周目：周回经验已关闭（原版×1.0）", round);
            }

            UiControlFactory.SyncSegmentedSelection(
                _chestBgs,
                _chestTxts,
                Plugin.OverrideConfig.EnableChestSortAndFastTransfer.Value ? 1 : 0);

            UiControlFactory.SyncSegmentedSelection(
                _aoyiBgs,
                _aoyiTxts,
                Plugin.OverrideConfig.EnableAoyiPriorityAndPin.Value ? 1 : 0);
        }

        private static void RestyleVanillaToggle(Transform toggleTf)
        {
            Toggle toggle = toggleTf.GetComponent<Toggle>();
            Transform bgTf = toggleTf.FindChild("Background");
            Image bgImg = null;

            if (bgTf != null)
            {
                RectTransform bgRt = bgTf as RectTransform;
                if (bgRt != null)
                {
                    bgRt.anchorMin = new Vector2(0f, 0.5f);
                    bgRt.anchorMax = new Vector2(0f, 0.5f);
                    bgRt.pivot = new Vector2(0f, 0.5f);
                    bgRt.anchoredPosition = Vector2.zero;
                    bgRt.sizeDelta = new Vector2(36f, 36f);
                }

                bgImg = bgTf.GetComponent<Image>();
                if (bgImg != null)
                {
                    bgImg.sprite = ModTheme.GetSolidSprite();
                    bgImg.color = (toggle != null && toggle.isOn)
                        ? ModTheme.CheckboxCheckedBg
                        : ModTheme.CheckboxUncheckedBg;
                }

                Outline bgOutline = bgTf.GetComponent<Outline>();
                if (bgOutline == null)
                {
                    bgOutline = bgTf.gameObject.AddComponent<Outline>();
                }
                bgOutline.effectColor = ModTheme.BronzeOuter;
                bgOutline.effectDistance = new Vector2(1.5f, -1.5f);

                Transform checkTf = bgTf.FindChild("Checkmark");
                if (checkTf != null)
                {
                    RectTransform chkRt = checkTf as RectTransform;
                    if (chkRt != null)
                    {
                        chkRt.anchorMin = Vector2.zero;
                        chkRt.anchorMax = Vector2.one;
                        chkRt.offsetMin = new Vector2(2f, 2f);
                        chkRt.offsetMax = new Vector2(-2f, -2f);
                    }

                    Image checkImg = checkTf.GetComponent<Image>();
                    if (checkImg != null)
                    {
                        checkImg.sprite = ModTheme.GetCheckmarkSprite();
                        checkImg.color = ModTheme.IvoryText;
                    }
                }
            }

            if (toggle != null && bgImg != null && toggleTf.FindChild("JyxToggleHooked") == null)
            {
                GameObject marker = new GameObject("JyxToggleHooked");
                marker.transform.SetParent(toggleTf, false);
                Image capturedBg = bgImg;
                toggle.onValueChanged.AddListener(delegate(bool isOn)
                {
                    if (capturedBg != null)
                    {
                        capturedBg.color = isOn ? ModTheme.CheckboxCheckedBg : ModTheme.CheckboxUncheckedBg;
                    }
                });
            }

            Transform labelTf = toggleTf.FindChild("Label");
            if (labelTf != null)
            {
                RectTransform lblRt = labelTf as RectTransform;
                if (lblRt != null)
                {
                    lblRt.anchorMin = new Vector2(0f, 0.5f);
                    lblRt.anchorMax = new Vector2(0f, 0.5f);
                    lblRt.pivot = new Vector2(0f, 0.5f);
                    lblRt.anchoredPosition = new Vector2(48f, 0f);
                    lblRt.sizeDelta = new Vector2(210f, 42f);
                }

                Text labelText = labelTf.GetComponent<Text>();
                if (labelText != null)
                {
                    labelText.color = ModTheme.InkTextPrimary;
                    labelText.alignment = TextAnchor.MiddleLeft;
                    labelText.fontSize = 21;
                    labelText.horizontalOverflow = HorizontalWrapMode.Overflow;
                    labelText.verticalOverflow = VerticalWrapMode.Overflow;
                }

                // Remove heavy dark outlines meant for white-on-snow text so dark ink stays crisp on Xuan paper
                Outline[] outlines = labelTf.GetComponents<Outline>();
                for (int i = 0; i < outlines.Length; i++)
                {
                    outlines[i].enabled = false;
                }

                Shadow[] shadows = labelTf.GetComponents<Shadow>();
                for (int i = 0; i < shadows.Length; i++)
                {
                    shadows[i].enabled = false;
                }
            }
        }

        private static Font ResolveGameFont(Transform togglesRoot)
        {
            if (togglesRoot != null)
            {
                Text t = togglesRoot.GetComponentInChildren<Text>();
                if (t != null && t.font != null)
                {
                    return t.font;
                }
            }

            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }
    }
}
