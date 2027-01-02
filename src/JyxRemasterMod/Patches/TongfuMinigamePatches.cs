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
    /// Plan 3 Unified World A (宋版書閣 · 宣紙墨韻) HUD for 同福客栈 minigames:
    /// - 佟湘玉 轻功 (DodgeUI): live stopwatch, 0..23s scale bar with 5/10/14/17/20/23s ticks,
    ///   and idle-only pre-run Xuan-paper reward preview with _tfkz acquired status.
    /// - 白展堂 葵花点穴手 (WhacAMole): live 30s countdown scale bar (10/20/30s ticks),
    ///   live score & loot counter, and unobtrusive bottom-left _tfkz unique checklist.
    /// </summary>
    [HarmonyPatch]
    internal static class TongfuMinigamePatches
    {
        private static readonly FieldInfo DodgeFlagField = AccessTools.Field(typeof(DodgeUI), "flag");
        private static readonly FieldInfo DodgeStartTimeField = AccessTools.Field(typeof(DodgeUI), "startTime");

        private static readonly FieldInfo MoleFlagField = AccessTools.Field(typeof(WhacAMole), "flag");
        private static readonly FieldInfo MoleStartTimeField = AccessTools.Field(typeof(WhacAMole), "startTime");
        private static readonly FieldInfo MolePointField = AccessTools.Field(typeof(WhacAMole), "point");
        private static readonly FieldInfo MoleItemsField = AccessTools.Field(typeof(WhacAMole), "items");

        private const string DodgeCanvasName = "JyxMod_TongfuDodgeCanvas";
        private const string MoleCanvasName = "JyxMod_TongfuMoleCanvas";

        private static readonly Color GoldTierFill = new Color(0.722f, 0.514f, 0.165f, 0.98f);

        // Cached Dodge UI refs
        private static GameObject _dodgeCanvas;
        private static GameObject _dodgePreviewCard;
        private static Text _dodgePreviewFoot;
        private static Text _dodgeTimerText;
        private static Text _dodgeTierStatusText;
        private static RectTransform _dodgeBarFill;
        private static float _dodgeBarWidth;
        private static Text[] _dodgeTierRowTexts;
        private static bool _dodgeLastRunning;

        // Cached WhacAMole UI refs
        private static GameObject _moleCanvas;
        private static Text _moleTimerText;
        private static Text _moleScoreText;
        private static RectTransform _moleBarFill;
        private static float _moleBarWidth;
        private static Text _moleLootListText;
        private static Text _moleProgressText;
        private static string _moleLastTfkz;

        private static Font ResolveGameFont(GameObject dialogPanel)
        {
            if (dialogPanel != null)
            {
                Transform ct = dialogPanel.transform.FindChild("ContentText");
                if (ct != null)
                {
                    Text t = ct.GetComponent<Text>();
                    if (t != null && t.font != null) return t.font;
                }
            }
            return Resources.GetBuiltinResource<Font>("Arial.ttf");
        }

        private static string GetCurrentTfkz()
        {
            if (RuntimeData.Instance == null || RuntimeData.Instance.KeyValues == null)
            {
                return string.Empty;
            }
            string val;
            return RuntimeData.Instance.KeyValues.TryGetValue("_tfkz", out val) ? val : string.Empty;
        }

        private static GameObject CreateOverlayCanvas(string name)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            cg.interactable = false;
            cg.blocksRaycasts = false;

            return go;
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

        private static Image AddSolidImage(RectTransform rt, Color color)
        {
            Image img = rt.gameObject.AddComponent<Image>();
            img.sprite = ModTheme.GetSolidSprite();
            img.color = color;
            return img;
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
            t.text = value ?? string.Empty;
            return t;
        }

        private static void AddBorderedPanel(RectTransform rt, Color bg, Color outerBorder, Color innerBorder)
        {
            AddSolidImage(rt, outerBorder);
            RectTransform mid = CreateRect("InnerBorder", rt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-4f, -4f));
            AddSolidImage(mid, innerBorder);
            RectTransform fill = CreateRect("BgFill", mid, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-2f, -2f));
            AddSolidImage(fill, bg);
        }

        // =====================================================================
        // 1. 佟湘玉・轻功 (DodgeUI)
        // =====================================================================
        [HarmonyPostfix]
        [HarmonyPatch(typeof(DodgeUI), "Start")]
        private static void DodgeStartPostfix(DodgeUI __instance)
        {
            if (__instance == null
                || __instance.type != 0
                || !Plugin.OverrideConfig.EnableTongfuMinigameUi.Value)
            {
                return;
            }

            EnsureDodgeUi(__instance);
            RefreshDodgePreview();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(DodgeUI), "Update")]
        private static void DodgeUpdatePostfix(DodgeUI __instance)
        {
            if (__instance == null
                || __instance.type != 0
                || !Plugin.OverrideConfig.EnableTongfuMinigameUi.Value)
            {
                return;
            }

            if (_dodgeCanvas == null)
            {
                EnsureDodgeUi(__instance);
                RefreshDodgePreview();
            }

            bool isRunning = DodgeFlagField != null && (bool)DodgeFlagField.GetValue(__instance);
            if (_dodgePreviewCard != null && isRunning != _dodgeLastRunning)
            {
                _dodgePreviewCard.SetActive(!isRunning);
                _dodgeLastRunning = isRunning;
            }

            if (!isRunning)
            {
                return;
            }

            float startTime = DodgeStartTimeField != null ? (float)DodgeStartTimeField.GetValue(null) : Time.time;
            float elapsed = Mathf.Max(0f, Time.time - startTime);
            UpdateDodgeHud(elapsed);
        }

        private static void EnsureDodgeUi(DodgeUI instance)
        {
            if (_dodgeCanvas != null)
            {
                UnityEngine.Object.Destroy(_dodgeCanvas);
                _dodgeCanvas = null;
            }

            Font font = ResolveGameFont(instance.dialogPanel);
            _dodgeCanvas = CreateOverlayCanvas(DodgeCanvasName);
            _dodgeLastRunning = false;

            // --- Top Woodblock Timer + Scale Bar (720 x 78) ---
            RectTransform hud = CreateRect(
                "DodgeTopHud",
                _dodgeCanvas.transform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -12f),
                new Vector2(740f, 80f));
            AddBorderedPanel(hud, ModTheme.ChromeInk, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform timerRt = CreateRect("TimerText", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(150f, 32f));
            _dodgeTimerText = AddText(timerRt, font, 22, ModTheme.IvoryText, TextAnchor.MiddleLeft, "0.0 秒");

            RectTransform statusRt = CreateRect("StatusText", hud, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -8f), new Vector2(-175f, 32f));
            _dodgeTierStatusText = AddText(statusRt, font, 15, ModTheme.ParchmentMutedText, TextAnchor.MiddleRight, "点击开始轻功修炼  |  5秒起有奖");

            // Segmented scale track
            _dodgeBarWidth = 700f;
            RectTransform track = CreateRect("ScaleTrack", hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(_dodgeBarWidth, 14f));
            AddSolidImage(track, ModTheme.TrackBackground);

            _dodgeBarFill = CreateRect("ScaleFill", track, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 0f));
            AddSolidImage(_dodgeBarFill, ModTheme.CeladonAction);

            // Tick marks at 5 / 10 / 14 / 17 / 20 / 23s
            for (int i = 0; i < TongfuMinigameLogic.DodgeScaleTicks.Length; i++)
            {
                int sec = TongfuMinigameLogic.DodgeScaleTicks[i];
                float x = (sec / TongfuMinigameLogic.DodgeMaxGaugeSeconds) * _dodgeBarWidth;
                RectTransform tick = CreateRect("Tick_" + sec, track, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(2f, 4f));
                AddSolidImage(tick, ModTheme.GoldInner);

                RectTransform lbl = CreateRect("TickLbl_" + sec, hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-_dodgeBarWidth * 0.5f + x, 5f), new Vector2(44f, 16f));
                AddText(lbl, font, 12, ModTheme.ParchmentMutedText, TextAnchor.MiddleCenter, sec + "s");
            }

            // --- Idle-only Pre-Start Xuan-Paper Reward Card (Right-bottom corner, non-blocking) ---
            RectTransform card = CreateRect(
                "DodgePreviewCard",
                _dodgeCanvas.transform,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 18f),
                new Vector2(740f, 214f));
            AddBorderedPanel(card, ModTheme.XuanPaper, ModTheme.BronzeOuter, ModTheme.GoldInner);
            _dodgePreviewCard = card.gameObject;

            RectTransform headRt = CreateRect("CardHeader", card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(-32f, 26f));
            AddText(headRt, font, 16, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, "同福客栈・轻功奖励一览（开始后自动隐藏）");

            _dodgeTierRowTexts = new Text[TongfuMinigameLogic.DodgeTiers.Length];
            for (int i = 0; i < TongfuMinigameLogic.DodgeTiers.Length; i++)
            {
                RectTransform rowRt = CreateRect("TierRow_" + i, card, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f - i * 24f), new Vector2(-32f, 22f));
                _dodgeTierRowTexts[i] = AddText(rowRt, font, 13, ModTheme.InkTextPrimary, TextAnchor.MiddleLeft, string.Empty);
            }

            RectTransform bodyDiv = CreateRect("CardDiv", card, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(-32f, 1f));
            AddSolidImage(bodyDiv, ModTheme.BronzeOuter);

            RectTransform footRt = CreateRect("CardFooter", card, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(-32f, 20f));
            _dodgePreviewFoot = AddText(footRt, font, 12, ModTheme.InkTextSecondary, TextAnchor.MiddleLeft, string.Empty);
        }

        private static void RefreshDodgePreview()
        {
            if (_dodgeTierRowTexts == null) return;
            HashSet<string> acquired = TongfuMinigameLogic.ParseAcquiredUniqueItems(GetCurrentTfkz());

            for (int i = 0; i < TongfuMinigameLogic.DodgeTiers.Length; i++)
            {
                DodgeRewardTier tier = TongfuMinigameLogic.DodgeTiers[i];
                string summary = TongfuMinigameLogic.FormatDodgeTierItemsSummary(tier, acquired);
                _dodgeTierRowTexts[i].text = string.Format("【{0}】  {1}", tier.Label, summary);
            }

            if (_dodgePreviewFoot != null && RuntimeData.Instance != null && RuntimeData.Instance.Team != null && RuntimeData.Instance.Team.Count > 0)
            {
                Role hero = RuntimeData.Instance.Team[0];
                int curShenfa = hero.shenfa;
                int cap = CommonSettings.SMALLGAME_MAX_ATTRIBUTE;
                int dp = RuntimeData.Instance.DodgePoint;
                _dodgePreviewFoot.text = curShenfa >= cap
                    ? string.Format("当前身法：{0}（已达小游戏上限 {1}）  ·  每次冷却 30 天", curShenfa, cap)
                    : string.Format("当前身法：{0} / {1}  ·  轻功心得：{2} / {3}（满后身法+5）  ·  每次冷却 30 天", curShenfa, cap, dp, curShenfa);
            }
        }

        private static void UpdateDodgeHud(float elapsed)
        {
            if (_dodgeTimerText != null)
            {
                _dodgeTimerText.text = string.Format("{0:0.0} 秒", elapsed);
            }
            if (_dodgeTierStatusText != null)
            {
                _dodgeTierStatusText.text = TongfuMinigameLogic.FormatDodgeTierStatus(elapsed);
            }
            if (_dodgeBarFill != null)
            {
                float ratio = TongfuMinigameLogic.GetDodgeProgressRatio(elapsed);
                _dodgeBarFill.sizeDelta = new Vector2(_dodgeBarWidth * ratio, 0f);
                Image fillImg = _dodgeBarFill.GetComponent<Image>();
                if (fillImg != null)
                {
                    if (elapsed >= 23f) fillImg.color = ModTheme.CinnabarSeal;
                    else if (elapsed >= 17f) fillImg.color = GoldTierFill;
                    else if (elapsed >= 5f) fillImg.color = ModTheme.CeladonAction;
                    else fillImg.color = ModTheme.WalnutNeutral;
                }
            }
        }

        // =====================================================================
        // 2. 白展堂・葵花点穴手 (WhacAMole)
        // =====================================================================
        [HarmonyPostfix]
        [HarmonyPatch(typeof(WhacAMole), "Start")]
        private static void MoleStartPostfix(WhacAMole __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableTongfuMinigameUi.Value)
            {
                return;
            }

            EnsureMoleUi(__instance);
            RefreshMoleLootStrip();
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(WhacAMole), "Update")]
        private static void MoleUpdatePostfix(WhacAMole __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableTongfuMinigameUi.Value)
            {
                return;
            }

            if (_moleCanvas == null)
            {
                EnsureMoleUi(__instance);
                RefreshMoleLootStrip();
            }

            bool isRunning = MoleFlagField != null && (bool)MoleFlagField.GetValue(__instance);
            float startTime = MoleStartTimeField != null ? (float)MoleStartTimeField.GetValue(__instance) : Time.time;
            float elapsed = Mathf.Max(0f, Time.time - startTime);
            float remain = Mathf.Max(0f, TongfuMinigameLogic.WhacAMoleDurationSeconds - elapsed);

            if (_moleTimerText != null)
            {
                _moleTimerText.text = isRunning
                    ? string.Format("剩余 {0:0.0} 秒", remain)
                    : "已结束";
            }

            if (_moleScoreText != null)
            {
                int pt = MolePointField != null ? (int)MolePointField.GetValue(__instance) : 0;
                int lootCount = 0;
                Dictionary<string, int> got = MoleItemsField != null ? MoleItemsField.GetValue(__instance) as Dictionary<string, int> : null;
                if (got != null)
                {
                    foreach (KeyValuePair<string, int> kv in got)
                    {
                        lootCount += kv.Value;
                    }
                }
                _moleScoreText.text = string.Format("积分：{0}  |  本次获得：{1} 件  |  勿点老板娘（-2）", pt, lootCount);
            }

            if (_moleBarFill != null)
            {
                float ratio = TongfuMinigameLogic.GetWhacAMoleRemainingRatio(elapsed);
                _moleBarFill.sizeDelta = new Vector2(_moleBarWidth * ratio, 0f);
                Image fillImg = _moleBarFill.GetComponent<Image>();
                if (fillImg != null)
                {
                    fillImg.color = remain <= 5f ? ModTheme.CinnabarSeal : (remain <= 12f ? GoldTierFill : ModTheme.CeladonAction);
                }
            }

            string curTfkz = GetCurrentTfkz();
            if (!string.Equals(curTfkz, _moleLastTfkz, StringComparison.Ordinal))
            {
                RefreshMoleLootStrip();
            }
        }

        private static void EnsureMoleUi(WhacAMole instance)
        {
            if (_moleCanvas != null)
            {
                UnityEngine.Object.Destroy(_moleCanvas);
                _moleCanvas = null;
            }

            Font font = ResolveGameFont(instance.dialogPanel);
            _moleCanvas = CreateOverlayCanvas(MoleCanvasName);
            _moleLastTfkz = null;

            // --- Top Woodblock Countdown Timer + Scale Bar (exact same grammar as Dodge) ---
            RectTransform hud = CreateRect(
                "MoleTopHud",
                _moleCanvas.transform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -12f),
                new Vector2(740f, 80f));
            AddBorderedPanel(hud, ModTheme.ChromeInk, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform timerRt = CreateRect("TimerText", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(18f, -8f), new Vector2(170f, 32f));
            _moleTimerText = AddText(timerRt, font, 22, ModTheme.IvoryText, TextAnchor.MiddleLeft, "剩余 30.0 秒");

            RectTransform scoreRt = CreateRect("ScoreText", hud, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -8f), new Vector2(-190f, 32f));
            _moleScoreText = AddText(scoreRt, font, 14, ModTheme.ParchmentMutedText, TextAnchor.MiddleRight, "积分：0  |  本次获得：0 件");

            _moleBarWidth = 700f;
            RectTransform track = CreateRect("ScaleTrack", hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(_moleBarWidth, 14f));
            AddSolidImage(track, ModTheme.TrackBackground);

            _moleBarFill = CreateRect("ScaleFill", track, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(_moleBarWidth, 0f));
            AddSolidImage(_moleBarFill, ModTheme.CeladonAction);

            for (int i = 0; i < TongfuMinigameLogic.WhacAMoleScaleTicks.Length; i++)
            {
                int sec = TongfuMinigameLogic.WhacAMoleScaleTicks[i];
                float x = (sec / TongfuMinigameLogic.WhacAMoleDurationSeconds) * _moleBarWidth;
                RectTransform tick = CreateRect("Tick_" + sec, track, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(2f, 4f));
                AddSolidImage(tick, ModTheme.GoldInner);

                RectTransform lbl = CreateRect("TickLbl_" + sec, hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-_moleBarWidth * 0.5f + x, 5f), new Vector2(44f, 16f));
                AddText(lbl, font, 12, ModTheme.ParchmentMutedText, TextAnchor.MiddleCenter, sec + "s");
            }

            // --- Compact Bottom-Left Loot Checklist Strip (never blocks center moles) ---
            RectTransform strip = CreateRect(
                "MoleLootStrip",
                _moleCanvas.transform,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(18f, 14f),
                new Vector2(640f, 58f));
            AddBorderedPanel(strip, ModTheme.XuanPaper, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform listRt = CreateRect("LootList", strip, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-24f, 20f));
            _moleLootListText = AddText(listRt, font, 13, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, string.Empty);

            RectTransform progRt = CreateRect("ProgressText", strip, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-24f, 18f));
            _moleProgressText = AddText(progRt, font, 12, ModTheme.InkTextSecondary, TextAnchor.MiddleLeft, string.Empty);
        }

        private static void RefreshMoleLootStrip()
        {
            string tfkz = GetCurrentTfkz();
            _moleLastTfkz = tfkz;
            HashSet<string> acquired = TongfuMinigameLogic.ParseAcquiredUniqueItems(tfkz);

            if (_moleLootListText != null)
            {
                _moleLootListText.text = "限定掉落：" + TongfuMinigameLogic.FormatWhacAMoleUniqueChecklist(acquired);
            }

            if (_moleProgressText != null && RuntimeData.Instance != null && RuntimeData.Instance.Team != null && RuntimeData.Instance.Team.Count > 0)
            {
                Role hero = RuntimeData.Instance.Team[0];
                int curBili = hero.bili;
                int cap = CommonSettings.SMALLGAME_MAX_ATTRIBUTE;
                int bp = RuntimeData.Instance.biliPoint;
                _moleProgressText.text = curBili >= cap
                    ? string.Format("当前臂力：{0}（已达上限 {1}）  ·  常驻含：血刀 / 大还丹 / 大蟠桃 / 九转熊蛇丸 / 生生造化丹", curBili, cap)
                    : string.Format("当前臂力：{0}/{1}  ·  臂力心得：{2}/{3}（满后+5）  ·  常驻含：血刀 / 大还丹 / 生生造化丹", curBili, cap, bp, curBili);
            }
        }
    }
}
