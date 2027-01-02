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
    /// World A (宋版書閣 · 宣紙墨韻) Auto-Dice Roller for RollRoleUI:
    /// - Keeps the vanilla dice button intact (1-roll reflex untouched).
    /// - Adds a compact woodblock pill "自动摇点" beside the dice button.
    /// - Opens a 980x560 two-column Xuan-paper modal:
    ///   * Left column (Plan 2): 10-stat table with exact [base, base+40] range, -/+ target steppers, status/超上限 guard.
    ///   * Right column (Plan 3): Top 3 kept candidates with 1-click "采用" directly onto RollRoleUI.makeRole.
    /// </summary>
    [HarmonyPatch]
    internal static class AutoDiceRollerPatches
    {
        private static readonly FieldInfo MakeRoleField = AccessTools.Field(typeof(RollRoleUI), "makeRole");
        private static readonly int[] AttemptPresets = { 1000, 5000, 20000 };

        private const string PillObjectName = "JyxMod_AutoDicePill";
        private const string ModalCanvasName = "JyxMod_AutoDiceModalCanvas";

        private static int[] _baseStats = new int[AutoDiceRollerLogic.StatCount];
        private static int[] _targets = CreateDefaultTargets();
        private static AutoDiceMatchMode _matchMode = AutoDiceMatchMode.All;
        private static int _attemptPresetIndex = 1; // 5000
        private static AutoDiceSimulationResult _lastResult;
        private static bool _diceStageEntered;
        private static bool _hidButtonsForItemMenu;

        private static GameObject _modalCanvas;
        private static Text[] _curValueTexts;
        private static Text[] _rangeTexts;
        private static Text[] _targetTexts;
        private static Text[] _statusTexts;
        private static Text _modeAllText;
        private static Text _modeAnyText;
        private static Text _attemptLimitText;
        private static Text _summaryText;
        private static GameObject[] _candidateCards;
        private static Image[] _candidateBorders;
        private static Text[] _candidateTitles;
        private static Text[] _candidatePrimaryTexts;
        private static Text[] _candidateSecondaryTexts;
        private static Button[] _candidateApplyBtns;

        private static int[] CreateDefaultTargets()
        {
            int[] arr = new int[AutoDiceRollerLogic.StatCount];
            for (int i = 0; i < arr.Length; i++) arr[i] = -1;
            return arr;
        }

        private static int GetRoleStat(Role role, string key)
        {
            if (role == null) return 0;
            switch (key)
            {
                case "wuxing": return role.wuxing;
                case "bili": return role.bili;
                case "shenfa": return role.shenfa;
                case "fuyuan": return role.fuyuan;
                case "gengu": return role.gengu;
                case "dingli": return role.dingli;
                case "quanzhang": return role.quanzhang;
                case "jianfa": return role.jianfa;
                case "daofa": return role.daofa;
                case "qimen": return role.qimen;
                default: return 0;
            }
        }

        private static void SetRoleStat(Role role, string key, int value)
        {
            if (role == null) return;
            switch (key)
            {
                case "wuxing": role.wuxing = value; break;
                case "bili": role.bili = value; break;
                case "shenfa": role.shenfa = value; break;
                case "fuyuan": role.fuyuan = value; break;
                case "gengu": role.gengu = value; break;
                case "dingli": role.dingli = value; break;
                case "quanzhang": role.quanzhang = value; break;
                case "jianfa": role.jianfa = value; break;
                case "daofa": role.daofa = value; break;
                case "qimen": role.qimen = value; break;
            }
        }

        private static Font ResolveFont(RollRoleUI ui)
        {
            if (ui != null && ui.rolePanelObj != null)
            {
                Text[] texts = ui.rolePanelObj.GetComponentsInChildren<Text>(true);
                for (int i = 0; i < texts.Length; i++)
                {
                    if (texts[i] != null && texts[i].font != null) return texts[i].font;
                }
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RollRoleUI), "MakeBeginningCondition")]
        private static void CaptureBaseStatsPostfix(RollRoleUI __instance)
        {
            if (__instance == null || MakeRoleField == null) return;
            Role role = MakeRoleField.GetValue(__instance) as Role;
            if (role == null) return;

            for (int i = 0; i < AutoDiceRollerLogic.StatCount; i++)
            {
                _baseStats[i] = GetRoleStat(role, AutoDiceRollerLogic.StatKeys[i]);
            }
            _lastResult = null;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RollRoleUI), "ShowBeginningCondition")]
        private static void EnsurePillPostfix(RollRoleUI __instance)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableAutoDiceRoller.Value
                || __instance.RoleResetButtonObj == null)
            {
                return;
            }

            _diceStageEntered = true;
            _hidButtonsForItemMenu = false;
            EnsureAutoDicePill(__instance);
            if (_modalCanvas != null && _modalCanvas.activeSelf)
            {
                RefreshModal(__instance);
            }
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(RollRoleUI), "Update")]
        private static void EscapeCloseModalPostfix(RollRoleUI __instance)
        {
            if (_modalCanvas != null && _modalCanvas.activeSelf && Input.GetKeyDown(KeyCode.Escape))
            {
                _modalCanvas.SetActive(false);
            }

            // Hide dice/confirm/auto-dice buttons while RollRoleUI's ItemMenu overlay is open
            // so the green checkmark never overlaps "排序：名称" and clicks cannot leak through.
            if (!_diceStageEntered || __instance == null || __instance.rolePanel == null)
            {
                return;
            }

            GameObject itemMenuObj = __instance.rolePanel.ItemMenuObj;
            bool menuOpen = itemMenuObj != null && itemMenuObj.activeInHierarchy;
            if (menuOpen == _hidButtonsForItemMenu)
            {
                return;
            }

            _hidButtonsForItemMenu = menuOpen;
            if (__instance.RoleResetButtonObj != null)
            {
                __instance.RoleResetButtonObj.SetActive(!menuOpen);
            }
            if (__instance.RoleConfirmButtonObj != null)
            {
                __instance.RoleConfirmButtonObj.SetActive(!menuOpen);
            }
            if (__instance.RoleResetButtonObj != null && __instance.RoleResetButtonObj.transform.parent != null)
            {
                Transform pill = __instance.RoleResetButtonObj.transform.parent.FindChild(PillObjectName);
                if (pill != null)
                {
                    pill.gameObject.SetActive(!menuOpen);
                }
            }
        }

        private static void EnsureAutoDicePill(RollRoleUI ui)
        {
            Transform parent = ui.RoleResetButtonObj.transform.parent;
            if (parent == null) return;

            Transform existing = parent.FindChild(PillObjectName);
            if (existing != null)
            {
                existing.gameObject.SetActive(ui.RoleResetButtonObj.activeSelf);
                return;
            }

            Font font = ResolveFont(ui);
            RectTransform diceRt = ui.RoleResetButtonObj.GetComponent<RectTransform>();

            GameObject go = new GameObject(PillObjectName);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            if (diceRt != null)
            {
                rt.anchorMin = diceRt.anchorMin;
                rt.anchorMax = diceRt.anchorMax;
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = diceRt.anchoredPosition + new Vector2(68f, 6f);
            }
            else
            {
                rt.anchorMin = new Vector2(0f, 0f);
                rt.anchorMax = new Vector2(0f, 0f);
                rt.pivot = new Vector2(0f, 0.5f);
                rt.anchoredPosition = new Vector2(120f, 44f);
            }
            rt.sizeDelta = new Vector2(118f, 38f);

            AddBorderedImage(rt, ModTheme.ChromeInk, ModTheme.BronzeOuter, ModTheme.GoldInner);
            Image hitImg = go.GetComponent<Image>();
            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = hitImg;

            RollRoleUI captured = ui;
            btn.onClick.AddListener(delegate
            {
                OpenModal(captured);
            });

            RectTransform lblRt = CreateRect("Label", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddText(lblRt, font, 16, ModTheme.IvoryText, TextAnchor.MiddleCenter, "自动摇点");
        }

        private static void OpenModal(RollRoleUI ui)
        {
            if (_modalCanvas == null)
            {
                BuildModal(ui);
            }
            _modalCanvas.SetActive(true);
            RefreshModal(ui);
        }

        private static RectTransform CreateRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private static Image AddSolid(RectTransform rt, Color color)
        {
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = color;
            return img;
        }

        private static void AddBorderedImage(RectTransform rt, Color bg, Color outer, Color inner)
        {
            AddSolid(rt, outer);
            RectTransform mid = CreateRect("Inner", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f));
            AddSolid(mid, inner);
            RectTransform fill = CreateRect("Fill", mid, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-2f, -2f));
            AddSolid(fill, bg);
        }

        private static Text AddText(RectTransform rt, Font font, int fontSize, Color color, TextAnchor align, string value)
        {
            Text t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.color = color;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            t.text = value ?? string.Empty;
            return t;
        }

        private static Button AddButton(RectTransform parent, Font font, string label, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, Color bgColor, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform rt = CreateRect("Btn_" + label, parent, anchorMin, anchorMax, pivot, pos, size);
            Image bg = AddSolid(rt, bgColor);
            Button b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = bg;
            if (onClick != null) b.onClick.AddListener(onClick);
            RectTransform lt = CreateRect("Lbl", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddText(lt, font, fontSize, ModTheme.IvoryText, TextAnchor.MiddleCenter, label);
            return b;
        }

        private static void BuildModal(RollRoleUI ui)
        {
            Font font = ResolveFont(ui);
            _modalCanvas = new GameObject(ModalCanvasName);
            Canvas canvas = _modalCanvas.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;

            CanvasScaler scaler = _modalCanvas.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;
            _modalCanvas.AddComponent<GraphicRaycaster>();

            // Scrim
            RectTransform scrim = CreateRect("Scrim", _modalCanvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image scrimImg = AddSolid(scrim, new Color(0.08f, 0.06f, 0.04f, 0.68f));
            Button scrimBtn = scrim.gameObject.AddComponent<Button>();
            scrimBtn.targetGraphic = scrimImg;
            scrimBtn.onClick.AddListener(delegate { _modalCanvas.SetActive(false); });

            // Main Modal (980 x 560)
            RectTransform modal = CreateRect("Modal", _modalCanvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980f, 560f));
            AddBorderedImage(modal, ModTheme.XuanPaper, ModTheme.BronzeOuter, ModTheme.GoldInner);

            // Title & Close
            RectTransform titleRt = CreateRect("Title", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(26f, -14f), new Vector2(-120f, 32f));
            AddText(titleRt, font, 21, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, "自动摇点 · 理论范围与上位 3 候选");

            AddButton(modal, font, "×", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(36f, 32f), ModTheme.WalnutNeutral, 18, delegate
            {
                _modalCanvas.SetActive(false);
            });

            RectTransform div = CreateRect("TopDiv", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -52f), new Vector2(-48f, 2f));
            AddSolid(div, ModTheme.BronzeOuter);

            // ==================== LEFT COLUMN: 10-Stat Table (x=24, w=556) ====================
            RectTransform leftHdr = CreateRect("LeftHeader", modal, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -64f), new Vector2(556f, 28f));
            AddSolid(leftHdr, ModTheme.BronzeOuter);
            AddText(CreateRect("H0", leftHdr, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(10f, 0f), new Vector2(68f, 0f)), font, 13, ModTheme.IvoryText, TextAnchor.MiddleLeft, "能力");
            AddText(CreateRect("H1", leftHdr, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(78f, 0f), new Vector2(62f, 0f)), font, 13, ModTheme.IvoryText, TextAnchor.MiddleCenter, "当前");
            AddText(CreateRect("H2", leftHdr, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(142f, 0f), new Vector2(126f, 0f)), font, 13, ModTheme.IvoryText, TextAnchor.MiddleCenter, "理论范围(低～高)");
            AddText(CreateRect("H3", leftHdr, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(276f, 0f), new Vector2(150f, 0f)), font, 13, ModTheme.IvoryText, TextAnchor.MiddleCenter, "目标下限");
            AddText(CreateRect("H4", leftHdr, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(436f, 0f), new Vector2(110f, 0f)), font, 13, ModTheme.IvoryText, TextAnchor.MiddleCenter, "判定");

            _curValueTexts = new Text[AutoDiceRollerLogic.StatCount];
            _rangeTexts = new Text[AutoDiceRollerLogic.StatCount];
            _targetTexts = new Text[AutoDiceRollerLogic.StatCount];
            _statusTexts = new Text[AutoDiceRollerLogic.StatCount];

            for (int i = 0; i < AutoDiceRollerLogic.StatCount; i++)
            {
                int idx = i;
                RectTransform row = CreateRect("Row_" + i, modal, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -94f - i * 36f), new Vector2(556f, 34f));
                AddSolid(row, (i % 2 == 0) ? new Color(0.84f, 0.78f, 0.67f, 0.55f) : new Color(0.90f, 0.85f, 0.75f, 0.35f));

                AddText(CreateRect("Name", row, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(64f, 0f)), font, 14, ModTheme.InkTextPrimary, TextAnchor.MiddleLeft, AutoDiceRollerLogic.StatLabels[i]);
                _curValueTexts[i] = AddText(CreateRect("Cur", row, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(78f, 0f), new Vector2(62f, 0f)), font, 14, ModTheme.InkTextPrimary, TextAnchor.MiddleCenter, "0");
                _rangeTexts[i] = AddText(CreateRect("Rng", row, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(142f, 0f), new Vector2(126f, 0f)), font, 13, ModTheme.InkTextSecondary, TextAnchor.MiddleCenter, "0～40");

                // - / value / + steppers (right-click/Shift feel via ±5 button option)
                AddButton(row, font, "-", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(276f, 0f), new Vector2(26f, 24f), ModTheme.WalnutNeutral, 15, delegate
                {
                    AdjustTarget(idx, -1, ui);
                });
                _targetTexts[i] = AddText(CreateRect("Tgt", row, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(304f, 0f), new Vector2(66f, 0f)), font, 13, ModTheme.InkTextPrimary, TextAnchor.MiddleCenter, "不限");
                AddButton(row, font, "+", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(372f, 0f), new Vector2(26f, 24f), ModTheme.WalnutNeutral, 15, delegate
                {
                    AdjustTarget(idx, 1, ui);
                });
                AddButton(row, font, "+5", new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(401f, 0f), new Vector2(30f, 24f), new Color(0.36f, 0.28f, 0.20f, 0.94f), 11, delegate
                {
                    AdjustTarget(idx, 5, ui);
                });

                _statusTexts[i] = AddText(CreateRect("Stat", row, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(436f, 0f), new Vector2(110f, 0f)), font, 13, ModTheme.InkTextSecondary, TextAnchor.MiddleCenter, "—");
            }

            // Bottom control bar under left column
            RectTransform modeAllBtnRt = CreateRect("ModeAll", modal, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 66f), new Vector2(138f, 28f));
            Button modeAllBtn = modeAllBtnRt.gameObject.AddComponent<Button>();
            modeAllBtn.targetGraphic = AddSolid(modeAllBtnRt, ModTheme.XuanPaperSub);
            _modeAllText = AddText(CreateRect("Lbl", modeAllBtnRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), font, 12, ModTheme.InkTextPrimary, TextAnchor.MiddleCenter, "● 全部满足 (AND)");
            modeAllBtn.onClick.AddListener(delegate { _matchMode = AutoDiceMatchMode.All; RefreshModal(ui); });

            RectTransform modeAnyBtnRt = CreateRect("ModeAny", modal, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(168f, 66f), new Vector2(132f, 28f));
            Button modeAnyBtn = modeAnyBtnRt.gameObject.AddComponent<Button>();
            modeAnyBtn.targetGraphic = AddSolid(modeAnyBtnRt, ModTheme.XuanPaperSub);
            _modeAnyText = AddText(CreateRect("Lbl", modeAnyBtnRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), font, 12, ModTheme.InkTextSecondary, TextAnchor.MiddleCenter, "○ 任一满足 (OR)");
            modeAnyBtn.onClick.AddListener(delegate { _matchMode = AutoDiceMatchMode.Any; RefreshModal(ui); });

            RectTransform limBtnRt = CreateRect("AttemptLimit", modal, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(308f, 66f), new Vector2(146f, 28f));
            Button limBtn = limBtnRt.gameObject.AddComponent<Button>();
            limBtn.targetGraphic = AddSolid(limBtnRt, ModTheme.XuanPaperSub);
            _attemptLimitText = AddText(CreateRect("Lbl", limBtnRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero), font, 12, ModTheme.InkTextPrimary, TextAnchor.MiddleCenter, "上限: 5000 次");
            limBtn.onClick.AddListener(delegate
            {
                _attemptPresetIndex = (_attemptPresetIndex + 1) % AttemptPresets.Length;
                RefreshModal(ui);
            });

            AddButton(modal, font, "开始自动摇点", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(24f, 16f), new Vector2(190f, 40f), ModTheme.CinnabarSeal, 16, delegate
            {
                RunSimulation(ui);
            });
            AddButton(modal, font, "清空条件", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(226f, 16f), new Vector2(118f, 40f), ModTheme.WalnutNeutral, 14, delegate
            {
                _targets = CreateDefaultTargets();
                _lastResult = null;
                RefreshModal(ui);
            });

            _summaryText = AddText(CreateRect("Summary", modal, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(358f, 16f), new Vector2(224f, 40f)), font, 12, ModTheme.InkTextSecondary, TextAnchor.MiddleLeft, "设定目标后点击开始");

            // ==================== RIGHT COLUMN: Top 3 Kept Candidates (x=600, w=356) ====================
            AddText(CreateRect("RightHdr", modal, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(600f, -64f), new Vector2(356f, 26f)), font, 15, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, "上位 3 候选（点击「采用」立即生效）");

            _candidateCards = new GameObject[AutoDiceRollerLogic.MaxKeptCandidates];
            _candidateBorders = new Image[AutoDiceRollerLogic.MaxKeptCandidates];
            _candidateTitles = new Text[AutoDiceRollerLogic.MaxKeptCandidates];
            _candidatePrimaryTexts = new Text[AutoDiceRollerLogic.MaxKeptCandidates];
            _candidateSecondaryTexts = new Text[AutoDiceRollerLogic.MaxKeptCandidates];
            _candidateApplyBtns = new Button[AutoDiceRollerLogic.MaxKeptCandidates];

            for (int c = 0; c < AutoDiceRollerLogic.MaxKeptCandidates; c++)
            {
                int slot = c;
                RectTransform card = CreateRect("Cand_" + c, modal, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(600f, -96f - c * 136f), new Vector2(356f, 124f));
                _candidateBorders[c] = AddSolid(card, ModTheme.BronzeOuter);
                RectTransform inner = CreateRect("Inner", card, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f));
                AddSolid(inner, ModTheme.IvoryText);
                _candidateCards[c] = card.gameObject;

                _candidateTitles[c] = AddText(CreateRect("Title", inner, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -10f), new Vector2(-106f, 24f)), font, 14, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, "第 " + (c + 1) + " 候选（待执行）");
                _candidatePrimaryTexts[c] = AddText(CreateRect("Pri", inner, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f), new Vector2(12f, -38f), new Vector2(-24f, 40f)), font, 13, ModTheme.InkTextPrimary, TextAnchor.UpperLeft, "—");
                _candidateSecondaryTexts[c] = AddText(CreateRect("Sec", inner, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 0f), new Vector2(12f, 10f), new Vector2(-24f, 34f)), font, 11, ModTheme.InkTextSecondary, TextAnchor.LowerLeft, string.Empty);

                _candidateApplyBtns[c] = AddButton(inner, font, "采用", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-10f, -8f), new Vector2(72f, 30f), ModTheme.CeladonAction, 14, delegate
                {
                    ApplyCandidate(slot, ui);
                });
            }

            AddText(CreateRect("Note", modal, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(600f, 18f), new Vector2(356f, 38f)), font, 11, ModTheme.InkTextSecondary, TextAnchor.MiddleLeft, "※ 完全遵循原作随机公式（+10×3、+1×10 共40点）；\n   仅自动化摇点，不修改上限与概率。");
        }

        private static void AdjustTarget(int idx, int delta, RollRoleUI ui)
        {
            int cur = _targets[idx];
            int minBase = _baseStats[idx];
            int maxAllowed = minBase + AutoDiceRollerLogic.TotalBonusPool;

            if (cur < 0)
            {
                if (delta > 0) _targets[idx] = Math.Min(maxAllowed, minBase + Math.Max(5, delta));
            }
            else
            {
                int next = cur + delta;
                if (next < minBase) _targets[idx] = -1;
                else _targets[idx] = Math.Min(maxAllowed + 5, next); // allow stepping slightly above to visibly demonstrate 超上限 warning
            }
            RefreshModal(ui);
        }

        private static void RunSimulation(RollRoleUI ui)
        {
            int limit = AttemptPresets[_attemptPresetIndex];
            _lastResult = AutoDiceRollerLogic.Simulate(
                _baseStats,
                _targets,
                _matchMode,
                limit,
                new System.Random(Environment.TickCount));
            RefreshModal(ui);
        }

        private static void ApplyCandidate(int slot, RollRoleUI ui)
        {
            if (_lastResult == null || slot < 0 || slot >= _lastResult.TopCandidates.Count) return;
            Role role = ui != null && MakeRoleField != null ? MakeRoleField.GetValue(ui) as Role : null;
            if (role == null) return;

            AutoDiceCandidate cand = _lastResult.TopCandidates[slot];
            for (int i = 0; i < AutoDiceRollerLogic.StatCount; i++)
            {
                SetRoleStat(role, AutoDiceRollerLogic.StatKeys[i], cand.Stats[i]);
            }

            if (ui.rolePanel != null)
            {
                ui.rolePanel.Show(role);
            }
            _modalCanvas.SetActive(false);
        }

        private static void RefreshModal(RollRoleUI ui)
        {
            Role role = ui != null && MakeRoleField != null ? MakeRoleField.GetValue(ui) as Role : null;

            for (int i = 0; i < AutoDiceRollerLogic.StatCount; i++)
            {
                int curVal = role != null ? GetRoleStat(role, AutoDiceRollerLogic.StatKeys[i]) : _baseStats[i];
                int minV = _baseStats[i];
                int maxV = minV + AutoDiceRollerLogic.TotalBonusPool;
                int tgt = _targets[i];

                _curValueTexts[i].text = curVal.ToString();
                _rangeTexts[i].text = string.Format("{0} ～ {1}", minV, maxV);
                _targetTexts[i].text = tgt < 0 ? "不限" : string.Format("≥ {0}", tgt);

                if (tgt < 0)
                {
                    _statusTexts[i].text = "—";
                    _statusTexts[i].color = ModTheme.InkTextSecondary;
                }
                else if (AutoDiceRollerLogic.IsTargetImpossible(minV, tgt))
                {
                    _statusTexts[i].text = "超上限";
                    _statusTexts[i].color = ModTheme.CinnabarHeading;
                }
                else if (curVal >= tgt)
                {
                    _statusTexts[i].text = "已达";
                    _statusTexts[i].color = ModTheme.CeladonAction;
                }
                else
                {
                    _statusTexts[i].text = "未达";
                    _statusTexts[i].color = ModTheme.CinnabarHeading;
                }
            }

            _modeAllText.text = _matchMode == AutoDiceMatchMode.All ? "● 全部满足 (AND)" : "○ 全部满足 (AND)";
            _modeAllText.color = _matchMode == AutoDiceMatchMode.All ? ModTheme.CinnabarHeading : ModTheme.InkTextSecondary;
            _modeAnyText.text = _matchMode == AutoDiceMatchMode.Any ? "● 任一满足 (OR)" : "○ 任一满足 (OR)";
            _modeAnyText.color = _matchMode == AutoDiceMatchMode.Any ? ModTheme.CinnabarHeading : ModTheme.InkTextSecondary;
            _attemptLimitText.text = string.Format("上限: {0} 次", AttemptPresets[_attemptPresetIndex]);

            if (_lastResult == null)
            {
                _summaryText.text = "设定目标后点击「开始自动摇点」";
                _summaryText.color = ModTheme.InkTextSecondary;
            }
            else if (_lastResult.MatchedExact)
            {
                _summaryText.text = string.Format("达成！共摇 {0} 次即命中", _lastResult.TotalAttempts);
                _summaryText.color = ModTheme.CeladonAction;
            }
            else
            {
                _summaryText.text = string.Format("已摇 {0} 次，未全中（已留上位3）", _lastResult.TotalAttempts);
                _summaryText.color = ModTheme.CinnabarHeading;
            }

            for (int c = 0; c < AutoDiceRollerLogic.MaxKeptCandidates; c++)
            {
                if (_lastResult == null || c >= _lastResult.TopCandidates.Count)
                {
                    _candidateBorders[c].color = ModTheme.BronzeOuter;
                    _candidateTitles[c].text = string.Format("第 {0} 候选（待执行）", c + 1);
                    _candidateTitles[c].color = ModTheme.InkTextSecondary;
                    _candidatePrimaryTexts[c].text = "—";
                    _candidateSecondaryTexts[c].text = string.Empty;
                    _candidateApplyBtns[c].interactable = false;
                    continue;
                }

                AutoDiceCandidate cand = _lastResult.TopCandidates[c];
                _candidateBorders[c].color = cand.ExactMatch ? ModTheme.CeladonAction : ModTheme.BronzeOuter;
                _candidateTitles[c].text = cand.ExactMatch
                    ? string.Format("第 {0} 候选 (#{1}·达成)", c + 1, cand.AttemptIndex)
                    : string.Format("第 {0} 候选 (#{1}·{2}/{3})", c + 1, cand.AttemptIndex, cand.MatchedCount, cand.ActiveTargetCount);
                _candidateTitles[c].color = cand.ExactMatch ? ModTheme.CeladonAction : ModTheme.CinnabarHeading;

                List<string> focus = new List<string>();
                List<string> rest = new List<string>();
                for (int i = 0; i < AutoDiceRollerLogic.StatCount; i++)
                {
                    string lbl = AutoDiceRollerLogic.StatLabels[i];
                    if (_targets[i] >= 0)
                    {
                        focus.Add(string.Format("{0} {1}(+{2})", lbl, cand.Stats[i], cand.Deltas[i]));
                    }
                    else
                    {
                        rest.Add(string.Format("{0}{1}", lbl, cand.Stats[i]));
                    }
                }
                if (focus.Count == 0)
                {
                    for (int i = 0; i < 4; i++) focus.Add(string.Format("{0} {1}(+{2})", AutoDiceRollerLogic.StatLabels[i], cand.Stats[i], cand.Deltas[i]));
                    rest.Clear();
                    for (int i = 4; i < AutoDiceRollerLogic.StatCount; i++) rest.Add(string.Format("{0}{1}", AutoDiceRollerLogic.StatLabels[i], cand.Stats[i]));
                }

                _candidatePrimaryTexts[c].text = string.Join("  |  ", focus.ToArray());
                _candidateSecondaryTexts[c].text = "他: " + string.Join(" / ", rest.ToArray());
                _candidateApplyBtns[c].interactable = true;
            }
        }
    }
}
