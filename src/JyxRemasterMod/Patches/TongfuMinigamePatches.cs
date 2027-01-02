using System;
using System.Collections;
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
    /// v0.9.27 Plan 3 Polished World A (宋版書閣 · 宣紙墨韻) HUD for 同福客栈 minigames:
    /// - 佟湘玉 轻功 (DodgeUI):
    ///   * Full centered Xuan-paper briefing modal (zero text overlap, click to dismiss -> click again to start)
    ///   * Top woodblock stopwatch + 0..23s scale bar (5/10/14/17/20/23s ticks)
    ///   * Freezes stopwatch cleanly on GameOver() (fixes vanilla leaving flag=true)
    /// - 白展堂 葵花点穴手 (WhacAMole):
    ///   * Full centered Xuan-paper briefing modal pausing countdown until player clicks Start
    ///   * Top woodblock 30s countdown scale bar (10/20/30s ticks) + live score & loot count
    ///   * Clean bottom-left _tfkz strip with safe margins (zero left-edge clipping)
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
        private static readonly FieldInfo MolePojosField = AccessTools.Field(typeof(WhacAMole), "pojos");

        private const string DodgeHudCanvasName = "JyxMod_TongfuDodgeHud";
        private const string DodgeModalCanvasName = "JyxMod_TongfuDodgeModal";
        private const string MoleHudCanvasName = "JyxMod_TongfuMoleHud";
        private const string MoleModalCanvasName = "JyxMod_TongfuMoleModal";

        private static readonly Color GoldTierFill = new Color(0.722f, 0.514f, 0.165f, 0.98f);

        // Dodge state & refs
        private static GameObject _dodgeHudCanvas;
        private static GameObject _dodgeModalCanvas;
        private static Text _dodgeTimerText;
        private static Text _dodgeTierStatusText;
        private static RectTransform _dodgeBarFill;
        private static float _dodgeBarWidth;
        private static bool _dodgeBriefingOpen;
        private static bool _dodgeStarted;
        private static bool _dodgeFinished;
        private static float _dodgeFinalElapsed;

        // WhacAMole state & refs
        private static GameObject _moleHudCanvas;
        private static GameObject _moleModalCanvas;
        private static Text _moleTimerText;
        private static Text _moleScoreText;
        private static RectTransform _moleBarFill;
        private static float _moleBarWidth;
        private static Text _moleLootListText;
        private static Text _moleProgressText;
        private static string _moleLastTfkz;
        private static bool _moleBriefingOpen;
        private static bool _moleReadyToStart;
        private static float _moleOpenedAtTime;
        private static GameObject _moleClickToStartOverlay;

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

        private static GameObject CreateOverlayCanvas(string name, int sortOrder, bool interactive)
        {
            GameObject go = new GameObject(name);
            Canvas canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortOrder;

            CanvasScaler scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 0.5f;

            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            cg.interactable = interactive;
            cg.blocksRaycasts = interactive;

            if (interactive)
            {
                go.AddComponent<GraphicRaycaster>();
            }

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
            t.lineSpacing = 1.18f;
            t.supportRichText = true;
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

        private static Button CreateActionButton(RectTransform parent, Font font, string label, Vector2 pos, Vector2 size, Color bgColor, UnityEngine.Events.UnityAction onClick)
        {
            RectTransform btnRt = CreateRect("ActionBtn", parent, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), pos, size);
            Image bg = AddSolidImage(btnRt, bgColor);
            Button btn = btnRt.gameObject.AddComponent<Button>();
            btn.targetGraphic = bg;
            if (onClick != null)
            {
                btn.onClick.AddListener(onClick);
            }

            RectTransform txtRt = CreateRect("Label", btnRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddText(txtRt, font, 17, ModTheme.IvoryText, TextAnchor.MiddleCenter, label);
            return btn;
        }

        // =====================================================================
        // 1. 佟湘玉・轻功 (DodgeUI)
        // =====================================================================
        [HarmonyPrefix]
        [HarmonyPatch(typeof(DodgeUI), "RandomItem")]
        private static bool DodgeRandomItemPrefix(string[] names, ref Item __result)
        {
            if (names == null
                || names.Length == 0
                || RuntimeData.Instance == null
                || !Plugin.OverrideConfig.EnableTongfuUniquePriority.Value)
            {
                return true;
            }

            if (RuntimeData.Instance.KeyValues == null)
            {
                return true;
            }

            if (!RuntimeData.Instance.KeyValues.ContainsKey("_tfkz"))
            {
                RuntimeData.Instance.KeyValues.Add("_tfkz", string.Empty);
            }

            HashSet<string> acquired = TongfuMinigameLogic.ParseAcquiredUniqueItems(GetCurrentTfkz());
            int weight = Plugin.OverrideConfig.LeizhenSwordDropWeight.Value;
            List<string> pool = TongfuMinigameLogic.BuildWeightedDodgePool(names, acquired, true, weight);
            if (pool.Count == 0)
            {
                return true;
            }

            string picked = pool[UnityEngine.Random.Range(0, pool.Count)];
            Item item = ResourceManager.Get<Item>(picked);
            if (item == null)
            {
                return true;
            }

            if (TongfuMinigameLogic.DodgeUniqueItems.Contains(item.Name))
            {
                RuntimeData.Instance.KeyValues["_tfkz"] = RuntimeData.Instance.KeyValues["_tfkz"] + "#" + item.Name;
            }

            if (Plugin.Log != null)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[TongfuDodge] Weighted pick '{0}' (poolSize={1}, leizhenWeight={2})",
                    item.Name,
                    pool.Count,
                    weight));
            }

            __result = item;
            return false;
        }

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

            _dodgeFinished = false;
            _dodgeStarted = false;
            _dodgeFinalElapsed = 0f;
            _dodgeBriefingOpen = true;
            if (DodgeStartTimeField != null)
            {
                DodgeStartTimeField.SetValue(null, Time.time);
            }
            NormalizeDodgePlayerScale(__instance);
            EnsureDodgeUi(__instance);
            UpdateDodgeHud(0f, false);
        }

        private static void NormalizeDodgePlayerScale(DodgeUI instance)
        {
            if (instance == null || instance.zhu == null || instance.zhu.sprite == null)
            {
                return;
            }

            // Target the exact visual world size of the vanilla opponent portraits (dong/xi/nan/bei)
            float targetWorldSize = 0f;
            if (instance.dong != null && instance.dong.sprite != null)
            {
                targetWorldSize = Mathf.Max(instance.dong.bounds.size.x, instance.dong.bounds.size.y);
            }
            if (targetWorldSize < 0.05f)
            {
                targetWorldSize = 1.28f;
            }

            Vector3 spriteSize = instance.zhu.sprite.bounds.size;
            float unscaledMax = Mathf.Max(spriteSize.x, spriteSize.y);
            if (unscaledMax < 0.001f)
            {
                return;
            }

            float parentScaleX = instance.zhu.transform.parent != null ? Mathf.Abs(instance.zhu.transform.parent.lossyScale.x) : 1f;
            float parentScaleY = instance.zhu.transform.parent != null ? Mathf.Abs(instance.zhu.transform.parent.lossyScale.y) : 1f;
            float parentScale = Mathf.Max(0.001f, Mathf.Max(parentScaleX, parentScaleY));

            float desiredLocalScale = (targetWorldSize / unscaledMax) / parentScale;
            instance.zhu.transform.localScale = new Vector3(desiredLocalScale, desiredLocalScale, 1f);

            BoxCollider2D box = instance.zhu.GetComponent<BoxCollider2D>();
            CircleCollider2D circle = instance.zhu.GetComponent<CircleCollider2D>();
            // Keep collider strictly matched to the normalized visual portrait (fair 72% hitbox)
            if (box != null)
            {
                box.size = new Vector2(spriteSize.x * 0.72f, spriteSize.y * 0.72f);
                box.offset = Vector2.zero;
            }
            else if (circle != null)
            {
                circle.radius = unscaledMax * 0.36f;
                circle.offset = Vector2.zero;
            }

            if (Plugin.Log != null)
            {
                Plugin.Log.LogInfo(string.Format(
                    "[TongfuDodge] Normalized zhu sprite='{0}' raw={1:0.00} target={2:0.00} localScale={3:0.000} box={4} circle={5}",
                    instance.zhu.sprite.name,
                    unscaledMax,
                    targetWorldSize,
                    desiredLocalScale,
                    box != null ? box.size.ToString() : "none",
                    circle != null ? circle.radius.ToString("0.00") : "none"));
            }
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DodgeUI), "StartClick")]
        private static bool DodgeStartClickPrefix()
        {
            // First click closes the briefing modal; second click starts the run.
            if (_dodgeBriefingOpen)
            {
                CloseDodgeBriefing();
                return false;
            }
            // Only initialize startTime on the actual start click (never reset timer on mid-game clicks!)
            if (!_dodgeStarted && !_dodgeFinished)
            {
                _dodgeStarted = true;
                if (DodgeStartTimeField != null)
                {
                    DodgeStartTimeField.SetValue(null, Time.time);
                }
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DodgeUI), "OnTriggerEnter2D")]
        private static bool DodgeTriggerGuardPrefix(DodgeUI __instance)
        {
            // Block any accidental collision on zhu (type == -1) before the player actually starts or after GameOver.
            if (__instance != null
                && __instance.type == -1
                && Plugin.OverrideConfig.EnableTongfuMinigameUi.Value
                && (_dodgeBriefingOpen || !_dodgeStarted || _dodgeFinished))
            {
                return false;
            }
            return true;
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(DodgeUI), "GameOver")]
        private static bool DodgeGameOverPrefix()
        {
            // Guard against premature GameOver before active play begins (e.g. lingering static startTime = 0f).
            if (Plugin.OverrideConfig.EnableTongfuMinigameUi.Value
                && (_dodgeBriefingOpen || !_dodgeStarted || _dodgeFinished))
            {
                return false;
            }
            float startTime = DodgeStartTimeField != null ? (float)DodgeStartTimeField.GetValue(null) : Time.time;
            _dodgeFinalElapsed = Mathf.Max(0f, Time.time - startTime);
            _dodgeFinished = true;
            _dodgeStarted = false;
            UpdateDodgeHud(_dodgeFinalElapsed, true);
            return true;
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

            if (_dodgeHudCanvas == null)
            {
                EnsureDodgeUi(__instance);
            }

            if (_dodgeFinished)
            {
                UpdateDodgeHud(_dodgeFinalElapsed, true);
                return;
            }

            if (_dodgeBriefingOpen)
            {
                return;
            }

            bool isRunning = DodgeFlagField != null && (bool)DodgeFlagField.GetValue(__instance);
            if (!isRunning)
            {
                return;
            }

            float startTime = DodgeStartTimeField != null ? (float)DodgeStartTimeField.GetValue(null) : Time.time;
            float elapsed = Mathf.Max(0f, Time.time - startTime);
            UpdateDodgeHud(elapsed, false);
        }

        private static void CloseDodgeBriefing()
        {
            _dodgeBriefingOpen = false;
            if (_dodgeModalCanvas != null)
            {
                _dodgeModalCanvas.SetActive(false);
            }
            if (_dodgeTierStatusText != null)
            {
                _dodgeTierStatusText.text = "点击画面开始轻功修炼  |  5秒起有奖";
            }
        }

        private static void EnsureDodgeUi(DodgeUI instance)
        {
            if (_dodgeHudCanvas != null) UnityEngine.Object.Destroy(_dodgeHudCanvas);
            if (_dodgeModalCanvas != null) UnityEngine.Object.Destroy(_dodgeModalCanvas);

            Font font = ResolveGameFont(instance.dialogPanel);

            // --- Top Woodblock Timer + Scale Bar ---
            _dodgeHudCanvas = CreateOverlayCanvas(DodgeHudCanvasName, 120, false);
            RectTransform hud = CreateRect(
                "DodgeTopHud",
                _dodgeHudCanvas.transform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -12f),
                new Vector2(740f, 80f));
            AddBorderedPanel(hud, ModTheme.ChromeInk, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform timerRt = CreateRect("TimerText", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -8f), new Vector2(180f, 32f));
            _dodgeTimerText = AddText(timerRt, font, 22, ModTheme.IvoryText, TextAnchor.MiddleLeft, "0.0 秒");

            RectTransform statusRt = CreateRect("StatusText", hud, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -8f), new Vector2(-200f, 32f));
            _dodgeTierStatusText = AddText(statusRt, font, 15, ModTheme.ParchmentMutedText, TextAnchor.MiddleRight, "请先查看奖励说明");

            _dodgeBarWidth = 700f;
            RectTransform track = CreateRect("ScaleTrack", hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(_dodgeBarWidth, 14f));
            AddSolidImage(track, ModTheme.TrackBackground);

            _dodgeBarFill = CreateRect("ScaleFill", track, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 0f));
            AddSolidImage(_dodgeBarFill, ModTheme.CeladonAction);

            for (int i = 0; i < TongfuMinigameLogic.DodgeScaleTicks.Length; i++)
            {
                int sec = TongfuMinigameLogic.DodgeScaleTicks[i];
                float x = (sec / TongfuMinigameLogic.DodgeMaxGaugeSeconds) * _dodgeBarWidth;
                RectTransform tick = CreateRect("Tick_" + sec, track, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, 0f), new Vector2(2f, 4f));
                AddSolidImage(tick, ModTheme.GoldInner);

                RectTransform lbl = CreateRect("TickLbl_" + sec, hud, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-_dodgeBarWidth * 0.5f + x, 5f), new Vector2(44f, 16f));
                AddText(lbl, font, 12, ModTheme.ParchmentMutedText, TextAnchor.MiddleCenter, sec + "s");
            }

            // --- Full Centered Briefing Modal (zero overlap, click to close -> click again to start) ---
            _dodgeModalCanvas = CreateOverlayCanvas(DodgeModalCanvasName, 140, true);
            RectTransform scrimRt = CreateRect("Scrim", _dodgeModalCanvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image scrimImg = AddSolidImage(scrimRt, new Color(0.08f, 0.06f, 0.04f, 0.72f));
            Button scrimBtn = scrimRt.gameObject.AddComponent<Button>();
            scrimBtn.targetGraphic = scrimImg;
            scrimBtn.onClick.AddListener(CloseDodgeBriefing);

            RectTransform modal = CreateRect("DodgeBriefingCard", _dodgeModalCanvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(940f, 566f));
            AddBorderedPanel(modal, ModTheme.XuanPaper, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform titleRt = CreateRect("Title", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-56f, 34f));
            AddText(titleRt, font, 23, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, "同福客栈 · 轻功奖励一览（佟湘玉）");

            RectTransform subRt = CreateRect("Subtitle", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -56f), new Vector2(-56f, 22f));
            AddText(subRt, font, 14, ModTheme.InkTextSecondary, TextAnchor.MiddleLeft, "规则：拖动主角头像躲避四周头像，按坚持秒数随机获得对应档位 1 件奖励；“限定”每存档仅出 1 次。");

            RectTransform topDiv = CreateRect("TopDiv", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -86f), new Vector2(-56f, 2f));
            AddSolidImage(topDiv, ModTheme.BronzeOuter);

            // Explicit generous row heights so 14-16s (10 manuals) never overlaps neighbors
            HashSet<string> acquired = TongfuMinigameLogic.ParseAcquiredUniqueItems(GetCurrentTfkz());
            float[] rowHeights = { 34f, 50f, 96f, 44f, 44f, 44f };
            float curY = -100f;
            for (int i = 0; i < TongfuMinigameLogic.DodgeTiers.Length; i++)
            {
                DodgeRewardTier tier = TongfuMinigameLogic.DodgeTiers[i];
                float h = i < rowHeights.Length ? rowHeights[i] : 44f;

                RectTransform rowBg = CreateRect("RowBg_" + i, modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, curY), new Vector2(-56f, h));
                AddSolidImage(rowBg, (i % 2 == 0) ? new Color(0.84f, 0.78f, 0.67f, 0.52f) : new Color(0.90f, 0.85f, 0.75f, 0.35f));

                RectTransform labelRt = CreateRect("TierLabel", rowBg, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(14f, 0f), new Vector2(106f, -8f));
                AddText(labelRt, font, 16, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, "【" + tier.Label + "】");

                RectTransform itemsRt = CreateRect("TierItems", rowBg, new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(126f, 0f), new Vector2(-140f, -8f));
                string summary = TongfuMinigameLogic.FormatDodgeTierItemsSummary(tier, acquired);
                AddText(itemsRt, font, 15, ModTheme.InkTextPrimary, TextAnchor.MiddleLeft, summary);

                curY -= (h + 6f);
            }

            RectTransform botDiv = CreateRect("BotDiv", modal, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 108f), new Vector2(-56f, 1f));
            AddSolidImage(botDiv, ModTheme.BronzeOuter);

            string footText = "每次冷却：游戏内 30 天";
            if (RuntimeData.Instance != null && RuntimeData.Instance.Team != null && RuntimeData.Instance.Team.Count > 0)
            {
                Role hero = RuntimeData.Instance.Team[0];
                int cap = CommonSettings.SMALLGAME_MAX_ATTRIBUTE;
                footText = hero.shenfa >= cap
                    ? string.Format("当前身法：{0}（已达小游戏上限 {1}）  ·  每次冷却 30 天", hero.shenfa, cap)
                    : string.Format("当前身法：{0} / {1}  ·  轻功心得：{2} / {3}（满后身法+5）  ·  每次冷却 30 天", hero.shenfa, cap, RuntimeData.Instance.DodgePoint, hero.shenfa);
            }
            RectTransform footRt = CreateRect("Footer", modal, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(-56f, 24f));
            AddText(footRt, font, 14, ModTheme.InkTextSecondary, TextAnchor.MiddleCenter, footText);

            CreateActionButton(modal, font, "已知晓（返回画面后，再点击一次开始）", new Vector2(0f, 22f), new Vector2(360f, 44f), ModTheme.CinnabarSeal, CloseDodgeBriefing);
            _dodgeModalCanvas.SetActive(_dodgeBriefingOpen);
        }

        private static void UpdateDodgeHud(float elapsed, bool frozen)
        {
            if (_dodgeTimerText != null)
            {
                _dodgeTimerText.text = frozen
                    ? string.Format("最终 {0:0.0} 秒", elapsed)
                    : string.Format("{0:0.0} 秒", elapsed);
            }
            if (_dodgeTierStatusText != null)
            {
                if (frozen)
                {
                    int idx = TongfuMinigameLogic.GetDodgeTierIndex(elapsed);
                    string tierName = idx < 0 ? "未入档（不足5秒）" : TongfuMinigameLogic.DodgeTiers[idx].Label;
                    _dodgeTierStatusText.text = string.Format("已结束  |  结算档位：【{0}】", tierName);
                }
                else
                {
                    _dodgeTierStatusText.text = TongfuMinigameLogic.FormatDodgeTierStatus(elapsed);
                }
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

            _moleBriefingOpen = true;
            _moleReadyToStart = false;
            _moleOpenedAtTime = Time.time;
            EnsureMoleUi(__instance);
            RefreshMoleLootStrip();
        }

        [HarmonyPrefix]
        [HarmonyPatch(typeof(WhacAMole), "Update")]
        private static bool MoleUpdatePrefix(WhacAMole __instance)
        {
            if (__instance == null || !Plugin.OverrideConfig.EnableTongfuMinigameUi.Value)
            {
                return true;
            }

            // Pause countdown & mole spawning while briefing modal OR ready-to-start wait screen is active
            if (_moleBriefingOpen || _moleReadyToStart)
            {
                return false;
            }

            return true;
        }

        [HarmonyPostfix]
        [HarmonyPatch(typeof(WhacAMole), "Update")]
        private static void MoleUpdatePostfix(WhacAMole __instance)
        {
            if (__instance == null
                || !Plugin.OverrideConfig.EnableTongfuMinigameUi.Value
                || _moleBriefingOpen
                || _moleReadyToStart)
            {
                return;
            }

            if (_moleHudCanvas == null)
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

        private static void CloseMoleBriefing()
        {
            if (!_moleBriefingOpen) return;
            _moleBriefingOpen = false;
            _moleReadyToStart = true;

            if (_moleModalCanvas != null)
            {
                _moleModalCanvas.SetActive(false);
            }
            if (_moleClickToStartOverlay != null)
            {
                _moleClickToStartOverlay.SetActive(true);
            }
            if (_moleScoreText != null)
            {
                _moleScoreText.text = "准备就绪  |  点击画面任意处开始 30 秒倒计时";
            }
        }

        private static void StartMoleFromReady(WhacAMole instance)
        {
            if (!_moleReadyToStart) return;
            float pausedDuration = Mathf.Max(0f, Time.time - _moleOpenedAtTime);
            _moleReadyToStart = false;

            if (_moleClickToStartOverlay != null)
            {
                _moleClickToStartOverlay.SetActive(false);
            }

            if (instance != null && MoleStartTimeField != null)
            {
                MoleStartTimeField.SetValue(instance, Time.time);

                // Shift each MolePojo.activeTime by pausedDuration so spawning begins naturally
                if (MolePojosField != null)
                {
                    IDictionary pojos = MolePojosField.GetValue(instance) as IDictionary;
                    if (pojos != null)
                    {
                        foreach (DictionaryEntry entry in pojos)
                        {
                            object pojo = entry.Value;
                            if (pojo == null) continue;
                            FieldInfo atField = AccessTools.Field(pojo.GetType(), "activeTime");
                            if (atField != null)
                            {
                                float cur = (float)atField.GetValue(pojo);
                                atField.SetValue(pojo, cur + pausedDuration);
                            }
                        }
                    }
                }
            }
        }

        private static void EnsureMoleUi(WhacAMole instance)
        {
            if (_moleHudCanvas != null) UnityEngine.Object.Destroy(_moleHudCanvas);
            if (_moleModalCanvas != null) UnityEngine.Object.Destroy(_moleModalCanvas);

            Font font = ResolveGameFont(instance.dialogPanel);
            _moleLastTfkz = null;

            // --- Top Woodblock Countdown Timer + Scale Bar ---
            _moleHudCanvas = CreateOverlayCanvas(MoleHudCanvasName, 120, false);
            RectTransform hud = CreateRect(
                "MoleTopHud",
                _moleHudCanvas.transform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -12f),
                new Vector2(740f, 80f));
            AddBorderedPanel(hud, ModTheme.ChromeInk, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform timerRt = CreateRect("TimerText", hud, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(20f, -8f), new Vector2(180f, 32f));
            _moleTimerText = AddText(timerRt, font, 22, ModTheme.IvoryText, TextAnchor.MiddleLeft, "剩余 30.0 秒");

            RectTransform scoreRt = CreateRect("ScoreText", hud, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-20f, -8f), new Vector2(-200f, 32f));
            _moleScoreText = AddText(scoreRt, font, 14, ModTheme.ParchmentMutedText, TextAnchor.MiddleRight, "积分：0  |  本次获得：0 件  |  勿点老板娘（-2）");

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

            // --- Compact Bottom-Left Loot Checklist Strip (safe left inset = 40px) ---
            RectTransform strip = CreateRect(
                "MoleLootStrip",
                _moleHudCanvas.transform,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(40f, 16f),
                new Vector2(680f, 58f));
            AddBorderedPanel(strip, ModTheme.XuanPaper, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform listRt = CreateRect("LootList", strip, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -8f), new Vector2(-36f, 20f));
            _moleLootListText = AddText(listRt, font, 13, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, string.Empty);

            RectTransform progRt = CreateRect("ProgressText", strip, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(-36f, 18f));
            _moleProgressText = AddText(progRt, font, 12, ModTheme.InkTextSecondary, TextAnchor.MiddleLeft, string.Empty);

            // --- Centered Briefing Modal (pauses 30s countdown until user clicks Start) ---
            _moleModalCanvas = CreateOverlayCanvas(MoleModalCanvasName, 140, true);
            RectTransform scrimRt = CreateRect("Scrim", _moleModalCanvas.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            AddSolidImage(scrimRt, new Color(0.08f, 0.06f, 0.04f, 0.72f));

            RectTransform modal = CreateRect("MoleBriefingCard", _moleModalCanvas.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 380f));
            AddBorderedPanel(modal, ModTheme.XuanPaper, ModTheme.BronzeOuter, ModTheme.GoldInner);

            RectTransform titleRt = CreateRect("Title", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(-56f, 34f));
            AddText(titleRt, font, 23, ModTheme.CinnabarHeading, TextAnchor.MiddleLeft, "同福客栈 · 葵花点穴手说明（白展堂）");

            RectTransform topDiv = CreateRect("TopDiv", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(-56f, 2f));
            AddSolidImage(topDiv, ModTheme.BronzeOuter);

            HashSet<string> acquired = TongfuMinigameLogic.ParseAcquiredUniqueItems(GetCurrentTfkz());
            string body = string.Format(
                "玩法规则：限时 30 秒，点击人物积攒臂力心得（勿点老板娘佟湘玉：-2 分）；点击随机出现的道具即可收入囊中。\n\n" +
                "限定掉落（每存档各 1 次）：{0}\n\n" +
                "常驻随机掉落（可重复获得）：血刀、大还丹、大蟠桃、冬虫夏草、九转熊蛇丸、生生造化丹",
                TongfuMinigameLogic.FormatWhacAMoleUniqueChecklist(acquired));

            RectTransform bodyRt = CreateRect("Body", modal, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(-56f, 170f));
            AddText(bodyRt, font, 16, ModTheme.InkTextPrimary, TextAnchor.UpperLeft, body);

            string footText = "每次冷却：游戏内 30 天";
            if (RuntimeData.Instance != null && RuntimeData.Instance.Team != null && RuntimeData.Instance.Team.Count > 0)
            {
                Role hero = RuntimeData.Instance.Team[0];
                int cap = CommonSettings.SMALLGAME_MAX_ATTRIBUTE;
                footText = hero.bili >= cap
                    ? string.Format("当前臂力：{0}（已达小游戏上限 {1}）  ·  每次冷却 30 天", hero.bili, cap)
                    : string.Format("当前臂力：{0} / {1}  ·  臂力心得：{2} / {3}（满后臂力+5）  ·  每次冷却 30 天", hero.bili, cap, RuntimeData.Instance.biliPoint, hero.bili);
            }
            RectTransform footRt = CreateRect("Footer", modal, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 78f), new Vector2(-56f, 24f));
            AddText(footRt, font, 14, ModTheme.InkTextSecondary, TextAnchor.MiddleCenter, footText);

            WhacAMole captured = instance;
            CreateActionButton(modal, font, "已知晓（返回画面后，再点击一次开始）", new Vector2(0f, 22f), new Vector2(380f, 44f), ModTheme.CinnabarSeal, CloseMoleBriefing);
            _moleModalCanvas.SetActive(_moleBriefingOpen);

            // --- Ready-to-Start Click Catcher (unified 2-click start rhythm with Dodge) ---
            if (_moleClickToStartOverlay != null) UnityEngine.Object.Destroy(_moleClickToStartOverlay);
            _moleClickToStartOverlay = CreateOverlayCanvas("JyxMod_TongfuMoleReady", 130, true);
            RectTransform readyRt = CreateRect("ReadyScrim", _moleClickToStartOverlay.transform, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            Image readyImg = AddSolidImage(readyRt, new Color(0f, 0f, 0f, 0.01f));
            Button readyBtn = readyRt.gameObject.AddComponent<Button>();
            readyBtn.targetGraphic = readyImg;
            readyBtn.onClick.AddListener(delegate
            {
                StartMoleFromReady(captured);
            });

            RectTransform hintRt = CreateRect("ReadyHint", readyRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 64f));
            AddBorderedPanel(hintRt, new Color(0.133f, 0.110f, 0.086f, 0.88f), ModTheme.BronzeOuter, ModTheme.GoldInner);
            RectTransform hintTxtRt = CreateRect("HintText", hintRt, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24f, -12f));
            AddText(hintTxtRt, font, 20, ModTheme.IvoryText, TextAnchor.MiddleCenter, "点击画面任意处开始（30 秒倒计时）");
            _moleClickToStartOverlay.SetActive(false);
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
